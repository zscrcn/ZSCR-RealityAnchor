# 现实锚点 Reality Anchor · VRChat 房间位置面板

> **项目性质：VRChat 游戏内工具** —— 本项目运行在 VRChat 世界内部（UdonSharp 面板），不是独立软件、桌面程序或网页服务。
>
> **制作说明：AI 辅助制作** —— 代码、调试与文档在 AI 辅助下完成，由作者 zscr 负责需求设计、测试验证与发布。

一个不依赖服务器的 VRChat 世界面板：玩家进入房间后，客户端自动按自己的公网 IP 定位，在一张铺满面板的中国政区图上**框出所有有玩家所在的省份**，并在图上写出 `省 市 [区县] · 玩家名`；右侧并排一张官方标准世界地图，境外玩家或加速器出口落到世界地图上（带「（出口）」标记）。

![多人效果预览](docs/images/preview_many.png)

> 由作者 ZSCRMuseum 地图工程里的「现实锚点」模块整理开源，对应工程内 build96 版本（Unity 2022.3.22f1 / VRChat Worlds SDK 3.10.1）。

## 功能特性

- **进房自动定位**：无需点击任何按钮；每个玩家只查询自己的 IP（避免互相查询超时），结果通过 Udon 同步给房间内所有人。
- **默认隐藏、按需显示**：面板左侧有「显示我的位置」开关（默认关闭），玩家点一下才把自己的位置显示在地图上，再点一下隐藏。
- **两人以上的房间**：16 个玩家槽按先到先得占位，玩家离场后自动腾出槽位；所有有玩家的省份都会被框选；同一城市 / 同一省份 / 同一国家自动分组防重叠。
- **官方标准地图底图**：
  - 中国政区图：来自自然资源部标准地图服务（bzdt.ch.mnr.gov.cn）16 档官方 GeoJSON 矢量数据渲染的 4096×2920 贴图，分省设色、清晰省界与地级市界，含南海附图。
  - 世界地图：2021 版对开《世界地图》（GS(2021)5443 号）整理出的 4096×2544 贴图，28 个常见国家带落点坐标。
- **中文地名优先**：中国城市表 **338 条**（覆盖全国 337 个地级行政区 + 敦煌），带英文别名（ipwho.is / ip.sb 的拼音城市名最长匹配）、经纬度、省归属；区县表 **98 条**（北京 16 / 天津 16 / 上海 16 / 重庆 37 / 兰州 8 / 白银 5）与 120 条旧称别名（如 江北区/渝北区 → 两江新区）。
- **四源 IP 定位链路**（纯客户端，全部免参数接口）：
  1. `ipwho.is`（主源，英文 JSON）
  2. `api.ip.sb/geoip/`（备源）
  3. `ip.zxinc.org`（纯真 IP 库，中文 `中国–省–市–区县` 复核）
  4. `myip.ipip.net`（ipip.net，中文 `中国 省 市 运营商` 复核）
  - 中文地名按「市名段 token」优先、最长命中；第四源带同省校验；超时/报错自动降级与失败重试（详见 [docs/LOCATION-PIPELINE.md](docs/LOCATION-PIPELINE.md)）。
- **细节处理**：港澳台按 IP 库国家码直判（不会被「最近城市」误判成深圳/珠海）；直辖市与兰州/白银显示区县；机房/加速器出口标注「（出口）」。
- **地图可整个拖动**：面板是场景里的单一根节点 `[现实锚点]`，整棵子树一起移动，不需要单独对齐。

## 效果预览

单人与世界地图（含境外出口标记）预览：

![世界地图预览](docs/images/preview_world.png)

左侧「显示我的位置」开关近景：

![显示开关近景](docs/images/switch_closeup.png)

## 目录结构

