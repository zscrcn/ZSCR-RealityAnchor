# 现实锚点 Reality Anchor

**给 VRChat 世界作者用的房间位置面板。**

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/zscrcn/ZSCR-RealityAnchor?label=release)](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.5.0)

## 为什么做这个

VRChat 房间里想展示“大家来自哪里”，常见做法是逐个问、手动记，或者接一台自己的服务器。这个项目把定位和显示都放进世界里的一个 UdonSharp 面板：每个玩家用本机公网 IP 查询归属地，结果同步给房间内所有人。它不依赖作者服务器，默认不显示任何人位置，玩家自己打开开关后才开始定位。

## 功能亮点

| 功能 | 一句话说明 | 状态 |
|---|---|---|
| 玩家自主显示位置 | 进房自动占位，左侧「显示我的位置」开关默认关闭，玩家自行点开 | ✅ 已实现 |
| 四源 IP 定位 | 依次查询 `ipwho.is`、`api.ip.sb`、`ip.zxinc.org`、`myip.ipip.net`，失败自动降级 | ✅ 已实现 |
| 中国地图与省框选 | 所有有玩家的省份都会被框出；按省、市、区县分组写入标签 | ✅ 已实现 |
| 世界地图与出口标记 | 境外玩家或加速器/机房出口落到右侧世界地图，名字后加「（出口）」 | ✅ 已实现 |
| 16 人多人同步 | 16 个玩家槽先到先得，玩家离场自动释放并重排 | ✅ 已实现 |
| 成品安装包 | Release 提供 `RealityAnchor_v1.5.0.unitypackage`，拖进 Unity 即可使用 | ✅ 已实现 |
| Quest / Android 端与其它版本 | 只验证过 PC 端 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1 | 🚧 未验证，不承诺 |

## 截图与预览

多人效果预览（项目内置 `WorldAudit` 离线渲染，并非 VRChat 实机截图）：

![多人效果预览](docs/images/preview_many.png)

右侧世界地图与出口标记预览（离线渲染）：

![世界地图预览](docs/images/preview_world.png)

左侧「显示我的位置」开关近景（离线渲染）：

![显示开关近景](docs/images/switch_closeup.png)

成品安装包导入干净工程后的预览（离线渲染，`docs/images/preview_package.png`）：

![成品安装包预览](docs/images/preview_package.png)

## 快速开始

### 路线 A：直接使用成品安装包（推荐）

1. 准备 Unity **2022.3.22f1**、VRChat Creator Companion（VCC）创建的 Worlds 工程、VRChat Worlds SDK **3.10.1**、TextMeshPro **3.0.6**（版本要求见 `NOTICE.md`）。
2. 从 [Release v1.5.0](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.5.0) 下载 `RealityAnchor_v1.5.0.unitypackage`，拖进 Unity 工程窗口，点 `Import All`。
3. 在 Project 窗口把 `Assets/RealityAnchor/RealityAnchor.prefab` 拖进你的世界场景。根节点 `[现实锚点]` 是整块面板，可直接移动与旋转；整体约 5.2 m × 1.6 m，中国地图宽 2.2 m，世界地图在右侧，显示开关在左侧（依据：`Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:885-901`；预制体默认带 Y 轴 180°，如方向不合需自行旋转根节点）。
4. 按 VRChat SDK 正常流程 **Build & Upload**。预计结果：SDK 控制面板完成构建与上传，没有编译错误。
5. 进入房间后，每位玩家需要在 VRChat 设置中开启「允许不受信任的链接 / Allow Untrusted URLs」，再点击左侧「显示我的位置」开关（依据：`Assets/RealityAnchor/Scripts/RAS_PlayerSlot.cs:71-94`、`RAS_LocationPanel.cs:1117`、`RAS_PlayerSlot.cs:35`）。预计结果：自己的槽位开始查询，随后地图上出现省份框选与「省 市 · 玩家 ID」。

常见失败排查：

