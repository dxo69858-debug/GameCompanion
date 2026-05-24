# GameCompanion — 项目上下文

> 本文档是 AI 助手和新开发者的**第一入口**。
> 每次 AI 会话启动时会自动注入此文。保持更新，做到"读完这篇就能干活"。

---

## 一句话描述

Windows 常驻游戏陪玩助手：悬浮窗聊天 + 屏幕识别 + 自动化脚本 + 攻略检索。

---

## 技术栈

| 层 | 技术 | 说明 |
|----|------|------|
| UI | C# WinForms .NET 10 | 托盘、悬浮窗、热键 |
| 核心库 | C# .NET 10 ClassLib | 引擎通信、数据库、键鼠模拟 |
| AI 引擎 | Python 3.12 + FastAPI | OCR、LLM、RAG，监听 localhost:18900 |
| 存储 | SQLite (Microsoft.Data.Sqlite) | `%LocalAppData%\GameCompanion\game_companion.db` |
| 进程通信 | HTTP (localhost:18900) | C# ↔ Python |

---

## 项目结构

```
GameCompanion/
├── GameCompanion.slnx              # VS 2026 解决方案
├── AGENTS.md                       # ← 本文（AI 上下文）
├── .gitignore
├── docs/
│   ├── 01-需求文档.md
│   └── 02-架构设计.md
├── .hermes/plans/                  # 实现计划
├── src/
│   ├── GameCompanion.UI/           # WinForms 主程序
│   │   ├── Program.cs              # 入口：Application.Run(TrayApplicationContext)
│   │   ├── TrayApplicationContext.cs  # 托盘生命周期 + AiClient 管理
│   │   ├── OverlayForm.cs          # 悬浮窗 UI + 聊天
│   │   └── HotkeyManager.cs        # 全局热键 Ctrl+Shift+G (RegisterHotKey)
│   ├── GameCompanion.Core/         # 核心库
│   │   ├── AiClient.cs             # 聊天接口（HTTP → Python 引擎）
│   │   ├── EngineProcess.cs        # Python 子进程管理（启动/停止/健康检查）
│   │   └── Database.cs             # SQLite 数据访问
│   └── GameCompanion.Engine/       # Python AI 引擎
│       ├── main.py                 # FastAPI 入口
│       ├── chat_service.py         # 对话管理（占位，待接 LLM）
│       └── requirements.txt
```

---

## 环境要求

### Windows 端
- .NET 10 SDK（`dotnet --version` → 10.0.x）
- VS 2026 或 VS Code
- Python 3.12（需在 Windows PATH 中）

### WSL 端（开发用）
- Hermes Agent（CLI AI 助手）
- WSL 中调用 Windows dotnet 用 `cmd.exe /c`

---

## 快速启动

### 1. 还原 & 编译

```powershell
cd D:\vs2026repos\GameCompanion
dotnet restore GameCompanion.slnx
dotnet build GameCompanion.slnx
```

### 2. 安装 Python 依赖

```powershell
cd src\GameCompanion.Engine
pip install -r requirements.txt
```

### 3. 运行

按 F5（VS）或：

```powershell
dotnet run --project src\GameCompanion.UI
```

程序启动后：
- 托盘出现图标，Python 引擎自动拉起（端口 18900）
- Ctrl+Shift+G 呼出悬浮窗
- 输入消息 → 占位回复（Phase 1）

### 4. 单独测试 Python 引擎

```powershell
cd src\GameCompanion.Engine
python main.py
# 另一个终端
curl http://localhost:18900/health          # → {"status":"ok"}
curl -X POST http://localhost:18900/chat/send -H "Content-Type: application/json" -d '{"message":"你好"}'  # → {"reply":"..."}
```

---

## 核心数据流

```
用户按 Ctrl+Shift+G
  → HotkeyManager 触发
  → TrayApplicationContext.OnShowOverlay()
  → OverlayForm.Show()（获取焦点，光标落输入框）

用户输入文字点发送
  → OverlayForm.OnSend()
  → AiClient.ChatAsync(message)
  → HTTP POST localhost:18900/chat/send
  → Python chat_service.send()
  → 返回回复文本
  → 显示在 RichTextBox 中

用户退出程序
  → OnExit()
  → HTTP POST /shutdown → Python 进程退出
  → AiClient.Dispose()
```

---

## 当前状态（Phase 1 完成 → Phase 2 进行中）

| Phase | 状态 | 内容 |
|-------|------|------|
| Phase 1 | ✅ 完成 | 托盘 + 悬浮窗 + 热键 + Python引擎 + SQLite |
| Phase 2 | 🔜 待开始 | DXGI截图 + OCR + 剧情记录 |
| Phase 3 | ⬜ 计划中 | LLM对话 + 上下文注入 |
| Phase 4 | ⬜ 计划中 | 脚本录制回放 |
| Phase 5 | ⬜ 计划中 | 攻略检索 |
| Phase 6 | ⬜ 计划中 | 插件系统 + 发布 |

