# Quota Mini 0.3.0-beta.4 · Windows x64 预发布版

在托盘 Q 中自由组合 Work / Codex、Gemini 应用、AG · Gemini 和 AG · Claude/GPT。右键切换横竖排，左键展开查看周额度。紧凑方块只显示 5 小时剩余量，缺失时显示横线。窗口显示时每分钟后台查询，隐藏后暂停新查询。

![紧凑方块](small.png)

![展开窗口](large.png)

两图均为模拟数据。Beta 4 新增 AG 安装与登录引导。勾选任一 AG 项时若缺少 CLI，可前往 Google 官方安装页、查看教程或重新检测。托盘 Q 中也可随时打开引导。详见 [安装步骤](../README.md#ag-安装与登录)。

## 安装与更新

1. 下载 QuotaMini-0.3.0-beta.4-Windows-x64.zip，对照发布页 SHA-256。解压后用 PowerShell 运行 `Get-FileHash .\*.exe`，对照 SHA256SUMS.txt。安装包未签名，SmartScreen 可能警告。来源或校验有疑问时请停止安装。
2. 已安装 Beta 的用户先在托盘退出并关闭专用浏览器，再运行 QuotaMini-0.3.0-beta.4-win-x64.exe 覆盖安装。独立版无需 ChatGPT 插件，旧插件请查看 [v0.2.5](https://github.com/SouthernAlley/-quota-mini/releases/tag/v0.2.5)。
3. 初装默认全部关闭。Windows 10/11 x64 需 .NET Framework 4.8 和 Windows PowerShell 5.1。内置 Node.js 和 Playwright Core。Codex 和 AG 需分别安装并登录对应 CLI。Gemini 应用需 Chrome 或 Edge。

Gemini 应用通过专用浏览器登录，在内存中使用会话 Cookie 独立查询 Google 非公开接口。接口可能变动。请勿分享浏览器资料。卸载前从托盘注销并在 Google 页面确认，再退出小窗。通过压缩包内卸载入口或 Windows 设置卸载，偏好和专用登录资料会保留。详见[隐私与清理](../PRIVACY.md)。

一位朋友确认 Beta 2 在另一台电脑可用，浏览器类型、两个菜单入口及持续时间未逐项记录。Beta 4 尚未跨机确认。真实账号逐项接入、仅 Edge 登录、长时刷新、混合 DPI 多屏、登录过期恢复及不同代理环境仍待验证。
