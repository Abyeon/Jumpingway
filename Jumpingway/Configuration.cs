using Dalamud.Configuration;
using System;

namespace Jumpingway;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;
    public string PuzzleArchiveToken { get; set; } = string.Empty;

    // The below exists just to make saving less cumbersome
    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
