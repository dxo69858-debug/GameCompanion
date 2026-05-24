using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace GameCompanion.Core;

public class AiClient : IDisposable
{
    private readonly EngineProcess _engine;
    private readonly HttpClient _http;

    public bool IsReady => _engine.IsRunning;

    public AiClient()
    {
        _engine = new EngineProcess();
        _http = new HttpClient
        {
            BaseAddress = new Uri(_engine.BaseUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public async Task StartAsync()
    {
        await _engine.StartAsync();
    }

    public async Task<string> ChatAsync(string message, string? context = null)
    {
        var payload = JsonSerializer.Serialize(new { message, context });
        var content = new StringContent(payload, Encoding.UTF8, "application/json");
        var resp = await _http.PostAsync("/chat/send", content);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("reply").GetString() ?? "(空回复)";
    }

    public async Task StopAsync()
    {
        await _engine.StopAsync();
    }

    public void Dispose()
    {
        _engine.Dispose();
        _http.Dispose();
    }
}
