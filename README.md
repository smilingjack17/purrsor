# purrsor

A cat for your Windows cursor. It chases the mouse, takes naps on company time, and has strong opinions about the volume.

![A black cat bats a lime cursor toward a white cat, while a ginger cat tries to sleep. The three take turns chasing, tumbling and meowing.](media/purrsor-transparent.gif)

**[Download purrsor.exe](https://github.com/smilingjack17/purrsor/releases/latest/download/purrsor.exe)** · [Release notes](https://github.com/smilingjack17/purrsor/releases/latest) · Windows 10/11 x64 · .NET Framework 4.8

## Adopt a cursor

Run `purrsor.exe` from a folder you can write to. Pick **Black**, **White**, or **Ginger**. All three posed for the GIF. Only one will agree to work at a time.

The lime dot marks the exact spot you click. Prefer the Windows arrow? Turn off **Dot cursor** and the cat will walk beside it. Text selection and resize cursors keep their usual shapes.

Close the settings window to let the cat roam. Double-click the tray cat to bring settings back, or right-click it to pause or quit. **Ctrl + Alt + M** pauses and resumes purrsor. Handy when someone asks you to share your screen.

## Field notes

| You do this | The cat does this |
| --- | --- |
| Move slowly, then faster | Walks, breaks into a run, and tries to keep up. |
| Click left, right, or middle | Swats with one paw, the other paw, or both. |
| Drag something | Leans forward and holds on. |
| Scroll up, then down | Does a somersault and reverses direction. |
| Wiggle the mouse | Purrs and sends up hearts. Overdo it and the cat sees stars. |
| Change the system volume | Pops up a **MEOW!** bubble, even if you mute the cat. |
| Leave the mouse alone | Curls up for a nap and stretches when you return. |

Choose from three sizes, nap delays of 5, 12, or 30 seconds, and motion targets of 30, 60, or 120 FPS. The cat slows down to 12 FPS when asleep. Even the CPU gets a break.

Settings are available in English, Turkish, German, Spanish, French, and Italian.

## What the cat can see

purrsor reads mouse movement, buttons, scrolling, and the default playback device’s volume and mute state. It runs offline. It keeps no input history, records no audio, and saves preferences in `purrsor.ini` beside the executable.

Dot mode temporarily replaces the normal Windows arrow. Pausing or quitting restores it. A second purrsor process waits in the background to reload your cursor scheme if the main process crashes. If you force both processes to close, reapply your pointer scheme in **Mouse Properties → Pointers**.

The overlay lets clicks pass through. Some full-screen apps and protected Windows screens can hide it.

## Build it yourself

The portable executable is unsigned. To build it locally, run this in PowerShell from the repository root on 64-bit Windows with .NET Framework 4.8 installed.

```powershell
.\build.ps1 -Test
```

The script uses the Windows .NET Framework C# compiler and writes `purrsor.exe` to the repository root. No package restore is needed.

The cat came over from [meowse](https://github.com/smilingjack17/meowse). Apparently the keyboard was getting crowded.
