# Tray Mic Switcher

**English** | [Türkçe](README.tr.md)

A tiny Windows app that sits in the notification area, next to the clock. Click it to see your microphones; the one you pick becomes the Windows default.

Virtual audio software such as SteelSeries Sonar can take over the default microphone. When the headset is not plugged in, your mic then stops working. This app was written to fix that.

> The app's interface is in Turkish. The menu items are explained in English below.

## Features

| Menu item (Turkish) | What it does |
| --- | --- |
| *(microphone list)* | Lists the active microphones. The one you click becomes the default and communications mic. |
| **Seçimi koru** – *Keep selection* | If another program changes the default mic, the app switches it back within 3 seconds. Does nothing while the chosen mic is unplugged. |
| **PUBG için mikrofon** – *Mic for PUBG* | Assigns a dedicated mic to PUBG (`TslGame.exe`) and applies it automatically every time the game starts. |
| **Açık uygulamaya mikrofon ata** – *Assign mic to an open app* | Gives any windowed app (Discord, a browser, …) its own mic. Same as *Volume mixer → app → Input device* in Windows 11. |
| **Tüm uygulama atamalarını sıfırla** – *Reset all app assignments* | Same as the "Reset" button in the Windows volume mixer. Asks for confirmation first. |
| **Windows açılışında başlat** – *Start with Windows* | Starts the app automatically when you sign in to Windows. One click to turn on or off. |
| **Windows ses ayarlarını aç** – *Open Windows sound settings* | Opens the Recording tab of the classic Sound dialog. |
| **Çıkış** – *Exit* | Closes the app. |

## Install

1. Download `MikrofonSecici.exe` from the [Releases](../../releases) page and put it in a permanent folder.
2. Double-click to run. The icon (a white mic on a blue circle) appears next to the clock; if you don't see it, check the `^` overflow arrow.
3. To start it with Windows, click the icon and tick **Windows açılışında başlat** (*Start with Windows*). Click it again to turn it off.

   It uses your user's `Run` registry entry, so no admin rights are needed. From a script: `MikrofonSecici.exe --baslangic ac` (on) or `--baslangic kapat` (off).

## Performance

It is very light. Measured on a 20-core laptop while idle in the tray:

- **CPU:** well under 0.01% of the machine (about 125 ms of CPU time over 140 seconds).
- **Memory:** about 26 MB private (most of it is the .NET runtime), stable over time.
- **Handles:** stable (~318); Windows audio and process objects are released right after use.
- It checks the audio state every 3 seconds; it does not listen to the microphone or process audio.

## Build from source

Nothing to install. The .NET Framework compiler that ships with Windows is enough:

```
derle.cmd
```

## Known limitations

- Per-app mic assignment uses an undocumented Windows interface (the same one EarTrumpet uses). It needs Windows 10 21H2 or later and could break with a future Windows update.
- Windows refuses to remove a single app's assignment; only resetting all of them at once works.
- Some games and apps pick the mic only at startup, so they may need a restart after a change.
- The app only changes Windows audio settings; it never touches a game's memory or files.

Settings are stored in `ayarlar.txt` next to the exe.

## License

MIT. See [LICENSE](LICENSE).
