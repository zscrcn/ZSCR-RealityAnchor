# 制作说明与免责声明 · Reality Anchor

> 最后更新：2026-12-31
>
> 适用范围：本仓库（`zscrcn/ZSCR-RealityAnchor`）内全部代码、着色器、贴图、矢量数据、数据表、工具脚本、文档与预览图，以及由本仓库构建并放入 VRChat 世界的「现实锚点 Reality Anchor」面板（以下统称“本项目”）。

## 1. 项目性质：VRChat 游戏内工具

- 本项目是一个 **VRChat 游戏内工具**：运行在 VRChat 世界内部的 **UdonSharp 面板 / 世界组件**，由玩家在 VRChat 房间内直接观看和交互。
- 本项目**不是**独立软件、桌面应用、手机 App、网页服务、网站、浏览器插件、后端 API 或 SaaS；**没有自有服务器、数据库或账号系统**。
- 使用路径：把 `Assets/RealityAnchor` 与 `MapData` 放入一个 VRChat Worlds Unity 工程，通过 VRChat Creator Companion（VCC）安装所需的 VRChat Worlds SDK，在 Unity 编辑器中使用 Builder 生成面板，再通过 VRChat SDK 的 **Build & Upload** 上传到 VRChat 世界。
- 本项目**不是 VRChat 官方产品、官方插件或官方支持的世界组件**，与 VRChat Inc. 没有任何隶属、合作、赞助或背书关系。

## 2. AI 辅助制作说明

- **需求与发布**：功能需求、交互与视觉取舍、验收标准、场景测试与开源发布由作者 **zscr（张氏传人）** 负责。
- **AI 辅助范围**：项目代码（C# / UdonSharp 运行时脚本、Unity Editor 脚本）、ShaderLab 着色器、数据表扩充与校对、Python 贴图渲染脚本、QA / 自检 / 预览工具、README 与文档、开源整理与发布材料，均在 **AI 编程助手（DeepSeek V4.1 Flash）** 辅助下完成；AI 参与了代码编写、调试、数据处理、文档撰写与仓库整理。
- **AI 不负责**：AI 不是项目作者、版权人或发布者，不对项目内容作任何担保，也不对使用后果承担责任。
- **风险提示**：AI 输出可能包含错误、遗漏、过时信息、不兼容写法或与特定环境不匹配的内容。本项目按“现状（AS IS）”提供，使用者应在自己的 Unity / VRChat 工程中自行审查代码、编译 Udon、运行 QA 并在实机验证后再上传发布。
- **运行时不使用 AI**：本项目运行在 VRChat 内时**不调用任何 AI 模型或 AI 服务**，也不向任何 AI 服务上传玩家数据。

## 3. 用什么做的：开发与运行环境

