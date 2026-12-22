# Quota Mini 0.3.0-beta.4

An unofficial always-on-top quota widget for Windows x64. The app UI is in Simplified Chinese. Read [Privacy](PRIVACY.md) before connecting accounts.

Combine any of the four services. Gemini Apps uses a dedicated background session, separate from AG Gemini. You can close the usage page after signing in.

![Compact view with simulated data](docs/small.png)

![Expanded view with simulated data](docs/large.png)

Both examples use simulated data. Extract the Windows x64 Beta 4 ZIP from [Releases](https://github.com/SouthernAlley/-quota-mini/releases). The [v0.2.5 ChatGPT plugin](https://github.com/SouthernAlley/-quota-mini/releases/tag/v0.2.5) has its own installation process. Windows 10/11 x64 requires .NET Framework 4.8 and Windows PowerShell 5.1. SmartScreen may warn about an unknown publisher.

Run the unsigned installer after checking its SHA-256. Node and Playwright Core are included. Open the mint Q tray icon and choose services. All start disabled. Sign in separately to Codex or Google Antigravity CLI. AG requires %LOCALAPPDATA%\agy\bin\agy.exe. For Gemini Apps install Chrome or Edge, choose Gemini 账号管理 → 登录 / 更换账号, sign in on Google and close that window.

Left-click to expand, right-click a compact tile to change orientation and scroll to resize. Compact tiles show five-hour remaining quota. Expand for weekly values. A dash means unavailable. The app refreshes every minute while visible. Use 退出小窗 to quit before upgrading or uninstalling through Windows Settings. Older versions and profiles stay separate. Sign out of Gemini and verify sign-out first. Uninstall retains preferences and the dedicated browser profile. See [Privacy](PRIVACY.md) for removal.

One friend reported Beta 2 working on another PC without specifying the browser, menu actions or duration. Beta 4 still needs cross-PC testing. Edge-only login, mixed-DPI displays, long sessions, expired sessions and proxy variations remain unverified.


## Antigravity CLI

Open AG 安装与登录 from the tray or select an AG service. Follow [Google’s Windows PowerShell instructions](https://antigravity.google/docs/getting-started/?tab=cli). In a new PowerShell session run `agy --version`, then `agy login` and `agy usage --json`. Keep the output private. Click 重新检测 to check for the executable at the default path. A successful file check enables any pending selection. It does not verify sign-in.
