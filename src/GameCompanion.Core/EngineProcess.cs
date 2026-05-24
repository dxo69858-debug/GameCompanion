using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace GameCompanion.Core;

public class EngineProcess : IDisposable
{
    private Process? _process;
    private readonly string _engineDir;
    private readonly HttpClient _http;
    private const int Port = 18900;

    public string BaseUrl => $"http://127.0.0.1:{Port}";
    public bool IsRunning => _process != null && !_process.HasExited;

    public EngineProcess()
    {
        var assemblyDir = Path.GetDirectoryName(typeof(EngineProcess).Assembly.Location)!;
        _engineDir = Path.GetFullPath(Path.Combine(assemblyDir,
            "..", "..", "..", "..", "GameCompanion.Engine"));
        _http = new HttpClient { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromSeconds(5) };
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        if (IsRunning) return;

        _process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = "main.py",
                WorkingDirectory = _engineDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            },
            EnableRaisingEvents = true
        };

        _process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null) Debug.WriteLine($"[Engine] {e.Data}");
        };
        _process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null) Debug.WriteLine($"[Engine:ERR] {e.Data}");
        };

        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        // 等待引擎就绪 (最多 30 次 x 500ms = 15s)
        for (int i = 0; i < 30; i++)
        {
            if (ct.IsCancellationRequested) break;
            await Task.Delay(500, ct);
            if (await HealthCheckAsync())
                return;
        }

        throw new TimeoutException("Python 引擎启动超时");
    }

    public async Task<bool> HealthCheckAsync()
    {
        try
        {
            var resp = await _http.GetAsync("/health");
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task StopAsync()
    {
        try { await _http.PostAsync("/shutdown", null); } catch { /* ignore */ }
        if (_process is { HasExited: false })
        {
            _process.Kill();
            await Task.Run(() => _process.WaitForExit());
        }
    }

    public void Dispose()
    {
        _http.Dispose();
        _process?.Dispose();
    }
}
