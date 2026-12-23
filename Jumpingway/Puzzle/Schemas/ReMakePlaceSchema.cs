using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Lumina.Excel.Sheets;
using Lumina.Extensions;

namespace Jumpingway.Puzzle.Schemas;

public class ReMakePlaceSchema : ILayoutParser
{
    public bool TryRead(ReadOnlySpan<byte> data, out ParsedLayout parsedLayout)
    {
        parsedLayout = new ParsedLayout();

        RmpLayout? rmpLayout;
        try
        {
            rmpLayout = JsonSerializer.Deserialize<RmpLayout>(data, JsonSerializerOptions.Web);
        }
        catch
        {
            return false;
        }

        if (rmpLayout?.InteriorFurniture is null) return false;
        
        var scale = rmpLayout.InteriorScale == 0 ? 1f : rmpLayout.InteriorScale;
        parsedLayout.InteriorLighting = (byte)(rmpLayout.LightLevel.HasValue ? float.Floor(rmpLayout.LightLevel.Value * 5) : 0);

        var allFurniture = rmpLayout.InteriorFurniture.SelectMany(f => f.Attachments is { Count: > 0 } ? f.Attachments.Prepend(f) : [f]);

        foreach (var furniture in allFurniture)
        {
            if (!RowByItemId.Value.TryGetValue(furniture.ItemId, out var modelKey))
                continue;

            var loc = furniture.Transform?.Location;
            var rot = furniture.Transform?.Rotation;

            var materialKey = GetMaterialKey(furniture.Properties);
            
            parsedLayout.InteriorFurniture.Add(new Furniture
            {
                RowId = modelKey,
                MaterialKey = materialKey,
                Position = loc is { Count: >= 3 } ? new Vector3(loc[0] / scale, loc[2] / scale, loc[1] / scale) : Vector3.Zero,
                Rotation = rot is { Count: >= 4 } ? -float.Atan2(2f * ((rot[3] * rot[2]) + (rot[0] * rot[1])), 1f - (2f * ((rot[1] * rot[1]) + (rot[2] * rot[2])))) : 0f,
                Stain = GetClosestStain(furniture.Properties),
                Variant = GetVariant(furniture.Properties)
            });
        }

        foreach (var fixture in rmpLayout.InteriorFixture ?? [])
        {
            byte floor = fixture.Level switch
            {
                "Ground Floor" => 0,
                "Upper Floor" => 1,
                "Basement" => 2,
                "Main" => 3,
                _ => 255
            };

            byte part = fixture.Type switch
            {
                "Wall" => 0,
                "Window" => 1,
                "Door" => 2,
                "Floor" => 3,
                "Light" => 4,
                _ => 255
            };

            if (floor == 255 || part == 255 || !TryGetFixtureFromItem(fixture.ItemId, out var id)) continue;
            
            parsedLayout.Fixtures.Add(new Fixture
            {
                Floor = floor,
                Part = part,
                Id = id
            });
        }

        return true;
    }

    private static readonly Lazy<Dictionary<uint, uint>> RowByItemId =
        new(() => Service.DataManager.GetExcelSheet<HousingFurniture>()
                         .Where(x => x.Item.RowId != 0)
                         .GroupBy(x => x.Item.RowId)
                         .ToDictionary(x => x.Key, x => x.First().RowId));

    private static readonly Lazy<(byte R, byte G, byte B, byte Id)[]> Stains = 
        new(() => Service.DataManager.GetExcelSheet<Stain>()
                         .Where(x => x.IsHousingApplicable)
                         .Select(x => ((byte)(x.Color >> 16), (byte)(x.Color >> 8), (byte)x.Color, (byte)x.RowId))
                         .ToArray());

    private static ushort GetMaterialKey(Dictionary<string, JsonElement>? props)
    {
        if (props is null || !props.TryGetValue("material", out var element))
            return 0;

        if (!element.TryGetProperty("itemId", out var itemId) || !itemId.TryGetUInt32(out var id) || id == 0)
            return 0;

        if (!Service.DataManager.GetExcelSheet<VaseFlower>().TryGetFirst(p => p.Item.RowId == id, out var result))
            return 0;
        
        return result.Unknown0;
    }

    private static bool TryGetFixtureFromItem(uint itemId, out int id)
    {
        id = 0;
        if (!Service.DataManager.GetExcelSheet<Item>().TryGetRow(itemId, out var row)) return false;
        if (row.AdditionalData.Is<HousingInterior>() || row.AdditionalData.Is<HousingExterior>())
        {
            id = (int)row.AdditionalData.RowId;
            return true;
        }

        return false;
    }

    private static byte GetClosestStain(Dictionary<string, JsonElement>? props)
    {
        if (props is null || !props.TryGetValue("color", out var element) ||
            element.GetString() is not { Length: >= 6 } hex)
            return 0;

        if (!uint.TryParse(hex.AsSpan(0, 6), NumberStyles.HexNumber, null, out var rgb))
            return 0;

        var (r, g, b) = ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return Stains.Value.MinBy(x => ((x.R - r) * (x.R - r)) + 
                                       ((x.G - g) * (x.G - g)) + 
                                       ((x.B - b) * (x.B - b))).Id;
    }

    private static bool GetVariant(Dictionary<string, JsonElement>? props)
    {
        if (props is null || !props.TryGetValue("consumed", out var element)) return false;
        return element.GetBoolean();
    }
    
    private record RmpLayout(string? HouseSize, float InteriorScale, List<RmpFixture>? InteriorFixture, List<RmpFurniture>? InteriorFurniture, float? LightLevel);
    private record RmpTransform(List<float>? Location, List<float>? Rotation);
    private record RmpFixture(string? Level, string? Type, string? Name, uint ItemId);
    private record RmpFurniture(string? Name, uint ItemId, RmpTransform? Transform, Dictionary<string, JsonElement>? Properties, List<RmpFurniture>? Attachments);
}