**Phase 2 任务清单** → https://github.com/dxo69858-debug/GameCompanion/milestone/2
- [ ] #1 DXGI 屏幕捕获模块
- [ ] #2 OCR 文字识别接入
- [ ] #3 剧情自动记录功能

---

## 开发约定

### 代码规范
- C#: `ImplicitUsings` + `Nullable` 全开
- 命名空间: `GameCompanion.UI` / `GameCompanion.Core`
- 文件名 = 类名（一个文件一个类）
- 异步方法命名 `Async` 后缀

### 编译 & 验证
- 每次改动后必须 `dotnet build` 通过
- 从 WSL 编译: `cmd.exe /c "cd /d D:\... && dotnet build"`

### Git
- 分支: `main` 为主线
- Commit 信息用中文
- 提交粒度: 一个功能点一次提交

### 文档更新
- 架构变动 → 更新 `docs/02-架构设计.md`
- 新模块/文件 → 更新本文的"项目结构"部分
- 新约定 → 补充"开发约定"部分

---

## GitHub 仓库

- Owner: `dxo69858-debug`
- Repo: `GameCompanion`
- Remote: `git@github.com:dxo69858-debug/GameCompanion.git`
- 认证: Personal Access Token（存储在 `~/.hermes/.env` 的 `GITHUB_TOKEN`）

---

## 代码提交流程（AI 和开发者通用）

**不允许直接 push 到 `main`。所有改动必须走 PR。**

### AI 操作流程

当用户说"改一下 X"或你（AI）需要修改代码时：

```bash
# 1. 从最新 main 拉分支
git checkout main && git pull origin main
git checkout -b feat/描述改了什么

# 2. 改代码（用 write_file / patch）

# 3. 提交
git add <改的文件>
git commit -m "feat: 做了什么"

# 4. 推送
git push -u origin HEAD

# 5. 用 curl 创建 PR（gh CLI 未安装）
BRANCH=$(git branch --show-current)
TOKEN=$(grep GITHUB_TOKEN ~/.hermes/.env | cut -d= -f2 | tr -d '\n\r')
OWNER_REPO="dxo69858-debug/GameCompanion"

curl -s -X POST \
  -H "Authorization: token $TOKEN" \
  -H "Accept: application/vnd.github.v3+json" \
  "https://api.github.com/repos/$OWNER_REPO/pulls" \
  -d "{\"title\":\"feat: XXXX\",\"body\":\"## 做了什么\n- ...\n\n## 验证\n- dotnet build 通过\",\"head\":\"$BRANCH\",\"base\":\"main\"}"

# 6. 把 PR 链接发给用户
```

### 分支命名

| 前缀 | 用途 | 例子 |
|------|------|------|
| `feat/` | 新功能 | `feat/screen-capture` |
| `fix/` | 修 bug | `fix/overlay-focus` |
| `refactor/` | 重构 | `refactor/ai-client` |
| `docs/` | 文档 | `docs/api-reference` |

### Commit 格式

```
<type>: <简短描述>

<详细说明（可选）>
```

类型：`feat` `fix` `refactor` `docs` `chore`

### PR 要求

- 标题简洁描述改动
- Body 写清楚改了什么 + 怎么验证
- `dotnet build` 必须通过
- 合并方式：Squash and merge

---

## 常见坑

1. **WS_EX_NOACTIVATE**: 会导致悬浮窗无法获取焦点。已移除，现在悬浮窗正常获取焦点。
2. **dotnet build 文件锁定**: 如果上次运行的 exe 没关，build 会失败。先 `taskkill /F /IM GameCompanion.UI.exe`。
3. **Python 引擎路径**: `EngineProcess` 中硬编码相对路径 `../../../../GameCompanion.Engine`，发布时需改为绝对路径。
4. **WSL → Windows 路径**: WSL 下 `cmd.exe /c` 需先 `cd /d D:\...`，否则 UNC 路径报错。
5. **.slnx 格式**: .NET 10 默认 .slnx（XML 格式），非传统 .sln。dotnet CLI 兼容，VS 2026 原生支持。
6. **GitHub Token 权限**: 当前 token 没有 `repo` 权限，无法创建仓库。如需自动创建仓库，需在 GitHub Settings → Tokens 中给 token 加 `repo` scope。

---

> **新开发者**: 读完这篇 → 按"快速启动"跑起来 → 看 `docs/` 了解设计 → 改代码 → 开 PR。
> **AI 助手**: 本文档注入系统提示。做任何事之前先读它。**改动代码必须走 PR，禁止直接 push main。**
