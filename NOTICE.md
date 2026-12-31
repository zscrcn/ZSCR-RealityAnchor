# NOTICE · 第三方数据、开发依赖、地图与商标说明

本项目以 **MIT License** 开源的只是**本项目自有的代码与文档**（见 [LICENSE](LICENSE)）。仓库内还包含或依赖下列第三方内容、数据、工具与商标，它们各自受原权利人的条款约束，**不在 MIT 许可范围内**。本项目与以下任何公司、机构、服务均无隶属、合作、赞助或背书关系。

> 制作说明、AI 辅助声明、隐私说明与完整免责条款见 [DISCLAIMER.md](DISCLAIMER.md)。

## 1. 中国政区图底图与矢量数据

**仓库内文件**
- `Assets/RealityAnchor/Textures/RA_ChinaMap.png`（视觉图，4096×2920）
- `Assets/RealityAnchor/Textures/RA_ChinaProv.png`（R=省号+1，G=隔省界对面省号+1）
- `Assets/RealityAnchor/Textures/RA_ChinaDist.png`（R=到省界距离×4，G=省内最大距离×4）
- `MapData/china_polys.txt`、`MapData/china_prov.txt`（国界/省级政区多边形坐标）
- `MapData/prov_anchors.txt`（由 `RAMapTexture.cs` 从省级多边形生成的标注锚点）
- `tools/render_official_cn.py`（贴图生成脚本）

**来源**
- **自然资源部标准地图服务**（<http://bzdt.ch.mnr.gov.cn/>）提供的官方标准地图矢量数据（16 档 GeoJSON，含省级政区、省界、海岸线、岛礁、南海诸岛等相关要素）。该 GeoJSON 原件不随本仓库分发，需自行从标准地图服务下载到 `MapData/gj16/`（脚本缺数据时不会伪造数据）。
- **地级市界线**：来自**阿里云 DataV.GeoAtlas**（<https://datav.aliyun.com/portal/school/atlas/area_selector>）的公开行政区划边界 JSON（`MapData/datav/`，可选，不随仓库分发）；仅在官方省面内部作为装饰性细线绘制，省界与国界以官方标准地图数据为准。

**使用要求**
- 地图仅用于 VRChat 世界内的位置展示。
- 继续使用、修改或再分发底图时，请遵守《中华人民共和国地图管理条例》《地图审核管理规定》《公开地图内容表示规范》以及标准地图服务的使用声明；**不得删改、裁切、覆盖、破坏或弱化国界线、省界线、海岸线、南海诸岛、钓鱼岛、赤尾屿、台湾、藏南、阿克赛钦等地图要素**；不得添加错误领土/边界表述；不得标注虚假审图号。
- 本项目的贴图为游戏内展示用二次渲染图，**不是标准地图、不是测绘成果、不提供审图号**，不得作为地图审核、出版、导航、边界认定或任何官方用途的依据。
- 用于公开发布、传播、出版或经营性用途时，请自行确认是否需要送审或取得授权；相关合规与版权责任由使用者承担。

## 2. 世界地图底图

**仓库内文件**
- `Assets/RealityAnchor/Textures/RA_WorldMap.png`（4096×2544）

**来源与限制**
- 来源：**2021 版对开《世界地图》（审图号：GS(2021)5443 号）** 扫描图，经裁切、清理图例后整理为游戏内展示贴图。
- 底图版权与使用限制归原出版方 / 标准地图服务所有；原图审图号属于原图，**不构成对本项目衍生贴图的审核、许可或认可**。
- 本项目仅在非商业 VRChat 地图内展示；再分发、修改或商用前请自行核实地图内容合规性与版权授权。

## 3. 字体与文字渲染

