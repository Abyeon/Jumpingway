using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.Interop;
using Jumpingway.Furniture;

namespace Jumpingway.Services;

public class HouseManager : IAsyncDisposable
{
    public delegate void FurnitureSnapHandler(ref bool shouldOverride);
    public delegate void FurniturePhaseHandler(Vector3 position, float radius, ref bool shouldOverride);
    
    internal event FurnitureSnapHandler? OnFurnitureSnap;
    internal event FurniturePhaseHandler? OnFurniturePhase;
    
    private delegate void SnapFurnitureDelegate(nint housingLayoutController, bool onlySnapDirtyFurniture);
    private delegate Pointer<LayoutWorld> PhaseFurnitureDelegate(Pointer<Vector3> position, float radius);
    
    [Signature("E9 ?? ?? ?? ?? 48 83 C4 ?? 41 5C C3", DetourName = nameof(SnapFurnitureDetour))]
    private readonly Hook<SnapFurnitureDelegate>? snapFurnitureHook = null!;

    [Signature("E9 ?? ?? ?? ?? C7 83 ?? ?? ?? ?? 00 00 00 00 0F 28 74 24", DetourName = nameof(PhaseFurnitureDetour))]
    private readonly Hook<PhaseFurnitureDelegate>? phaseFurnitureHook = null!;
    
    public HouseManager()
    {
        Service.GameInteropProvider.InitializeFromAttributes(this);
        snapFurnitureHook?.Enable();
        phaseFurnitureHook?.Enable();
    }
    
    #region FurnitureToggling

    private readonly Dictionary<int, FurnitureState> cachedFurnitureStates = new();
    private bool furnitureShowing = true;
    
    public unsafe void ToggleRealFurniture(bool enabled)
    {
        var man = HousingManager.Instance();
        if (man is null) return;
        if (!man->IsInside()) return;

        var gameObjectManager = GameObjectManager.Instance();
        if (gameObjectManager is null) return;

        var furnMan = man->GetFurnitureManager();
        if (furnMan is null) return;

        // Toggle event npcs
        foreach (Pointer<GameObject> obj in gameObjectManager->Objects.IndexSorted)
        {
            if (obj.IsNull) continue;
            if (obj.Value->GetObjectKind() != ObjectKind.EventNpc) continue;
            obj.Value->SetVisibility((byte)(enabled ? 0 : 1));
        }
        
        ref var arr = ref furnMan->ObjectManager.ObjectArray;
        var max = Math.Min(arr.Objects.Length, arr.ObjectCount);
        foreach (var ptr in furnMan->FurnitureVector)
        {
            if (ptr.IsNull) continue;
            
            int index = ptr.Value->Index;
            if ((uint)index >= (uint)max) continue;
            
            var obj = (HousingObject*)arr.Objects[index].Value;
            if (obj == null) continue;

            ToggleHousingObject(index, obj, enabled);
        }
        
        // Clear the cached furniture after stopping preview
        if (enabled) cachedFurnitureStates.Clear();
        furnitureShowing = enabled;
    }
    
    private unsafe void ToggleHousingObject(int key, HousingObject* obj, bool enabled)
    {
        var group = obj->SharedGroupLayoutInstance;
        if (group == null) return;

        switch (enabled)
        {
            case true:
                if (!cachedFurnitureStates.TryGetValue(key, out var state))
                {
                    group->SetActive(true);
                    break;
                }

                state.ApplyStateTo(obj);
                break;
            case false:
                cachedFurnitureStates.TryAdd(key, FurnitureState.CopyAndDisable(obj));
                break;
        }
    }
    
    #endregion

    private void SnapFurnitureDetour(nint housingLayoutController, bool onlySnapDirtyFurniture)
    {
        try
        {
            var shouldOverride = false;
            OnFurnitureSnap?.Invoke(ref shouldOverride);
            if (shouldOverride)
            {
                Service.Log.Verbose("Cancelling Snap event!");
                return;
            }
        }
        catch (Exception e)
        {
            Service.Log.Error(e, "An error occurred while handling a Furniture Snap event");
        }

        snapFurnitureHook!.Original(housingLayoutController, onlySnapDirtyFurniture);
    }

    private Pointer<LayoutWorld> PhaseFurnitureDetour(Pointer<Vector3> position, float radius)
    {
        try
        {
            unsafe
            {
                var shouldOverride = false;
                OnFurniturePhase?.Invoke(*position.Value, radius, ref shouldOverride);
                if (shouldOverride)
                {
                    Service.Log.Verbose("Cancelling Phase event!");
                    return LayoutWorld.Instance();
                }
            }
        }
        catch (Exception e)
        {
            Service.Log.Error(e, "An error occured while handling a Furniture Phase event");
        }
        
        return phaseFurnitureHook!.Original(position, radius);
    }
    
    public async ValueTask DisposeAsync()
    {
        snapFurnitureHook?.Dispose();
        phaseFurnitureHook?.Dispose();
        
        await Service.Framework.Run(() =>
        {
            if (!furnitureShowing)
            {
                ToggleRealFurniture(true);
            }
        });
    }
}
