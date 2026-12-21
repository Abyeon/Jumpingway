using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Numerics;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Dalamud.Utility;

namespace Jumpingway.Services;

public class PuzzleArchiveService : IAsyncDisposable
{
    private readonly HttpClient client;

    public PuzzleArchiveService()
    {
        client = new HttpClient
        {
            BaseAddress = new Uri("https://puzzle-archive.mudribbit.dev/api/") // yes I know /furniture.json exists I do not care
        };

        if (!Plugin.Configuration.PuzzleArchiveToken.IsNullOrEmpty())
        {
            UpdateToken(Plugin.Configuration.PuzzleArchiveToken);
        }
    }

    internal void UpdateToken(string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<T> Get<T>(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        using var response = client.SendAsync(request).Result;
        
        if (response is { IsSuccessStatusCode: false, StatusCode: HttpStatusCode.Unauthorized })
        {
            Service.ChatGui.PrintError("Puzzle Archive token is invalid, please generate a new one!");
        }
        
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public Task<List<SharedPuzzle>> SharedPuzzles() => Get<List<SharedPuzzle>>("/api/shared");

    public record SharedPuzzle(string Id, string Name, string Builder, bool Active, List<SharedSave> Saves);
    public record SharedSave(string Sha256, string Area, [property: JsonPropertyName("item_count")] int ItemCount);
    public record SharedRecords(string Area, int FirstSlot, string Records);
    public record PlacedItem(int Slot, ushort FurnitureId, byte Stain, float Rotation, Vector3 Position);
    
    public ValueTask DisposeAsync()
    {
        try
        {
            client.Dispose();
            return ValueTask.CompletedTask;
        }
        catch (Exception exception)
        {
            return ValueTask.FromException(exception);
        }
    }
}
