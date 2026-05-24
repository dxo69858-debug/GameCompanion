using System;
using System.Drawing;
using System.Windows.Forms;
using GameCompanion.Core;

namespace GameCompanion.UI;

public partial class OverlayForm : Form
{
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    private TextBox _inputBox = null!;
    private Button _sendBtn = null!;
    private RichTextBox _chatBox = null!;
    private AiClient? _aiClient;

    public OverlayForm()
    {
        InitializeComponent();
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        Opacity = 0.85;
        BackColor = Color.FromArgb(30, 30, 30);
        Size = new Size(360, 480);
        StartPosition = FormStartPosition.Manual;

        var screen = Screen.PrimaryScreen!;
        Location = new Point(
            screen.WorkingArea.Right - Width - 20,
            screen.WorkingArea.Bottom - Height - 80
        );
    }

    public void SetAiClient(AiClient client)
    {
        _aiClient = client;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _inputBox.Focus();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_LAYERED;
            return cp;
        }
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        _chatBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 20, 20),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            Font = new Font("Microsoft YaHei", 10F)
        };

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
            BorderStyle = BorderStyle.FixedSingle,
            TabIndex = 0
        };

        _sendBtn = new Button
        {
            Text = "发送",
            Location = new Point(284, 11),
            Width = 60,
            FlatStyle = FlatStyle.Flat
        };
        _sendBtn.Click += OnSend;
        _inputBox.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) OnSend(s, e);
        };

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
        if (string.IsNullOrEmpty(text)) return;

        _chatBox.AppendText($"\n你: {text}\n");
        _inputBox.Clear();

        if (_aiClient == null || !_aiClient.IsReady)
        {
            _chatBox.AppendText("助手: [引擎未就绪，请稍候...]\n");
            _chatBox.ScrollToCaret();
            return;
        }

        try
        {
            var reply = await _aiClient.ChatAsync(text);
            _chatBox.AppendText($"助手: {reply}\n");
        }
        catch (Exception ex)
        {
            _chatBox.AppendText($"[错误: {ex.Message}]\n");
        }
        _chatBox.ScrollToCaret();
    }
}
