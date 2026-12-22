# Windows x64 本地构建

需要 PowerShell 7、.NET Framework 4.8 自带编译器、Windows PowerShell 5.1 和 Inno Setup 7.1.1 x64。在源码目录的同级目录新建 QuotaMini-build。

1. 将 https://nodejs.org/dist/v24.24.0/node-v24.24.0-win-x64.zip 保存为 QuotaMini-build/node.zip。
2. 将 https://registry.npmjs.org/playwright-core/-/playwright-core-1.62.1.tgz 保存为 QuotaMini-build/pw.tgz。
3. 将官方 Inno Setup 7.1.1 x64 便携版放在 QuotaMini-build/compiler，入口 ISCC.exe。
4. 在源码根目录运行 ./scripts/build.ps1。脚本校验两个运行依赖，生成独立 stage 目录和安装包。外部编译器只用于构建。
5. 在源码目录使用 Node 24 运行 node --test tests/*.test.mjs。Windows 窗口设置可用 powershell.exe -NoProfile -STA -File scripts/test-window-settings.ps1 测试。模拟数据渲染用 powershell.exe -NoProfile -STA -File scripts/test-render.ps1 -Stage <stage绝对路径> -Output <已有目录绝对路径>。不要把开发电脑的配置或会话目录加入发行包。

6. 在 PowerShell 7 中运行 ./scripts/package.ps1。脚本检查版本，组装 ZIP，解压复核并生成同名 .sha256，已有 ZIP 时停止。每次改动源码、依赖或安装说明后先重新构建。安装程序与版本化卸载入口存放在 QuotaMini-build，ZIP 和校验值在源码目录的上一级。
7. 菜单事件测试可运行 powershell.exe -NoProfile -STA -File scripts/test-account.ps1 -Stage <stage绝对路径>。应依次输出 login 和 usage，掩码均为 0。此测试仅检查窗口发出的命令，不启动浏览器。
