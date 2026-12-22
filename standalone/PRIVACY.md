# 隐私与登录 / Privacy

首次安装不查询任何账户。勾选服务后，本程序读取对应额度、周期和重置时间。未配置开发者数据接收服务。Codex 和 Antigravity 的查询由各自 CLI 执行，CLI 自行管理登录和网络请求。应用不发送聊天提示词。窗口偏好保存在 %LOCALAPPDATA%\QuotaMiniBeta\window.json。

Gemini 为实验功能。登录使用独立浏览器配置 %LOCALAPPDATA%\QuotaMiniBeta\GeminiChrome 或 %LOCALAPPDATA%\QuotaMiniBeta\GeminiEdge。请只在 Google 官方页面登录。此目录含登录状态，切勿上传、共享或附在故障报告中。使用 Gemini 时，程序将专用浏览器中匹配用量请求的会话 Cookie 加载到内存，查询 gemini.google.com 的非公开网页接口，不另存 Cookie 文件。此类凭据具有账号访问能力。仅在信任应用和本机环境时启用。启动或重新建立会话时会打开无界面的专用浏览器。Google 修改接口可能导致读取失败。使用本地回环 HTTP 代理时会尝试沿用系统配置。

取消勾选会停止该服务的新查询，正在执行的请求可能完成。取消勾选不会注销账号。托盘「Gemini 账号管理 → 退出登录」会请求确认并打开 Google 注销页，可能退出专用窗口内的多个账号。请在页面核实结果。卸载不会自动抹除浏览器资料。如需完全清理，请先注销、退出 Beta 和专用浏览器，卸载后只删除上述 QuotaMiniBeta 数据目录。其他 CLI 和日常浏览器由用户管理。

No providers are enabled by default. Selected providers query usage and reset times. Codex and Antigravity use their own CLI sessions. Gemini optionally uses a separate Chrome or Edge profile and loads applicable session cookies into memory to query an unofficial Gemini web endpoint. Protect the profile as sensitive account data. No separate cookie file is exported. Sign out from the Gemini account submenu and verify sign-out in Google before uninstalling. Uninstall keeps settings and profile data. For full removal, close Beta and the dedicated browser and remove only %LOCALAPPDATA%\QuotaMiniBeta after uninstalling.
