using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Group;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Layer;
using FFXIVClientStructs.Interop;
using Task = System.Threading.Tasks.Task;
using Transform = FFXIVClientStructs.FFXIV.Client.LayoutEngine.Transform;

namespace Jumpingway.Furniture;

public class SharedGroup : IAsyncDisposable
{
    public Pointer<SharedGroupLayoutInstance> Data;
    
    private readonly CancellationTokenSource cts;
    private CancellationToken Token => cts.Token;
    
    private static uint IDCounter;
    public uint Id { get; } = Interlocked.Increment(ref IDCounter);

    public Vector3 Position { get; set; } = Vector3.Zero;
    public Quaternion Rotation { get; set; } = Quaternion.Identity;
    public Vector3 Scale { get; set; } = Vector3.One;

    public byte Stain { get; set; }

    public FurnitureRowRef Furniture { get; init; }
    public string Path => Furniture.Path;
    public ushort MaterialKey { get; init; }
    public bool Variant { get; init; }

    public SharedGroup(FurnitureRowRef furniture, CancellationToken token = default)
    {
        Furniture = furniture;
        cts = CancellationTokenSource.CreateLinkedTokenSource(token);
        
        if (!Service.DataManager.FileExists(Path))
        {
            Service.Log.Error($"SGB {Path} not found!");
            return;
        }
        
        Service.Log.Verbose($"Spawning shared group {Id}");
    }

    public async Task LoadAsync()
    {
        await Service.Framework.Run(() =>
        {
            if (!TryCreateSharedGroup()) throw new Exception($"Failed to load {Path}");
            UpdateTransform();
        }, Token);

        await Init();
    }

    private unsafe bool TryCreateSharedGroup()
    {
        Service.Log.Verbose($"Attempting to create shared group {Path}");

        try
        {
            var transform = new Transform
            {
                Translation = Position,
                Rotation = Rotation,
                Scale = Scale
            };

            Data = Service.GroupFunctions.Create(transform, Path);
            return !Data.IsNull;
        }
        catch (Exception e)
        {
            Service.Log.Error($"Failed to create shared group {Path}: {e}");
        }
        
        return false;
    }

    private async Task Init()
    {
        Token.ThrowIfCancellationRequested();
        if (Data.IsNull) return;
        
        while (!await Service.Framework.Run(IsLoaded, Token))
        {
            Token.ThrowIfCancellationRequested();
            if (Data.IsNull) return;
            await Service.Framework.DelayTicks(1, Token);
        }

        await Service.Framework.Run(OnLoad, Token);
    }
    
    private unsafe bool IsLoaded()
    {
        return !Data.IsNull && Data.Value->IsPrimaryReady() && Data.Value->StainInfo != null;
    }

    private void OnLoad()
    {
        ThreadSafety.AssertMainThread("Attempted to load SGL off thread!");
        UpdateTransform();
        StartStainTask();
        FixFlags();
    }

    public unsafe void UpdateTransform()
    {
        if (Data.IsNull) return;
        var transform = Data.Value->GetTransformImpl();

        if (transform == null) return;
        transform->Translation = Position;
        transform->Rotation = Rotation;
        transform->Scale = Scale;
        
        Data.Value->SetActive(true); // Doing this specifically fixes mannequin models not spawning- however if it causes issues down the road we may have to remove this line
        Data.Value->SetTransformImpl(transform);
        ToggleVariant(); // seems you need to apply this after updating transform
    }

    private unsafe void FixFlags()
    {
        var stainInfo = (SharedGroupStainInfoEx*)Data.Value->StainInfo;
        stainInfo->SnapFlags |= SnapFlags.NeedsSnap;
        stainInfo->PlacementType = (PlacementType)Furniture.HousingItemCategory;
        
        foreach (var ptr in Data.Value->Instances.Instances)
        {
            if (ptr.IsNull) continue;
            var instance = ptr.Value->Instance;
            
            if (instance->Id.Type != InstanceType.BgPart) continue;
            
            var bgObject = (BgObjectEx*)((BgPartsLayoutInstance*)instance)->GraphicsObject;
            bgObject->RenderFlags |= BgObjectRenderFlags.Furniture;
        }
    }

    private unsafe void ToggleVariant()
    {
        if (Data.IsNull || Furniture.CustomTalk.RowId == 0) return;

        if (!Variant)
        {
            Data.Value->PlayTimeline(0, 0);
            return;
        }
        
        for (uint i = 1; i < 16; ++i)
        {
            if (!Data.Value->IsTimelineIndexValid(i))
                continue;
            
            Data.Value->PlayTimeline(i, 0);
        }
    }

