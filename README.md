# Desktop Stationery

**English** · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

**A little sticky note app for Windows. Jot something down, toss it, or keep it for later, just like a paper note.**

![Three sticky notes showing weekend plans on grid paper, a to-do list on plain paper, and a custard recipe on ruled paper](docs/images/desk-en.png)

| Toss a note | Revisit saved notes |
| :---: | :---: |
| ![A finished list folds into a paper airplane and flies away](docs/images/discard-en.gif) | ![Five notes spread out around the spike. The recipe opens for a closer look, then the notes slide back onto the spike.](docs/images/spread-en.gif) |

I’ve used sticky notes since I was a student. I’d write down what I needed to do that day and stick the note somewhere I’d see it. When I started spending more time at my computer, I did what I’d seen people do on TV and stuck them all over my screen. I doubt I was the only one.

They covered up whatever I was working on and left a sticky patch when I peeled them off. So I wondered what it would be like to stick them *inside* the screen. I could move them around, change what I’d written, and let them fade or hide them when they got in the way. That’s how I got started vibe coding Desktop Stationery.

## Download

Windows 11 · .NET Framework 4.8

> **Before you download** — This beta is unsigned. Microsoft Defender SmartScreen may show a warning, and Smart App Control may block the app on Windows 11. [How Windows checks apps](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation)

Download `DesktopStationery-0.1.0-beta.3-Windows.zip` from [**Releases**](https://github.com/Yuuu-3/desktop-stationery/releases/tag/v0.1.0-beta.3), extract the entire ZIP, and open `DesktopStationery.exe`. No installation needed.

To bring your notes back every time you sign in, right-click the sticky note icon in the system tray and select **Start when I sign in to Windows**.

## How to use it

- **Write** on a note by clicking the paper. Drag the top edge to move it. Right-click and choose **New note** for another sheet.
- **Choose your paper** under **Paper style** in the right-click menu. Plain, grid, and ruled paper each come in five colors. On ruled paper, you can write on both sides of the vertical line.
- **See what’s underneath.** Right-click to hide a note or make all notes translucent. Lock them in translucent mode to click through to the window below. Use the tray icon to show hidden notes or unlock them.

![A four-serving custard recipe on ruled paper, with translucent reminders around a crème caramel recipe page](docs/images/recipe-en.png)

*Keeping my own recipe for four handy while I read [the crème caramel recipe on Cookidoo](https://cookidoo.co.uk/recipes/recipe/en-GB/r151870).*

- **Keep a note** by right-clicking it and choosing **File on the spike**. Click the base to spread out your notes. Click one to read it, or drag it back to the desktop to keep writing.
- **Throw one away** with **Discard note**. Once you confirm, the note folds into a paper airplane and flies away. Deletion is permanent.

Select text and press `Ctrl+Shift+X` to cross it out, `Ctrl+Shift+H` to highlight, `Ctrl+B` for bold, or `Ctrl+U` to underline. Press the same shortcut again to remove the formatting.

Notes save automatically on this PC and are stored unencrypted. Right-click the tray icon to change the language or quit. The app supports English, Japanese, Korean, Simplified Chinese, and Traditional Chinese.

[Quick start](docs/QuickStart.txt) · [Updates, builds, and tests](docs/development.md)

[MIT license for code](LICENSE) · [Artwork terms](ASSETS.md)
