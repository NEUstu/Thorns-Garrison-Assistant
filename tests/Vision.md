# 截图识别与复验

`src/Vision.cs` 只读取传入图像，使用 Windows 自带的简体中文 OCR。没有网络请求或进程启动。由本机中文系统字体生成文本匹配模板，补充短名称和角标数字。已确认开发机有简体中文 OCR 系统组件，精简版 Windows 可能缺少该组件。

商店算法从金色资金徽标估计界面缩放，再利用价格徽标确定卡片主题与位置。名称栏拼成单张临时内存位图供 OCR 识别。返回框使用原始图片坐标。价格角标不清晰时用资料表参考价，可能与局内打折或升阶价格不同。回合、资金、等级不确定时可能为空。灰色盟约表示阵容不完整。禁用干员只对滚动到可见区域的完整头像进行识别。

测试覆盖 16∶9 完整图和底栏保留图。宽屏、裁切、遮挡、自选皮肤、特殊界面缩放及退场动画均可能造成错误。样本集用于布局校准与回归测试，不能据此外推实战准确率。桌面热键、标记、地图、层数以及场上小人识别由独立模块处理。

## 运行

从 Thorns 的父目录运行以下 PowerShell 命令。生成的测试程序位于 tests 中，生产应用无需它。

```powershell
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /codepage:65001 /target:exe /optimize+ /platform:x64 /out:Thorns\tests\VisionTest.exe /reference:System.Core.dll /reference:System.Web.Extensions.dll /reference:System.Drawing.dll Thorns\src\Vision.cs Thorns\tests\VisionTest.cs
if($LASTEXITCODE) {throw 'Vision tests failed to compile'}
& .\Thorns\tests\VisionTest.exe --synthetic .\Thorns\data\opening.png $((Get-ChildItem -LiteralPath Thorns/tests -Filter 'Vision-*.png').FullName)
if($LASTEXITCODE) {throw 'Vision tests failed'}
```

测试包含一张临时合成的带文字标签的商店图、`data/opening.png` 和 11 张公开回归图。其中七张商店图共含 32 张可见卡牌，测试逐张核对其名称与槽位，同时断言资金、等级、升级价格和可见回合。升级价格需要角标轮廓匹配且两种裁剪尺寸的数字读数一致，6 级或未读出时返回空值。开局图检查盟约总数、不完整标记数、首领与特训数量。禁用列表检查 18 名可见干员。备战截图检查场景、资金与回合。

## 数据来源

`vision/names.json`、`vision/portraits.json` 由 `tests/VisionAssets.py` 从本项目静态图鉴数据及干员、时装、领袖游戏头像生成。开发时可用 Python 与 Pillow 重新生成，运行时只读这两个 JSON。匹配特征取自 16×16 采样，比较时忽略角标区域并减去行均值。

下表列出测试用原始截图和对应的 Git 文件对象标识。文件名增加前缀 `Vision-`。游戏画面和原始美术归上海鹰角网络科技有限公司及相应权利人所有。运行中的识别模块不读取测试图。

| 测试图 | Git 对象 |
| --- | --- |
| [field-411-m06-duplicates.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/field-411-m06-duplicates.png) | `eb73c4821800037d981cb1e4bffc786625271348` |
| [info-420-85.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/info-420-85.png) | `7d6424c7c8399dbb150e3752130357b4556b691a` |
| [prep-ready-1920x1080.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/prep-ready-1920x1080.png) | `4e4e24e04afefecd822a1d44c41ac907d6383016` |
| [shop-frontier-tier4-gray-glow.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/shop-frontier-tier4-gray-glow.png) | `8e548b5b6e48daf56bb6d77a4b8d247904cf81c5` |
| [shop-terminal-tier2-duplicates.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/shop-terminal-tier2-duplicates.png) | `afffbd982d797f28fbb1bf2ca60b8500bc1b09cf` |
| [shop-terminal-ui100-2000x1125.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/shop-terminal-ui100-2000x1125.png) | `0ec628a06ab96468bf40b8d92673c1df4726daa8` |
| [shop-tier6-frozen.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/shop-tier6-frozen.png) | `67e77898fbb3f6d3515af06f47ab9af8d1e84318` |
| [shop-ui100-2000x1125.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/shop-ui100-2000x1125.png) | `7bb8654dbb4c2c9a5cb45dae02c1dcd746a4f834` |
| [shop-ursus-ui100-2000x1125.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/shop-ursus-ui100-2000x1125.png) | `21525f8d191f6414941d3dd7d0584b4ea6b5dd04` |
| [user-ban-1-1920x1080.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/user-ban-1-1920x1080.png) | `b985c52bd83bc80f8dcc2a5b3cfe5aaabf9d45ff` |
| [user-ban-4-1920x1080.png](https://github.com/LBEILC/StrongholdAssistant/blob/v1.4.1/src/StrongholdAssistant.Tests/TestData/user-ban-4-1920x1080.png) | `577a2087294b4aeca48d9b2bc2ddd2a593721e70` |