- **导入后文字不显示或材质变粉**：确认工程为 TMP 3.0.6，且没有旧版 TextMeshPro 冲突；成品包自带 TMP 最小资源，其它 TMP 版本未验证。
- **显示「定位失败」或长时间无结果**：检查玩家是否开启「允许不受信任的链接」、网络是否能访问四个 IP 接口（地址见 `RealityAnchorBuilder.cs:781-786`），再检查同一房间是否已有 16 名玩家占满槽位（`RealityAnchorBuilder.cs:682`）。
- **点击开关无反应**：确认场景里的面板没有被禁用；开关的交互依靠 `BoxCollider` 与 `RAS_Button`（`RealityAnchorBuilder.cs:844-850`），不要把碰撞体删掉。
- **别人看不到我的位置**：每位玩家都要各自打开开关；同步字段由槽位持有者写入（`RAS_PlayerSlot.cs:13-35`）。

### 路线 B：从源码构建

1. 复制仓库的 `Assets/RealityAnchor` 到你的 Unity 工程 `Assets/RealityAnchor`，并把 `MapData/china_polys.txt`、`MapData/china_prov.txt`、`MapData/prov_anchors.txt` 放到工程根目录 `MapData/`（与 `Assets/` 平级）。
2. 准备一个合法可用的中文 TTF，放到 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`，或修改 `Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:1031` 的 `FontSrcPath` 指向你的字体（依据：`RealityAnchorBuilder.cs:1031-1032`）。
3. 确认场景路径：Builder 默认打开 `Assets/Scenes/VRCDefaultWorldScene.unity`（`RealityAnchorBuilder.cs:17`）；如果你的场景不同，修改该常量或把生成逻辑改到自己的场景。
4. 打开场景，执行菜单 **工具 → 现实锚点 → 生成面板到博物馆场景**（`RealityAnchorBuilder.cs:384`）；批处理入口为 `RealityAnchorBuilder.BuildFromBatch`（`RealityAnchorBuilder.cs:396`）：

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" `
  -batchmode -projectPath "D:\YourVRCWorld" `
  -executeMethod RealityAnchorBuilder.BuildFromBatch -quit -logFile build.log
```

5. 预期日志包含 `[RA] 生成完成`（`RealityAnchorBuilder.cs:873-877`）并且没有 `error CS`。常见失败：菜单不存在先看 Console 是否有编译错误；`[RA树] 场景里找不到 [现实锚点]` 说明面板尚未生成（`RealityAnchorBuilder.cs:524-528`）；缺字或字体报错就更换/指定字体（`RealityAnchorBuilder.cs:1031-1032`）。
6. 生成后按路线 A 的第 4、5 步构建世界并在 VRChat 中开启不受信任链接。

## 配置说明

| 配置项 | 类型 | 默认值 | 是否必填 | 说明 |
|---|---|---|---|---|
| `[现实锚点]` 根节点 Transform | Unity Transform | 位置 (0,0,0)、Y 旋转 180°、缩放 1（成品包预制体） | 是 | 拖入场景后调整位置和朝向；面板在地图中心的局部原点（依据：`RealityAnchorBuilder.cs:885-901`） |
| `RAS_PlayerSlot.showMe` | bool，`[UdonSynced]` | `false` | 运行时由玩家点击开关 | 控制该槽位是否查询并显示位置（`RAS_PlayerSlot.cs:35`） |
| `RAS_PlayerSlot.apiUrl` / `apiUrl2` / `apiUrl3` / `apiUrl4` | `VRCUrl` | 四个公开 IP 接口（见下） | 是 | 缺省由 Builder 填入；改接口需同步改槽位字段，URL 不能运行时拼接（`RAS_PlayerSlot.cs:71-94`、`RealityAnchorBuilder.cs:781-786`） |
| 玩家槽位数量 | Builder 常量 `SlotCount` | 16 | 固定 | 房间内最多同时显示 16 人；改动需重新生成 prefab（`RealityAnchorBuilder.cs:682`） |
| `RAS_LocationPanel.selfTest` | bool | `false` | 否 | 打开后输出 `[RA自检]` 调试日志，正式上传保持关闭（`RAS_LocationPanel.cs:80`） |
| `FontSrcPath` / `RaFontPath` | string 常量 | `SIMKAI.TTF` / `RA_SIMKAI SDF.asset` | 源码构建必填 | 仅源码 Builder 使用；成品包使用预烘的 Noto 字体资产（`RealityAnchorBuilder.cs:1031-1032`） |
| `ScenePath` | string 常量 | `Assets/Scenes/VRCDefaultWorldScene.unity` | 源码构建必填 | Builder 默认场景路径，按自己的工程修改（`RealityAnchorBuilder.cs:17`） |

