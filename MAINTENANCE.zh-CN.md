# WinSwitch 代码仓库维护指南

本文档面向仓库维护者，涵盖构建、测试、发布、架构原则与日常维护任务。终端用户使用说明请参考 [USAGE.md](USAGE.md)，AI 协作指引请参考 [AGENTS.md](AGENTS.md)。

---

## 1. 项目概述

WinSwitch 是一款 Windows 窗口切换工具，复刻 macOS 的 Cmd+Tab 体验：

- 拦截 Alt+Tab，显示图标行覆盖层（按最近使用排序）
- Alt+\` 在同一应用的多个窗口间循环切换
- 支持图标行 / 图标行+缩略图两种样式
- 支持中英双语、亮/暗主题、开机自启

技术栈：.NET 8 / WPF / WinForms / Win32 P-Invoke

---

## 2. 开发环境

| 依赖 | 要求 |
|------|------|
| .NET SDK | 8.0 或更高 |
| 操作系统 | Windows 10 (1903+) 或 Windows 11 |
| IDE | Visual Studio 2022 或 VS Code + C# Dev Kit |

验证安装：

```bash
dotnet --version
```

---

## 3. 仓库结构

```
win-switch/
├── src/
│   ├── WinSwitch.Core/              # 纯逻辑层 (net8.0)，无 Windows 依赖
│   │   ├── Models/                 # 数据模型 (AppSettings, AppEntry, ...)
│   │   ├── Mru/                    # 最近使用排序 (MruStore)
│   │   ├── Switcher/               # 切换器状态机 (SwitcherState)
│   │   └── Windows/               # 窗口过滤/分组（纯静态逻辑）
│   └── WinSwitch/                   # 应用层 (net8.0-windows)
│       ├── Interop/                # Win32 P-Invoke (User32, Shell32, ...)
│       ├── Services/               # 业务服务 (钩子、枚举、激活、设置...)
│       ├── ViewModels/             # MVVM
│       └── Views/                   # WPF 窗口 (覆盖层、设置、帮助)
├── tests/
│   ├── WinSwitch.Core.Tests/        # Core 单元测试 (net8.0)
│   └── WinSwitch.App.Tests/        # App 集成测试 (net8.0-windows)
├── publish/                         # 自包含发布产物（已 gitignore）
├── screenshots/                     # 文档截图
├── *.ps1                            # 辅助脚本（图标生成、调试等）
├── WinSwitch.sln                    # 解决方案文件
├── Directory.Build.props            # 全局构建属性
└── AGENTS.md / USAGE.md / MAINTENANCE.md
```

---

## 4. 构建与测试

### 4.1 构建

```bash
dotnet build WinSwitch.sln
```

### 4.2 运行全部测试

```bash
dotnet test WinSwitch.sln
```

### 4.3 仅运行 Core 单元测试（跨平台）

```bash
dotnet test tests/WinSwitch.Core.Tests/WinSwitch.Core.Tests.csproj
```

### 4.4 测试约定与注意事项

- 测试框架：xunit + FluentAssertions
- `WinSwitch.App.Tests` 目标为 `net8.0-windows`，**只能在 Windows 上运行**
- 集成测试标记为 `[Trait("Category", "Integration")]`，会枚举真实桌面窗口——在无交互会话的 CI 环境中会失败
- 跳过集成测试：

```bash
dotnet test WinSwitch.sln --filter "Category!=Integration"
```

- 测试命名采用下划线风格方法名（如 `Promote_moves_existing_key_to_front_and_dedupes`），保留这一风格

### 4.5 本地调试运行

```bash
dotnet run --project src/WinSwitch/WinSwitch.csproj
```

> 注意：应用启动后会注册全局键盘钩子拦截 Alt+Tab。调试时如需恢复系统原生 Alt+Tab，先关闭应用进程。

---

## 5. 发布流程

项目无 publish profile，使用命令行发布。三个目标架构对应 `publish/` 下的目录名：

```bash
# x64 (64位)
dotnet publish src/WinSwitch/WinSwitch.csproj -c Release -r win-x64 --self-contained

