# Naiwa Cursor Manager（奶蛙鼠标指针管理器）

一个轻量、零外部依赖的 Windows 10/11 一体式鼠标指针管理工具，专为 [65636/naiwa-cursor](https://github.com/65636/naiwa-cursor) 奶蛙鼠标指针皮肤设计。

## 功能特性

- **一键切换皮肤**：在奶蛙鼠标指针 (`NaiwaCursors`) 与 Windows 默认指针 (`Windows Aero`) 之间即时切换，无需管理员权限。
- **滑动调节指针大小**：支持 1–15 档（`32 px` – `256 px`）滑动条实时调节，并提供常用尺寸快捷按钮（32 / 48 / 64 / 96 / 128 px）。
- **最小化到系统托盘**：支持最小化/关闭到右下角任务栏托盘，单击托盘图标显示/隐藏面板，右键托盘菜单可快捷开关皮肤或切换大小。
- **单实例防多开**：重复打开程序会自动唤起已在托盘运行的窗口。
- **开箱即用**：支持直接将 17 个 `.cur` 光标内嵌到单文件 `.exe` 中，也支持程序内一键从 `65636/naiwa-cursor` 下载素材（便于开源发布，无需在仓库内二次分发素材文件）。

## 本地编译（无需安装 Visual Studio / .NET SDK）

直接使用 Windows 自带的 .NET Framework 4.x `csc.exe` 即可一键编译：

```powershell
# 1. 编译轻量版（首次运行时可在界面点击“下载素材”）
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 2. 编译一体式单文件版（自动内嵌本地 17 个 .cur 文件与图标）
powershell -ExecutionPolicy Bypass -File .\build.ps1 -CursorDir "..\naiwa-cursor" -Output "dist\奶蛙指针管理器.exe"
```

## 命令行参数

- `--minimized`：启动时直接最小化到系统托盘（适合加入 Windows 开机自启）。

## 致谢与版权说明

- 奶蛙鼠标指针素材版权归原作者 [65636/naiwa-cursor](https://github.com/65636/naiwa-cursor) 所有。

## Contributors

- [@smashedpotatoleo](https://github.com/smashedpotatoleo)
- **Gemini** (AI Co-author)
