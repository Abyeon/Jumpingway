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
    public ParsedLayout File { get; } = file;
    public List<SharedGroup> Groups { get; } = [];

    public async Task LoadAsync()
    {
        foreach (var furniture in File.InteriorFurniture)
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

        await Task.WhenAll(Groups.Select(g => g.LoadAsync()));
        await Service.Framework.Run(() => SnapHelper.Snap(Groups),token);
    }

    public async ValueTask DisposeAsync()
    {
        await Task.WhenAll(Groups.Select(g => g.DisposeAsync().AsTask()));
        Groups.Clear();
    }
}
