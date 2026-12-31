# 现实锚点 Reality Anchor · VRChat 房间位置面板

> **项目性质：VRChat 游戏内工具** —— 运行在 VRChat 世界内部的 UdonSharp 面板，不是独立软件、桌面应用、App 或网页服务；不是 VRChat 官方产品，与 VRChat Inc. 无关联。
>
> **制作说明：AI 辅助制作** —— 作者 zscr 负责需求设计、测试验证与发布；代码、调试、数据表整理与文档在 AI 编程助手（DeepSeek V4.1 Flash）辅助下完成。运行时不调用任何 AI 服务。
>
> **用到什么**：Unity 2022.3.22f1 · VRChat Worlds SDK 3.10.1（UdonSharp）· TextMeshPro 3.0.6 · 自写 ShaderLab 着色器 · Python 3 + NumPy + Pillow；地图来自自然资源部标准地图服务与 GS(2021)5443《世界地图》；定位使用 ipwho.is / api.ip.sb / ip.zxinc.org / myip.ipip.net 四个公开接口；源码构建需自备合法中文字体，成品安装包已内置开源字体 Noto Sans CJK SC Bold（SIL OFL 1.1）。详见 [NOTICE.md](NOTICE.md)。
>
> **免责声明**：按「现状」提供，不保证定位准确、接口可用或版本兼容；IP 定位只能到网络出口（开加速器会显示出口并标「（出口）」）；地图贴图为游戏内二次渲染，不是标准地图/测绘成果，再分发或商用请自行核实授权与合规；完整制作说明与免责声明见 [DISCLAIMER.md](DISCLAIMER.md)。

一个不依赖服务器的 VRChat 世界面板：玩家进入房间后，客户端自动按自己的公网 IP 定位，在一张铺满面板的中国政区图上**框出所有有玩家所在的省份**，并在图上写出 `省 市 [区县] · 玩家名`；右侧并排一张官方标准世界地图，境外玩家或加速器出口落到世界地图上（带「（出口）」标记）。

![多人效果预览](docs/images/preview_many.png)

> 由作者 ZSCRMuseum 地图工程里的「现实锚点」模块整理开源，对应工程内 build96 版本（Unity 2022.3.22f1 / VRChat Worlds SDK 3.10.1）。

## 直接下载使用（推荐，不用装源码）

> 不想碰 Builder、MapData 和字体？直接下载成品安装包：**[RealityAnchor_v1.5.0.unitypackage](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/download/v1.5.0/RealityAnchor_v1.5.0.unitypackage)**

1. 把 `.unitypackage` 拖进 Unity 工程（`Assets → Import Package → Custom Package`），点 `Import All`。
2. 打开 `Assets/RealityAnchor/RealityAnchor.prefab`，拖进你的 VRChat 世界场景。根节点 `[现实锚点]` 就是整个面板，可直接拖动/旋转；整体约 5.2 m × 1.6 m（中国地图宽 2.2 m 位于预制体原点并居中、世界地图在画面右侧、显示开关在画面左侧；正面朝根节点局部 +Z）。建议把中国地图中心放在约 1.0~1.2 m 高、正面朝向玩家。
3. 按 VRChat SDK 正常流程 **Build & Upload** 即可使用，无需运行 Builder、无需 MapData、无需另配字体。

安装包已包含：自包含预制体（18 个 UdonBehaviour 及对应编译程序资产、全部材质/贴图/着色器）、离线数据表、预烘好的 Noto Sans CJK SC Bold 字体资产（SIL OFL 1.1，含许可全文）以及 TextMesh Pro Essential Resources 最小集（TMP Settings、LiberationSans、TMP 着色器等，Unity Companion License）。环境要求：Unity 2022.3.22f1、VRChat Worlds SDK 3.10.1、TextMeshPro 3.0.6。进游戏后玩家仍需在 VRChat 设置中开启「允许不受信任的链接」，并自行点开左侧「显示我的位置」开关。

## 功能特性

