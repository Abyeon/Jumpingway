using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Windowing;

namespace Jumpingway.Windows;

public class MainWindow : Window
{
    private FileDialogManager fileDialogManager;
    
    public MainWindow() : base("Jumpingway###JumpingwayMain", ImGuiWindowFlags.None, true)
    {
        Size = new Vector2(300, 300);
        fileDialogManager = new FileDialogManager();
    }

    public override void Draw()
    {
        ImGui.Text("Jumping");
        
        fileDialogManager.Draw();

        if (ImGui.Button("Load from file"))
        {
            fileDialogManager.OpenFileDialog("Open Layout File", "Layout Files{.json,.gz}", (success, path) =>
            {
                if (!success) return;
                Task.Run(async () => await Service.PuzzleManager.LoadFromFileAsync(path));
            });
        }

        if (ImGui.Button("Stop playing"))
        {
            Task.Run(() => Service.PuzzleManager.QuitPuzzleAsync());
        }

        if (ImGui.Button("Fetch Puzzles"))
        {
            if (Service.PuzzleArchive.HasToken)
            {
                Task.Run(async () =>
                {
                    Service.PuzzleArchive.PuzzleCache = await Service.PuzzleArchive.SharedPuzzles();
                });
            }
        }

        foreach (var puzzle in Service.PuzzleArchive.PuzzleCache)
        {
            if (ImGui.Selectable($"{puzzle.Name} by {puzzle.Builder}"))
            {
                Task.Run(async () =>
                {
                    await Service.PuzzleArchive.LoadPuzzle(puzzle.Saves[0].Sha256);
                });
            }
        }
    }
}
