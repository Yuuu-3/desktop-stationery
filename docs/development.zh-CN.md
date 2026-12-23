[返回桌面文具](../README.zh-CN.md)

# 运行、构建与测试

## 直接使用发布版

已在 Windows 11 和 .NET Framework 4.8 环境下验证运行。请下载 `DesktopStationery-0.1.0-beta.3-Windows.zip`。GitHub 上的「Source code」供开发使用。

1. 将 ZIP 完整解压到有写入权限的文件夹。确认 `DesktopStationery.exe`、`QuickStart.txt`、`assets` 和 `locales` 在同一目录下。
2. 双击 `DesktopStationery.exe` 启动。试用版程序尚未进行代码签名，请先核对下载来源和文件名。
3. 右键点击任务栏通知区的便签图标可以调整设置。选择「显示所有便签」可找回隐藏的便签，选择「查看便签针座」可重新显示针座。双击图标就能新建一张纯色便签。

如需核对下载的文件，请在下载目录中运行以下命令，将显示的哈希值与同一版本的 `SHA256SUMS.txt` 中的值进行比对。

```powershell
Get-FileHash -Algorithm SHA256 .\DesktopStationery-0.1.0-beta.3-Windows.zip
```

### 更新与迁移

- 如果启用了自启动，请先取消勾选「登录 Windows 时启动」，再选择「退出（保留便签）」。如果保存失败，请在放弃更改前先检查保存位置。
- 将 `%LOCALAPPDATA%\DesktopStationery\Preview` 整个文件夹复制到其他位置。`notes.xml` 保存便签和设置，`notes.xml.bak` 保留上一次保存的内容。请勿公开这些文件。
- 将新版 ZIP 解压到另一个文件夹。新旧试用版如果使用同一保存位置，新版启动时会自动读取已有内容。可按需重新开启自启动。
- 从保存位置不同的旧版迁移时，请先退出旧版，再在新版的通知区菜单里选择「导入旧版便签…」，选取旧版的 `notes.xml`。只需导入一次。导入时会追加便签，内容或位置不同的便签可能会被当作另一张便签加入。
- 如需卸载，请先关闭自启动，退出应用后删除解压目录。便签数据仍保留在单独的保存位置。

## 从源码构建

需要 Windows 桌面环境、.NET Framework 4.8，以及 Windows PowerShell 5.1 或 PowerShell 7。请在仓库根目录依次运行以下命令。构建脚本使用本机 .NET Framework 的 C# 编译器，无需下载外部依赖包。

```powershell
.\build.ps1
.\tests\run.ps1
.\package.ps1
```

| 命令 | 用途与输出 |
| --- | --- |
| [build.ps1](../build.ps1) | 生成 `bin\Release\DesktopStationery.exe`，并复制纸张图片和语言文件 |
| [tests/run.ps1](../tests/run.ps1) | 重新构建测试版，在 `bin\Test\runs` 下创建专用测试数据。运行时可能会短暂出现测试窗口 |
| [package.ps1](../package.ps1) | 将最近一次构建的 Release 版本打包为 Windows 版 ZIP，放到 `bin\packages` 目录。修改后请先重新运行 `build.ps1` |

如果使用 Visual Studio，请先安装 .NET Framework 4.8 Developer Pack，再打开 [DesktopStationery.csproj](../src/DesktopStationery.csproj)。常规构建的程序与发布版共用同一保存位置。运行自动化测试时，请务必使用专用测试脚本。

## 代码导览

| 功能 | 主要文件 |
| --- | --- |
| WPF 便签窗口、文字格式与右键菜单 | [PaperWindow.cs](../src/PaperWindow.cs) · [PaperMenu.cs](../src/PaperMenu.cs) |
| 窗口管理与 Windows Forms 通知区图标 | [TextureNotes.cs](../src/TextureNotes.cs) |
| 纸张纹理与格线布局 | [SkinImage.cs](../src/SkinImage.cs) · [NoteLayout.cs](../src/NoteLayout.cs) |
| 便签的存档与取回、排列与重叠 | [Rack.cs](../src/Rack.cs) · [SpreadLayout.cs](../src/SpreadLayout.cs) · [SpreadScene.cs](../src/SpreadScene.cs) |
| 纸飞机的折叠过程与飞行轨迹 | [Flight.cs](../src/Flight.cs) |
| XML 和 RTF 的保存、恢复与旧版数据导入 | [Storage.cs](../src/Storage.cs) |
| 菜单和首次启动示例的翻译 | [Localization.cs](../src/Localization.cs) · [简体中文文案](../locales/zh-Hans.json) |

图片文件名对应已有存档中的纸张 ID。如需更改显示名称，请编辑 `locales` 目录下的 JSON 文件。

## 测试范围

测试依次执行五个阶段，分别是进程中断、Windows 结束会话时的保存、重新启动、作业纸和回归测试。请确认最后显示 `PASS`。

- [保存与恢复](../tests/DayOne.cs)　测试输入停顿和连续输入时的保存、写入失败、备份恢复、旧版数据导入和语言切换。
- [作业纸](../tests/Ruled.cs)　检查左右栏、文字宽度、切换纸张后重新显示的内容，以及各语言的首次启动画面。
- [桌面操作](../tests/LegacyChecks.cs)　检查文字格式、透明锁定，以及删除时的纸飞机动效和右键菜单。
- [便签针座](../tests/Review.cs)　用 15 张虚构便签测试翻页、放大、取消拖动、取回便签和保留针孔。

模拟关机时，测试会调用应用的保存逻辑，结束测试进程，再重新启动。测试不会实际关闭 Windows 或切断电源。日语输入体验、实际登录时的自启动和多显示器上的显示效果仍需手动确认。