# x86 (32位)
dotnet publish src/WinSwitch/WinSwitch.csproj -c Release -r win-x86 --self-contained

# ARM64
dotnet publish src/WinSwitch/WinSwitch.csproj -c Release -r win-arm64 --self-contained
```

发布产物为自包含 exe（约 145MB），无需用户安装 .NET 运行时。

`publish/` 目录已被 `.gitignore` 忽略，不应提交构建产物。如需分发，使用 GitHub Release 附加二进制文件。

自动打包脚本publish.ps1
使用方法：
```
# Publish all 3 platforms          
\publish.ps1   

# Publish only one platform  
\publish.ps1 -Rid win-x64

# Use existing build output (skip dotnet publish)       
.\publish.ps1 -SkipBuild 
```


### 版本号

版本号集中在 `Directory.Build.props` 的 `<Version>` 节点，发布前更新即可：

```xml
<Version>1.0.0</Version>
```

---

## 6. 架构原则

### 6.1 Core / App 分层

这是最核心的架构约束，必须保持：

| 项目 | 框架 | 职责 | 可测试性 |
|------|------|------|----------|
| `WinSwitch.Core` | net8.0 | 纯逻辑、数据模型、状态机 | 跨平台单元测试 |
| `WinSwitch` | net8.0-windows | 应用外壳、Win32 互操作、WPF 界面 | 仅 Windows |

**规则：** 需要测试的逻辑放进 Core；依赖 Windows API 的代码放进 App。Core 不得引用任何 Windows 命名空间。

### 6.2 关键组件职责

| 组件 | 位置 | 职责 |
|------|------|------|
| `SwitcherState` | Core | 纯状态机：open / cycle / close + 环绕 |
| `MruStore` | Core | 最近使用排序，容量上限 64 |
| `WindowFilter` | Core | 纯静态：判断窗口是否可切换 |
| `WindowGrouper` | Core | 纯静态：按进程分组成 AppEntry |
| `SwitcherController` | App | 编排枚举 + MRU 排序 + 激活 |
| `LowLevelKeyboardHook` | App | 全局键盘钩子 (WH_KEYBOARD_LL) |
| `KeyboardSequenceDetector` | App | 识别 Alt+Tab / Alt+\` 序列 |
| `WindowEnumerationService` | App | 调用 Win32 枚举窗口 |
| `SettingsService` | App | 读写 settings.json |

### 6.3 行为与实现需求

切换器模拟 macOS Cmd+Tab 而非 Windows Alt+Tab。以下为硬性需求——不要当作 bug 去"修复"或让其退化。它们凝结自已修复的 bug；违反任一会重新引入已修复的缺陷。

**行为（用户可见）：**

- 打开时初始选中索引为 1（上一个应用），而非 0（当前应用）。当前应用以暗淡状态位于位置 0
- 图标顺序基于 MRU：`SwitcherController.Show` 在枚举*之前* 把前台进程名提升进 `MruStore`，使当前应用排到索引 0。初始索引为 `apps.Count >= 2 ? 1 : 0`——不要改成 0
- Alt+\` 仅在前台应用有 2 个及以上窗口时生效
- Alt+左 / Alt+右 方向键切换（左→Backward，右→Forward），无需 Shift。键按下和抬起均 `e.Handled = true`，方向键不会泄露给前台应用
- 覆盖层背景始终为深色（`#CC1C1C1E`），不受主题设置影响
- 任何切换后，Alt 键不得表现为卡住，前台应用菜单栏不得被激活
- 激活目标窗口不得改变其尺寸

**实现（承重——移除任一会重现已修复 bug）：**