| 类别 | 工具 / 技术 | 版本或说明 | 用途 |
|---|---|---|---|
| 游戏引擎 | Unity Editor | **2022.3.22f1**（2022.3 LTS；其他 2022.3 版本未做完整验证） | 场景编辑、材质/贴图导入、Editor 脚本、Build & Upload |
| 世界管理 | VRChat Creator Companion（VCC） | 通过 VCC 管理 VRChat 包 | 创建/维护 VRChat Worlds 工程 |
| VRChat SDK | `com.vrchat.worlds`（含 `com.vrchat.base`、Udon / UdonSharp、SDK3 组件） | **3.10.1** | 世界运行时、`VRCStringDownloader`、`VRCUrl`、玩家/同步 API |
| 运行时脚本 | C# + UdonSharp | 随 VRChat Worlds SDK 3.10.1 | 面板主控、16 个玩家槽位、开关按钮、定位链路 |
| 编辑器脚本 | Unity Editor C# | Unity 2022.3.22f1 | 一键生成面板（Builder）、数据表写入、QA 体检、离线预览 |
| 文字渲染 | Unity TextMeshPro（TMP） | **3.0.6**（`com.unity.textmeshpro`） | 面板位置文字、SDF 字体预烘与图集 |
| 着色器 | Unity ShaderLab（自写） | `RA_ProvinceHL.shader`、`RA_SwitchUI.shader` | 省份框选（距离场描边）、显示开关 UI；不依赖第三方 Shader 包 |
| 贴图生成 | Python 3 + NumPy + Pillow（PIL） | `tools/render_official_cn.py` | 将官方 GeoJSON 与 DataV 市界渲染为 4096×2920 的 `RA_ChinaMap / RA_ChinaProv / RA_ChinaDist` |
| 离线预览与自检 | Unity Editor + `WorldAudit` / `RealityAnchorQA` | 仓库内脚本 | 静态 50 项体检、数据自检、16 人预览渲染 |
| 本地运行时自检 | Unity Play Mode + VRChat ClientSim | 单客户端模拟 | `RAPlayTest` 自动探针；**不是**真实 VRChat 多人环境 |
| 字体（源码构建） | 任意合法中文字体 TTF | 默认示例路径为 `SIMKAI.TTF`（华文楷体，**不随仓库分发**）；推荐思源黑体 / Noto Sans SC 等开源字体（SIL OFL） | 生成面板 SDF 字体 |
| 字体（成品安装包） | Noto Sans CJK SC Bold | SIL Open Font License 1.1；仅 `RealityAnchor_v1.5.0.unitypackage` 内置（含 OTF 与 OFL 全文） | 预烘可分发 SDF 字体 `RA_NotoSansCJK SDF.asset` |
| TMP Essential Resources | TextMeshPro 3.0.6 最小集 | Unity Companion License；仅成品安装包内置（TMP Settings / LiberationSans / 着色器） | 成品包开箱渲染文字 |
| 版本管理 / 托管 | Git、GitHub | 仓库 `zscrcn/ZSCR-RealityAnchor` | 代码版本管理、Issue 与发布 |

> 说明：Unity 编辑器、VRChat SDK、VCC、VRChat 客户端、VRChat ClientSim 与商业字体均**不包含在本仓库中**，需按各自官方许可自行获取与安装。本仓库只包含本项目自有源码、脚本、自制贴图、文档，以及第三方地图/矢量数据渲染结果和必要的数据文件。成品安装包 `RealityAnchor_v1.5.0.unitypackage` 额外内置开源字体 Noto Sans CJK SC Bold（SIL OFL 1.1）与 TMP Essential Resources 最小集（Unity Companion License），详见 [NOTICE.md](NOTICE.md)。

## 4. 用到什么：数据、接口与第三方内容

完整第三方说明见 [NOTICE.md](NOTICE.md)，以下为摘要：

### 4.1 中国地图

- **中国政区底图与矢量**：来自**自然资源部标准地图服务**（<http://bzdt.ch.mnr.gov.cn/>）提供的官方标准地图矢量数据（16 档 GeoJSON，包含省级政区、省界、海岸线、岛礁及南海诸岛等要素），由 `tools/render_official_cn.py` 二次渲染为游戏内贴图。
- **地级市界线**：来自**阿里云 DataV.GeoAtlas**（<https://datav.aliyun.com/portal/school/atlas/area_selector>），只作为省面内部装饰性细线绘制，省界/国界以官方标准地图数据为准。
- **仓库内文件**：`Assets/RealityAnchor/Textures/RA_ChinaMap.png`、`RA_ChinaProv.png`、`RA_ChinaDist.png`、`MapData/china_polys.txt`、`MapData/china_prov.txt`、`MapData/prov_anchors.txt`。

### 4.2 世界地图

- `Assets/RealityAnchor/Textures/RA_WorldMap.png`：由 **2021 版对开《世界地图》（审图号 GS(2021)5443 号）** 扫描图裁切、清理图例后整理得到的 4096×2544 游戏内展示贴图；底图版权与使用限制归原出版方 / 标准地图服务所有，再分发或商用前请自行核实授权。

