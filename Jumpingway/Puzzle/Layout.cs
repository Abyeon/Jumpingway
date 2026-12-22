using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Jumpingway.Furniture;
using Jumpingway.Puzzle.Capabilities;
using Jumpingway.Puzzle.Capabilities.Helpers;
using Jumpingway.Puzzle.Schemas;

namespace Jumpingway.Puzzle;

public class Layout(ParsedLayout file, CancellationToken token) : IAsyncDisposable
{
    public readonly List<SharedGroup> Groups = [];
    public ICapability[] Capabilities = [];

    public async Task LoadAsync()
    {
        await Service.Framework.Run(() => Service.HouseManager.ToggleRealFurniture(false));
        
        foreach (var furniture in file.InteriorFurniture)
        {
            var row = new FurnitureRowRef(furniture.RowId, HousingObjectType.Furniture);
            Groups.Add(new SharedGroup(row, token)
            {
                Position = furniture.Position,
                Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, furniture.Rotation),
                Stain = furniture.Stain,
                MaterialKey = furniture.MaterialKey,
                Variant = furniture.Variant
            });
        }

        await Service.Framework.Run(() => Service.FixtureService.LoadFixtures(file.Fixtures));
        await Task.WhenAll(Groups.Select(g => g.LoadAsync()));
        await Service.Framework.Run(() => SnapHelper.Snap(Groups)); // game snaps furniture on load, so regardless of capability we should do this
        
        BuildCapabilities();
    }

    private void BuildCapabilities()
    {
        List<ICapability> capabilities = [];
        if (file.Capabilities.HasFlag(CapabilityFlags.Snapping))
            capabilities.Add(new Snapping(Groups));
        
        if (file.Capabilities.HasFlag(CapabilityFlags.Phasing))
            capabilities.Add(new Phasing(Groups));
        
        if (file.Capabilities.HasFlag(CapabilityFlags.Ghosting))
            capabilities.Add(new Ghosting(Groups));

        Capabilities = capabilities.ToArray();

        foreach (var capability in Capabilities) capability.Enable();
    }
    
    public async ValueTask DisposeAsync()
    {
        foreach (var capability in Capabilities) capability.Disable();
        
        await Task.WhenAll(Groups.Select(g => g.DisposeAsync().AsTask()));
        await Service.Framework.Run(() =>
        {
            Service.HouseManager.ToggleRealFurniture(true);
            Service.FixtureService.PlaceOldFixtures();
        });
        
        Groups.Clear();
    }
}
