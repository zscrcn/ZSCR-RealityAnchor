# 第三方组件与来源声明（NOTICE）

**项目**：现实锚点 Reality Anchor（<https://github.com/zscrcn/ZSCR-RealityAnchor>）

**更新日期**：2027-01-02

**适用版本**：v1.5.0 及当前仓库主线

本文件列出项目使用的第三方软件、素材、数据来源、授权类型与分发边界。本项目自有代码与文档采用 MIT License（见 [LICENSE](LICENSE)）；**以下第三方内容不在 MIT 授权范围内**，其权利归各自权利人所有。若本文件与第三方许可证原文不一致，以许可证原文为准。

## 1. 运行与构建环境（不随仓库分发）

| 组件 | 版本（已验证） | 用途 | 授权/获取方式 |
|---|---|---|---|
| Unity Editor / Runtime | 2022.3.22f1 | 打开工程、生成面板、打包 VRChat 世界 | Unity 专有许可；需自行从 Unity 官方安装 |
| VRChat Creator Companion（VCC） | 当前稳定版（未固定） | 创建并管理 Worlds 工程 | VRChat 官方工具条款；自行安装 |
| VRChat Worlds SDK（含 UdonSharp） | 3.10.1 | UdonSharp 编译、同步、构建上传 | VRChat SDK License；需自行通过 VCC 安装并接受条款 |
| TextMeshPro（TMP） | 3.0.6 | 面板文字渲染 | Unity Companion License；随 Unity 工程使用 |
| .NET / C# 运行环境 | 随 Unity 附带 | 脚本编译 | 随 Unity 分发 |

项目不包含 Unity 编辑器、VRChat SDK 或 VCC 的安装文件。Quest / Android 端、Unity 其它版本、VRChat SDK 其它版本均**未验证**。

## 2. 成品安装包内随附的第三方资源

Release `v1.5.0` 的 `RealityAnchor_v1.5.0.unitypackage` 内包含以下第三方资源的最小使用集：

| 资源 | 位置（安装包内） | 授权 | 说明 |
|---|---|---|---|
| TMP Essential Resources 最小集（16 个文件） | `Assets/TextMesh Pro/...` | Unity Companion License | 仅用于让 TextMeshPro 在干净工程中正常生成文字网格；不得单独提取、转售或作为独立素材包分发 |
| Noto Sans CJK SC Bold | `Assets/RealityAnchor/PackageFonts/NotoSansCJKsc-Bold.otf` | SIL Open Font License 1.1 | 成品包面板字体；许可全文见同目录 `LICENSE-NotoSansCJK.txt`；允许随项目嵌入与再分发，不得单独出售字体 |
| Noto 预烘 TMP 字体与材质 | `PackageFonts/RA_NotoSansCJK SDF.asset`、`RA_Text_NotoSansCJK.mat` | 基于 Noto（SIL OFL 1.1）的衍生资产 | 为面板字形预烘的 SDF 图集与材质，随项目分发 |
| 使用说明文本 | `RealityAnchor_使用说明.txt` | 随项目 MIT | 成品包导入步骤与注意事项 |

- Noto Sans CJK SC Bold 的版权归 Google LLC / Adobe 等原作者所有，按 SIL OFL 1.1 授权；字体文件保留原版权与许可声明，不可单独销售。
- TMP Essential Resources 来自 Unity TextMeshPro 3.0.6 包，按 Unity Companion License 使用；本项目仅在安装包中放入运行所需最小文件以解决干净工程中 `TMP_Settings.instance` 为空的问题，不声明对其拥有所有权。
- 源码仓库本身不存放 `PackageFonts/` 与 TMP Essentials 文件；从源码构建时，Builder 默认读取 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`（`Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:1067`）。**`SIMKAI.TTF`（华文楷体）为第三方字体，仓库不提供，使用者须自行取得合法授权或改用已授权字体。**

## 3. 地图与地理数据

| 数据/贴图 | 来源 | 年份/标识 | 坐标系与处理 | 衍生关系与分发 |
|---|---|---|---|---|
| 中国政区图（省界、国界、南海附图） | 自然资源部标准地图服务（`bzdt.ch.mnr.gov.cn`）公开官方矢量数据 | 下载时的公开版本，以来源站点为准 | 以米制 Albers 等积投影将官方矢量直接栅格化到 4096 级贴图；运行时由 shader 叠加省框与标签 | 仓库 `Assets/RealityAnchor/Textures/RA_ChinaMap.png` 等为项目二次渲染的衍生贴图；原始矢量下载目录 `MapData/gj16/` 不入库 |
| 中国市界细线 | 阿里云 DataV.GeoAtlas 公开地市边界数据 | 下载时的公开版本 | 作为叠加细线绘制到省级贴图；原始坐标系以来源为准 | 渲染结果体现在仓库贴图与生成脚本 `tools/render_official_cn.py`；原始数据 `MapData/datav/` 不入库 |
| 世界地图贴图 | 自然资源部标准地图服务公开世界地图《世界地图》 | 审图号 GS(2021)5443 | 栅格图裁剪、缩放；原 28 个标签落点按图面量取，新增 92 个落点使用 Natural Earth 1:110m 国家边界数据（Public Domain，WGS84 经纬度，下载主分支版本未固定）的标签点经拟合的图面投影模型换算；落点为图面 0–1 归一化坐标，不是 GIS 坐标 | 仓库 `Assets/RealityAnchor/Textures/RA_WorldMap.png` 为整理后的游戏贴图；Natural Earth 原始数据仅离线使用、不随仓库分发；原始素材与候选目录 `MapData/worldcand/` 不入库 |
| 省/市/区县/国家地名表 | 项目内置人工整理表 | 见下 | 仅文本名称与索引，无坐标 | 随仓库源码分发（MIT）后按项目许可使用 |

**地图声明**：上述中国地图、世界地图及其衍生贴图均为**游戏内示意图**，经过简化、缩放、栅格化与引擎采样，不保证边界、地名、比例与官方标准图完全一致；**不构成标准地图，不具备审图号**。任何对外发布或商业使用，请遵守《地图管理条例》等相关规定并自行核对最新标准地图。若权利人认为某张贴图的使用不当，可按第 6 节提交通知，我们会核实并移除或替换。

原始矢量与底图数据需从来源站点自行获取，仓库仅保留渲染后的游戏贴图与生成脚本（`tools/render_official_cn.py`）。`docs/images/` 下的预览图均为项目工具的离线渲染结果，不是 VRChat 实机截图。

## 4. 内置数据规模

- **省级条目**：34 项（省、自治区、直辖市、特别行政区）。
- **中国城市表**：338 条（337 个地级行政区 + 1 个补充县级市条目）。
- **区县表**：98 条，另有 120 条常见旧称/别名映射；覆盖四个直辖市与部分重点城市，其余区县会回落到所属地级市或省级标签。
- **世界地图落点**：120 个国家/地区标签落点（保留原有 28 个，新增 92 个主要国家和地区），覆盖常见访客来源；其余境外 IP 会显示在右侧世界地图的默认区域或国家/地区标签兜底。

数据表仅用于游戏内归类与展示，不是官方行政区划代码库，也不保证与最新区划调整同步。

## 5. 运行时网络接口与第三方服务

| 接口 | 运营方/来源 | 用途 | 说明 |
|---|---|---|---|
| `https://ipwho.is/` | ipwho.is | 第一源定位与 hosting 判断 | 公开免密钥接口；按其服务条款与隐私政策提供 |
| `https://api.ip.sb/geoip/` | ip.sb（IP.SB） | 第二源定位 | 公开接口；可能限流 |
| `https://ip.zxinc.org/api.php?type=json` | 纯真 IP 库（zxinc.org） | 第三源定位 | 公开接口；数据更新由站点决定 |
| `https://myip.ipip.net/` | IPIP.net | 第四源兜底定位 | 公开接口；文本格式返回，由脚本解析 |

