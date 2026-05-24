# Phase 1: 项目骨架 — 实现计划

> **For Hermes:** 逐任务实现，每步编译验证。

**目标:** 搭出双进程骨架 — WinForms 托盘+悬浮窗 + Python FastAPI 引擎 + HTTP 通信 + SQLite 初始化。

**架构:** C# 主进程 (WinForms .NET 10) + Python AI 引擎 (FastAPI, localhost:18900)，双进程通过 HTTP 通信。

**技术栈:** .NET 10 WinForms, FastAPI, SQLite, HttpClient, RegisterHotKey P/Invoke

---

## 任务 1：创建解决方案和项目结构

**目标:** 建 .sln + 3 个项目 + Python 引擎目录

**文件:**
- 创建: `GameCompanion.sln`
- 创建: `src/GameCompanion.UI/GameCompanion.UI.csproj`
- 创建: `src/GameCompanion.Core/GameCompanion.Core.csproj`
- 创建: `src/GameCompanion.Engine/requirements.txt`
- 创建: `src/GameCompanion.Engine/main.py`

**步骤 1: 创建 .sln 和项目**

```bash
cd /mnt/d/vs2026repos/GameCompanion
cmd.exe /c "dotnet new sln -n GameCompanion"
cmd.exe /c "dotnet new winforms -n GameCompanion.UI -o src/GameCompanion.UI --framework net10.0-windows"
cmd.exe /c "dotnet new classlib -n GameCompanion.Core -o src/GameCompanion.Core --framework net10.0-windows"
cmd.exe /c "dotnet sln GameCompanion.sln add src/GameCompanion.UI/GameCompanion.UI.csproj"
cmd.exe /c "dotnet sln GameCompanion.sln add src/GameCompanion.Core/GameCompanion.Core.csproj"
cmd.exe /c "dotnet add src/GameCompanion.UI/GameCompanion.UI.csproj reference src/GameCompanion.Core/GameCompanion.Core.csproj"
```

**步骤 2: 创建 Python 引擎骨架**

创建 `src/GameCompanion.Engine/main.py`：
```python
"""GameCompanion AI Engine - FastAPI server on localhost:18900"""
from fastapi import FastAPI
import uvicorn

app = FastAPI(title="GameCompanion Engine")

@app.get("/health")
async def health():
    return {"status": "ok"}

if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=18900)
```

创建 `src/GameCompanion.Engine/requirements.txt`：
```
fastapi==0.115.*
uvicorn[standard]==0.34.*
pydantic==2.*
```

**步骤 3: 清理模板代码**

删除 WinForms 模板自带的 Form1.cs，改成我们自己的。

**验证:** `cmd.exe /c "dotnet build GameCompanion.sln"` 成功，Python 引擎 `python main.py` 启动后 `curl http://localhost:18900/health` 返回 `{"status":"ok"}`

---

## 任务 2：托盘图标 + 右键菜单

**目标:** 程序启动后最小化到系统托盘，右键菜单有基本选项

**文件:**
- 修改: `src/GameCompanion.UI/Program.cs`
- 创建: `src/GameCompanion.UI/TrayIcon.cs`
- 创建: `src/GameCompanion.UI/app.manifest` (如需管理员权限则加)

**步骤 1: 修改 Program.cs — 隐藏主窗口启动**

```csharp
using System;
using System.Windows.Forms;

namespace GameCompanion.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
```

**步骤 2: 创建 TrayApplicationContext — 托盘+菜单**

