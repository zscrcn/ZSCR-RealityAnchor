# 现实锚点 Reality Anchor

**给 VRChat 世界作者用的房间位置面板。**

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/zscrcn/ZSCR-RealityAnchor?label=release)](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.5.0)

## 为什么做这个

VRChat 房间里想展示“大家来自哪里”，逐个问、手动记或自建服务器都费事。项目把定位和显示放进一个 UdonSharp 面板（VRChat 世界里运行 C# 脚本的组件）：每位玩家用本机公网 IP（网络出口地址）查询归属地，再把结果同步给房间内其他人。它不需要作者自建服务器，默认不显示任何人，玩家自己打开开关后才开始定位。

## 功能亮点

| 功能 | 一句话说明 | 状态 |
|---|---|---|
| 玩家自主显示位置 | 进房自动占位，左侧「显示我的位置」开关默认关闭，由玩家自行打开 | ✅ 已实现 |
| 四源 IP 定位 | 依次查询四个公开接口，失败自动换源 | ✅ 已实现 |
| 中国地图与省框选 | 框出所有有玩家的省份，标签按省、市、区县分组 | ✅ 已实现 |
| 世界地图与出口标记 | 境外或加速器/机房出口显示在右侧世界地图，名字后加「（出口）」 | ✅ 已实现 |
| 16 人多人同步 | 16 个玩家槽先到先得，离场自动释放并重排 | ✅ 已实现 |
| 成品安装包 | Release 提供 `RealityAnchor_v1.5.0.unitypackage`，导入 Unity 即可摆放 | ✅ 已实现 |

## 截图与预览

以下均为示意图，由项目内置 `WorldAudit` 工具离线渲染，不是 VRChat 实机截图。

多人效果示意图：16 人标签分组与省份框选。

![多人效果示意图](docs/images/preview_many.png)

世界地图示意图：境外与加速器出口标签。

![世界地图示意图](docs/images/preview_world.png)

显示开关示意图：左侧「显示我的位置」卡片。

![显示开关示意图](docs/images/switch_closeup.png)

成品安装包示意图：导入干净工程后的正面布局。

![成品安装包示意图](docs/images/preview_package.png)

## 快速开始

### 路线 A：直接使用成品安装包（推荐）

1. 准备 Unity **2022.3.22f1**、VRChat Creator Companion（VCC，VRChat 官方工程管理工具）创建的 Worlds 工程、VRChat Worlds SDK **3.10.1**（上传世界的开发包）、TextMeshPro **3.0.6**（TMP，Unity 文字组件）（依据：`NOTICE.md:15-18`）。
2. 从 [Release v1.5.0](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.5.0) 下载 `RealityAnchor_v1.5.0.unitypackage`，拖进 Unity 工程窗口并点 `Import All`；安装包自带脚本、字体与 TMP 最小资源（依据：`CHANGELOG.md:29-30`、`NOTICE.md:23-32`）。
3. 把 `Assets/RealityAnchor/RealityAnchor.prefab`（预制体，可重复使用的场景对象）拖进世界场景，移动或旋转根节点 `[现实锚点]` 摆到玩家面前；整体约 5.2 m × 1.6 m，中国地图宽 2.2 m，世界地图在右、开关在左（依据：`Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:885-901`）。
4. 按 VRChat SDK 流程执行 **Build & Upload**（构建并上传世界）；预期 SDK 面板完成上传且 Console 无 `error CS`（依据：`NOTICE.md:17`）。
5. 进入房间后，每位玩家在 VRChat 设置中开启「允许不受信任的链接 / Allow Untrusted URLs」，再点左侧「显示我的位置」；预期出现本省框选与「省 市 · 玩家 ID」（依据：`RAS_PlayerSlot.cs:71-94`、`RAS_LocationPanel.cs:1117`、`RAS_PlayerSlot.cs:35`）。

常见失败排查：

- 文字不显示或材质变粉：确认 TMP 3.0.6 且无旧版 TextMeshPro 冲突；其它 TMP 版本未验证（`NOTICE.md:18`）。
- 显示「定位失败」：检查不受信任链接开关、四个接口是否可访问，以及 16 个槽位是否占满（`RealityAnchorBuilder.cs:682`、`:781-786`）。
- 开关无反应：不要删除开关上的碰撞体 `BoxCollider` 与 `RAS_Button`（`RealityAnchorBuilder.cs:844-850`）。
- 别人看不到我的位置：每位玩家都要各自打开开关（`RAS_PlayerSlot.cs:13-35`）。

### 路线 B：从源码构建