- Alt-up 是两半机制：`KeyboardSequenceDetector._suppressAltUp` 用 `e.Handled = true` 抑制真实 Alt-up 以阻止菜单栏激活，随后 `ForegroundActivator.ReleaseStuckModifiers()` 用 `keybd_event` 注入 Alt-up/Shift-up 清除 OS 全局按键状态。两者缺一不可——去掉任一会重现卡 Alt 或菜单栏闪现
- `KeyboardSequenceDetector.OnKeyUp` 中 Alt（及 Shift）抬起事件若 `e.IsInjected == true`（来自 `User32.cs` 的 `LLKHF_INJECTED` 0x10 标志）直接 return——它们仅清除 OS 状态，**不得** 重置 `_altDown`/`_shiftDown` 或关闭切换器。去掉该守卫会重现竞态：注入的 Alt-up 在下一次真实 Alt-down 之后重置状态（现象：Alt+Tab 间歇性透传到 Windows 切换器）
- `ForegroundActivator.Activate` 仅在 `IsIconic(hwnd)` 为真时调用 `ShowWindow(SW_RESTORE)`——绝不应对已正常窗口调用 `SW_SHOWNORMAL`/`SW_SHOW`（会改变尺寸）。`SetForegroundWindow` 被阻塞时回退到 `AttachThreadInput` + `BringWindowToTop`；保留该回退，否则间歇性激活失败会复现
- 托盘图标使用 `System.Windows.Forms.NotifyIcon` + `System.Drawing.Icon`——**不要** 重新引入 H.NotifyIcon.Wpf（在 ImageSource 转换时崩溃）。`WinSwitch.csproj` 的 `<UseWindowsForms>true</UseWindowsForms>` 和 `App.xaml.cs` 的 `using Application = System.Windows.Application;` 都必须保留，以解决 WPF/WinForms `Application` 歧义。若托盘图标再次消失，先检查输出目录是否残留 `H.NotifyIcon.*` DLL，再去改代码
- 同应用切换（`SameAppSwitcherController.StartCycle`）按进程**名**经 `EnumerateWindowsForProcessName(name)` 枚举（`GetProcessInfo` 为 `public`），而非按 PID——PowerShell 等应用每个顶层窗口在独立进程中运行，按 PID 只能找到一个窗口
- ARM64 构建会发布，但本机为 x64 无法做运行时测试；构建验证即足够。无 ARM 环境时不要因 ARM 运行时测试阻塞发布

任何切换器改动后：构建，运行 `dotnet test WinSwitch.sln`，再手动验证 Alt+Tab（打开/循环/关闭）、Alt+\`（同应用）、Alt+方向键，以及托盘图标是否出现。

---

## 7. 代码规范

由 `Directory.Build.props` 统一配置：

- `<Nullable>enable</Nullable>` — 可空引用类型
- `<ImplicitUsings>enable</ImplicitUsings>` — 隐式 using
- `<LangVersion>latest</LangVersion>` — 最新 C# 语言版本
- `<TreatWarningsAsErrors>false</TreatWarningsAsErrors>` — 警告不视为错误

### 编码风格

- 使用文件范围命名空间（`namespace Foo;`）
- Core 公共 API 添加 XML 文档注释
- P-Invoke 声明放在 `Interop/` 目录，按 API 模块分文件
- 设置序列化使用 `System.Text.Json` + camelCase（见 `SettingsService`）

### 添加新功能时的检查清单

1. 逻辑是否可测试？能放 Core 就不放 App
2. 是否需要新的 Win32 API？声明加到 `Interop/` 对应文件
3. 是否涉及用户可配置项？扩展 `AppSettings` 并在 `SettingsWindow` 添加 UI
4. 是否影响 Alt+Tab 行为？确认不违反 §6.3 的 macOS 不变量
5. 是否需要本地化？在 `Strings` 服务中同时提供中英文

---

## 8. 运行时文件

应用运行时读写以下路径，调试问题时先检查：

| 用途 | 路径 |
|------|------|
| 设置文件 | `%LocalAppData%\WinSwitch\settings.json` |
| 调试日志 | `%LocalAppData%\WinSwitch\debug.log` |
| 开机自启 | 注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\WinSwitch` |

