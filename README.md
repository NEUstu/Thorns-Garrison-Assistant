<p align="center">
  <img src="assets/thorns.png" width="148" alt="棘刺是一直在C的">
</p>

<h1 align="center">棘刺是一直在C的</h1>

<p align="center">
  《明日方舟》卫戍协议·规程　｜　国服序列Ⅰ　｜　Windows x64
</p>
<p align="center">
  <a href="https://github.com/NEUstu/Thorns-Garrison-Assistant/archive/refs/heads/windows-x64.zip"><b>下载 Windows x64 便携包</b></a> ·
  <a href="使用说明.md">使用说明</a> ·
  <a href="tests/Vision.md">截图识别</a> ·
  <a href="tools/damage.md">伤害试算</a> ·
  <a href="来源与验证.md">来源与验证</a>
</p>

开局看哪些干员被禁，刷新时找还差的牌，休整时算下一回合能叠多少层。这个非官方桌面助手把这些操作放在游戏旁的侧栏里。也可以关掉识别，手动配队和试算。

![本局页面，查看编队、盟约进度、商店与追踪目标](docs/images/home.png)

## 在 Windows 上开始使用

1. 下载 [Windows x64 便携包](https://github.com/NEUstu/Thorns-Garrison-Assistant/archive/refs/heads/windows-x64.zip)，完整解压到可写文件夹，双击 **棘刺是一直在C的.exe**。首次启动会自动还原图鉴，请保留同目录的 DLL 和资源文件夹。也可以切换到 [windows-x64 分支](https://github.com/NEUstu/Thorns-Garrison-Assistant/tree/windows-x64) 后选择 **Code → Download ZIP**。`main` 分支提供[源码](https://github.com/NEUstu/Thorns-Garrison-Assistant/archive/refs/heads/main.zip)，可按下方[从源码构建](#从源码构建)生成程序。
2. 推荐使用 Windows 11 x64。启动需要 Microsoft Edge WebView2 运行时，读图需要系统简体中文 OCR，识别场上干员还需要 Windows 机器学习组件。便携包运行无需 Python、Node.js 或本地服务器。
3. 没开游戏也能试。点 **本局 → 试读样图**，检查盟约、领袖与特训敌人。确认无误后点 **合并进本局**。只想试算时，在空编队点 **叠层示例**，进入 **叠层计算器 → 读取当前编队**。

### 边玩边用

让 PC 客户端以窗口化或无边框运行，建议使用 16∶9 标准镜头。保持标题为「明日方舟」的游戏窗口完整可见、无遮挡。点助手右上角 **侧栏**，可以将窗口贴在游戏旁边。

| 默认快捷键 | 功能 |
| --- | --- |
| <kbd>Alt</kbd> + <kbd>S</kbd> | 最小化或恢复助手窗口 |
| <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>B</kbd> | 截取一次前台游戏画面并识别 |

快捷键冲突时，在 **设置 → 窗口与识别** 更换字母键。也可用 **导入截图** 读取 PNG、JPG 或 BMP。

| 时机 | 建议操作 |
| --- | --- |
| 开局 | 停在「确认本局信息」，点 **连续识别** 后切回游戏。名单太长时手动滚动，助手会合并可见的禁用干员。「不完整」表示部分成员缺席，仍可使用其他成员。 |
| 配队 | 在 **阵容规划** 选择目标盟约、档位和关键干员，核对禁用与转职条件。也可以从 **我的阵容** 载入旧方案，按回合阶段切换追踪清单。 |
| 刷新商店 | 重点商品会在游戏上方描框。打开 **本局 → 商店与识别** 修正读数、查看选购建议。点「已购」只记录进度，购买仍由你在游戏里完成。 |
| 休整 | 核对场上成员、整备区和顶栏层数。在 **站位棋盘** 选择地图、回合和怪组，调整朝向并预览路线。投影前确认「商店展开」与游戏画面一致。 |
| 结算 | 点 **结算本局** 保存对局。在 **战绩** 筛选记录、复用编队或导出 CSV。自动结算属于实验选项，默认关闭。 |

## 叠层与伤害怎么算

![叠层计算器，查看启动干员、本轮收益、九宫格对位和逐回合累计](docs/images/tide.png)

**叠层计算器** 支持空弦、霍尔海雅和陨星。可以调整品质、配件生效回合、单轮开技次数与辅助站位，分别查看战斗和休整收益。要核对默认算例，点 **重置参数**。空弦的「精准」在第 10 回合应显示战斗 +20、休整 +3、累计 230 层，第 15 回合累计 342 层。

点 **写回累计层数** 会更新本局所选盟约的永久层数，保留临时层数。站位棋盘另有按事件计数的单轮账单，同一回合请避免重复写回。

**伤害试算** 可以同步编队，比较干员、装备和敌人条件，查看伤害时间轴与输出排行。可先在 **养成** 录入练度，再确认套用至本局。技能等级、专精会存档，试算倍率采用赛季资料。部分干员有专门的技能与天赋模型，其余使用通用估算。索敌、召唤物、控制链和首领转阶段等机制未完全覆盖，详见[计算范围](tools/damage.md)。

## 存档、分享与隐私

- **换电脑前**，在 **设置 → 导出本机数据** 备份当前局、阵容、设置与战绩。恢复时会追加阵容和战绩、载入备份中的对局，并保留当前设备的偏好。养成档案与伤害配置需在各自页面另存 JSON。
- **分享 / 导入** 支持 SA1–SA4、鸿雪阵容 JSON、本助手 JSON、攻略文字与[森空岛公开攻略](tests/guide.md)。跨工具交换只保留双方支持的字段，SA 分享码不含整备区。保留完整编队请选本助手 JSON。
- 本机存档位于 `%LOCALAPPDATA%\ThornsC`。识别在本机完成，自动截图处理后会尝试删除临时文件。手动导入的原图保留。预览森空岛链接时会用攻略编号匿名请求公开接口，截图和编队不会随请求发送。
- 助手通过屏幕画面识别游戏状态，标记和投影使用独立的鼠标穿透窗口。程序不读取游戏进程内存，不代替玩家购买、部署或滚屏。

## 识别范围与已知限制

内置资料对应 `act3autochess/V3_1_1`。版本更新、皮肤、动画遮挡、非标准镜头与缩放都可能影响读数。商店价格不清晰时会采用参考价。连续识别需要两次结果一致才更新回合与资金，刷新后请给它一点时间。

地图特征覆盖 10 张地图，当前实图回归覆盖 `m01`、`m05`、`m06`。战场成员的精锐状态、站位和面向需自行核对。公开样图和合成样本用于检查功能，尚未在真实对局中完成整局连续验证。漏怪数与伤害均为估计值。

目前不提供账号登录、社区广场、云同步、自动更新或模拟器 ADB 接入。

## 从源码构建

桌面程序使用 C#、WinForms 和 WebView2，前端为原生 JavaScript。在 Windows 上用 PowerShell 7 打开仓库根目录，执行以下命令。构建脚本调用 x64 .NET Framework 4.x 自带的 C# 编译器。若系统策略禁止运行脚本，可以直接使用[便携版](https://github.com/NEUstu/Thorns-Garrison-Assistant/archive/refs/heads/windows-x64.zip)，无需修改系统策略。

首次编译时，`build.ps1` 会自动把 `resources` 中的 1,402 张 WebP 图鉴图片还原到 `assets`，并用 `assets/thorns.png` 生成程序图标。主头像和文档图片可以直接查看。编译前请确认根目录有以下三个 DLL。如果源码包缺少这些文件，可从 NuGet 包 `Microsoft.Web.WebView2`（本版使用 `1.0.3537.50`）中取出并复制到根目录。

| 包内目录 | 所需文件 |
| --- | --- |
| `lib/net462/` | `Microsoft.Web.WebView2.Core.dll` 和 `Microsoft.Web.WebView2.WinForms.dll` |
| `runtimes/win-x64/native/` | `WebView2Loader.dll` |

~~~powershell
.\build.ps1
~~~

生成的 `棘刺是一直在C的.exe` 位于仓库根目录。构建使用现有数据快照，无需下载其他助手。`tools` 下的数据生成脚本另需原始资料，仅在更新快照时使用。

需要便携包时，在编译后执行 `python -B -X utf8 tools/release.py`。脚本会在项目上一级目录生成 `棘刺是一直在C的-Windows-x64.zip`，检查压缩包完整性并输出 SHA-256。构建和使用助手本身不需要 Python。

### 运行测试

使用 Node.js 24 运行逻辑测试，涵盖编队、攻略、分享、规划、叠层、伤害与养成。

~~~powershell
$files = (Get-ChildItem -LiteralPath .\tests -Filter '*.test.cjs').FullName
node --test $files
~~~

构建完成后可执行桌面自检。它使用独立的 WebView2 配置和本地样图，不注册快捷键，也不截取真实游戏。退出码为 `0` 表示通过，报告和页面截图写入 `cache`。

~~~powershell
$exe = (Resolve-Path -LiteralPath '.\棘刺是一直在C的.exe').Path
$check = Start-Process -FilePath $exe -ArgumentList '--verify' -WindowStyle Hidden -Wait -PassThru
Get-Content -LiteralPath .\cache\report.json -Encoding UTF8
if ($check.ExitCode -ne 0) { throw '桌面自检失败' }
~~~

[叠层回归测试](tests/tide.test.cjs) 用固定种子核对 2,500 组配置、33,930 个回合的结算与对位结果。[识别测试说明](tests/Vision.md) 列出了样图、预期结果与复验方法。反馈识别问题时，请注明分辨率、游戏界面缩放、所在阶段、实际结果和预期结果。如需附图，请先遮住个人信息，并保留棋盘和界面边缘。

## 实现与致谢

桌面窗口、截图调度、识别与投影逻辑、阵容规划、计算引擎和界面均由本项目独立实现。运行时不启动其他助手，也不嵌入第三方计算器网页。以下区分了机制参考与实际使用的资料。

| 来源 | 使用范围 |
| --- | --- |
| [PRTS](https://prts.wiki/w/卫戍协议·规程)、[路标档案馆](https://www.lubiao.wiki/)、[国服游戏数据](https://github.com/Kengxxiao/ArknightsGameData) | 玩法与机制参考、活动表和盟约条件核对 |
| [StrongholdAssistant](https://github.com/LBEILC/StrongholdAssistant) | 图鉴数据及游戏图片、地图、路线、波次、部分识别特征、回归样图及预训练的场上干员分类模型和类别表。模型沿用上游权重 |
| [鸿雪·卫戍助手](https://github.com/bingyunhe/hongxue-stronghold-companion) | 阵容交换格式与检索首字母数据 |
| [soillayer 叠层计算器](https://soillayer.github.io/garrison-stack-calculator/muguizifenxiao/) | 专项叠层规则、界面风格及回归基准 |
| [Arknights-Covenant-Calculator](https://github.com/han-homo/Arknights-Covenant-Calculator) | 伤害试算的静态面板、技能参数、装备与帧数据 |

本项目为玩家制作，与游戏官方无关联。《明日方舟》角色、美术与游戏资料归原权利人所有。具体复用范围、署名和许可见[来源与验证](来源与验证.md)及 [credits](credits/)。再次分发前请分别核对游戏素材、模型与第三方资料的许可范围。

<details>
<summary>还有一条未读记录</summary>

[查看记录](extras/README.md)

</details>
