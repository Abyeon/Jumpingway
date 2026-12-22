using System.Collections.Generic;
using System.Numerics;
using Dalamud.Plugin.Services;
using Jumpingway.Furniture;
using Jumpingway.Puzzle.Capabilities.Helpers;

namespace Jumpingway.Puzzle.Capabilities;

public class Phasing(List<SharedGroup> groups) : ICapability
{
    public string Name => "Phasing";
    public string Description => "This allows furniture collision to be disabled when the player is stuck running in place.";

    public List<SharedGroup> Groups { get; } = groups;

    public void Enable()
    {
        Service.HouseManager.OnFurniturePhase += OnFurniturePhase;
    }

    private bool unphasing;
    
    private void OnFurniturePhase(Vector3 position, float radius, ref bool shouldOverride)
    {
        shouldOverride = true;
        if (PhaseHelper.TryPhase(Groups, position, radius) && !unphasing)
        {
            unphasing = true;
            Service.Framework.Update += OnUpdate;
        }
    }
    
    private void OnUpdate(IFramework framework)
    {
        if (PhaseHelper.TryUnphase(Groups))
        {
            unphasing = false;
            Service.Framework.Update -= OnUpdate;
        }
    }

    public void Disable()
    {
        Service.HouseManager.OnFurniturePhase -= OnFurniturePhase;
        
        if (unphasing)
        {
            Service.Framework.Update -= OnUpdate;
            unphasing = false;
        }
    }
}
