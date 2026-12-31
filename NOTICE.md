# NOTICE · 第三方数据、地图与商标说明

本项目以 MIT 许可证开源的是**自有代码与文档**。仓库内还包含/依赖下列第三方内容，它们各自受原条款约束，不在 MIT 许可范围内：

## 1. 中国政区图底图与矢量数据

- `Assets/RealityAnchor/Textures/RA_ChinaMap.png`、`RA_ChinaProv.png`、`RA_ChinaDist.png`
- `MapData/china_polys.txt`、`MapData/china_prov.txt`、`MapData/prov_anchors.txt`
- `tools/render_official_cn.py` 用到的 16 档官方 GeoJSON（不在本仓库，需从标准地图服务自行下载）

来源：**自然资源部标准地图服务**（<http://bzdt.ch.mnr.gov.cn/>）提供的官方标准地图矢量数据（16 档 GeoJSON，含省级政区、省界、海岸线、岛礁、南海诸岛归属范围线等）。地级市界线数据来自 **阿里云 DataV.GeoAtlas**（<https://datav.aliyun.com/portal/school/atlas/area_selector>）。

使用要求：地图仅用于 VRChat 世界内的位置展示；继续使用或再分发底图时请遵守《地图管理条例》及标准地图服务的使用声明，**不得删改、裁切或破坏国界线、省界线、南海诸岛等地图要素**，不得将本贴图作为标准地图或测绘成果使用。本项目的贴图为游戏内展示用二次渲染图，不是标准地图。

## 2. 世界地图底图

- `Assets/RealityAnchor/Textures/RA_WorldMap.png`

来源：2021 版对开《世界地图》（审图号 **GS(2021)5443 号**）扫描图裁切、清理图例后得到的 4096×2544 贴图。底图版权与使用限制归原出版方/标准地图服务所有；本项目仅在非商业 VRChat 地图内展示，再分发或商用前请自行核实授权。

## 3. 字体

- Builder 默认依赖 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`（华文楷体）来生成面板 SDF 字体。

字体文件与预烘生成的 `RA_SIMKAI SDF.asset` **均未包含在本仓库中**。请自行准备具有合法使用授权的中文字体，放到上述路径或在 `RealityAnchorBuilder.cs` 修改 `FontSrcPath` 常量（推荐开源字体如思源黑体 / Noto Sans SC，SIL OFL 协议）。

## 4. IP 定位数据源

面板运行时会由每个玩家客户端直接请求以下公开接口，仅用于查询该玩家自己的 IP 归属：

| 顺序 | 接口 | 说明 |
|---|---|---|
| 主源 | `https://ipwho.is/` | 英文 JSON（country / region / city / latitude / longitude / connection） |
| 备源 | `https://api.ip.sb/geoip/` | 英文 JSON |
| 第三源 | `https://ip.zxinc.org/api.php?type=json` | 纯真 IP 库（中文 `中国–省–市–区县`） |
| 第四源 | `https://myip.ipip.net/` | ipip.net 纯文本（中文 `中国 省 市 运营商`） |

这些服务的可用性、免费额度与使用条款由各运营方决定；本项目与它们无隶属关系，不保证查询结果准确性。四个域名目前都不在 VRChat 默认信任域名列表，玩家需要在 VRChat 设置中开启「允许不受信任的链接」才能使用。

## 5. 商标

- VRChat、UdonSharp 等名称与标识归 VRChat Inc. 所有；本项目与 VRChat Inc. 无关联。
- 本项目不包含 VRChat Worlds SDK、UIManager 等任何第三方包，需通过 VRChat Creator Companion（VCC）按 `Packages/vpm-manifest.json` 自行安装。
