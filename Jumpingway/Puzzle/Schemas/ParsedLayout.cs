using System;
using System.Collections.Generic;
using System.Numerics;

namespace Jumpingway.Puzzle.Schemas;

public class ParsedLayout
{
    public uint TerritoryId { get; set; }
    public List<Furniture> InteriorFurniture { get; set; } = [];
    public List<Fixture> Fixtures { get; set; } = [];
    public byte InteriorLighting { get; set; }
    public CapabilityFlags Capabilities { get; set; } = CapabilityFlags.Snapping | CapabilityFlags.Phasing | CapabilityFlags.Ghosting;
}

public struct Furniture
{
    public uint RowId;
    public ushort MaterialKey;
    public Vector3 Position;
    public float Rotation;
    public byte Stain;
    public bool Variant;
}

public struct Fixture
{
    public byte Floor;
    public byte Part;
    public int Id;
    public sbyte Stain;
}

[Flags]
public enum CapabilityFlags : byte
{
    None = 0,
    Snapping = 1 << 0,
    Phasing = 1 << 1,
    Ghosting = 1 << 2
}
