# Key HUD

A lightweight, **100% standalone** transparent Windows soundboard & live keybind HUD built for VRChat, Discord, and desktop gaming — compiled to a single **~240 KB** native `.exe` with zero external runtimes, zero Electron bloat, and zero `ffmpeg` required.

![Key HUD Preview](docs/preview.png)

---

## Highlights

- **100% Standalone Native Audio Engine** — Decodes `.mp3`, `.wav`, `.m4a`, `.aac`, `.wma`, and `.flac` using built-in Windows **MediaFoundation** and streams simultaneously via dual **WASAPI** to your **Headphones** + **Virtual Mic** (`VB-Cable` auto-detected).
- **Single-Sound Mode + Live Visual Feedback** — Plays one sound at a time (no overlap), lights up the active tile with a real-time progress bar, pulses the top-left status dot live with PCM audio peaks, and supports **press same key again to stop**.
- **Conflict-Free Auto-Binding** — Pulls new clips via drag-and-drop or the purple `⬇` button and assigns legible `Ctrl` / `Shift` macros after checking your board, OBS configs, and live Windows `RegisterHotKey` (falling back to `Alt` only once `Ctrl` & `Shift` keys are exhausted).
- **Compact Live Mini Keyboard** — Shows real-time key presses (clean outer-border-only highlight) and bound key indicators, with a header toggle (`⌨`) that auto-shrinks the window and remembers its state across sessions.
- **Ghost / Game Lock (`Ctrl + Alt + L`)** — Turns the HUD completely click-through so you can play games right underneath it, plus built-in **Pin Always on Top (`📌`)** and global **Show / Hide (`Ctrl + Alt + H`)**.
- **Click Mode & Right-Click Tile Controls** — Enable `Click` to double-click tiles live, or right-click any tile for:
  - **Local Ear-Check** *(private headphones-only preview — never sent to your mic)*
  - **Change Keybind** *(live key capture with free macro suggestions)*
  - **Clip Volume** (`25%` – `150%`)
  - **Rename Label**, **Re-roll Random Icon**, **Upload / Pick Custom Icon** *(bit-exact `≤14×14` pixel icons or automatic `14×14` fit)*, and **Remove**
  - Conditional **Save** button with an unsaved-changes prompt on exit
- **Themes, Transparency & Secrets** — Includes 4 built-in themes (**Cyber**, **Japan**, **Emerald**, **Amber**), 14-step snapped tile font scaling, smooth transparency slider, `.zip` profile backup/restore, multi-app migration (**Soundux**, **Soundpad `.spl`**, **EXP Soundboard `.json`**), and a few hidden Easter eggs tucked inside the HUD and `ReadMe.MD`.

---

## Quick Start (Download Release)

1. Download **`KeyHUD-v1.0.0-win-x64.zip`** from the [Releases](../../releases) page and extract the folder anywhere (e.g., `Desktop\KeyHUD`).
2. Run **`SounduxKeyHUD.exe`**.
   > **Windows SmartScreen note:** Because the executable is not signed with a paid commercial certificate, Windows may show *"Windows protected your PC"* on first run. Click **More info → Run anyway** (or build directly from the C# source below in 1 second).
3. **Drag & drop** `.mp3` / `.wav` / `.m4a` / `.flac` clips straight onto the window — Key HUD auto-assigns conflict-free macros and icons immediately.

### Routing Into VRChat / Discord (Optional)
1. Install [VB-Audio Virtual Cable](https://vb-audio.com/Cable/) (free).
2. Click the **top-left status dot** (or dark-purple **`☰` → Audio Settings...**) — Key HUD auto-detects **`CABLE Input`** as your Virtual Mic output and lets you adjust **Local (Headphones)** vs **Mic (Broadcast)** volumes separately.
3. In VRChat or Discord, choose **`CABLE Output`** as your input microphone (or route through your preferred virtual mixer).

---

## Controls & Shortcuts

| Shortcut / Control | Action |
| :--- | :--- |
| **`Ctrl + Alt + H`** | Show / Hide HUD globally |
| **`Ctrl + Alt + L`** | Toggle Ghost / Game Lock (click-through mode) |
| **`Shift + Backspace`** | Stop playing sound immediately |
| **Top-left status dot** | Open Audio Routing & Volume Settings *(Green = Dual Stream Ready, Amber = Headphones Only)* |
| **Bright Purple `⬇`** | Pull & auto-bind new clips from Downloads (past 72h, ≤15 MB), assigned folder, and Sounds |
| **Dark Purple `☰`** | Audio Settings, Import from Soundux, Backup / Restore `.zip`, Custom Icons folder, Center Window |
| **`ReadMe.MD`** | Built-in quick guide inside the app *(+ a couple of hidden goodies at the bottom)* |

---

## Build From Source

No Visual Studio, NuGet packages, or external SDKs required — builds directly using Windows' built-in `.NET Framework 4.x` C# compiler (`csc.exe`):

```powershell
.\build.ps1
```

### Project Structure

```text
KeyHUD/
├── Program.cs          # WPF transparent HUD, mini keyboard, themes, dialogs, global keyboard hook
├── AudioEngine.cs      # Native Windows MediaFoundation decoder + dual WASAPI render engine
├── SoundLibrary.cs     # Portable soundboard.json storage, conflict-free macro pool, multi-app importers
├── build.ps1           # Zero-dependency single-command build script (csc.exe)
├── SounduxKeyHUD.ico   # Application & tray icon
└── icons/              # Crisp 14×14 sound icons + 64-icon randomized pack
```

---

## License

Released under the [MIT License](LICENSE).
