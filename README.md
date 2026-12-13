<p align=center><img src=assets/thorns.png alt=锋潮 width=136></p>

# 棘刺是一直在C的 · Windows x64

[下载 v2.0.0 便携版](https://github.com/NEUstu/Thorns-Garrison-Assistant/archive/refs/heads/windows-x64.zip) · [使用说明](使用说明.md) · [项目首页与源码](https://github.com/NEUstu/Thorns-Garrison-Assistant/tree/main)

1. 将 ZIP 完整解压至可写文件夹，双击 **棘刺是一直在C的.exe**。首次启动时程序会在本地恢复图鉴，请保留资源目录和三个 DLL。
2. 建议使用 Windows 11 x64 和 Microsoft Edge WebView2 运行时。简体中文 OCR 和 Windows 机器学习组件用于识别。无需安装其他助手或构建工具。
3. 在 **本局** 点击 **试读样图** 检查识别，或载入 **叠层示例** 后进入 **叠层计算器**。游戏请使用窗口或无边框模式。商店和战场读数需手动核对。

本项目为玩家制作，与游戏官方无关联。相关素材、资料及组件归各自权利人所有。参见[来源与验证](来源与验证.md)和[署名及许可](credits/)。

[SHA256SUMS.txt](SHA256SUMS.txt) 列出程序和运行时文件的 SHA-256。可在解压目录的 PowerShell 里使用下面的命令核对主程序。

`powershell
Get-FileHash -LiteralPath '.\棘刺是一直在C的.exe' -Algorithm SHA256
`
