# Quota Mini 0.3.0-beta.4

[English](README.en.md) · [隐私与登录](PRIVACY.md)

Windows x64 桌面额度小窗。无需安装 ChatGPT 插件。支持 Codex、Gemini 应用以及 Antigravity 的 Gemini 和 Claude/GPT 两组额度。只显示服务实际返回的 5 小时与每周窗口。

四项可自由组合。紧凑方块可横排或竖排，展开后对照每周额度。Gemini 应用通过独立会话在后台查询，无需让日常浏览器停在用量页。AG 的 Gemini 与 Gemini 应用分别计量。

![紧凑方块，模拟数据](docs/small.png)

![展开窗口，模拟数据](docs/large.png)

两图均为模拟数据。请从 [Releases](https://github.com/SouthernAlley/-quota-mini/releases) 选择 **0.3.0-beta.4** 的 Windows x64 ZIP，解压后运行 QuotaMini-0.3.0-beta.4-win-x64.exe。旧 ChatGPT 插件使用 [v0.2.5](https://github.com/SouthernAlley/-quota-mini/releases/tag/v0.2.5) 的安装说明。

## 首次使用

运行安装包，安装到当前 Windows 账户。使用托盘里薄荷绿 Q 图标勾选想查看的项目。首次启动默认不查询。再次启动会唤出已有实例。界面目前为简体中文。

| 项目 | 准备工作 |
|---|---|
| Work / Codex | 安装并登录 Codex，需能找到 OpenAI 本机安装下的 codex.exe 或 PATH 中的 codex.exe。此处显示 Codex 额度，不代表所有 ChatGPT 模型。 |
| Gemini 应用 | 优先使用 Chrome，也支持 Edge。已有专用配置时继续使用原浏览器。阅读 PRIVACY.md 后，从托盘的「Gemini 账号管理」登录。看到用量后关闭专用窗口并勾选 Gemini。 |
| AG 两组 | 另行安装并登录 Google Antigravity CLI，当前读取 %LOCALAPPDATA%\agy\bin\agy.exe。运行 agy usage --json 应能看到额度。不会自动下载或更新这个组件。 |

## AG 安装与登录

仅 AG 两项需要 Google Antigravity CLI。勾选时若找不到 agy.exe，会打开引导。也可从托盘 Q → AG 安装与登录随时查看。

1. 打开 [Google 官方安装页](https://antigravity.google/docs/getting-started/?tab=cli)，选择 CLI 下的 Windows (PowerShell)，按官网步骤安装。小窗不会代为执行安装脚本。
2. 重新打开 PowerShell，运行 `agy --version` 检查版本，再运行 `agy login`，在 Google 页面完成登录。
3. 运行 `agy usage --json` 在本机确认有额度数据，请勿分享原始输出。回到小窗点「重新检测」。从勾选进入时，找到文件后会启用刚才选择的项目。取消不会新增项目。
4. 检测仅检查 `%LOCALAPPDATA%\agy\bin\agy.exe` 是否存在，登录和额度以实际查询为准。找不到命令时请重新打开终端并核对安装位置。若已安装但无数据，检查账号和网络。

## 使用

左键展开，点击行查看重置时间。减号缩成方块，右键方块切换排列，滚轮缩放，拖动可贴边。小方块只显示 5 小时剩余量。低于 40% 显示橙色，低于 15% 显示红色。缺失或过期时显示「—」。展开卡片的过期读数会变暗。每分钟查询选中项目，右上角可手动刷新。隐藏后暂停发起新查询。关闭按钮隐藏，完全退出请用托盘菜单。

## 更新与卸载

先从托盘退出，再运行新版安装包。0.2.5 插件、0.3 本地版和 Beta 的设置互相独立，不自动迁移账号。双击试用包中的「卸载 Quota Mini Beta.exe」，或通过 Windows 已安装的应用卸载 Quota Mini Beta。卸载前请先退出 Gemini 登录。卸载保留登录资料和偏好，清理方法见 PRIVACY.md。

## 试用范围

面向 Windows 10/11 x64，需 .NET Framework 4.8 及 Windows PowerShell 5.1。内含 Node.js 24.24.0 和 Playwright Core 1.62.1。主程序采用 MIT 许可证，依赖的许可证分别在 runtime/LICENSE 和 node_modules/playwright-core 下。安装包未签名，请核对 SHA-256。Windows SmartScreen 可能提示未知发布者，来源或校验有疑问时请停止安装。

一位朋友确认 Beta 2 在另一台电脑可用，未记录浏览器、两个菜单入口的逐项结果或运行时长。Beta 3 和 Beta 4 尚待跨机复测。仅 Edge 登录、长期运行、混合 DPI 多屏、会话过期恢复和不同代理环境仍待验证。非官方项目，与各服务商无隶属关系。


[版本说明](docs/RELEASE.md) · [构建与测试](docs/BUILD.md)