四个默认 IP 接口：`https://ipwho.is/`、`https://api.ip.sb/geoip/`、`https://ip.zxinc.org/api.php?type=json`、`https://myip.ipip.net/`（`RealityAnchorBuilder.cs:781-786`）。

## 使用示例

**最小可用**：下载 Release 成品包 → Import All → 把 `RealityAnchor.prefab` 拖进场景并摆到玩家面前 → Build & Upload → 进入房间打开 VRChat 的「允许不受信任的链接」，点击「显示我的位置」。预期看到自己的省份被框出，并出现「省 市 · 玩家 ID」标签。

**进阶用法（源码构建后跑离线体检）**：在 Unity 2022.3.22f1 中依次执行以下批处理入口，检查数据与场景状态（入口来自仓库脚本；本次文档更新未重新执行源码体检）：

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorQA.RunFromBatch -quit -logFile qa.log
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorQA.CityAuditFromBatch -quit -logFile city.log
```

入口位置：`Assets/RealityAnchor/Editor/RealityAnchorQA.cs:26`、`RealityAnchorQA.cs:545`。预期结果见 `docs/ARCHITECTURE.md` 与 QA 日志中的 `[QA]` 行；如果失败，先检查 MapData 文件是否齐全与字体是否缺字。

## 工作原理与目录结构

1. 玩家进房后，面板为本地玩家抢占 1 个槽位（`RAS_LocationPanel.cs:176`，槽位总数 16）。
2. 玩家打开开关后，槽位通过 VRChat `VRCStringDownloader` 请求四个免参数 IP 接口（`RAS_PlayerSlot.cs:169-207`、`RealityAnchorBuilder.cs:781-786`）。
3. 槽位对结果做领地/城市/区县仲裁，并把省、市、区县、国家和出口标记写入同步字段（`RAS_PlayerSlot.cs:13-35`）。
4. 面板读取全部槽位，合并同城/同省/同国标签，绘制省份框选与文字（`RAS_LocationPanel.cs:693-960`）。
5. 玩家离场时释放槽位并触发重排（`RAS_LocationPanel.cs:1110-1115`）。

```text
ZSCR-RealityAnchor/
├── README.md / README.en.md / DISCLAIMER.md / NOTICE.md
├── CONTRIBUTING.md / SECURITY.md / CHANGELOG.md / LICENSE
├── .github/ISSUE_TEMPLATE/{bug_report.md,feature_request.md} 与 pull_request_template.md
├── docs/
│   ├── ARCHITECTURE.md            模块与数据流说明
│   ├── LOCATION-PIPELINE.md       四源 IP 定位与地名仲裁细节
│   ├── PUBLISHING.md              About / Topics / Release / 分享文案
│   └── images/                    README 预览图（均为离线渲染）
├── Assets/RealityAnchor/
│   ├── Scripts/                   RAS_LocationPanel / RAS_PlayerSlot / RAS_Button / RAPlayProbe
│   ├── Editor/                    Builder / QA / 贴图生成 / 离线预览工具
│   ├── Shaders/                   RA_ProvinceHL.shader / RA_SwitchUI.shader
│   └── Textures/                  RA_ChinaMap / RA_ChinaProv / RA_ChinaDist / RA_WorldMap / 开关贴图
├── MapData/                       官方省界与国界多边形、省级标注锚点
└── tools/render_official_cn.py    中国地图贴图生成脚本
```

## FAQ

- **进房后为什么看不到任何位置？** 开关默认关闭，且每位玩家必须自己开启「允许不受信任的链接」并点击「显示我的位置」（`RAS_PlayerSlot.cs:35`、`RealityAnchorBuilder.cs:781-786`）。
- **为什么显示定位失败？** 常见原因是未开启不受信任的链接、四个公开接口临时不可用，或同房间 16 个槽位已满（`RealityAnchorBuilder.cs:682`）。
- **开加速器后位置不对？** IP 定位只能到网络出口；主源报告 hosting 时会加上「（出口）」标记，显示的是出口所在地（`RAS_PlayerSlot.cs:347-358`）。
- **可以超过 16 人吗？** 当前版本不行；槽位数由 `SlotCount = 16` 固定，超出后没有空槽可显示（`RealityAnchorBuilder.cs:682`）。
- **为什么同城的人标签会挤在一起？** 面板会把同城/同省/同国的人分组并排开，不需要手动调整（`RAS_LocationPanel.cs:693-960`）。
- **源码构建找不到场景或报字体错误？** 修改 `ScenePath`（`RealityAnchorBuilder.cs:17`）和 `FontSrcPath`（`RealityAnchorBuilder.cs:1031-1032`）后再运行 Builder。
- **Quest / Android 端可以用吗？** 未验证，不承诺可用；当前只验证 PC 端 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1。

## 已知限制与路线图

- **只到 IP 级别**：共享出口、NAT、基站、校园网/公司网、代理与加速器都会让位置落到出口所在地；不提供 GPS 级定位，也不保证准确率。
- **必须开启不受信任链接**：四个接口域名不在 VRChat 默认信任列表内（`RealityAnchorBuilder.cs:781-786`）。
- **16 人上限**：超过 16 名玩家时不再新增槽位（`RealityAnchorBuilder.cs:682`）。
- **数据覆盖有限**：中国城市表 338 条，区县表覆盖 4 个直辖市与部分重点城市；未收录的县级市会回落到地级市或省会（依据：`NOTICE.md` 数据表说明）。
- **地图不是标准地图**：中国地图为官方矢量数据二次渲染，世界地图为 GS(2021)5443 扫描图整理；均为游戏内示意图，不构成标准地图，不具备审图号（`NOTICE.md`）。
- **不打算做**：独立 App、网页服务、自有服务器、账号系统；也不承诺 Quest 端、其它 Unity/SDK 版本或接口长期可用。
- **路线图**：仅列出可验证的后续方向——补充更多区县数据、增加更多离线自检、改善多语言文档；没有承诺时间表。

## 贡献方式

欢迎提交 Issue 与 Pull Request：先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)，不要在公开 Issue 中粘贴个人 IP、Token 或未脱敏日志。安全与隐私问题见 [SECURITY.md](SECURITY.md)。

## 致谢与依赖

- 运行环境：Unity 2022.3.22f1、VRChat Worlds SDK 3.10.1（UdonSharp）、TextMeshPro 3.0.6。
- 地图：自然资源部标准地图服务官方矢量数据（二次渲染）、阿里云 DataV.GeoAtlas 市界细线、GS(2021)5443《世界地图》整理贴图。
- 字体：成品安装包内置 Noto Sans CJK SC Bold（SIL OFL 1.1）及 TMP Essential Resources 最小集；源码默认的华文楷体需自备授权。
- IP 接口：`ipwho.is`、`api.ip.sb`、`ip.zxinc.org`（纯真）、`myip.ipip.net`。
- 逐项授权与商标说明见 [NOTICE.md](NOTICE.md)。

## 免责声明

- 本项目是 **VRChat 游戏内工具**，不是 VRChat 官方产品，与 VRChat Inc.、Unity Technologies 无关联，未获其赞助或背书。
- IP 定位仅供游戏内展示，受出口、代理、加速器影响，不保证准确，不可用于导航、测绘、救援或其它专业用途。
- 地图贴图为游戏内示意图，不是标准地图、不具备审图号；第三方数据的授权与合规责任由使用者自行确认。
- 完整条款见 [DISCLAIMER.md](DISCLAIMER.md)。

## 许可证

本项目自有代码与文档采用 [MIT License](LICENSE)；地图、字体、SDK、TMP Essential Resources 等第三方内容不在 MIT 范围内，详见 [NOTICE.md](NOTICE.md)。

## 目录

- [为什么做这个](#为什么做这个)
- [功能亮点](#功能亮点)
- [截图与预览](#截图与预览)
- [快速开始](#快速开始)
- [配置说明](#配置说明)
- [使用示例](#使用示例)
- [工作原理与目录结构](#工作原理与目录结构)
- [FAQ](#faq)
- [已知限制与路线图](#已知限制与路线图)
- [贡献方式](#贡献方式)
- [致谢与依赖](#致谢与依赖)
- [免责声明](#免责声明)
- [许可证](#许可证)