```
Assets/RealityAnchor/
  RealityAnchor.asmdef            运行时程序集（UdonSharp 兼容）
  Scripts/
    RAS_LocationPanel.cs          面板主控：16 槽位、地名表、渲染/分组、开关、调试事件
    RAS_PlayerSlot.cs             单槽位：占位、四源 IP 查询、地名/坐标仲裁、同步字段
    RAS_Button.cs                 交互按钮 → 向面板发自定义事件
    RAPlayProbe.cs                Play 模式自动探针（配合 RAPlayTest 用）
  Editor/
    RealityAnchorBuilder.cs       一键生成面板（场景物件、文字、字体预烘、Udon 字段、城市/区县表）
    RAMapTexture.cs               省界多边形读取、PointInProvinces、省标注锚点、省号贴图辅助
    RealityAnchorQA.cs            编辑器体检 + 城市表/地名仲裁复算
    WorldAudit.cs                 离线预览渲染（多人生成/世界地图/开关近景/省份框选）
    RAPlayTest.cs                 Play 模式批量自检入口
    RAVerify.cs / RAInteractDebug.cs / RAFixVars.cs   调试与字段校验工具
  Shaders/
    RA_ProvinceHL.shader          省份框选着色器（读省号贴图 + 邻接图做内外收口边框）
    RA_SwitchUI.shader            开关 UI 着色器
  Textures/
    RA_ChinaMap.png               中国政区视觉图（4096×2920）
    RA_ChinaProv.png              R=省号+1，G=隔一道省界对面的省号+1
    RA_ChinaDist.png              R=到省界距离×4，G=省内最大距离×4（用于画边框）
    RA_WorldMap.png               世界地图（4096×2544）
    RA_SwitchCard/Track/Knob.png  显示开关 UI 贴图
MapData/
  china_polys.txt                 国界多边形（环坐标）
  china_prov.txt                  省级政区多边形（adcode|省名|坐标串）
  prov_anchors.txt                省级标注锚点（由 RAMapTexture 生成）
tools/
  render_official_cn.py           用官方 16 档 GeoJSON 生成三张中国地图贴图的 Python 脚本
docs/
  ARCHITECTURE.md                 模块结构与运行时数据流
  LOCATION-PIPELINE.md            四源 IP 定位与地名仲裁细节
  images/                         README 用截图
```

> 说明：仓库只保留源码与必要的贴图/矢量输入。`Assets/RealityAnchor/Fonts/`（预烘 SDF 字体，约 33 MB）、`Materials/`、`*.asset`（Udon 程序资产）由 Builder 运行后自动生成，不入库；`SIMKAI.TTF` 系第三方商业字体（华文楷体），不随仓库分发。

## 快速开始

### 环境

- Unity **2022.3.22f1**（其它 2022.3 LTS 一般也可）
- 用 **VRChat Creator Companion (VCC)** 创建 Worlds 项目：
  - `com.vrchat.worlds` **3.10.1**（含 UdonSharp）
  - `com.unity.textmeshpro` 3.0.6（Worlds SDK 依赖自带）
