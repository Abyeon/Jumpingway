using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Jumpingway.Furniture;
using Jumpingway.Puzzle.Capabilities;
using Jumpingway.Puzzle.Capabilities.Helpers;
using Jumpingway.Puzzle.Schemas;
using Jumpingway.Services;

namespace Jumpingway.Puzzle;

public class Layout(ParsedLayout file, CancellationToken token) : IAsyncDisposable
{
    public readonly List<SharedGroup> Groups = [];
    public ICapability[] Capabilities = [];

    private readonly CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(token);
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task LoadAsync()
    {
        await gate.WaitAsync(cts.Token);
        try
        {
            Trace.Assert(HouseManager.IsInside, "Must be inside a house in order to load layouts!");

            await Service.Framework.Run(() =>
            {
                Service.HouseManager.ToggleRealFurniture(false);
                Service.HouseManager.SetBrightness(file.InteriorLighting);
            }, cts.Token);

            foreach (var furniture in file.InteriorFurniture)
            {
                cts.Token.ThrowIfCancellationRequested();

                var row = new FurnitureRowRef(furniture.RowId, HousingObjectType.Furniture);
                Groups.Add(new SharedGroup(row, cts.Token)
                {
                    Position = furniture.Position,
                    Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, furniture.Rotation),
                    Stain = furniture.Stain,
                    MaterialKey = furniture.MaterialKey,
                    Variant = furniture.Variant
                });
            }

            await Task.WhenAll(Groups.Select(g => g.LoadAsync()));
            await Service.Framework.Run(() =>
            {
                Service.FixtureService.LoadFixtures(file.Fixtures);
                SnapHelper.Snap(Groups); // game snaps furniture on load, so regardless of capability we should do this
            }, cts.Token);

            cts.Token.ThrowIfCancellationRequested();
            BuildCapabilities();
        }
        catch (Exception e)
        {
            Service.Log.Error(e, "Error occurred while loading Layout");
        }
        finally
        {
            gate.Release();
        }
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
        await cts.CancelAsync();
        await gate.WaitAsync();

        try
        {
            foreach (var capability in Capabilities) capability.Disable();

            await Task.WhenAll(Groups.Select(g => g.DisposeAsync().AsTask()));
            Groups.Clear();

            await Service.Framework.Run(() =>
            {
                Service.HouseManager.ResetBrightness();
                Service.HouseManager.ToggleRealFurniture(true);
                Service.FixtureService.PlaceOldFixtures();
            });
        }
        catch (Exception e)
        {
            Service.Log.Error(e, "Error occurred while disposing Layout");
        }
        finally
        {
            gate.Dispose();
            cts.Dispose();
        }
    }
}
