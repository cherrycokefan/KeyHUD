# Key HUD

[![Download on itch.io](https://img.shields.io/badge/Download%20on-itch.io-FA5C5C?style=flat-square&logo=itch.io&logoColor=white)](https://cherrycokefan.itch.io/key-hud)
[![Support on Ko-fi](https://img.shields.io/badge/Support%20on-Ko--fi-E11D48?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/cherrycokefan)
[![License: MIT](https://img.shields.io/badge/License-MIT-38BDF8?style=flat-square)](LICENSE)

A lightweight, **100% standalone** transparent Windows soundboard & live keybind HUD built for VRChat, Discord, and desktop gaming — compiled to a single **~460 KB** native `.exe` with zero external runtimes, zero Electron bloat, and zero `ffmpeg` required.

![Key HUD Preview](docs/preview.png)

---

## Highlights

- **100% Standalone Native Audio Engine** — Decodes `.mp3`, `.wav`, `.m4a`, `.aac`, `.wma`, and `.flac` using built-in Windows **MediaFoundation** and streams simultaneously via dual **WASAPI** to your **Headphones** + **Virtual Mic** (`VB-Cable` auto-detected), with built-in **Auto-Level Quiet Clips** (active-RMS boost + smooth soft-limiter) and up to **200% Mic Boost** so soft clips cut cleanly through Discord/VRChat noise gates without crackling.
- **Single-Sound Mode + Live Visual Feedback** — Plays one sound at a time (no overlap), lights up the active tile with a real-time progress bar, pulses the top-left status dot live with PCM audio peaks, and supports **press same key again to stop**.
- **Conflict-Free Auto-Binding** — Pulls new clips via drag-and-drop or the purple `⬇` button and assigns legible `Ctrl` / `Shift` macros after checking your board, OBS configs, and live Windows `RegisterHotKey` (falling back to `Alt` only once `Ctrl` & `Shift` keys are exhausted).
- **Compact Live Mini Keyboard** — Shows real-time key presses (clean outer-border-only highlight) and highlights any hovered bind's exact key combo in a matching keyboard shade, with a header toggle (`⌨`) that auto-shrinks the window and remembers its state across sessions.
- **Ghost / Game Lock (`Ctrl + Alt + L`)** — Turns the HUD completely click-through so you can play games right underneath it (with an option in `ReadMe.MD` to auto-hide the button until locked), plus built-in **Pin Always on Top (`📌`)** and global **Show / Hide (`Ctrl + Alt + H`)**.
- **Click Mode, 3D Physical Keycaps, Compact Flip Chips & Right-Click Controls** — Enable `Click` to double-click tiles live, toggle **Physical Keycaps Mode** in `ReadMe.MD` to turn every tile into a sculpted 3D square mechanical key (ALL CAPS, macro printed on the sloped top bezel, physical press-down & RGB glow when playing), switch on **Compact Flip Chips** for slim `[key + icon]` micro-chips that flip to the sound name on hover/play, or right-click any tile for:
  - **Local Ear-Check** *(private headphones-only preview — never sent to your mic)*
  - **Change Keybind** *(live key capture with free macro suggestions)*
  - **Clip Volume** (`25%` – `150%`)
  - **Category** *(move to any category, create a new one, or pick **No Category (Top List)** to display headerless at the top)*
  - **Rename Label**, **Re-roll Random Icon**, **Upload / Pick Custom Icon** *(bit-exact `≤14×14` pixel icons or automatic `14×14` fit)*, and **Remove**
  - Conditional **Save** button with an unsaved-changes prompt on exit
- **Single-Box Cyber + DOS Startup & Post-Load Scatter FX** — Opens inside one seamless rounded window with a Cyber boot console, streaming black & blue block bar, low-tech `C:\KEYHUD>` DOS progress bar, and a 3-second diagonal cool-color flicker & scatter reveal behind the HUD.
- **Themes, 4 Macro Profiles, Chinese (`中`) & German (`DE`) Modes, Transparency & Secrets** — Includes 4 built-in themes (**Cyber**, **Japan**, **Emerald**, **Amber**), **4 independent Macro Profiles (`1`–`4`)** inside `ReadMe.MD` (swap entire boards/keybinds without wiping your main setup — plus right-click copy/clear per slot!), **1-click Full Simplified Chinese (`中`) & Full German (`DE`) Modes** at the top of `ReadMe.MD` (live-translates the entire HUD, menus, Audio Setup helper, hover key names, Chinese IME capture, and switches the mini keyboard to Chinese legends or an authentic German **QWERTZ** layout with `Y`/`Z`, `Ä`/`Ö`/`Ü`/`ß`, `STRG`, `UMSCH`, `AGR` & 24-hour clock!), 14-step snapped tile font scaling (`Left Ctrl + Mouse Wheel`), smooth transparency slider, `.zip` profile backup/restore (backs up all 4 profiles), multi-app migration (**Soundux**, **Soundpad `.spl`**, **EXP Soundboard `.json`**), and a few hidden Easter eggs tucked inside the HUD and `ReadMe.MD`.

---

## Quick Start (Download)

1. Download **`KeyHUD`** from **[itch.io](https://cherrycokefan.itch.io/key-hud)** *(Pay What You Want — free or optional tip!)* or grab **`KeyHUD-v1.0.0-win-x64.zip`** from the [GitHub Releases](../../releases) page, and extract the folder anywhere (e.g., `Desktop\KeyHUD`).
2. Run **`KeyHUD.exe`**.
   > **Windows SmartScreen / Antivirus note:** Because the executable is unsigned and uses Windows' global hotkey hook (`SetWindowsHookEx`) so macros work inside fullscreen games, SmartScreen or heuristic antivirus shields (like Bitdefender Advanced Threat Defense) may show a false positive on first run. Click **More info → Run anyway** (or add an exception), or inspect & compile directly from the clean C# source below in 1 second via `.\build.ps1`.
3. **Drag & drop** `.mp3` / `.wav` / `.m4a` / `.flac` clips straight onto the window — Key HUD auto-assigns conflict-free macros and icons immediately.

### Routing Into VRChat / Discord
> **Broadcasting into VRChat / Discord (30-Second Setup):** Click the **top-left status dot** inside Key HUD for the built-in 3-step **Virtual Mic Setup Helper** — includes a 1-click link to free **VB-CABLE** ([vb-audio.com/Cable](https://vb-audio.com/Cable/)), **Auto-Detect Cable** (no restart needed), and a **Windows Mic Settings** shortcut to keep your real voice + soundboard playing together!

1. **Install Virtual Cable (Free):** Click **`Get VB-CABLE (Free)`** inside Key HUD's Audio Settings (or download directly from [vb-audio.com/Cable](https://vb-audio.com/Cable/)), unzip it, right-click **`VBCABLE_Setup_x64.exe`**, and choose **Run as Administrator → Install Driver**. *(Already use Voicemeeter? Key HUD auto-detects `Voicemeeter Input` too.)*
2. **Connect in One Click:** Back in Key HUD's Audio Settings, click **`Auto-Detect Cable`** — it immediately hooks into **`CABLE Input`** and turns the top-left status dot **Green** (no app restart needed).
3. **Keep Your Real Voice + Soundboard Together:** Click **`Windows Mic Settings`** inside Key HUD's Audio Settings → double-click your real microphone → **Listen** tab → check **"Listen to this device"** → pick **`CABLE Input`** → **Apply**. Then select **`CABLE Output`** as your microphone in **VRChat / Discord**. Both your real voice and soundboard clips now play together cleanly!

---

## Controls & Shortcuts

| Shortcut / Control | Action |
| :--- | :--- |
| **`Ctrl + Alt + H`** | Show / Hide HUD globally |
| **`Ctrl + Alt + L`** | Toggle Ghost / Game Lock (click-through mode) |
| **`Shift + Backspace`** | Stop playing sound immediately |
| **`Left Ctrl + Mouse Wheel`** | Resize sound tile text (disengages after releasing LCtrl & 1.5s wheel idle) |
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
├── KeyHUD.ico          # Application & tray icon
└── icons/              # Crisp 14×14 sound icons + 112-icon randomized AI pack (152 total)
```

---

## Support Key HUD

Key HUD is **100% free & open-source**. If it saved you a headache or made your VRChat / Discord sessions more fun, you can buy me a cherry coke (or coffee!) on Ko-fi:

[![Support on Ko-fi](https://img.shields.io/badge/Support%20on-Ko--fi-E11D48?style=for-the-badge&logo=ko-fi&logoColor=white)](https://ko-fi.com/cherrycokefan)

---

## License

Released under the [MIT License](LICENSE).
