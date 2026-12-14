# Contributing to Gemini Floating Ball

Thank you for testing and helping improve Gemini Floating Ball! Because this project compiles natively with the built-in Windows `.NET Framework 4.x` compiler (`csc.exe`), anyone on Windows 10 or Windows 11 can build and test changes in seconds without installing Visual Studio.

## Local Build & Self-Test

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\dist\GeminiFloatingBall.exe --selftest
```

## Opening Visual Previews

You can verify UI changes offscreen without touching desktop state:

```powershell
.\dist\GeminiFloatingBall.exe --render-ui-preview=menu_test.png
.\dist\GeminiFloatingBall.exe --render-themes-preview=themes_test.png
.\dist\GeminiFloatingBall.exe --render-captions-preview=captions_test.png
.\dist\GeminiFloatingBall.exe --render-dashboard-preview=dashboard_test.png
.\dist\SelectionHelper\SelectionHelper.exe --render-ui-preview=selection_test.png
```

## Pull Request Guidelines

- Keep zero third-party `.NET` runtime dependencies unless strictly justified.
- Never commit personal keys, `config.ini`, `usage-stats.json`, `selection-history.json`, or `dist/`.
- Verify `--selftest` passes (`exit code 0`) before submitting.