- Builder 默认依赖 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`（**华文楷体**）生成面板 SDF 字体。
- 字体文件与预烘生成的 `RA_SIMKAI SDF.asset` **均未包含在本仓库中**。请自行准备具有合法使用授权的中文字体，放到上述路径，或修改 `RealityAnchorBuilder.cs` 中的 `FontSrcPath` 常量（例如改用思源黑体 / Noto Sans SC 等 SIL OFL 开源字体）。
- **成品安装包** `RealityAnchor_v1.5.0.unitypackage` 使用 **Noto Sans CJK SC Bold**（Google / Adobe，**SIL Open Font License 1.1**）生成可分发的预烘字体资产 `RA_NotoSansCJK SDF.asset`；包内同时附带未修改的 `NotoSansCJKsc-Bold.otf` 与 `LICENSE-NotoSansCJK.txt`（OFL 1.1 全文）。Noto 字体不在 MIT 许可范围内，再分发或修改时须遵守 OFL 1.1（保留版权与许可声明，不得单独出售字体文件等）。
- 文字渲染依赖 **Unity TextMeshPro 3.0.6**（`com.unity.textmeshpro`），其许可归 Unity Technologies 所有，不随本仓库分发。成品安装包为开箱即用附带了一份 **TMP Essential Resources 最小集**（`Assets/TextMesh Pro/Resources/TMP Settings.asset`、`LiberationSans SDF`、`LiberationSans.ttf`、`EmojiOne`、默认样式表、`TMP_SDF*.shader` / `TMP_Sprite.shader` / `TMPro*.cginc`），版权归 Unity Technologies，按 **Unity Companion License** 仅随 Unity 工程使用，不在 MIT 许可范围内。

## 4. 运行时 IP 定位数据源

面板运行时，由**每个玩家自己的 VRChat 客户端**（通过 `VRCStringDownloader`）直接请求以下公开接口，仅用于查询该玩家自己的 IP 归属；无作者自建服务器、无 API Key、无代理：

| 顺序 | 接口 | 地址 | 说明 |
|---|---|---|---|
| 主源 | ipwho.is | `https://ipwho.is/` | 英文 JSON：country / country_code / region / city / latitude / longitude / connection.is_hosting 等 |
| 备源 | api.ip.sb | `https://api.ip.sb/geoip/` | 英文 JSON：主源失败或超时后降级 |
| 第三源 | 纯真 IP 库（zxinc） | `https://ip.zxinc.org/api.php?type=json` | 中文 `中国–省–市[–区县]` 及运营商信息，国内城市/区县复核 |
| 第四源 | ipip.net | `https://myip.ipip.net/` | 中文纯文本 `当前 IP：… 来自于：中国 省 市 运营商`，纯真未到区县时复核地市 |

**说明与限制**
- 这些服务的可用性、免费额度、限流规则、返回格式、使用条款与隐私政策由各运营方决定；本项目与它们无隶属、合作或背书关系，不保证查询结果准确、及时或持续可用。
- 四个域名目前均不在 VRChat 默认信任域名列表，玩家需在 VRChat 设置中开启「允许不受信任的链接 / Allow Untrusted URLs」才能使用。
- 各接口运营方可能按其隐私政策记录请求来源 IP、请求时间、User-Agent 等信息；详见 [DISCLAIMER.md](DISCLAIMER.md) 第 5 节。
- 如需商业用途、大规模使用或接口下线，请自行查阅各接口最新条款，或替换为自行取得授权的定位服务（相关 URL 位于 Builder 常量中，可自行修改）。

## 5. 开发工具、运行环境与开源依赖

以下工具/组件仅作为开发或运行环境使用，**不随本仓库分发**，各自遵循其官方许可：

| 组件 | 版本/说明 | 用途 | 权利归属 |
|---|---|---|---|
| Unity Editor | 2022.3.22f1（其他 2022.3 LTS 未完整验证） | 引擎、编辑器、构建与上传 | Unity Technologies |
| VRChat Creator Companion（VCC） | VCC 管理 | 创建/维护 VRChat Worlds 工程 | VRChat Inc. |
| VRChat Worlds SDK（`com.vrchat.worlds`） | 3.10.1（含 `com.vrchat.base` 3.10.1） | Udon / UdonSharp、SDK3 组件、`VRCStringDownloader`、`VRCUrl`、玩家与同步 API | VRChat Inc. |
| Unity TextMeshPro | 3.0.6 | 面板文字与 SDF 字体预烘 | Unity Technologies |
| Unity TextMeshPro Essential Resources | TMP 3.0.6 最小集（仅成品安装包内置） | 开箱渲染面板文字（TMP Settings / 默认字体 / 着色器） | Unity Technologies（Unity Companion License） |
| Noto Sans CJK SC Bold | SIL OFL 1.1（仅成品安装包内置） | 可分发的中文 SDF 字体 | Google / Adobe（OFL 1.1） |
| VRChat ClientSim | 随开发环境使用的本地模拟组件 | Play 模式单客户端自检（非真实多人环境） | VRChat Inc. |
| Python 3 | 3.x | 运行贴图生成脚本 | Python Software Foundation License |
| NumPy | Python 包 | 贴图数组运算 | NumPy License (BSD) |
| Pillow（PIL） | Python 包 | 贴图绘制与滤镜 | MIT-CMU / PIL License |
| Git / GitHub | — | 版本管理、开源托管 | 各自权利人 |

