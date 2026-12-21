using System.Threading.Tasks;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Jumpingway.Services;

namespace Jumpingway;

public class Service
{
    [PluginService] internal static IChatGui ChatGui { get; set; } = null!;
    [PluginService] internal static IClientState ClientState { get; set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; set; } = null!;
    [PluginService] internal static IFramework Framework { get; set; } = null!;
    [PluginService] internal static IGameInteropProvider GameInteropProvider { get; set; } = null!;
    [PluginService] internal static IPluginLog Log { get; set; } = null!;

    internal static FixtureService FixtureService { get; set; } = null!;
    internal static GroupFunctions GroupFunctions { get; set; } = null!;
    internal static HouseManager HouseManager { get; set; } = null!;
    internal static PuzzleArchiveService PuzzleArchive { get; set; } = null!;
    internal static PuzzleManager PuzzleManager { get; set; } = null!;

    public static async Task LoadAsync(IDalamudPluginInterface pluginInterface)
    {
        await pluginInterface.CreateAsync<Service>();
        PuzzleManager = new PuzzleManager();
        GroupFunctions = new GroupFunctions();
        HouseManager = new HouseManager();
        FixtureService = new FixtureService();
        PuzzleArchive = new PuzzleArchiveService();
    }
    
    public static async ValueTask DisposeAsync()
    {
        await PuzzleManager.DisposeAsync();
        await HouseManager.DisposeAsync();
        await FixtureService.DisposeAsync();
        await PuzzleArchive.DisposeAsync();
    }
}