- **进房自动定位**：无需点击任何按钮；每个玩家只查询自己的 IP（避免互相查询超时），结果通过 Udon 同步给房间内所有人。
- **默认隐藏、按需显示**：面板左侧有「显示我的位置」开关（默认关闭），玩家点一下才把自己的位置显示在地图上，再点一下隐藏。
- **两人以上的房间**：16 个玩家槽按先到先得占位，玩家离场后自动腾出槽位；所有有玩家的省份都会被框选；同一城市 / 同一省份 / 同一国家自动分组防重叠。
- **官方标准地图底图**：
  - 中国政区图：来自自然资源部标准地图服务（bzdt.ch.mnr.gov.cn）16 档官方 GeoJSON 矢量数据渲染的 4096×2920 贴图，分省设色、清晰省界与地级市界，含南海附图。
  - 世界地图：2021 版对开《世界地图》（GS(2021)5443 号）整理出的 4096×2544 贴图，28 个常见国家带落点坐标。
- **中文地名优先**：中国城市表 **338 条**（覆盖全国 337 个地级行政区 + 敦煌），带英文别名（ipwho.is / ip.sb 的拼音城市名最长匹配）、经纬度、省归属；区县表 **98 条**（覆盖 4 个直辖市与部分重点城市）与 120 条旧称别名（如 江北区/渝北区 → 两江新区）。
- **四源 IP 定位链路**（纯客户端，全部免参数接口）：
  1. `ipwho.is`（主源，英文 JSON）
  2. `api.ip.sb/geoip/`（备源）
  3. `ip.zxinc.org`（纯真 IP 库，中文 `中国–省–市–区县` 复核）
  4. `myip.ipip.net`（ipip.net，中文 `中国 省 市 运营商` 复核）
  - 中文地名按「市名段 token」优先、最长命中；第四源带同省校验；超时/报错自动降级与失败重试（详见 [docs/LOCATION-PIPELINE.md](docs/LOCATION-PIPELINE.md)）。
- **细节处理**：港澳台按 IP 库国家码直判（不会被「最近城市」误判成深圳/珠海）；直辖市与部分重点城市显示区县；机房/加速器出口标注「（出口）」。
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

> 提示：面板整体宽约 5.2 m、高约 1.6 m（中国地图宽 2.2 m + 右侧世界地图约 2.5 m + 左侧显示开关），按 VRChat 平均身高 1.2 m 标定；如果放在别处，保证下沿不贴地即可。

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

改定位逻辑后重点跑 `RAPlayTest.RunFromBatch`，它会在 Play 模式下发射 `DebugRegionTest`（港澳台 + 中文地名样本）、`DebugFourthMatrix`（第四源裁决矩阵）、`ToggleMyShow`（开关切换）、`DebugExitDemo`、`DebugDistrictDemo`、`DebugFourthDemo` 并检查面板文字与框选状态。

## 数据与定位说明

- 定位链路、四源仲裁规则、地名匹配、港澳台/区县/出口标记的完整说明见 [docs/LOCATION-PIPELINE.md](docs/LOCATION-PIPELINE.md)。
- 模块结构（面板/槽位/Builder/QA/着色器/贴图通道）见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。
- 本面板不会把玩家 IP 发给作者或任何中间服务器：每个客户端直接请求上面列出的公开 IP 接口，面板只同步 `省 / 市 / 区县 / 出口标记` 与玩家显示名。

## 已知限制

- **只到 IP 级别**：共享出口、NAT、手机基站、校园/公司网关都会让位置偏到出口所在地；开了加速器会显示加速器节点（标「（出口）」），这是 IP 定位固有限制。
- **必须开启不受信任链接**：四个接口域名不在 VRChat 默认信任列表内。
- **同客户端限流**：VRChat 的字符串下载同一客户端约 5 秒一次，多人同时进房时查询会排队；链路已带超时（15 秒）与失败重试。
- **覆盖范围**：中国城市表覆盖全国 337 个地级行政区（+敦煌）；省直辖县级市（仙桃、潜江、石河子等）和普通县级市未收录，会回落到地级/省会；区县精度仅覆盖 4 个直辖市与部分重点城市。
- **验证范围**：离线 50 项 QA、城市落省自检、地名仲裁复算、单客户端 ClientSim Play 探针全部通过；**真实 VRChat 多人同房**（非信任链接、限流排队、不同运营商）尚未自动化验证，需要实机确认。
- 源码仓库的字体与其他第三方模型/资源不随仓库分发（成品安装包已内置开源字体 Noto Sans CJK SC Bold 与其 OFL 许可，以及 TMP Essential Resources 最小集）；世界地图底图受原图版权/标准地图规定约束，详见 [NOTICE.md](NOTICE.md)。

