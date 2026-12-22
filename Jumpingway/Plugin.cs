using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Interface.Windowing;
using Jumpingway.Windows;

namespace Jumpingway;

public sealed class Plugin : IAsyncDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;

    private const string CommandName = "/jump";

    public static Configuration Configuration { get; set; } = null!;

    public readonly WindowSystem WindowSystem = new("Jumpingway");

    internal static MainWindow MainWindow { get; set; } = null!;

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        
        await Service.LoadAsync(PluginInterface);
        
        MainWindow = new MainWindow();
        
        Service.CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "A useful message to display in /xlhelp"
        });

        WindowSystem.AddWindow(MainWindow);
        
        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
    }

    private void OnCommand(string command, string args) => MainWindow.Toggle();
    public void ToggleMainUi() => MainWindow.Toggle();

    public async ValueTask DisposeAsync()
    {
        await Service.DisposeAsync();
        
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        
        WindowSystem.RemoveAllWindows();
        Service.CommandManager.RemoveHandler(CommandName);
    }
}