1. 复制 `Assets/RealityAnchor` 与 `MapData/china_polys.txt`、`MapData/china_prov.txt`、`MapData/prov_anchors.txt` 到工程对应位置（依据：`RAMapTexture.cs:72-76`、`RealityAnchorBuilder.cs:594,606`）。
2. 把合法授权的 TTF 放到 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`，或修改 `FontSrcPath` 指向你的字体（依据：`RealityAnchorBuilder.cs:1031-1032`）。
3. 将 Builder（仓库自带编辑器脚本）的 `ScenePath` 改为你的场景路径；默认是 `Assets/Scenes/VRCDefaultWorldScene.unity`（依据：`RealityAnchorBuilder.cs:17`）。
4. 打开场景，执行菜单 **工具 → 现实锚点 → 生成面板到博物馆场景**（`RealityAnchorBuilder.cs:384`），或运行批处理入口 `RealityAnchorBuilder.BuildFromBatch`（`RealityAnchorBuilder.cs:396`）：

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" `
  -batchmode -projectPath "D:\YourVRCWorld" `
  -executeMethod RealityAnchorBuilder.BuildFromBatch -quit -logFile build.log
```

5. 预期日志含 `[RA] 生成完成` 且无 `error CS`（`RealityAnchorBuilder.cs:873-877`）。失败排查：菜单不存在先看 Console 编译错误；日志 `[RA树] 场景里找不到 [现实锚点]` 说明面板未生成（`RealityAnchorBuilder.cs:524-528`）；缺字或字体报错就更换字体（`RealityAnchorBuilder.cs:1031-1032`）。
6. 生成后按路线 A 第 4、5 步构建世界并开启不受信任链接。

## 配置说明

| 配置项 | 类型 | 默认值 | 是否必填 | 说明 |
|---|---|---|---|---|
| `[现实锚点]` 根节点 Transform | Unity Transform | 成品包默认：位置 (0,0,0)、Y 旋转 180°、缩放 1 | 是 | 拖入场景后调整位置与朝向；面板布局见 `RealityAnchorBuilder.cs:885-901` |
| `RAS_PlayerSlot.showMe` | bool，`[UdonSynced]`（同步字段） | `false` | 运行时由玩家点击开关 | 控制该槽位是否查询并显示位置（`RAS_PlayerSlot.cs:35`） |
| `RAS_PlayerSlot.apiUrl` / `apiUrl2` / `apiUrl3` / `apiUrl4` | `VRCUrl` | 四个公开 IP 接口（见下） | 是 | 由 Builder 填入；修改需改槽位字段，URL 不能运行时拼接（`RAS_PlayerSlot.cs:71-94`、`RealityAnchorBuilder.cs:781-786`） |
| 玩家槽位数量 | Builder 常量 `SlotCount` | 16 | 固定 | 房间内最多同时显示 16 人；改动需重新生成 prefab（`RealityAnchorBuilder.cs:682`） |
| `RAS_LocationPanel.selfTest` | bool | `false` | 否 | 打开后输出 `[RA自检]` 调试日志，正式上传保持关闭（`RAS_LocationPanel.cs:80`） |
| `FontSrcPath` / `RaFontPath` | string 常量 | `SIMKAI.TTF` / `RA_SIMKAI SDF.asset` | 源码构建必填 | 仅源码 Builder 使用；成品包使用预烘 Noto 字体（`RealityAnchorBuilder.cs:1031-1032`） |
| `ScenePath` | string 常量 | `Assets/Scenes/VRCDefaultWorldScene.unity` | 源码构建必填 | Builder 默认场景路径，按自己的工程修改（`RealityAnchorBuilder.cs:17`） |

四个默认 IP 接口：`https://ipwho.is/`、`https://api.ip.sb/geoip/`、`https://ip.zxinc.org/api.php?type=json`、`https://myip.ipip.net/`（`RealityAnchorBuilder.cs:781-786`）。

## 使用示例

**最小可用**：下载 Release 成品包 → `Import All` → 把 `RealityAnchor.prefab` 拖进场景并摆到玩家面前 → `Build & Upload` → 进房开启「允许不受信任的链接」，点击「显示我的位置」；预期本省被框出并出现「省 市 · 玩家 ID」标签（依据：路线 A 第 2–5 步）。

