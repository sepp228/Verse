<div align="center">
  <img src="assets/brand.png" width="88" alt="Verse logo">
  <h1>Verse · Beta</h1>
  <p><strong>Sing along right on your Windows 11 desktop.</strong></p>
  <p><a href="https://github.com/sepp228/Verse/releases/download/v0.1.0-beta.3/Verse-v0.1.0-beta.3-win-x64.zip"><strong>Download Beta 3 for Windows 11 x64 ↓</strong></a> &nbsp; · &nbsp; <a href="https://github.com/sepp228/Verse/releases">All releases</a></p>
</div>

Play a song on YouTube and press **Win + D**. Follow the highlighted lyrics, watch the album art spin on a vinyl record, and skip tracks without going back to your browser.

**New in Beta 3 · 15 languages** — Choose **Settings → Clock → Language** to switch the date, settings, and tray menu together. Verse remembers your choice.

> **Verse is still in beta.** On tracks with long intros, the first lines may appear after the vocals begin. Lyrics are unavailable for some songs.

![Verse desktop preview with an English clock, vinyl player and synchronized lyrics](assets/desktop.png)

*Preview with a sample track and illustrative wallpaper. Verse keeps your own wallpaper.*

## Get started

1. Extract the entire ZIP to a folder you can write to.
2. Run **Verse.exe** with **VerseData** next to it. No installation or build is required.
3. Click the Verse icon in the system tray. To change the default Russian interface to English, open the first tab and pick **English** from the bottom dropdown.
4. Drag each widget in the preview to move it. Adjust its width, height, and visibility independently. Changes save automatically.

![Clock settings with English selected in the language menu](assets/settings.png)

## Make it yours

- **Clock** — Pick a color that suits your wallpaper and choose the language for the weekday and month.
- **Player** — Pause, seek, or switch tracks using the translucent vinyl player. Available controls depend on your media player.
- **Lyrics** — Lines scroll smoothly as the song plays. A music note marks instrumental breaks.

Verse uses the active Windows media session. For YouTube, use a browser that shares track information, playback position, and controls with Windows.

### Fine-tune the lyrics

Right-click the Verse tray icon as a line begins. Choose **Sync by line** and select the line you just heard. If the timing gradually drifts, repeat near the end of the song.

Use **Choose lyrics…** to import a UTF-8 LRC or TXT file. Timing is approximate without timestamps.

<details>
<summary>View lyrics settings with optional vocal detection enabled</summary>

![Lyrics settings showing the width, height and vocal detection controls](assets/lyrics.png)

</details>

## Privacy and audio

Verse sends the title and artist from your media session to [LRCLIB](https://lrclib.net/) and, if needed, [lyrics.ovh](https://github.com/NTag/lyrics.ovh). Titles can include video names. Verse stores settings, timing corrections, and imported lyrics beside the executable.

**Vocal detection is off by default.** If you enable it in **Lyrics**, Verse may analyze audio from your output device through WASAPI at the start of a track. This can include other apps. Processing stays on your PC. Verse does not use your microphone, save audio to disk, or upload audio. Detection can be inaccurate.

## Build from source

On Windows 11 x64 with .NET Framework 4.8, open 64-bit PowerShell in the project folder and run

```powershell
.\build.ps1
.\bin\Verse.exe
```

The script uses the system C# compiler and copies the local model to `bin/VerseData`. Copy the entire `bin` folder to move the app. Exit Verse from the tray before rebuilding.

| Files in `src/` | Purpose |
| --- | --- |
| Combined.cs | Startup, desktop integration, media sessions, and lyric rendering |
| Clock.cs, Player.cs, Panel.cs | Widgets and settings |
| LyricsSearch.cs, Tracks.cs, CueSheet.cs | Track matching, LRC parsing, and timing |
| VerseLoopback.cs, Onset.cs, Engine.cs | Local audio analysis and Windows ML |

## Licenses

Verse source code uses the [MIT license](LICENSE). The [ONNX version of Google YAMNet](https://huggingface.co/audiomagic/yamnet-onnx) uses [Apache 2.0](VerseData/LICENSE.txt). See the [model and conversion notes](VerseData/YAMNet.md). Verse does not ship a lyrics catalog.