```csharp
using System;
using System.Drawing;
using System.Windows.Forms;

namespace GameCompanion.UI;

public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _showOverlayItem;
    private bool _overlayVisible;

    public TrayApplicationContext()
    {
        _showOverlayItem = new ToolStripMenuItem("显示悬浮窗", null, OnShowOverlay);
        
        var menu = new ContextMenuStrip();
        menu.Items.Add(_showOverlayItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("设置", null, (s, e) => { /* TODO */ });
        menu.Items.Add("退出", null, OnExit);

        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application, // 先用系统图标，后面换自定义
            Text = "游戏陪玩助手",
            ContextMenuStrip = menu,
            Visible = true
        };

        _trayIcon.DoubleClick += OnShowOverlay;
    }

    private void OnShowOverlay(object? sender, EventArgs e)
    {
        _overlayVisible = !_overlayVisible;
        _showOverlayItem.Text = _overlayVisible ? "隐藏悬浮窗" : "显示悬浮窗";
        // TODO: 实际显示/隐藏悬浮窗
    }

    private void OnExit(object? sender, EventArgs e)
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }
}
```

**步骤 3: 编译验证**

```bash
cmd.exe /c "dotnet build src/GameCompanion.UI/GameCompanion.UI.csproj"
```

**验证:** 编译通过，运行后托盘出现图标，右键有菜单，双击切换"显示/隐藏悬浮窗"文字。

---

## 任务 3：悬浮窗 OverlayForm

**目标:** 半透明置顶悬浮窗，Click-through（不阻挡游戏操作），可拖拽，带简单聊天 UI

**文件:**
- 创建: `src/GameCompanion.UI/OverlayForm.cs`

**步骤 1: 创建 OverlayForm 骨架**

```csharp
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GameCompanion.UI;

public partial class OverlayForm : Form
{
    // 窗口样式：置顶、不激活、Click-through
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    // 拖拽
    private bool _dragging;
    private Point _dragStart;

    public OverlayForm()
    {
        InitializeComponent();
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        Opacity = 0.85;
        BackColor = Color.FromArgb(30, 30, 30);
        Size = new Size(360, 480);
        StartPosition = FormStartPosition.Manual;
        // 默认放在右下角
        var screen = Screen.PrimaryScreen!;
        Location = new Point(
            screen.WorkingArea.Right - Width - 20,
            screen.WorkingArea.Bottom - Height - 80
        );
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED;
            // Click-through 模式：鼠标事件穿透到游戏
            cp.ExStyle |= WS_EX_TRANSPARENT;
            return cp;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Click-through 时无法拖拽，用热键切换模式再说
        base.OnMouseDown(e);
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Font;
        Text = "游戏陪玩助手";
        ResumeLayout(false);
    }
}
```

**步骤 2: 从 TrayApplicationContext 控制 OverlayForm**

在 `TrayApplicationContext` 中加：
```csharp
private OverlayForm? _overlayForm;

private void OnShowOverlay(object? sender, EventArgs e)
{
    if (_overlayForm == null || _overlayForm.IsDisposed)
    {
        _overlayForm = new OverlayForm();
        _overlayForm.Show();
        _overlayVisible = true;
    }
    else
    {
        _overlayVisible = !_overlayVisible;
        _overlayForm.Visible = _overlayVisible;
    }
    _showOverlayItem.Text = _overlayVisible ? "隐藏悬浮窗" : "显示悬浮窗";
}
```

**验证:** 编译通过，双击托盘 → 右下角出现半透明黑窗口，不抢焦点。

---

## 任务 4：全局热键

**目标:** 按 Ctrl+Shift+G 切换悬浮窗显示/隐藏

**文件:**
- 创建: `src/GameCompanion.UI/HotkeyManager.cs`

**步骤 1: RegisterHotKey P/Invoke + 消息循环**

```csharp
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GameCompanion.UI;

public sealed class HotkeyManager : IDisposable
{
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const uint MOD_CTRL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint VK_G = 0x47;
    private const int HOTKEY_ID = 1;

    private readonly MessageWindow _window;
    public event Action? HotkeyPressed;

    public HotkeyManager()
    {
        _window = new MessageWindow(this);
    }

    public void Register()
    {
        RegisterHotKey(_window.Handle, HOTKEY_ID, MOD_CTRL | MOD_SHIFT, VK_G);
    }

    public void Dispose()
    {
        UnregisterHotKey(_window.Handle, HOTKEY_ID);
        _window.Dispose();
    }

    internal void OnHotkey()
    {
        HotkeyPressed?.Invoke();
    }

    private class MessageWindow : NativeWindow, IDisposable
    {
        private readonly HotkeyManager _manager;
        private const int WM_HOTKEY = 0x0312;

        public MessageWindow(HotkeyManager manager)
        {
            _manager = manager;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
                _manager.OnHotkey();
            base.WndProc(ref m);
        }

        public void Dispose() => DestroyHandle();
    }
}
```