## 制作说明、用到的技术与免责声明（完整摘要）

### 项目性质

- 本项目是 **VRChat 游戏内工具**：运行在 VRChat 世界内部的 **UdonSharp 面板 / 世界组件**，玩家在 VRChat 房间内观看和交互。
- **不是**独立软件、桌面应用、手机 App、网页服务、网站、浏览器插件、后端 API 或 SaaS；**没有自有服务器、数据库或账号系统**。
- **不是 VRChat 官方产品**，与 VRChat Inc. 没有任何隶属、合作、赞助或背书关系。

### 制作方式（AI 辅助声明）

- **作者 zscr（张氏传人）**：负责需求设计、功能取舍、验收标准、场景测试与开源发布。
- **AI 编程助手（DeepSeek V4.1 Flash）**：辅助完成 C# / UdonSharp 运行时与 Editor 脚本、ShaderLab 着色器、数据表扩充与校对、Python 贴图渲染脚本、QA / 预览工具、文档撰写与仓库整理。
- AI 输出可能存在错误、遗漏或过时内容；本项目按“现状（AS IS）”提供。运行在 VRChat 内时**不调用任何 AI 模型或 AI 服务**，也不向 AI 服务上传玩家数据。

### 用什么做的：开发与运行环境

| 类别 | 工具 / 技术 | 版本或说明 | 用途 |
|---|---|---|---|
| 游戏引擎 | Unity Editor | 2022.3.22f1（2022.3 LTS） | 场景编辑、Editor 脚本、构建与上传 |
| 世界管理 | VRChat Creator Companion（VCC） | 通过 VCC 管理包 | 创建 / 维护 VRChat Worlds 工程 |
| VRChat SDK | `com.vrchat.worlds`（含 `com.vrchat.base`、Udon / UdonSharp、SDK3） | 3.10.1 | 世界运行时、`VRCStringDownloader`、`VRCUrl`、玩家与同步 API |
| 文字渲染 | Unity TextMeshPro | 3.0.6 | 面板位置文字、SDF 字体预烘 |
| 着色器 | Unity ShaderLab（自写） | `RA_ProvinceHL.shader`、`RA_SwitchUI.shader` | 省份框选、显示开关 UI |
| 贴图生成 | Python 3 + NumPy + Pillow | `tools/render_official_cn.py` | 官方 GeoJSON + DataV 市界 → 4096×2920 中国地图贴图 |
| 本地自检 | Unity Play Mode + VRChat ClientSim（单客户端） | `RAPlayTest`、`RealityAnchorQA`、`WorldAudit` | 离线 QA、数据自检、预览渲染、运行时探针；**非真实多人环境** |
| 字体 | 源码构建：合法中文字体 TTF（用户自备）；成品安装包：Noto Sans CJK SC Bold（SIL OFL 1.1） | 源码默认示例 `SIMKAI.TTF`（华文楷体，不随仓库分发）；成品包内置 Noto 字体资产、OTF 与 OFL 许可全文 | 生成 SDF 字体 |
| 版本管理 | Git / GitHub | `zscrcn/ZSCR-RealityAnchor` | 版本管理与开源托管 |

> 以上工具、SDK 与商业字体均不包含在本仓库中，需按各自官方许可自行安装；成品安装包额外内置开源字体 Noto Sans CJK SC Bold（OFL 1.1）与 TMP Essential Resources 最小集（Unity Companion License）。

### 用到什么：数据、接口与第三方内容

