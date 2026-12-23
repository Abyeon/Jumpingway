using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using Dalamud.Plugin.Services;
using Jumpingway.Furniture;
using Jumpingway.Puzzle.Capabilities.Helpers;

namespace Jumpingway.Puzzle.Capabilities;

public class Ghosting(List<SharedGroup> groups) : ICapability
{
    public string Name => "Ghosting";
    public string Description => "Allows for items to be despawned when out of range.";

    public List<SharedGroup> Groups => groups;
    public Dictionary<uint, Vector3> OriginalPositions = [];
    
    private readonly Stopwatch timer = new();
    private const long IntervalMs = 200;
    
    public void Enable()
    {
        foreach (var group in Groups) OriginalPositions[group.Id] = group.Position;
        
        Service.Framework.Update += OnUpdate;
        timer.Start();
    }

    private HashSet<uint> ghosted = [];
    
    private void OnUpdate(IFramework framework)
    {
        if (timer.ElapsedMilliseconds <= IntervalMs) return;
        timer.Restart();

        if (GhostHelper.TryGhost(Groups, ref ghosted, ref OriginalPositions))
        {
            Service.Log.Verbose($"Ghosting: {ghosted.Count} furniture.");
        }
    }

    public void Disable()
    {
        Service.Framework.Update -= OnUpdate;
        timer.Reset();
    }
}