**步骤 2: 接入 TrayApplicationContext**

```csharp
private readonly HotkeyManager _hotkeyManager;

public TrayApplicationContext()
{
    // ... 现有代码 ...
    
    _hotkeyManager = new HotkeyManager();
    _hotkeyManager.HotkeyPressed += (s, e) => OnShowOverlay(s, e);
    _hotkeyManager.Register();
}

private void OnExit(object? sender, EventArgs e)
{
    _hotkeyManager.Dispose();  // 加这行
    // ... 现有代码 ...
}
```

**验证:** 编译通过，运行后按 Ctrl+Shift+G 能切换悬浮窗显隐（哪怕焦点在别的窗口）。

---

## 任务 5：C# 端 AiClient（Python 引擎通信）

**目标:** C# 能启动/停止 Python 引擎，调用 `/health` 端点

**文件:**
- 创建: `src/GameCompanion.Core/AiClient.cs`
- 创建: `src/GameCompanion.Core/EngineProcess.cs`

**步骤 1: EngineProcess — 管理 Python 子进程**

```csharp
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
        // 引擎目录：相对于 Core.dll 的路径
        var coreDir = Path.GetDirectoryName(typeof(EngineProcess).Assembly.Location)!;
        _engineDir = Path.GetFullPath(Path.Combine(coreDir, "..", "..", "..", "..",
            "src", "GameCompanion.Engine"));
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
            }
        };

        _process.OutputDataReceived += (s, e) => Debug.WriteLine($"[Engine] {e.Data}");
        _process.ErrorDataReceived += (s, e) => Debug.WriteLine($"[Engine:ERR] {e.Data}");

        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        // 等待引擎就绪
        for (int i = 0; i < 30; i++)
        {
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
```

**步骤 2: AiClient — 对外暴露的简洁 API**

```csharp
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
        _http = new HttpClient { BaseAddress = new Uri(_engine.BaseUrl) };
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
        return await resp.Content.ReadAsStringAsync();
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
```

**注意:** Core 项目需要引用 `System.Net.Http.Json`（或直接用 System.Text.Json）。

**步骤 3: 在 Core 项目里加包引用**

修改 `src/GameCompanion.Core/GameCompanion.Core.csproj`：
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="System.Text.Json" Version="9.*" />
  </ItemGroup>
</Project>
```

**验证:** 编译通过。运行逻辑没测（没接 UI），但编译不报错即可。

---

## 任务 6：Python 引擎 — 聊天端点骨架

**目标:** `/chat/send` 端点能接收消息，返回占位回复（先不接 LLM）

**文件:**
- 修改: `src/GameCompanion.Engine/main.py`
- 创建: `src/GameCompanion.Engine/chat_service.py`

**步骤 1: chat_service.py**

```python
"""Chat service - conversation management."""
from dataclasses import dataclass, field
from datetime import datetime

@dataclass
class ChatMessage:
    role: str  # "user" | "assistant"
    content: str
    timestamp: str = field(default_factory=lambda: datetime.now().isoformat())

class ChatService:
    def __init__(self):
        self.history: list[ChatMessage] = []
        self.game_context: str = ""

    def send(self, message: str, context: str | None = None) -> str:
        """Send a message, return placeholder reply."""
        if context:
            self.game_context = context

        self.history.append(ChatMessage(role="user", content=message))

        # TODO: 接入 LLM API
        reply = f"[占位回复] 收到: {message[:50]}..."
        self.history.append(ChatMessage(role="assistant", content=reply))
        return reply