### 4.3 运行时 IP 定位服务（玩家客户端直连）

| 顺序 | 服务 | 请求地址 | 返回与用途 |
|---|---|---|---|
| 主源 | ipwho.is | `https://ipwho.is/` | 英文 JSON：国家码、地区、城市、经纬度、`connection.is_hosting` 等 |
| 备源 | api.ip.sb | `https://api.ip.sb/geoip/` | 英文 JSON：主源失败/超时后降级 |
| 第三源 | 纯真 IP 库（zxinc） | `https://ip.zxinc.org/api.php?type=json` | 中文 `中国–省–市[–区县]`，国内城市/区县复核 |
| 第四源 | ipip.net | `https://myip.ipip.net/` | 中文纯文本 `中国 省 市 运营商`，纯真未到区县时复核地市 |

- 四个地址是写死在面板槽位中的常量（Udon 不支持运行时 `new VRCUrl(string)`），**没有任何自有后端、API Key 或代理服务器**。
- 四个域名目前**不在 VRChat 默认受信任链接列表**中，玩家需要在 VRChat 设置中开启 **「允许不受信任的链接 / Allow Untrusted URLs」**，否则请求被拦截，面板显示「定位失败」。
- 各服务的可用性、免费额度、限流规则、返回格式、使用条款与隐私政策由各运营方决定；本项目与它们**无隶属、合作或背书关系**，也不保证其持续可用或结果准确。

### 4.4 字体

