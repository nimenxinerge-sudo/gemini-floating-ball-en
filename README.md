# Gemini Floating Ball

> 中文版：[gemini-floating-ball](https://github.com/nimenxinerge-sudo/gemini-floating-ball)

A zero-dependency Windows desktop AI widget featuring a **4-layer 3D crystal orb**, **system-wide silent text-selection assistant**, **multi-provider LLM routing**, **8-language translation & live system-audio captions**, and an integrated **Workspace Hub** for token analytics, history, custom prompts, and live visual theming.

> **Pure Windows Native (.NET Framework 4.x)** — Builds in 2 seconds with built-in `csc.exe`. No Visual Studio, Electron, or heavy runtime installers required.

---

## Screenshots

| Selection Bar & Result Card | Workspace Hub (Token Usage, History, Prompts & Style) |
|---|---|
| ![Selection Toolbar and Result](docs/screenshots/selection.png) | ![Workspace Hub Dashboard](docs/screenshots/dashboard.png) |

| Live Captions & Multi-Provider Settings | 4 Live Visual Themes |
|---|---|
| ![Live Captions and API Settings](docs/screenshots/captions.png) | ![4 Built-in Visual Themes](docs/screenshots/themes.png) |

<details>
<summary>Inspect Context Menu Preview</summary>

![Context Menu](docs/screenshots/menu.png)

</details>

---

## Key Features

### 1. Customizable 3D Neon-Crystal Orb & Edge Auto-Hide
- **4-Layer 3D Orbit Animation**: Frameless transparent star with zero idle CPU/GPU loop overhead. Hover scales to 105%, press dips to 95%, and left-click fires a 360-degree rainbow light trail along a `-24°` tilted orbit while toggling your Gemini desktop mini-window.
- **Magnetic Docked Base**: Right-clicking drops the ring smoothly into a glowing levitation dock beneath the star; clicking outside anywhere, dragging out, or pressing `Esc` immediately dismisses the menu.
- **4 Live Visual Themes**: Switch anytime between **Rainbow Neon**, **Glacier Blue**, **Obsidian Minimal**, and **Frosted Light** — synced instantaneously across the context menu, selection bar, result cards, captions, and dashboard.
- **Size, Idle Opacity & Edge Snap**: Choose **Small (56px)**, **Medium (68px)**, or **Large (82px)** orb sizes, **60% / 80% / 100%** idle transparency, and optional **Screen-Edge Auto-Hide** (snaps to screen edge and peeks out smoothly on hover).

### 2. Multi-Provider Selection AI & 8 Target Languages
- **Multi-Provider Support**: Connect **Google Gemini** natively, or switch with one click to any **OpenAI-compatible `/chat/completions` endpoint** (**OpenAI**, **OpenRouter**, **DeepSeek**, **Ollama localhost**, or custom `Base URL` + custom `Model`).
- **Silent Background Helper**: Runs with zero taskbar clutter or intrusive tray popups and closes cleanly in lockstep with the floating orb via a Win32 Job Object (`JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE`).
- **8 Built-in Target Languages**: Switch default output between **English (`EN`)**, **Spanish (`ES`)**, **French (`FR`)**, **German (`DE`)**, **Japanese (`JA`)**, **Korean (`KO`)**, **Simplified Chinese (`ZH`)**, and **Portuguese (`PT`)**.
- **Built-in + Custom Prompts**: Highlight text anywhere to trigger **Translate**, **Explain**, **Summarize**, **Polish**, **Ask Gemini**, plus up to **2 user-defined shortcut buttons** (pre-loaded with **Grammar**).

### 3. Live System Audio Bilingual Captions
- Captures desktop playback audio via **Windows WASAPI Loopback**, resamples to 16 kHz PCM, and streams to Google's `models/gemini-4-live-translate` WebSocket endpoint.
- Displays color-accented source and translated cards, source visibility toggle, `S / M / L` typography scaling, and an expandable caption transcript history window.

### 4. Workspace Hub Dashboard
Open **Dashboard (Usage / Style)** from the right-click menu to access four integrated tools:
- **Token Usage**: Daily KPI cards (`Today Calls`, `Prompt Tokens`, `Output Tokens`, `Total Tokens`), a 7-day bar chart, and action/model distribution stats stored locally in `usage-stats.json`.
- **History**: Searchable list of your last 100 selection results with one-click copy (`selection-history.json`).
- **Custom Prompts**: Edit labels, instructions, and toggles for custom selection bar buttons (`custom-prompts.json`).
- **Appearance**: Live controls for Theme, Orb Size, Idle Transparency, and Edge Auto-Hide.

---

## Requirements

- **OS**: Windows 10 or Windows 11 (`.NET Framework 4.x` is already pre-installed).
- **API Key**: Required for remote API providers (encrypted locally via Windows DPAPI). Local **Ollama** (`http://localhost:11434/v1`) works with no key required.
- **Node.js 22+** *(optional)*: Only needed if you use **Live Bilingual Captions** (built-in `WebSocket` support). Text selection AI uses native HTTPS directly without Node.js.
- **Official Gemini Desktop App** *(optional)*: Used for left-click window toggle, **Ask Gemini** paste-in, and `--follow-gemini` lifecycle sync.

---

## Quick Start

### 1. Build from Source (No Visual Studio Needed)

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Compiled binaries (`dist\GeminiFloatingBall.exe` and `dist\SelectionHelper\SelectionHelper.exe`) and runtime scripts are generated inside `dist\`.

### 2. Configure Provider, Model & API Key

1. Run `dist\GeminiFloatingBall.exe` (or `dist\LaunchSilent.vbs`).
2. Right-click the orb and select **API, Model & Language**.
3. Pick a provider preset (**Gemini**, **OpenAI**, **OpenRouter**, **DeepSeek**, or **Ollama**), adjust the Base URL or Model if needed, enter your API key (stored encrypted per Windows user via DPAPI), select your default target language (`EN` .. `PT`), and click **Save Settings**.

### 3. Optional CLI & Startup Sync

```powershell
# Sync orb open/exit with the official Gemini desktop app (persists when minimized to tray)
.\dist\GeminiFloatingBall.exe --follow-gemini

# Open Dashboard or Live Captions directly
.\dist\GeminiFloatingBall.exe --dashboard
.\dist\GeminiFloatingBall.exe --captions

# Install or remove Windows Startup sync shortcut
powershell -ExecutionPolicy Bypass -File .\scripts\InstallStartupSync.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\InstallStartupSync.ps1 -Uninstall
```

---

## Repository Structure

```text
├── src/
│   ├── Core/
│   │   └── AppConfig.cs                # Shared INI config, custom prompts, history & usage reader
│   ├── GeminiFloatingBall.cs           # 3D crystal orb, animations, edge-hide, 4-theme menu & watcher
│   └── SelectionHelper/
│       ├── SelectionHelper.cs          # UIAutomation selection capture, Gemini & OpenAI API clients
│       ├── LiveCaptions.cs             # Theme glass painter, WASAPI captions & provider settings dialog
│       ├── InsightsDashboard.cs        # 4-tab Hub (Token Usage, History, Custom Prompts, Appearance)
│       └── LiveCaptionsWorker.cjs      # Node.js WebSocket client for Gemini Live Translate
├── assets/
│   └── gemini_star_body.png            # 3D crystal star artwork embedded during build
├── docs/screenshots/                   # Rendered UI previews
├── scripts/
│   ├── LaunchSilent.vbs                # Windowless launcher
│   └── InstallStartupSync.ps1          # Startup shortcut installer / uninstaller
├── build.ps1                           # Zero-dependency .NET 4.x build script
├── config.example.json                 # Schema reference (no real keys)
├── CONTRIBUTING.md                     # Build, preview rendering & PR guide
├── .gitignore                          # Ignores dist/, keys, local configs, logs & stats
└── LICENSE                             # MIT License
```

---

## Privacy & Security

- This repository contains **zero** hardcoded keys, user credentials, or personal paths.
- Saved API keys are encrypted locally for the current Windows user via **DPAPI** (`%LOCALAPPDATA%\GeminiFloatingBallEn\captions-key.dat`).
- All runtime files (`config.ini`, `usage-stats.json`, `selection-history.json`, `custom-prompts.json`, `*.exe`, `*.dat`) are excluded in `.gitignore`.

---

## Feedback Welcome

Testing on different Windows DPI settings, monitors, or OpenAI-compatible endpoints? Please open an issue with your feedback or feature requests via [GitHub Issues](.github/ISSUE_TEMPLATE/feature_request.md)!

## License

Released under the [MIT License](LICENSE).