```

**步骤 2: 更新 main.py — 加 /chat/send**

```python
from fastapi import FastAPI
from pydantic import BaseModel
import uvicorn
from chat_service import ChatService

app = FastAPI(title="GameCompanion Engine")
chat = ChatService()

class ChatRequest(BaseModel):
    message: str
    context: str | None = None

@app.get("/health")
async def health():
    return {"status": "ok"}

@app.post("/chat/send")
async def chat_send(req: ChatRequest):
    reply = chat.send(req.message, req.context)
    return {"reply": reply}

@app.post("/shutdown")
async def shutdown():
    import os, signal
    os.kill(os.getpid(), signal.SIGTERM)

if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=18900)
```

**验证:** 启动 Python 引擎 → `curl -X POST http://localhost:18900/chat/send -H "Content-Type: application/json" -d '{"message":"你好"}'` → 返回 `{"reply":"[占位回复] 收到: 你好"}`

---

## 任务 7：集成 — 启动引擎 + 聊天打通

**目标:** C# 程序启动时拉起 Python 引擎，悬浮窗发消息能走通整个链路

**文件:**
- 修改: `src/GameCompanion.UI/TrayApplicationContext.cs`
- 修改: `src/GameCompanion.UI/OverlayForm.cs`

**步骤 1: TrayApplicationContext 管理 AiClient 生命周期**

```csharp
private readonly AiClient _aiClient;

public TrayApplicationContext()
{
    _aiClient = new AiClient();
    
    // ... 现有菜单代码 ...

    // 异步启动引擎（fire and forget）
    Task.Run(async () =>
    {
        try
        {
            await _aiClient.StartAsync();
            Debug.WriteLine("[GameCompanion] 引擎就绪");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[GameCompanion] 引擎启动失败: {ex.Message}");
        }
    });
}

private void OnExit(object? sender, EventArgs e)
{
    _hotkeyManager.Dispose();
    Task.Run(async () => await _aiClient.StopAsync()).Wait(3000);
    _trayIcon.Visible = false;
    _trayIcon.Dispose();
    Application.Exit();
}
```

**步骤 2: OverlayForm 加一个简单的输入框 + 发送按钮**

在 OverlayForm 的 InitializeComponent 里加：
```csharp
private TextBox _inputBox = null!;
private Button _sendBtn = null!;
private RichTextBox _chatBox = null!;
private AiClient? _aiClient;

public void SetAiClient(AiClient client)
{
    _aiClient = client;
}

private void InitializeComponent()
{
    SuspendLayout();
    
    // 聊天区域
    _chatBox = new RichTextBox
    {
        Dock = DockStyle.Fill,
        BackColor = Color.FromArgb(20, 20, 20),
        ForeColor = Color.White,
        BorderStyle = BorderStyle.None,
        ReadOnly = true,
        Font = new Font("Microsoft YaHei", 10)
    };
    
    // 底部输入面板
    var bottomPanel = new Panel
    {
        Dock = DockStyle.Bottom,
        Height = 50,
        BackColor = Color.FromArgb(40, 40, 40)
    };
    
    _inputBox = new TextBox
    {
        Location = new Point(8, 12),
        Width = 270,
        BackColor = Color.FromArgb(60, 60, 60),
        ForeColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };
    
    _sendBtn = new Button
    {
        Text = "发送",
        Location = new Point(284, 11),
        Width = 60,
        FlatStyle = FlatStyle.Flat
    };
    _sendBtn.Click += OnSend;
    _inputBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) OnSend(s, e); };

    bottomPanel.Controls.Add(_inputBox);
    bottomPanel.Controls.Add(_sendBtn);
    
    Controls.Add(_chatBox);
    Controls.Add(bottomPanel);
    
    AutoScaleMode = AutoScaleMode.Font;
    Text = "游戏陪玩助手";
    ResumeLayout(false);
}

private async void OnSend(object? sender, EventArgs e)
{
    var text = _inputBox.Text.Trim();
    if (string.IsNullOrEmpty(text) || _aiClient == null) return;

    _chatBox.AppendText($"\n你: {text}\n");
    _inputBox.Clear();

    try
    {
        var reply = await _aiClient.ChatAsync(text);
        _chatBox.AppendText($"助手: {reply}\n");
        _chatBox.ScrollToCaret();
    }
    catch (Exception ex)
    {
        _chatBox.AppendText($"[错误: {ex.Message}]\n");
    }
}
```

