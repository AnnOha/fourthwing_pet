# Fourth Wing desktop dragons

Three dragons who live on your Windows desktop. They walk along the taskbar, land on your windows, fly, nap, talk to each other and judge your work.

![Sgaeyl, Andarna and Tairn on the taskbar](preview.png)

| Dragon | What to expect |
|---|---|
| **Tairn** | Huge, black, morningstar tail. Grumpy. Secretly fond of you. |
| **Sgaeyl** | Sleek, navy blue, a blade on her tail. Judges everyone, including Tairn. |
| **Andarna** | Small, golden, feathered tail. Loves you, loves snacks, can't quite breathe fire yet. |

> **Tairn:** *Focus. Or should I get the wingleader?*
> **Sgaeyl:** *The wingleader is busy. I am not.*

## Get them

1. Download `Dragon.exe` from the [latest release](../../releases/latest).
2. Double-click it. There is nothing to install.

The program isn't signed, so Windows may show a "Windows protected your PC" message the first time.

They need Windows 10 or 11 and stay on your main screen. They hide while a full-screen app is open.

**Coming from version 1?** Quit Tairn first, then replace the old `Dragon.exe`. His name and size are kept.

## Playing with them

- **Click** a dragon to poke them, or **move the mouse back and forth over them** to pet them.
- **Drag** one to pick them up, and let go to drop or throw them.
- **Right-click** one to feed them, make them breathe fire, say something, fly, nap or follow your mouse. You can also change their size or name.
- **Who is here**, in the same menu, sends a dragon away or calls them back.

## Build it yourself

Run `build.ps1` in PowerShell. It uses the C# compiler that comes with Windows.

| File | What it is |
|---|---|
| `Dragon.cs` | The whole program |
| `tairn.bin`, `sgaeyl.bin`, `andarna.bin` | Their pictures, packed into the program when it is built |
| `dragon_model.py` | Sculpts, poses and renders all three in Blender |
| `pack_frames.py` | Packs the rendered pictures into a `.bin` file |

## Note

This is an unofficial fan project inspired by the dragons of *Fourth Wing* by Rebecca Yarros. It is not affiliated with or endorsed by the author or publisher.