`debug.log` 由 `DebugLog`（定义在 `LowLevelKeyboardHook.cs`）写入，默认启用，记录钩子事件与切换器状态变化。

---

## 9. 版本控制

### 9.1 分支与提交

- 主分支：`main`
- 提交信息当前无严格规范，建议采用约定式提交（Conventional Commits）：
  ```
  feat: 添加缩略图缓存
  fix: 修复 Alt+Tab 在多显示器下的偏移
  refactor: 提取窗口枚举为独立服务
  test: 补充 MruStore 边界用例
  docs: 更新维护指南
  ```

### 9.2 已忽略内容

`.gitignore` 仅忽略 `publish/`。`bin/` 和 `obj/` 由 .NET 默认忽略。**不要提交**：

- `publish/` 下的构建产物
- `bin/`、`obj/` 目录
- 用户个人 `settings.json`

---

## 10. 常见维护任务

### 10.1 添加新的可配置设置

1. 在 `src/WinSwitch.Core/Models/AppSettings.cs` 添加属性并设默认值
2. 更新 `tests/WinSwitch.App.Tests/SettingsServiceTests.cs` 的往返测试
3. 在 `src/WinSwitch/Views/SettingsWindow.xaml` 添加 UI 控件
4. 在 `src/WinSwitch/App.xaml.cs` 的 `OpenSettings` 中应用新设置

### 10.2 添加新的窗口过滤规则

修改 `src/WinSwitch.Core/Windows/WindowFilter.cs` 的 `IsSwitchable` 方法，并补充 `tests/WinSwitch.Core.Tests/WindowFilterTests.cs` 用例。

### 10.3 添加新的 Win32 API 调用

在 `src/WinSwitch/Interop/` 对应文件（如 `User32.cs`）添加 `[DllImport]` 声明。保持签名与 Windows SDK 一致。

### 10.4 添加 UI 本地化字符串

在 `src/WinSwitch/Services/Strings.cs` 中同时添加英文与中文文本，使用 `Strings.Get(en, zh)` 模式。

### 10.5 更新调试脚本

仓库根目录有若干 PowerShell 脚本用于手动测试：

| 脚本 | 用途 |
|------|------|
| `test-overlay.ps1` | 测试覆盖层显示 |
| `test-sameapp.ps1` | 测试同应用窗口切换 |
| `find-overlay.ps1` | 定位覆盖层窗口 |
| `make-icon.ps1` | 生成应用图标 |
| `install-dotnet.ps1` | 安装 .NET SDK |

---

## 11. 故障排查

| 症状 | 排查方向 |
|------|----------|
| 测试在 CI 失败 | 确认是否为 Integration 测试，CI 无桌面会话时会失败，用 `--filter Category!=Integration` 跳过 |
| 构建报错找不到类型 | 确认逻辑是否误放在 Core（Core 无 Windows 引用） |
| Alt+Tab 不生效 | 检查 `settings.json` 中 `interceptAltTab` 是否为 `true`；查看 `debug.log` |
| 应用无法启动 | 检查是否已有实例运行（`SingleInstanceGuard`）；检查 `debug.log` |
| 设置不生效 | 确认 `App.xaml.cs` 的 `OpenSettings` 中是否应用了新设置值 |
| 内存占用过高 | 检查是否启用了缩略图模式（`IconRowWithThumbnails`），该模式会捕获窗口位图 |
| `MSB4018 GenerateBundle: WinSwitch.exe is being used by another process` | 运行中的应用实例锁住了输出文件。发布前用 `taskkill //F //IM WinSwitch.exe` 结束它。运行时由 `SingleInstanceGuard` 强制单实例；输出目录中残留的 `H.NotifyIcon.*` DLL 也会导致托盘图标问题——清理 `publish/` 后重新构建 |
