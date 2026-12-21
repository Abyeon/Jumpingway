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
                Task.Run(() => Service.PuzzleManager.LoadFromFileAsync(path));
            });
        }

        if (ImGui.Button("Stop playing"))
        {
            Task.Run(() => Service.PuzzleManager.QuitPuzzleAsync());
        }
    }
}