**进阶用法（源码构建后跑离线体检）**：

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorQA.RunFromBatch -quit -logFile qa.log
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorQA.CityAuditFromBatch -quit -logFile city.log
```

入口位置：`Assets/RealityAnchor/Editor/RealityAnchorQA.cs:26`、`RealityAnchorQA.cs:545`。预期输出见 `docs/ARCHITECTURE.md` 与日志中的 `[QA]` 行；失败先检查 MapData 文件与字体（本次更新未重跑该体检）。

## 工作原理与目录结构

1. 玩家进房后，面板为本地玩家抢占 1 个槽位（`RAS_LocationPanel.cs:176`，槽位总数 16）。
2. 玩家打开开关后，槽位通过 VRChat `VRCStringDownloader`（字符串下载组件）请求四个免参数 IP 接口（`RAS_PlayerSlot.cs:169-207`、`RealityAnchorBuilder.cs:781-786`）。
3. 槽位完成归属地仲裁，只把省、市、区县、国家与出口标记写入同步字段，不同步完整 IP（`RAS_PlayerSlot.cs:13-35`）；项目没有作者服务器。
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
│   └── images/                    README 预览图（均为离线渲染示意图）
├── Assets/RealityAnchor/
│   ├── Scripts/                   RAS_LocationPanel / RAS_PlayerSlot / RAS_Button / RAPlayProbe
│   ├── Editor/                    Builder / QA / 贴图生成 / 离线预览工具
│   ├── Shaders/                   省框高亮与开关 UI 着色器（Shader）
│   └── Textures/                  中国地图 / 省界 / 区县 / 世界地图 / 开关贴图
├── MapData/                       省界与国界多边形、省级标注锚点
└── tools/render_official_cn.py    中国地图贴图生成脚本
```

## FAQ

- **进房后为什么看不到任何位置？** 开关默认关闭，每位玩家必须自己开启「允许不受信任的链接」并点击「显示我的位置」（`RAS_PlayerSlot.cs:35`、`RealityAnchorBuilder.cs:781-786`）。
- **为什么显示定位失败？** 常见原因是未开启不受信任的链接、四个公开接口临时不可用，或同房间 16 个槽位已满（`RealityAnchorBuilder.cs:682`）。
- **开加速器后位置不对？** IP 定位只能到网络出口；主源报告 hosting（机房/托管出口）时会加「（出口）」标记，显示的是出口所在地（`RAS_PlayerSlot.cs:347-358`）。
- **可以超过 16 人吗？** 当前版本不行，槽位数由 `SlotCount = 16` 固定（`RealityAnchorBuilder.cs:682`）。
- **为什么同城的人标签会挤在一起？** 面板会把同城/同省/同国的人分组并排开，不需要手动调整（`RAS_LocationPanel.cs:693-960`）。
- **源码构建找不到场景或报字体错误？** 修改 `ScenePath`（`RealityAnchorBuilder.cs:17`）和 `FontSrcPath`（`RealityAnchorBuilder.cs:1031-1032`）后再运行 Builder。
- **Quest / Android 端可以用吗？** 未验证且不承诺；当前只验证 PC 端 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1（`NOTICE.md:15-18`）。

## 已知限制与路线图

- **只到 IP 级别**：共享出口、NAT、基站、校园网/公司网、代理与加速器都会让位置落到出口所在地；不提供 GPS 级定位，也不保证准确率。
- **必须开启不受信任链接**：四个接口域名不在 VRChat 默认信任列表内（`RealityAnchorBuilder.cs:781-786`）。
- **16 人上限**：超过 16 名玩家时不再新增槽位（`RealityAnchorBuilder.cs:682`）。
- **数据覆盖有限**：中国城市表 338 条，区县表 98 条、覆盖 4 个直辖市与部分重点城市；未收录的县级市回落到地级市或省会（`NOTICE.md:51-55`）。
- **地图不是标准地图**：均为游戏内示意图，不构成标准地图，不具备审图号（`NOTICE.md:47`）。
- **不打算做**：独立 App、网页服务、自有服务器、账号系统；也不承诺 Quest 端、其它 Unity/SDK 版本或接口长期可用。
- **路线图**：补充更多区县数据、增加离线自检、改善多语言文档；不承诺时间表。

## 贡献方式

欢迎提交 Issue 与 Pull Request，请先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)；安全与隐私问题见 [SECURITY.md](SECURITY.md)，不要在公开 Issue 中粘贴 IP、Token 或未脱敏日志。

## 致谢与依赖

- 运行环境与素材：Unity 2022.3.22f1、VRChat Worlds SDK 3.10.1、TextMeshPro 3.0.6；地图、字体（Noto Sans CJK SC Bold，SIL OFL 1.1）、TMP Essential Resources 与四个公开 IP 接口的逐项授权见 [NOTICE.md](NOTICE.md)。
- AI 辅助说明：代码、文档与发布文案在开发过程中使用 DeepSeek V4.1 Flash 辅助编写、审查与整理；面板运行时不会调用 AI 模型，也不向 AI 服务发送数据。

## 免责声明

- 本项目是 VRChat 游戏内工具，非 VRChat 或 Unity 官方产品，与二者无关联，未获授权或背书。
- IP 定位仅供游戏内展示，不保证准确，不可用于导航、测绘、救援等专业用途。
- 地图为游戏内示意图，不构成标准地图、不具备审图号；第三方内容的授权与合规责任由使用者自行确认。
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
