using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Hooking;
using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.Interop;
using Jumpingway.Furniture;

namespace Jumpingway.Services;

public class HouseManager : IAsyncDisposable
{
    internal event Action OnFurnitureSnap = null!;
    
    private delegate void SnapFurnitureDelegate(nint housingLayoutController, bool onlySnapDirtyFurniture);
    
    [Signature("E9 ?? ?? ?? ?? 48 83 C4 ?? 41 5C C3")]
    private Hook<SnapFurnitureDelegate>? snapFurnitureHook;
    
    public HouseManager()
    {
        Service.GameInteropProvider.InitializeFromAttributes(this);
        snapFurnitureHook?.Enable();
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
            OnFurnitureSnap?.Invoke();
        }
        catch (Exception e)
        {
            Service.Log.Error(e, "An error occurred while handling a Furniture Snap event");
        }

        snapFurnitureHook!.Original(housingLayoutController, onlySnapDirtyFurniture);
    }
    
    public async ValueTask DisposeAsync()
    {
        snapFurnitureHook?.Dispose();
        
        await Service.Framework.Run(() =>
        {
            if (!furnitureShowing)
            {
                ToggleRealFurniture(true);
            }
        });
    }
}
