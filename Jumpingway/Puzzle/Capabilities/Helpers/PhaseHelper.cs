using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Group;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Layer;
using Jumpingway.Furniture;

namespace Jumpingway.Puzzle.Capabilities.Helpers;

public static class PhaseHelper
{
    private static bool ObjectPhased;
    
    public static unsafe bool TryPhase(List<SharedGroup> groups, Vector3 position, float radius)
    {
        foreach (var group in groups)
        {
            if (group.Data.IsNull) continue;

            Vector4 bounds;
            group.Data.Value->GetBoundingSphereImpl(&bounds);

            var center = new Vector3(bounds.X, bounds.Y, bounds.Z);
            var rad = radius + bounds.W;

            var distSq = Vector3.DistanceSquared(center, position);
            if (distSq <= rad * rad)
            {
                PhaseGroup(group.Data);
                ObjectPhased = true;
            }
        }

        return ObjectPhased;
    }

    public static unsafe bool TryUnphase(List<SharedGroup> groups)
    {
        if (!ObjectPhased) return true;

        var localPlayer = Control.Instance()->LocalPlayer;
        if (localPlayer is null) return false;
        
        Vector3 position = localPlayer->Position with { Y = localPlayer->Position.Y + 0.5f };

        var stillPhased = false;
        foreach (var group in groups)
        {
            if (group.Data.IsNull) continue;

            Vector4 bounds;
            group.Data.Value->GetBoundingSphereImpl(&bounds);
            
            var stainInfo = (SharedGroupStainInfoEx*)group.Data.Value->StainInfo;
            if (stainInfo is null || !stainInfo->Flags.HasFlag(SharedGroupStainFlagsEx.Phased)) continue;
            
            var center = new Vector3(bounds.X, bounds.Y, bounds.Z);
            var radius = bounds.W + 0.5f;
            
            var distSq = Vector3.DistanceSquared(center, position);
            if (distSq > radius * radius)
            {
                UnphaseGroup(group.Data);
            }
            else
            {
                stillPhased = true;
            }
        }
        
        ObjectPhased = stillPhased;
        return !ObjectPhased;
    }

    public static unsafe void PhaseGroup(SharedGroupLayoutInstance* group)
    {
        var stainInfo = (SharedGroupStainInfoEx*)group->StainInfo;
        if (stainInfo is null) return;
        
        stainInfo->Flags |= SharedGroupStainFlagsEx.Phased; // used to check later and un-phase the object
        foreach (var child in group->Instances.Instances)
        {
            if (child.IsNull) continue;
            var instance = child.Value->Instance;
            if (instance->Id.Type == InstanceType.BgPart)
            {
                var collider = instance->GetCollider2();
                if (collider is null) continue;
                collider->SetMaterial(0, 0x2000u);
            }
        }
    }

    public static unsafe void UnphaseGroup(SharedGroupLayoutInstance* group)
    {
        var stainInfo = (SharedGroupStainInfoEx*)group->StainInfo;
        if (stainInfo is null) return;
        
        stainInfo->Flags &= ~SharedGroupStainFlagsEx.Phased; // un-phase the shit

        foreach (var child in group->Instances.Instances)
        {
            if (child.IsNull) continue;
            var instance = (BgPartsLayoutInstance*)child.Value->Instance;
            if (instance->Id.Type == InstanceType.BgPart)
            {
                var collider = instance->GetCollider2();
                if (collider is null) continue;

                var id = instance->CollisionMaterialIdLow | ((ulong)instance->CollisionMaterialIdHigh << 32);
                var mask = instance->CollisionMaterialMaskLow | ((ulong)instance->CollisionMaterialMaskHigh << 32);
                collider->SetMaterial(id, mask);
            }
        }
    }
}
