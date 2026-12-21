using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Jumpingway.Furniture;
using Jumpingway.Puzzle.Schemas;

namespace Jumpingway.Puzzle;

public class Layout(ParsedLayout file, CancellationToken token) : IAsyncDisposable
{
    public List<SharedGroup> Groups { get; } = [];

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
        Service.HouseManager.OnFurnitureSnap += OnFurnitureSnap;
    }

    private void OnFurnitureSnap()
    {
        SnapHelper.Snap(Groups);
    }

    public async ValueTask DisposeAsync()
    {
        Service.HouseManager.OnFurnitureSnap -= OnFurnitureSnap;
        
        await Task.WhenAll(Groups.Select(g => g.DisposeAsync().AsTask()));
        await Service.Framework.Run(() =>
        {
            Service.HouseManager.ToggleRealFurniture(true);
            Service.FixtureService.PlaceOldFixtures();
        });
        
        Groups.Clear();
    }
}
