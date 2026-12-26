# 桌面文具 · Desktop Stationery

[English](README.md) · **简体中文** · [日本語](README.ja.md)

**像真的便利贴一样，随手记录、丢弃、存档的桌面便利贴小应用。**

![方格纸上的周末计划、纯色纸上的今日待办和作业纸上的布丁食谱](docs/images/desk-zh.png)

| 丢掉便签 | 翻看存档 |
| :---: | :---: |
| ![写完的便签折成纸飞机飞走](docs/images/discard-zh.gif) | ![铺开五张便签，读完食谱再收回去](docs/images/spread-zh.gif) |

从学生时代起，我就习惯把待办和当天的安排写在便利贴上，贴在一眼就能看见的地方。后来，在电脑前待的时间越来越长，我还是照写不误，甚至学着电视剧里常见的样子，把便利贴一张张贴到了屏幕上。这样做过的人，应该还挺多吧。

可贴着挡屏幕，撕下来又留胶。那要是能把便利贴贴到屏幕里面呢？想改就改，想挪就挪，挡住视线时还能调成半透明，或者干脆藏起来。想用上这样的便利贴，我就开始了这次 Vibe Coding。

## 下载

Windows 11 · .NET Framework 4.8

> **下载前请注意**　此测试版未签名。Microsoft Defender SmartScreen 可能会显示警告，Windows 11 的智能应用控制也可能阻止程序运行。 [查看微软说明](https://learn.microsoft.com/zh-cn/windows/apps/package-and-deploy/smartscreen-reputation)

从 [**Releases**](https://github.com/Yuuu-3/desktop-stationery/releases/tag/v0.1.0-beta.3) 下载 `DesktopStationery-0.1.0-beta.3-Windows.zip`，完整解压后双击 `DesktopStationery.exe`，无需安装。

想让便签开机自启动，右键点击任务栏通知区的便签图标，勾选「登录 Windows 时启动」即可。

## 怎么用

- **写字**　点一下纸面就能写，拖动上缘就能移动。想再贴一张，右键选择「新建便签」。
- **换纸**　右键 →「纸张样式」。纯色纸、方格纸、作业纸各有 5 种颜色。作业纸竖线两边都能写。
- **隐藏**　右键可以把便签调成半透明或隐藏。开启透明锁定后，可以直接点击下面的窗口。重新显示和解除锁定都在任务栏通知区的便签图标里。

![浏览布丁食谱时，在作业纸上记录用量，其他便签保持半透明](docs/images/recipe-zh.png)

*一边看[美善品的焦糖布丁食谱](https://cookidoo.com.cn/recipes/recipe/zh-CN/r56449)，一边记下自己常做的四人份配方。*

- **保留**　右键 →「戳到便签针座上」。点一下底座铺开便签，想看哪张就点哪张放大。想接着写，拖回桌面就好。
- **丢掉**　选择「删除便签」并确认后，便签就会折成纸飞机飞走。删除无法撤销。

选中文字后，按 `Ctrl+Shift+X` 划掉，`Ctrl+Shift+H` 用荧光笔标记，`Ctrl+B` 加粗，`Ctrl+U` 加下划线。再按一次相同的快捷键就能取消。

便签会自动保存在本机，内容未经加密。右键点击任务栏通知区的便签图标，可以切换语言或退出程序。

[使用指南](docs/QuickStart.txt) · [更新、构建与测试](docs/development.zh-CN.md)

[代码采用 MIT 许可](LICENSE) · [素材使用说明](ASSETS.md)