    private unsafe bool TrySetColor()
    { 
        if (!Data.Value->IsPrimaryReady()) return false;
        if (Data.Value->StainInfo == null) return false;

        if (Stain == 0) Stain = Data.Value->StainInfo->DefaultStainIndex;
        
        if (Data.Value->TryApplyStain(Stain))
            return true;
        
        var byteColor = SharedGroupLayoutInstance.GetObjectStainColorByIndex(Stain);
        if (byteColor == null) return false;
        
        Data.Value->ApplyStain(byteColor);
        Data.Value->ReapplyStain();

        return ((LayoutManagerEx*)Data.Value->Layout)->StainNeedsUpdating != 1;
    }

    private static uint StainingOwner;
    private bool stainTaskActive;
    
    private void ApplyStainTask(IFramework framework)
    {
        if (Data.IsNull || Token.IsCancellationRequested)
        {
            StopStainTask();
            return;
        }
        
        if (StainingOwner != 0 && StainingOwner != Id) return;
        
        StainingOwner = Id;
        
        Service.Log.Verbose($"Applying stain {Stain} to {Path}");
        if (TrySetColor())
        {
            Service.Log.Verbose("Successfully applied stain!");
            LoadMaterial(0, MaterialKey);
            UpdateTransform(); // fixes spinning enigma partitions... LOL
            StopStainTask();
            return;
        }
        
        Service.Log.Verbose("Failed to apply stain, attempting again..");
    }

    private void StartStainTask()
    {
        if (Token.IsCancellationRequested || Data.IsNull) return;
        
        if (!stainTaskActive)
        {
            Service.Framework.Update += ApplyStainTask;
            stainTaskActive = true;
        }

        Service.Framework.Run(() => ApplyStainTask(null!), Token);
    }

    private void StopStainTask()
    {
        if (StainingOwner == Id)
            StainingOwner = 0;

        if (stainTaskActive)
        {
            Service.Framework.Update -= ApplyStainTask;
            stainTaskActive = false;
        }
    }
    
    /// <summary>
    /// Load a "material" for this group. This applies to plants, wallpapers, paintings, and fish prints
    /// </summary>
    /// <param name="slot">The child slot to load the material</param>
    /// <param name="key">The model key to load. Found via VaseFlower or GardeningSeed sheets</param>
    public unsafe void LoadMaterial(long slot, ushort key)
    {
        Service.Log.Verbose($"Attempting to load material {key}");

        if (Data.IsNull) return;

        try
        {
            Service.GroupFunctions.TryLoadMaterial(Data, slot, key);
            Service.Log.Verbose($"Successfully loaded material {key}");
        }
        catch (Exception e)
        {
            Service.Log.Error($"Failed to load material {key}", e);
        }
    }

    /// <summary>
    /// Load a "sub material" for this group. This generally applies to flowers, as they have different colors to load.
    /// </summary>
    /// <param name="slot">The child slot to load the material</param>
    /// <param name="key">Not entirely sure what this is, but for flowers it is the Unknown1 column in VaseFlower</param>
    /// <param name="subKey">VaseFlower Unknown2, the actual color to load</param>
    public unsafe void LoadSubMaterial(uint slot, ushort key, ushort subKey)
    {
        Service.Log.Verbose($"Attempting to load sub material {key}");
        if (Data.IsNull) return;
        try
        {
            Service.GroupFunctions.TryLoadSubMaterial(Data, slot, key, subKey);
            Service.Log.Verbose($"Successfully loaded sub material {key}");
        }
        catch (Exception e)
        {
            Service.Log.Error($"Failed to load sub material {key}", e);
        }
    }

    /// <summary>
    /// Loads aquarium models at specified slots
    /// </summary>
    /// <param name="slot">The slot to load the data into. 0 = Water type (AquariumWater sheet), 1 = Accessory, 2-5 = Fish (AquariumFish sheet)</param>
    /// <param name="key">The model key to load</param>
    /// <param name="size">Typically the size of the aquarium, but for fish it depends on their size.</param>
    public unsafe void LoadAquariumData(uint slot, ushort key, ushort size)
    {
        Service.Log.Verbose($"Attempting to load aquarium data {key}");
        if (Data.IsNull) return;
        try
        {
            Service.GroupFunctions.TryLoadAquariumData(Data, slot, key, size);
            Service.Log.Verbose($"Successfully loaded aquarium data {key}");
        }
        catch (Exception e)
        {
            Service.Log.Error($"Failed to load aquarium data {key}", e);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await cts.CancelAsync();
        await Service.Framework.Run(() =>
        {
            Service.Log.Verbose($"Disposing {Path}");
            StopStainTask();

            unsafe
            {
                if (Data.IsNull) return;
                Service.GroupFunctions.Destroy(Data);
                Data = null;
            }
        });
        
        cts.Dispose();
    }
}
