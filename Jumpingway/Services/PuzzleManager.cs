using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState;
using Jumpingway.Puzzle;
using Jumpingway.Puzzle.Schemas;

namespace Jumpingway.Services;

public class PuzzleManager : IAsyncDisposable
{
    public Layout? LoadedLayout { get; set; }
    public bool InPuzzle => LoadedLayout is not null;
    
    private readonly CancellationTokenSource cts = new();

    public PuzzleManager()
    {
        Service.ClientState.ZoneInit += OnZoneInit;
    }

    private void OnZoneInit(ZoneInitEventArgs obj)
    {
        if (LoadedLayout is not null)
        {
            Task.Run(QuitPuzzleAsync);
        }
    }

    public async Task LoadFromFileAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Puzzle file not found", filePath);
        }
        
        await QuitPuzzleAsync();
        ReadOnlySpan<byte> bytes = await File.ReadAllBytesAsync(filePath);
        
        if (TryReadAny(bytes, out var parsedLayout))
        {
            Service.Log.Verbose($"Read {parsedLayout.InteriorFurniture.Count} furniture entries from {filePath}");
            await LoadPuzzleAsync(parsedLayout);
        }
    }

    public bool TryLoadFromData(ReadOnlySpan<byte> data)
    {
        if (TryReadAny(data, out var parsedLayout))
        {
            Service.Log.Verbose($"Read {parsedLayout.InteriorFurniture.Count}");
            Task.Run(() => LoadPuzzleAsync(parsedLayout), cts.Token);
            return true;
        }
        
        if (LoadedLayout is not null)
            Task.Run(QuitPuzzleAsync);

        return false;
    }

    public async Task LoadPuzzleAsync(ParsedLayout parsedLayout)
    { 
        await QuitPuzzleAsync();
        if (!HouseManager.IsInside)
        {
            Service.ChatGui.PrintError("Cannot load a puzzle while outdoors... yet.");
            return;
        }
        
        LoadedLayout = new Layout(parsedLayout, cts.Token);
        await LoadedLayout.LoadAsync();
    }

    public async Task QuitPuzzleAsync()
    {
        if (LoadedLayout is null) return;
        
        await LoadedLayout.DisposeAsync();
        LoadedLayout = null;
    }

    // Try all schemas
    private static bool TryReadAny(ReadOnlySpan<byte> bytes, [NotNullWhen(true)] out ParsedLayout? parsedLayout)
    {
        foreach (var parser in Parsers.Value)
            if (parser.TryRead(bytes, out parsedLayout))
                return true;
        
        parsedLayout = null;
        return false;
    }

    // Stinky reflection but I can be lazy in the future for more schemas
    private static readonly Lazy<ILayoutParser[]> Parsers = new(() => Assembly.GetExecutingAssembly()
                                                                              .GetTypes()
                                                                              .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ILayoutParser).IsAssignableFrom(t))
                                                                              .Select(t => (ILayoutParser)Activator.CreateInstance(t)!)
                                                                              .ToArray()); 
    
    public async ValueTask DisposeAsync()
    {
        Service.ClientState.ZoneInit -= OnZoneInit;
        
        await QuitPuzzleAsync();
        await cts.CancelAsync();
        cts.Dispose();
    }
}
