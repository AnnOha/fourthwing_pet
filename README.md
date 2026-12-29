# Tairn, a desktop dragon

A huge, grumpy black dragon who lives on your Windows desktop. He walks along the taskbar, climbs onto your windows, flies, naps, breathes fire and judges your work.

> *Focus. Or should I get the wingleader?*

![Tairn talking, breathing fire and flying](preview.png)

## Get him

1. Download `Dragon.exe` from the [latest release](../../releases/latest).
2. Double-click it. There is nothing to install.

The program isn't signed, so Windows may show a "Windows protected your PC" message the first time.

He needs Windows 10 or 11 and stays on your main screen. He hides while a full-screen app is open.

## Playing with him

- **Click** him to pet him.
- **Drag** him to pick him up, and let go to drop or throw him.
- **Right-click** him to feed him, make him breathe fire, say something, fly, nap or follow your mouse. You can also change his size, rename him or dismiss him.

## Build him yourself

Run `build.ps1` in PowerShell. It uses the C# compiler that comes with Windows.

| File | What it is |
|---|---|
| `Dragon.cs` | The whole program |
| `frames.bin` | His pictures, packed into the program when it is built |
| `tairn_model.py` | Sculpts, poses and renders him in Blender |
| `pack_frames.py` | Packs the rendered pictures into `frames.bin` |

## Note

This is an unofficial fan project inspired by Tairn from *Fourth Wing* by Rebecca Yarros. It is not affiliated with or endorsed by the author or publisher.
