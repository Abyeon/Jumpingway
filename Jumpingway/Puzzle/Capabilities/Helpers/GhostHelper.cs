using System.Collections.Generic;
using System.Numerics;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using Jumpingway.Furniture;

namespace Jumpingway.Puzzle.Capabilities.Helpers;

public class GhostHelper
{
    private const float Range = 100f * 100f;
    private const int MaxDespawnsPerTick = 5;
    
    public static unsafe bool TryGhost(List<SharedGroup> groups, ref HashSet<uint> ghosted, ref Dictionary<uint, Vector3> positions)
    {
        var localPlayer = Control.Instance()->LocalPlayer;
        if (localPlayer == null) return false;

        var playerPosition = localPlayer->Position;
        
        var outOfRange = false;
        var despawned = 0;
        foreach (var group in groups)
        {
            if (group.Data.IsNull) continue;
            if (!positions.TryGetValue(group.Id, out var position)) continue;
            
            outOfRange |= Vector3.DistanceSquared(position, playerPosition) >= Range;

            if (!outOfRange)
            {
                if (ghosted.Remove(group.Id))
                {
                    group.Data.Value->SetTranslationImpl(&position);
                    group.Data.Value->SetActive(true);
                }
            } else if (ghosted.Add(group.Id))
            {
                group.Data.Value->SetActive(false);
                if (++despawned == MaxDespawnsPerTick)
                {
                    break;
                }
            }
        }
        
        return outOfRange;
    }
}
