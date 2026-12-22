using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Jumpingway.Furniture;
using Jumpingway.Puzzle.Schemas;

namespace Jumpingway.Puzzle;

public class Layout(ParsedLayout file, CancellationToken token) : IAsyncDisposable
{
    public List<SharedGroup> Groups = [];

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
        Service.HouseManager.OnFurniturePhase += OnFurniturePhase;
    }

    private void OnFurnitureSnap(ref bool shouldOverride)
    {
        shouldOverride = true;
        SnapHelper.Snap(ref Groups);
    }
    
    private bool unphasing;
    
    private void OnFurniturePhase(Vector3 position, float radius, ref bool shouldOverride)
    {
        shouldOverride = true;
        if (PhaseHelper.TryPhase(ref Groups, position, radius) && !unphasing)
        {
            unphasing = true;
            Service.Framework.Update += OnUpdate;
        }
    }

    private void OnUpdate(IFramework framework)
    {
        if (PhaseHelper.TryUnphase(ref Groups))
        {
            unphasing = false;
            Service.Framework.Update -= OnUpdate;
        }
    }
    
    public async ValueTask DisposeAsync()
    {
        Service.HouseManager.OnFurnitureSnap -= OnFurnitureSnap;
        Service.HouseManager.OnFurniturePhase -= OnFurniturePhase;

        if (unphasing)
        {
            Service.Framework.Update -= OnUpdate;
            unphasing = false;
        }
        
        await Task.WhenAll(Groups.Select(g => g.DisposeAsync().AsTask()));
        await Service.Framework.Run(() =>
        {
            Service.HouseManager.ToggleRealFurniture(true);
            Service.FixtureService.PlaceOldFixtures();
        });
        
        Groups.Clear();
    }
}
