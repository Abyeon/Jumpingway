using System.Runtime.InteropServices;

namespace Jumpingway.Furniture;

[StructLayout(LayoutKind.Explicit)]
public struct LayoutManagerEx
{
    [FieldOffset(0x106)] public short StainNeedsUpdating;
}