- Builder 默认使用 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`（**华文楷体**）生成面板 SDF 字体。该字体属于第三方商业字体，**字体文件与预烘生成的 `RA_SIMKAI SDF.asset` 均不包含在本仓库中**。
- 使用者必须自行准备具有合法使用授权的中文字体，放到默认路径或修改 `RealityAnchorBuilder.cs` 中的 `FontSrcPath` 常量；推荐使用思源黑体 / Noto Sans SC 等 SIL OFL 开源字体。
- 成品安装包 `RealityAnchor_v1.5.0.unitypackage` 改用 **Noto Sans CJK SC Bold**（SIL Open Font License 1.1）预烘字体资产 `RA_NotoSansCJK SDF.asset`，并随包附带 `NotoSansCJKsc-Bold.otf` 与 `LICENSE-NotoSansCJK.txt`；该字体不在 MIT 许可范围内，再分发或修改须遵守 OFL 1.1。

### 4.5 数据表与自制资源

- **城市表 338 条**（全国 337 个地级行政区 + 敦煌）、**区县表 98 条 / 120 条别名**（4 个直辖市与部分重点城市）、**省级 34 项**、**世界国家落点 28 个**、**省份多边形与坐标锚点**：由作者 / AI 根据公开行政区划资料、公开 IP 归属地样本与项目实测结果整理校对，**仅供游戏内位置展示参考**，不是官方行政区划数据、测绘成果或 GIS 数据。
- 两套自写着色器（`RA_ProvinceHL.shader`、`RA_SwitchUI.shader`）、开关 UI 贴图（`RA_SwitchCard / Track / Knob.png`）、所有 C#/UdonSharp 代码与文档：项目自制（AI 辅助），自有部分按 MIT 许可发布。
- 预览图（`docs/images/*.png`）：由项目内置 `WorldAudit` 在 Unity 编辑器中离线渲染生成，用于展示效果。

### 4.6 商标与无关联声明

- **VRChat**、**VRChat SDK**、**UdonSharp**、**Udon**、**VRChat Creator Companion** 等名称、标识与相关资产归 **VRChat Inc.** 所有；本项目与 VRChat Inc. 无任何关联，未获其赞助或背书。
- **Unity**、**TextMeshPro** 等归 **Unity Technologies** 或其关联公司所有。
- **自然资源部标准地图服务**、**阿里云 DataV.GeoAtlas**、**ipwho.is**、**api.ip.sb**、**纯真 IP 库（zxinc）**、**ipip.net**、**华文楷体**、**Noto Sans CJK**及其他第三方名称/服务/字体分别归各自权利人所有。
- 本项目不包含 VRChat Worlds SDK、VRChat Base SDK、UIManager 等第三方包；仓库中出现的第三方名称仅用于说明数据来源与兼容环境。

## 5. 运行时数据与隐私说明

- **无自有服务器**：本项目没有作者自建的后端、数据库、统计上报或遥测服务。每个玩家客户端只通过 VRChat 的 `VRCStringDownloader` 直接请求第三方公开接口，查询**自己的公网 IP 归属**。
- **不上传 IP 给作者**：请求直接发往上述第三方接口，作者无法看到、也不收集玩家的 IP 地址；但第三方接口运营方可能按其隐私政策记录请求来源 IP、请求时间、User-Agent 等信息，请自行查阅其条款。
- **房间内同步的数据**：通过 VRChat / Udon 同步机制在房间内共享的字段仅包括：槽位占用状态、VRChat 玩家标识、玩家显示名、定位结果（省 / 市 / 区县 / 国家）、加速器/机房出口标记、开关显示状态等；**不包含完整 IP 地址**。这些信息对同房间玩家可见，这是实现多人地图显示的必需机制。
- **隐私提醒**：在 VRChat 房间中显示真实地理位置可能暴露隐私。使用者应自行评估风险，在公开/多人房间使用前取得参与者同意，并遵守当地法律法规与 VRChat 社区规则；**严禁用于跟踪、人肉搜索、骚扰、歧视、地域攻击或其他违法违规用途**。

## 6. IP 定位准确性、可用性与已知限制（不保证条款）

- **只能定位到网络出口**：IP 定位结果反映的是公网出口所在地，不是玩家实际物理位置。共享出口、运营商 NAT、手机基站、校园网/公司网关、代理、VPN、游戏加速器都会使位置偏移；使用加速器时通常显示加速器出口所在城市/国家，并在文字后标注「（出口）」。
- **港澳台**：按数据源返回的 `country_code`（HK / MO / TW）直接判定省区，避免被“最近城市”误判到深圳/珠海，但仍取决于数据源返回是否正确。
- **覆盖范围有限**：中国城市表 338 条 = 337 个地级行政区 + 敦煌；**不含**省直辖县级市（仙桃、潜江、天门、神农架、济源、石河子等）和普通县级市；区县精度只覆盖 4 个直辖市与部分重点城市；境外仅支持 28 个常见国家的世界地图落点。未覆盖地区会回落到省会/省级或无法显示。
- **依赖第三方接口**：四个公开接口可能限流、改版、返回异常/乱码、失效或停止服务；结果可能延迟、失败、只到省级或显示「定位失败」。
- **VRChat 限流**：VRChat 字符串下载同一客户端约 5 秒一次，16 人同时进房时请求会排队；链路带有 15 秒超时与重试，但个别玩家仍可能需要等待或重试后才能显示结果。
- **测试范围**：已验证离线 50 项 QA、338 城市落省自检、地名仲裁复算、ClientSim 单客户端 Play 探针；**真实 VRChat 多人同房**（不同运营商、加速器出口、非信任链接、限流排队等）尚未自动化验证，需要实机确认。
- **非专业用途**：所有定位结果仅供 VRChat 游戏内娱乐/社交展示，**不得用于导航、测绘、救援、执法、身份核验、商业风控或其他专业/法律用途**。

## 7. 地图合规特别声明

- 本仓库中的中国政区图是依据官方标准地图矢量数据二次渲染的**游戏内展示贴图**，世界地图是依据 GS(2021)5443 号标准地图扫描件整理的**游戏内展示贴图**；二者均**不是标准地图、不是测绘成果、不提供审图号**，也**不得**作为地图审核、出版、导航、边界认定或任何官方用途的依据。
- 使用、修改、再分发本仓库中的地图贴图或以其制作 VRChat 世界并公开上传时，请自行遵守《中华人民共和国地图管理条例》《地图审核管理规定》《公开地图内容表示规范》及自然资源部标准地图服务的使用要求：
  - 不得删改、裁切、遮挡、破坏或弱化国界线、省界线、海岸线、南海诸岛、钓鱼岛、赤尾屿、台湾、藏南、阿克赛钦等地图要素；
  - 不得改变地图的比例、位置关系或添加错误领土/边界表述；
  - 不得标注虚假审图号或冒充标准地图；
  - 用于公开发布、传播、出版或经营性用途时，应自行确认是否需要送审或取得授权。
- 世界地图原图的审图号 `GS(2021)5443` 属于原图出版方，**不意味着对本项目衍生贴图或对使用者的 VRChat 世界的审核、许可或认可**；再分发或商业使用前请自行核实底图版权与授权。
- 因使用、修改、再分发本项目地图内容产生的任何合规与版权责任，由使用者自行承担。

## 8. 免责声明与责任限制

1. **按现状提供**：本项目及所有代码、数据、贴图、文档均按 **“现状 / AS IS”** 和 **“现有 / AS AVAILABLE”** 提供，不附带任何明示或默示保证，包括但不限于：适销性、特定用途适用性、不侵权、准确性、完整性、及时性、可用性、安全性、兼容性或错误将被修复。
2. **责任限制**：在适用法律允许的最大范围内，作者 zscr、贡献者及 AI 工具提供方不对因使用或无法使用本项目而产生的任何直接、间接、附带、特殊、惩罚性或后果性损害承担责任，包括但不限于：数据丢失、Unity 工程损坏、VRChat 世界审核被拒/被下架/账号受限、定位错误或隐私泄露引发的纠纷、地图/字体/接口合规处罚、第三方接口费用或限流损失、设备或账号损失。
3. **使用者自担风险**：使用者应自行确认所在地区法律法规、VRChat 平台条款与社区规范、VRChat SDK / VCC 许可、第三方接口条款、地图与字体授权，以及其使用场景的合规性。如不同意上述任何条款，请勿下载、安装、修改或使用本项目。
4. **无官方关联**：本项目不是 VRChat 官方项目，也不代表 VRChat Inc.、Unity Technologies、自然资源部标准地图服务、阿里云、各 IP 数据和字体运营方的立场或观点。
5. **兼容性**：不保证与所有 Unity / VRChat SDK / VCC 版本兼容；升级依赖后可能出现编译或运行问题，需要使用者自行修改适配。
6. **权利通知**：如权利人认为本仓库内容（含 AI 辅助生成或整理的代码、数据、贴图）侵犯其合法权益，请通过 GitHub Issues 或仓库公开联系方式提出，作者核实后将及时删除、替换或调整相关内容。

## 9. 开源许可与文档索引

- **自有代码与文档**（本仓库中未另行注明来源的 C# / UdonSharp / Shader / Python / Markdown 等）：**MIT License**，见 [LICENSE](LICENSE)。
- **第三方地图、数据、接口、字体与商标**：**不在 MIT 许可范围内**，各自受原权利人条款约束，详见 [NOTICE.md](NOTICE.md)。
- 项目介绍与使用方式：[README.md](README.md)
- 模块架构：[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- 定位链路与地名仲裁：[docs/LOCATION-PIPELINE.md](docs/LOCATION-PIPELINE.md)

---

**一句话总结**：这是一个由作者 zscr 设计、测试与发布，在 **AI 编程助手（DeepSeek V4.1 Flash）辅助下制作**的 **VRChat 游戏内位置面板（UdonSharp）**；运行依赖 Unity、VRChat Worlds SDK、TextMeshPro、自写着色器与 Python 工具链，使用官方标准地图底图、公开 IP 定位接口及用户自备字体，**按现状提供、不保证准确与可用、地图与第三方内容存在独立授权与合规要求，请自行评估并承担使用风险**。
