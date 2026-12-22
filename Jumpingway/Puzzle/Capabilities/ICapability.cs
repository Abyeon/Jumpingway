using System.Collections.Generic;
using Jumpingway.Furniture;

namespace Jumpingway.Puzzle.Capabilities;

public interface ICapability
{
    string Name { get; }
    string Description { get; }
    
    List<SharedGroup> Groups { get; }

    void Enable();
    void Disable();
}