- 一个中文字体 TTF：默认使用 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`（华文楷体）。请自行准备任意合法可用的中文 TTF 放到该路径，或修改 `RealityAnchorBuilder.cs` 里的 `FontSrcPath` 常量指向你的字体（建议用思源黑体/Noto Sans SC 等开源字体；字重越大越好，面板是粗体）。

### 装进你的世界

1. 复制本仓库的 `Assets/RealityAnchor` 整个文件夹到你的 Unity 工程 `Assets/RealityAnchor`（覆盖同名目录）。
2. 复制本仓库的 `MapData/china_polys.txt`、`MapData/china_prov.txt`、`MapData/prov_anchors.txt` 到工程根目录下 `MapData/`（与 `Assets/` 平级）。
3. 打开含 `VRCWorld` 出生点物体的场景。
4. 执行菜单 **工具 → 现实锚点 → 生成面板到博物馆场景**（菜单文案沿用原工程；批处理等同入口：`RealityAnchorBuilder.BuildFromBatch`）。
   - Builder 会在场景里生成/更新唯一根节点 `[现实锚点]`（已存在则沿用旧位置；首次生成放在 VRCWorld 出生点前方 2.4 m、上方 1.5 m）。
   - 面板含：左侧「显示我的位置」开关、中国政区图、右侧世界地图、16 个玩家槽文字、省份框选层。
5. 在 VRChat SDK 控制面板里 **Build & Upload**。要移动整个面板，直接拖场景里的 `[现实锚点]` 根节点即可。

> 提示：面板宽 2.2 m、高约 1.57 m，按 VRChat 平均身高 1.2 m 标定；如果放在别处，保证下沿不贴地即可。

### 房间内使用

- 进入房间后默认**不显示**任何人位置（左侧开关处于关闭状态）。
- 每个玩家自己点击左侧「显示我的位置」开关，自己的槽位才会开始查询 IP 并显示。
- 玩家需要在自己的 VRChat 设置里开启 **「允许不受信任的链接」（Allow Untrusted URLs）**，否则四个第三方定位接口会被拦截，面板显示「定位失败」。
- 面板为英文玩家名直接显示原 ID；定位到境外或机房/加速器出口时，右侧世界地图显示「国家 · 玩家名」，出口带「（出口）」。

## 构建与自检（批处理 / 自动化）

`RealityAnchorBuilder` / `RealityAnchorQA` 等提供批处理入口，方便改完表或脚本后一键回归（日志里的 `[RA]`、`[QA]`、`[RA自检]`、`[PLAYTEST]` 为关键标记）：

| 入口（`-executeMethod`） | 作用 | 通过标志 |
|---|---|---|
| `RealityAnchorBuilder.CompileUdonFromBatch` | 编译 Udon 程序集 | `[RA-U#] 诊断错误数=0`，无 `not exposed` / `error CS` |
| `RealityAnchorBuilder.BuildFromBatch` | 生成面板到场景 | `城市归属缺失 0 个`、`字体预烘 … 缺字=无`、`城市表 338 条` |
| `RealityAnchorQA.RunFromBatch` | 场景/字段/字体/贴图体检（50 项） | 50 行 `[QA]` 无 `失败/不一致/✗` |
| `RealityAnchorQA.CityAuditFromBatch` | 338 个城市坐标落省自检 | `坐标落省不符：0 条` |
| `RealityAnchorQA.GeoAuditFromBatch` | 地名仲裁复算 | 各样本输出与期望一致 |
| `RAPlayTest.RunFromBatch` | Play 模式自动探针（单客户端） | 7 段判定全部「通过」、第四源矩阵 8/8 |

批处理示例（路径按你的环境改）：

```powershell
& "D:\UnityHub\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "E:\path\to\YourWorld" `
  -executeMethod RealityAnchorBuilder.BuildFromBatch -quit -logFile build.log
```

改定位逻辑后重点跑 `RAPlayTest.RunFromBatch`，它会在 Play 模式下发射 `DebugRegionTest`（港澳台 + 中文地名样本）、`DebugFourthMatrix`（第四源裁决矩阵）、`ToggleMyShow`（开关切换）、`DebugExitDemo`、`DebugDistrictDemo`、`DebugDistrictDemoGansu`、`DebugFourthDemo` 并检查面板文字与框选状态。

## 数据与定位说明

- 定位链路、四源仲裁规则、地名匹配、港澳台/区县/出口标记的完整说明见 [docs/LOCATION-PIPELINE.md](docs/LOCATION-PIPELINE.md)。
- 模块结构（面板/槽位/Builder/QA/着色器/贴图通道）见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。
- 本面板不会把玩家 IP 发给作者或任何中间服务器：每个客户端直接请求上面列出的公开 IP 接口，面板只同步 `省 / 市 / 区县 / 出口标记` 与玩家显示名。

## 已知限制

- **只到 IP 级别**：共享出口、NAT、手机基站、校园/公司网关都会让位置偏到出口所在地；开了加速器会显示加速器节点（标「（出口）」），这是 IP 定位固有限制。
- **必须开启不受信任链接**：四个接口域名不在 VRChat 默认信任列表内。
- **同客户端限流**：VRChat 的字符串下载同一客户端约 5 秒一次，多人同时进房时查询会排队；链路已带超时（15 秒）与失败重试。
- **覆盖范围**：中国城市表覆盖全国 337 个地级行政区（+敦煌）；省直辖县级市（仙桃、潜江、石河子等）和普通县级市未收录，会回落到地级/省会；区县精度仅北京/天津/上海/重庆/兰州/白银。
- **验证范围**：离线 50 项 QA、城市落省自检、地名仲裁复算、单客户端 ClientSim Play 探针全部通过；**真实 VRChat 多人同房**（非信任链接、限流排队、不同运营商）尚未自动化验证，需要实机确认。
- 字体与第三方模型/资源不随仓库分发；世界地图底图受原图版权/标准地图规定约束，详见 [NOTICE.md](NOTICE.md)。

## 许可证

- 本仓库自有代码与文档：**MIT License**（见 [LICENSE](LICENSE)）。
- 地图底图、字体、数据来源等第三方内容：见 [NOTICE.md](NOTICE.md)。

## 作者

zscr（张氏传人）· 最初为 VRChat 地图 ZSCRMuseum 的「现实锚点」面板开发。
