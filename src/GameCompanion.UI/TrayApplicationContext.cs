using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using GameCompanion.Core;

namespace GameCompanion.UI;

public class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _showOverlayItem;
    private readonly HotkeyManager _hotkeyManager;
    private readonly AiClient _aiClient;
    private OverlayForm? _overlayForm;
    private bool _overlayVisible;

    public TrayApplicationContext()
    {
        _aiClient = new AiClient();

        _showOverlayItem = new ToolStripMenuItem("显示悬浮窗", null, OnShowOverlay);

        var menu = new ContextMenuStrip();
        menu.Items.Add(_showOverlayItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("设置", null, (s, e) => { /* TODO */ });
        menu.Items.Add("退出", null, OnExit);

        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "游戏陪玩助手",
            ContextMenuStrip = menu,
            Visible = true
        };

        _trayIcon.DoubleClick += OnShowOverlay;

        _hotkeyManager = new HotkeyManager();
        _hotkeyManager.HotkeyPressed += () => OnShowOverlay(null, EventArgs.Empty);
        _hotkeyManager.Register();

        // 异步启动 Python 引擎
        _ = StartEngineAsync();
    }

    private async Task StartEngineAsync()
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
    }

    private void OnShowOverlay(object? sender, EventArgs e)
    {
        if (_overlayForm == null || _overlayForm.IsDisposed)
        {
            _overlayForm = new OverlayForm();
            _overlayForm.SetAiClient(_aiClient);
            _overlayForm.FormClosed += (s, args) =>
            {
                _overlayVisible = false;
                _showOverlayItem.Text = "显示悬浮窗";
            };
            _overlayForm.Show();
            _overlayVisible = true;
        }
        else
        {
            _overlayVisible = !_overlayVisible;
            _overlayForm.Visible = _overlayVisible;
            if (_overlayVisible)
                _overlayForm.Activate();
        }
        _showOverlayItem.Text = _overlayVisible ? "隐藏悬浮窗" : "显示悬浮窗";
    }

    private void OnExit(object? sender, EventArgs e)
    {
        _hotkeyManager.Dispose();
        _overlayForm?.Close();
        Task.Run(async () => await _aiClient.StopAsync()).Wait(3000);
        _aiClient.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }
}
