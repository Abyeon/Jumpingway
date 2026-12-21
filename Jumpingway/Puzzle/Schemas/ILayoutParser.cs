using System;

namespace Jumpingway.Puzzle.Schemas;

public interface ILayoutParser
{
    bool TryRead(ReadOnlySpan<byte> data, out ParsedLayout parsedLayout);
}
