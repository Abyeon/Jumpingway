using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Numerics;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Ipc.Exceptions;
using Dalamud.Utility;

namespace Jumpingway.Services;

public class PuzzleArchiveService : IAsyncDisposable
{
    public bool HasToken;

    public List<SharedPuzzle> PuzzleCache = [];
    
    private readonly HttpClient client;
    private readonly CancellationTokenSource cts = new();

    public PuzzleArchiveService()
    {
        client = new HttpClient
        {
            BaseAddress = new Uri("https://puzzle-archive.mudribbit.dev/api/") // yes I know /furniture.json exists I do not care
        };

        UpdateToken();
    }

    internal void UpdateToken()
    {
        if (TryGetToken(out var token))
        {
            Plugin.Configuration.PuzzleArchiveToken = token; // in case user deletes puzzle archive plugin
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            HasToken = true;
            return;
        }
        
        HasToken = false;
    }

    private static bool TryGetToken([NotNullWhen(true)] out string? token)
    {
        token = null;

        try
        {
            token = Plugin.PluginInterface.GetIpcSubscriber<string?>("PuzzleArchive.GetToken").InvokeFunc();
        }
        catch (IpcNotReadyError)
        {
            if (!Plugin.Configuration.PuzzleArchiveToken.IsNullOrEmpty())
                token = Plugin.Configuration.PuzzleArchiveToken;
        }
        
        return token != null;
    }

    public async Task<T> Get<T>(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = client.SendAsync(request, cts.Token).Result;
        
        if (response is { IsSuccessStatusCode: false, StatusCode: HttpStatusCode.Unauthorized })
        {
            Service.ChatGui.PrintError("Puzzle Archive token is invalid, please generate a new one!");
        }
        
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public async Task<byte[]> GetRaw(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = client.SendAsync(request, cts.Token).Result;
        
        if (response is { IsSuccessStatusCode: false, StatusCode: HttpStatusCode.Unauthorized })
        {
            Service.ChatGui.PrintError("Puzzle Archive token is invalid, please generate a new one!");
        }
        
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync();
    }

    public async Task<List<SharedPuzzle>> SharedPuzzles(bool refresh = false) => await Get<List<SharedPuzzle>>("shared");
    public async Task<byte[]> GetPuzzle(string sha256) => await GetRaw($"shared/{sha256}/records");

    public async Task LoadPuzzle(string sha256)
    {
        ReadOnlySpan<byte> data = await GetPuzzle(sha256);
        Service.PuzzleManager.TryLoadFromData(data);
    }

    public record SharedPuzzle(string Id, string Name, string Builder, bool Active, List<SharedSave> Saves);
    public record SharedSave(string Sha256, string Area, [property: JsonPropertyName("item_count")] int ItemCount);
    public record SharedRecords(string Area, int FirstSlot, string Records);
    public record PlacedItem(int Slot, ushort FurnitureId, byte Stain, float Rotation, Vector3 Position);
    
    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await cts.CancelAsync();
    }
}