> 本仓库不包含 VRChat Worlds SDK、VRChat Base SDK、VCC、Unity 编辑器、ClientSim 或任何 VCC/VPM 第三方包；请通过官方渠道自行安装并遵守其许可。

## 6. 数据表、贴图与自制内容

- **城市表 338 条**（337 个地级行政区 + 敦煌）、**区县表 98 条 / 120 条旧称别名**（4 个直辖市 85 条：北京 16、天津 16、上海 16、重庆 37；部分重点城市 13 条）、**省级表 34 项**、**世界国家落点 28 个**：由作者 / AI 根据公开行政区划资料、公开 IP 归属地样本与项目实测结果整理校对；**仅供游戏内展示参考**，不是官方行政区划数据、测绘成果或 GIS 数据，可能因区划调整或数据源差异存在误差或过时。
- **着色器** `RA_ProvinceHL.shader`、`RA_SwitchUI.shader`：项目自写（AI 辅助），仅依赖 Unity ShaderLab 内置能力。
- **界面贴图** `RA_SwitchCard.png`、`RA_SwitchTrack.png`、`RA_SwitchKnob.png`：项目自制（AI 辅助）。
- **其他贴图**（`RA_ChinaMap.png`、`RA_ChinaProv.png`、`RA_ChinaDist.png`、`RA_WorldMap.png`）：见第 1、2 节，含第三方地图数据，不在 MIT 许可范围。
- **预览图** `docs/images/preview_many.png`、`preview_world.png`、`switch_closeup.png`：由项目内置 `WorldAudit` 离线渲染生成，其中地图与字体内容同样受第 1、2、3 节约束。

## 7. 商标与无关联声明

- **VRChat**、**VRChat SDK**、**Udon**、**UdonSharp**、**VRChat Creator Companion**、**ClientSim** 等名称、标识与相关资产归 **VRChat Inc.** 所有；本项目为第三方爱好者开源项目，**不是 VRChat 官方产品**，与 VRChat Inc. 无任何关联，未获其赞助或背书。
- **Unity**、**TextMeshPro** 归 **Unity Technologies** 或其关联公司所有。
- **自然资源部标准地图服务**、**阿里云 DataV.GeoAtlas**、**ipwho.is**、**api.ip.sb**、**纯真 IP 库（zxinc）**、**ipip.net**、**华文楷体**、**Noto Sans CJK**（SIL OFL 1.1）及其他第三方名称、服务与字体分别归各自权利人所有。
- 本项目对第三方名称的使用仅为说明数据来源、兼容环境与事实性署名，不表示任何授权、合作或背书关系。

## 8. 通知与移除

若权利人认为本仓库中的任何内容（包括第三方地图贴图、数据、代码、文档或 AI 辅助生成/整理的内容）侵犯其合法权益，请通过 GitHub Issues（<https://github.com/zscrcn/ZSCR-RealityAnchor/issues>）提出，作者核实后将及时删除、替换或调整相关内容。

## 9. 相关链接

- 自然资源部标准地图服务：<http://bzdt.ch.mnr.gov.cn/>
- 阿里云 DataV.GeoAtlas：<https://datav.aliyun.com/portal/school/atlas/area_selector>
- VRChat Creator Companion：<https://vcc.docs.vrchat.com/>
- VRChat Worlds SDK 文档：<https://creators.vrchat.com/worlds/>
- ipwho.is：<https://ipwho.is/>
- api.ip.sb：<https://api.ip.sb/geoip/>
- 纯真 IP 库：<https://ip.zxinc.org/>
- ipip.net：<https://myip.ipip.net/>
