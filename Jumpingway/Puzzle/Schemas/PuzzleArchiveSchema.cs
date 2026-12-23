using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Jumpingway.Puzzle.Schemas;

public class PuzzleArchiveSchema : ILayoutParser
{
    private const int RecordSize = 24;
    
    public bool TryRead(ReadOnlySpan<byte> data, out ParsedLayout parsedLayout)
    {
        parsedLayout = new ParsedLayout();

        Archive? archive;
        
        // gzip magic check
        if (data.Length >= 2 && data[0] == 0x1F && data[1] == 0x8B)
        {
            using var input = new MemoryStream(data.ToArray());
            using var gzip = new GZipStream(input, CompressionMode.Decompress);
            archive = JsonSerializer.Deserialize<Archive>(gzip, JsonSerializerOptions.Web);
        }
        else
        {
            try
            {
                archive = JsonSerializer.Deserialize<Archive>(data, JsonSerializerOptions.Web);
            } catch 
            {
                return false;
            }
        }

        if (archive?.Records is null || archive.Schema < 2 || archive.Records.Length % RecordSize != 0) return false;

        var records = MemoryMarshal.Cast<byte, Record>(archive.Records);

        parsedLayout.TerritoryId = archive.TerritoryId ?? 0;
        parsedLayout.InteriorLighting = (byte)(archive.Interior is not null ? float.Floor(archive.Interior.LightLevel * 5) : 0);
        var indoor = archive.Area.Equals("indoor", StringComparison.OrdinalIgnoreCase);

        // Parse furniture
        for (var slot = 0; slot < records.Length; slot++)
        {
            ref readonly var record = ref records[slot];
            if (record.FurnitureID == 0) continue;

            ushort materialKey = 0;
            archive.Materials?.TryGetValue(slot, out materialKey);

            var row = indoor ? (uint)(0x30000 + record.FurnitureID) : (uint)(0x20000 + record.FurnitureID);

            parsedLayout.InteriorFurniture.Add(new Furniture
            {
                RowId = row,
                MaterialKey = materialKey,
                Position = record.Position,
                Rotation = record.Rotation,
                Stain = record.Stain,
                Variant = false
            });
        }
        
        // Parse fixtures
        if (archive.Interior?.Floors is { } floors)
        {
            for (var floor = 0; floor < floors.Length; floor++)
            {
                ref var parts = ref floors[floor];
                if (parts.Length == 0) continue;

                for (var part = 0; part < parts.Length; part++)
                {
                    ref var id = ref parts[part];
                    if (id <= 0) continue;
                    
                    parsedLayout.Fixtures.Add(new Fixture
                    {
                        Floor = (byte)floor,
                        Part = (byte)part,
                        Id = id
                    });
                }
            }
        }

        return true;
    }

    private class Archive
    {
        public int Schema { get; set; }
        public string Source { get; set; } = string.Empty;
        public string CapturedAt { get; set; } = string.Empty;
        public Address Address { get; set; } = new();
        public string Area { get; set; } = string.Empty;
        public uint? TerritoryId { get; set; }
        public ulong? HouseId { get; set; }
        public byte[]? Records { get; set; }
        public Interior? Interior { get; set; }
        public Dictionary<int, ushort>? Materials { get; set; } = [];
    }
    
    [StructLayout(LayoutKind.Explicit, Size = RecordSize)]
    private readonly struct Record
    {
        [FieldOffset(0)] public readonly ushort FurnitureID;
        [FieldOffset(2)] public readonly byte Kind;
        
        [FieldOffset(3)] private readonly byte unk3;
        
        [FieldOffset(4)] public readonly byte Stain;
        [FieldOffset(8)] public readonly float Rotation;
        [FieldOffset(12)] public readonly Vector3 Position;
    }

    private class Address
    {
        public string World { get; set; } = string.Empty;
        public uint WorldId { get; set; }
        public string District { get; set; } = string.Empty;
        public uint Ward { get; set; }
        public uint Plot { get; set; }
        public uint Wing { get; set; }
        public uint Room { get; set; }
    }

    private class Interior
    {
        public int[][]? Floors { get; set; }
        public byte[]? ExteriorStains { get; set; }
        public float LightLevel { get; set; }
        public uint Brightness { get; set; }
    }
}