**步骤 3: TrayApplicationContext 把 AiClient 传给 OverlayForm**

```csharp
private void OnShowOverlay(object? sender, EventArgs e)
{
    if (_overlayForm == null || _overlayForm.IsDisposed)
    {
        _overlayForm = new OverlayForm();
        _overlayForm.SetAiClient(_aiClient);
        _overlayForm.Show();
        _overlayVisible = true;
    }
    // ...
}
```

**验证:** 编译通过。运行 → 托盘图标出现 → 按 Ctrl+Shift+G → 悬浮窗出现 → 输入消息点发送 → 聊天框显示占位回复。后台 Python 引擎自动启动。

---

## 任务 8：SQLite 数据库初始化

**目标:** 创建数据库文件，建表（story_log, config）

**文件:**
- 创建: `src/GameCompanion.Core/Database.cs`

**步骤 1: Core 项目加 Microsoft.Data.Sqlite**

修改 `GameCompanion.Core.csproj`，加：
```xml
<PackageReference Include="Microsoft.Data.Sqlite" Version="10.*" />
```

**步骤 2: Database.cs**

```csharp
using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace GameCompanion.Core;

public class Database : IDisposable
{
    private readonly SqliteConnection _conn;
    private static readonly string DbPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GameCompanion", "game_companion.db");

    public Database()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
        _conn = new SqliteConnection($"Data Source={DbPath}");
        _conn.Open();
        InitTables();
    }

    private void InitTables()
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS story_log (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                timestamp TEXT NOT NULL,
                game TEXT DEFAULT '',
                raw_text TEXT NOT NULL,
                summary TEXT DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS config (
                key TEXT PRIMARY KEY,
                value TEXT
            );
        ";
        cmd.ExecuteNonQuery();
    }

    public void SaveStory(string rawText, string? summary = null)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "INSERT INTO story_log (timestamp, raw_text, summary) VALUES (@ts, @raw, @sum)";
        cmd.Parameters.AddWithValue("@ts", DateTime.Now.ToString("O"));
        cmd.Parameters.AddWithValue("@raw", rawText);
        cmd.Parameters.AddWithValue("@sum", (object?)summary ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() => _conn.Dispose();
}
```

**验证:** 编译通过。`Database db = new(); db.SaveStory("测试剧情");` → 检查 `%LocalAppData%\GameCompanion\game_companion.db` 中有数据。

---

## 验证清单

全部完成后，逐个验证：

- [ ] `dotnet build GameCompanion.sln` 编译零错误
- [ ] 运行程序 → 系统托盘出现图标
- [ ] 托盘右键菜单正常（显示悬浮窗 / 退出）
- [ ] Ctrl+Shift+G 切换悬浮窗显隐
- [ ] 悬浮窗输入"你好"点发送 → Python 引擎自动启动 → 返回占位回复
- [ ] 关闭程序 → Python 进程自动退出
- [ ] `%LocalAppData%\GameCompanion\game_companion.db` 存在且有表结构

---

## 注意事项

1. **dotnet build 在 WSL 调用需走 cmd.exe /c** — MSBuild 需要 Windows 路径。
2. **Python 引擎路径**：`EngineProcess` 的开发路径硬编码，发布时要改为相对于 exe 的路径。
3. **Click-through 的坑**：WS_EX_TRANSPARENT 让整个窗口鼠标穿透，包括按钮。后续需要双击热键切换"穿透/交互"模式，或者用独立控制面板。
4. **SQLite 在 %LocalAppData%**：C# 和 Python 都可以访问同一个路径（Windows 下路径一致）。