| 内容 | 来源 / 地址 | 说明与约束 |
|---|---|---|
| 中国政区图底图与矢量 | 自然资源部标准地图服务（`bzdt.ch.mnr.gov.cn`）16 档官方 GeoJSON | 二次渲染为游戏贴图；不是标准地图/测绘成果；不得删改国界、省界、南海诸岛等要素 |
| 地级市界线 | 阿里云 DataV.GeoAtlas（`datav.aliyun.com`） | 仅作省面内部装饰性细线，省界/国界以官方数据为准 |
| 世界地图底图 | 2021 版对开《世界地图》（审图号 **GS(2021)5443 号**） | 扫描件裁切、清理图例后整理为 4096×2544 贴图；版权归原出版方；再分发/商用请核实授权 |
| 主源 IP 定位 | `https://ipwho.is/` | 英文 JSON：国家/地区/城市/经纬度/机房标记 |
| 备源 IP 定位 | `https://api.ip.sb/geoip/` | 英文 JSON：主源失败/超时降级 |
| 第三源 IP 定位 | `https://ip.zxinc.org/api.php?type=json` | 纯真 IP 库：中文省市区县复核 |
| 第四源 IP 定位 | `https://myip.ipip.net/` | ipip.net：中文省市复核 |
| 字体 | 默认路径 `SIMKAI.TTF`（华文楷体） | 第三方商业字体，**不随仓库分发**；使用者自行准备合法授权字体 |
| 城市/区县等数据表 | 公开行政区划资料、公开 IP 归属样本与项目实测整理 | 338 城市 + 98 区县（120 别名）+ 34 省级 + 28 境外国家；仅供参考，非官方数据 |
| 自制内容 | 项目自写 C# / UdonSharp / Shader / Python / UI 贴图 / 文档 / 预览图 | 自有部分按 MIT 发布（预览图含第三方地图/字体内容） |

**运行时隐私**：无作者自建服务器；每个玩家客户端只请求自己的公网 IP 归属（第三方接口可能按其隐私政策记录请求 IP）；房间内通过 VRChat 同步的只有槽位状态、玩家标识/显示名、省/市/区县/国家、出口标记与开关状态等，**不包含完整 IP 地址**。

### 主要免责声明

1. **按现状提供**：不附带任何明示或默示保证（适销性、特定用途适用性、不侵权、准确性、完整性、可用性、兼容性等）。
2. **责任限制**：作者、贡献者及 AI 工具提供方不对使用或无法使用本项目导致的任何直接/间接损失负责（含数据丢失、工程损坏、世界审核被拒/下架、隐私或合规纠纷、第三方接口限流/费用等）。
3. **IP 定位限制**：只到网络出口所在地；NAT、共享出口、基站、校园/公司网、代理、VPN、加速器都会偏移；加速器出口会显示出口位置并标「（出口）」；港澳台按数据源国家码直判；未覆盖地区会回落或失败。
4. **功能与兼容性限制**：338 城市不含省直辖县级市与普通县级市；区县仅覆盖 4 个直辖市与部分重点城市；境外仅 28 国落点；四个接口域名不在 VRChat 默认信任列表，玩家必须开启「允许不受信任的链接」；VRChat 字符串下载同客户端约 5 秒限流，16 人同时进房可能排队/超时/失败；真实 VRChat 多人同房尚未自动化验证。
5. **地图合规**：本项目贴图不是标准地图、不提供审图号；公开上传 VRChat 世界、修改或再分发地图前，请自行遵守《地图管理条例》等规定并确认地图/字体/接口授权；相关责任由使用者承担。
6. **禁止滥用**：不得将本项目用于跟踪、人肉、骚扰、歧视、地域攻击或其他违法违规用途；公开房间使用请自行评估隐私影响并取得参与者同意。
7. **商标与无关联**：VRChat / UdonSharp / VRChat SDK 归 VRChat Inc.，Unity / TextMeshPro 归 Unity Technologies，其余地图、接口、字体名称归各自权利人；本项目与它们无关联、未获赞助或背书。

> 完整条款：[DISCLAIMER.md](DISCLAIMER.md) · 第三方数据与授权：[NOTICE.md](NOTICE.md) · 开源许可：[LICENSE](LICENSE)

## 许可证

- 本仓库自有代码与文档：**MIT License**（见 [LICENSE](LICENSE)）。
- 地图底图、字体、数据来源等第三方内容：见 [NOTICE.md](NOTICE.md)。
- 完整制作说明与免责声明：见 [DISCLAIMER.md](DISCLAIMER.md)。

## 作者

zscr（张氏传人）· 最初为 VRChat 地图 ZSCRMuseum 的「现实锚点」面板开发。
