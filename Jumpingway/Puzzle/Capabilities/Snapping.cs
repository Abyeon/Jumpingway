using System.Collections.Generic;
using Jumpingway.Furniture;
using Jumpingway.Puzzle.Capabilities.Helpers;

namespace Jumpingway.Puzzle.Capabilities;

public class Snapping(List<SharedGroup> groups) : ICapability
{
    public string Name => "Snapping";
    public string Description => "This allows for furniture to snap, enabling Pump tech";

    public List<SharedGroup> Groups { get; } = groups;

    public void Enable()
    {
        Service.HouseManager.OnFurnitureSnap += OnFurnitureSnap;
    }

    private void OnFurnitureSnap(ref bool shouldOverride)
    {
        shouldOverride = true;
        SnapHelper.Snap(Groups);
    }

    public void Disable()
    {
        Service.HouseManager.OnFurnitureSnap -= OnFurnitureSnap;
    }
}