- 接口地址配置见 `Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:817-822` 与 `Assets/RealityAnchor/Scripts/RAS_PlayerSlot.cs:71-94`。
- 本项目与上述接口运营方无关联、未获其赞助或背书；接口可用性、字段格式与数据准确性不受本项目控制，可能随时变化或中断。
- 使用这些接口产生的网络请求与第三方数据处理，受各运营方条款约束；本项目无自有服务器，也不代理或中转这些请求。

## 6. 字体与素材授权速查

| 类型 | 名称 | 授权 | 是否可随仓库/安装包分发 |
|---|---|---|---|
| 字体 | Noto Sans CJK SC Bold | SIL OFL 1.1 | 可随安装包分发，保留许可文件，不得单独出售 |
| 字体 | 华文楷体 `SIMKAI.TTF` | 第三方商业/系统字体（未核实具体许可） | 否；使用者自行获取授权 |
| 编辑器资源 | TMP Essential Resources 最小集 | Unity Companion License | 仅限随 Unity 项目使用的最小集；不得独立分发 |
| 地图数据与贴图 | 官方矢量渲染图、DataV 市界线、GS(2021)5443 整理贴图、Natural Earth 1:110m 标签点换算落点 | 来源站点条款 / Natural Earth Public Domain | 随仓库作为游戏示意贴图分发，需保留本声明，不得冒充标准地图 |
| 代码/着色器/文档 | 本项目自有内容 | MIT | 是，保留版权与许可声明 |

仓库不包含音乐、音效、图标包、商业模型或其它未注明的第三方素材。安装包内也未包含任何额外插件；VRChat SDK 由使用者通过 VCC 自行安装。

## 7. 商标与平台声明

- “VRChat”是 VRChat Inc. 的商标；“Unity”“TextMeshPro”是 Unity Technologies 的商标；“Noto”是 Google LLC 的字体品牌；其它名称归各自权利人所有。
- 本项目是社区开源项目，**非 VRChat 官方制作，未获 VRChat Inc. 或 Unity Technologies 授权、赞助或背书**。项目名称与文档中提及兼容环境仅用于说明用途，不暗示官方关系。
- 使用者上传世界或分发本项目时，应遵守 VRChat 服务条款、社区准则及 Unity 许可，不得以官方名义宣传。

## 8. 权利通知、反馈与免责

1. 本项目按「现状」提供，不提供任何明示或默示担保，具体责任限制见 [DISCLAIMER.md](DISCLAIMER.md)。
2. 若你是第三方素材、字体、地图数据或代码的权利人，认为仓库或 Release 中的内容使用不当，请通过 GitHub Issues（<https://github.com/zscrcn/ZSCR-RealityAnchor/issues>）提交标题以「权利通知」开头的 Issue，附具体文件路径、权利证明与处理诉求；核实后我们会移除、替换或补充署名。
3. 为避免公开个人联系方式，本项目不公开邮箱或即时通讯账号；所有反馈统一走 GitHub Issues。一般缺陷与功能建议请按 [CONTRIBUTING.md](CONTRIBUTING.md) 提交。
4. 本 NOTICE 随版本更新；历史 Release 页面保留对应版本的资产与说明。若本文件内容与后续新增第三方组件不一致，以对应版本 Release 附带的说明或本文件最新修订为准。
