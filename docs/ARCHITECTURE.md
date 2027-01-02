# 架构说明 · Reality Anchor

## 1. 总览

「现实锚点」是一块放在 VRChat 世界里的 3D 面板，由一个场景根节点 `[现实锚点]` 及其整棵子树构成，全部运行在 **Udon（UdonSharp）** 上，**没有服务器、没有 API 后端**。

```
[现实锚点]  (单一根节点，可整体拖动)
 ├─ 底板（深色背板 2.24m × 1.608m）
 ├─ 中国地图面（Quad，贴 RA_ChinaMap，2.20m × 1.568m）
 │   └─ 省份框选层（同尺寸透明 Quad，材质 RA_ProvHL：RA_ProvinceHL.shader）
 │   └─ 位置文字1..16（TextMeshPro，红字「省 市 [区县] · 玩家名」）
 ├─ 世界地图面（Quad，贴 RA_WorldMap，4096×2544）
 │   └─ 世界位置文字1..16（TextMeshPro，境外/出口玩家）
 └─ 显示开关（左侧卡片 + 轨道/滑块 + 文字「显示我的位置」+ BoxCollider + RAS_Button）
```

世界坐标系里面板中心位于约 `(4.85, 1.06, 18.17)`（ZSCRMuseum 场景中的位置，由 Builder 按出生点或旧位置沿用）。尺寸按 VRChat avatar 平均身高 1.2 m 标定，成年人站在面板正前方可看清各省与文字。

## 2. 运行时脚本（`Assets/RealityAnchor/Scripts`）

### RAS_LocationPanel（面板主控）

- 持有 16 个槽位 `slots[16]`、16 个中国图文字 `labels[16]`、16 个世界图文字 `worldLabels[16]`。
- 地名数据表（由 Builder 序列化写入）：`cityNames[338]`、`cityLats/Lons`、`cityProvIdx`（城市→省序号）、`provShort[34]`、`districtNames[98]`、`districtCityIdx` 等。
- `Update()` 每 0.4 秒调一次 `Render()`：
  - 遍历 16 槽，只渲染 `holder`（槽拥有者）仍在房间内且有结果的槽；
  - 按 `grpProv / grpCity / grpDist / grpExit` 分组：同城/同区县合并、同省错行、同国家错行，避免文字重叠；
  - 文字格式：`省 市 [区县] · 玩家名`（直辖市 `重庆 渝中区 · 名`；出口 `美国 · 名（出口）`）；
  - 汇总有玩家的省份编号写入 `provHl` 材质的 `_Index0.._Index15`（最多同时框 16 个省，全部有玩家的省都框）；
  - 用「渲染指纹」避免每帧无意义刷新文字；指纹中包含槽的 `holder` 是否在房、`OnPlayerLeft` 时作废指纹，防止离场玩家残留。
- `ToggleMyShow()`：左侧开关交互入口。默认不占槽；只有本地玩家打开开关时才调用 `ClaimSlot()` 按需抢空槽，并通过 `EnsureLookup()` 开始查询。关闭开关时调用 `ReleaseSlot()` 清空同步字段、释放槽位并隐藏自己；本机用不同步的缓存记住上次有效结果，再次打开直接恢复，不重复请求 IP（`RAS_LocationPanel.cs:65-79`、`:1152-1275`）。
- 调试事件（只打日志不改正式状态 / 或临时演示用）：测试区域、第四源裁决矩阵、出口标记、区县演示等事件。

### RAS_PlayerSlot（玩家槽位）

- 每个槽一个 UdonBehaviour。**槽拥有者（`holder`）才查询自己的 IP**，结果写入同步变量并 `RequestSerialization()`。
- 同步字段：`holder`（玩家 id）、`provIdx`、`cityIdx`、`districtIdx`、`exitFlag`、`showMe`、重试状态等。
- 占位逻辑：玩家点击开关后把自己写入空闲槽；关闭开关时调用 `ReleaseSlot()` 清空 `holder / showMe / 省市区县 / 国家 / 出口字段` 并请求序列化；`OnPlayerLeft` / `OnDeserialization` 时面板清理离场玩家占的槽和显示。
- 定位链路（细节见 `LOCATION-PIPELINE.md`）：
  1. 主源 `ipwho.is`（JSON：country / region / city / latitude / longitude / connection.hosting / country_code）；主源解析成功后先写入同步字段并序列化，让面板立即显示结果；
  2. 失败或超时 → 备源 `api.ip.sb/geoip/`；
  3. 主源给出的中文地名和坐标互相仲裁（距离 >500 km 的地名弃用；最近城市兜底限制 150 km；最近省份兜底 3000 km）；
  4. 国内（CN）结果进入第三源纯真（`ip.zxinc.org`）中文地名复核；复核阶段不清空已显示的同步字段；
  5. 纯真没到区县时等待约 6 秒补位后请求第四源 ipip（`myip.ipip.net`）复核地市，按同省校验 + 裁决规则取更可信的一个；失败或冲突时保留已有结果；
  6. 区县表匹配（4 个直辖市与部分重点城市），最终 `CommitLookup`。
- 回调守卫：每次请求记录 `activeUrl`，`OnStringLoadSuccess/Error` 丢弃迟到的旧请求回调，避免超时切源后串源。

### RAS_Button

- Interact 事件转发：`target.SendCustomEvent(eventName)`，面板用它接 `ToggleMyShow`。

### RAPlayProbe

- 挂在场景里的测试探针（只在 Editor Play / ClientSim 下使用，VRChat 上传后无副作用）。

## 3. 编辑器脚本（`Assets/RealityAnchor/Editor`）

| 文件 | 职责 |
|---|---|
| `RealityAnchorBuilder.cs` | 数据表（城市/省/英文键/区县及别名/世界国家落点/省份期望）、一键生成面板到场景、字体预烘（自动补字、图集 4096²）、把表写入面板与 16 个槽的 Udon 字段、批量入口 `BuildFromBatch` / `CompileUdonFromBatch` |
| `RAMapTexture.cs` | 读取 `MapData/china_polys.txt`、`china_prov.txt`；`PointInProvinces` 判定坐标落省；生成 `prov_anchors.txt` 标注锚点；批量入口 `RunFromBatch` |
| `RealityAnchorQA.cs` | 场景体检（层级/缩放/开关/碰撞盒/序列化字段/字体缺字/贴图/文案/遮挡 等 50 项）、`GeoAuditFromBatch` 地名仲裁复算、`CityAuditFromBatch` 城市坐标落省自检、`CityKeyConflictFromBatch` 英文键子串隐患 |
| `WorldAudit.cs` | 离线预览渲染器：16 人模拟、世界地图、开关近景、省框选、背面等 PNG 输出 |
| `RAPlayTest.cs` | 批量入口 `RunFromBatch`：进入 Play 模式、按时间线调用探针、写 `ra_playtest_result.txt` 后退出 |
| `RAFixVars.cs` / `RAInteractDebug.cs` / `RAVerify.cs` | 修复/校验 Udon 字段同步、交互调试、数据源实测工具 |

### 城市表结构（Builder 顶部）

六张**同序**数组，改一个必须六个一起改：

- `Cities[338]`：中文短名（不带「市/州/地区/盟」后缀，含 4 个直辖市、延边/大理/敦煌等惯用短名，以及 2026-12 补齐的 45 个地级单位：兴安、锡林郭勒、阿拉善、辽源、七台河、大兴安岭、萍乡、恩施、湘西、三沙、儋州、阿坝、甘孜、凉山、黔西南、黔东南、黔南、楚雄、红河、文山、西双版纳、德宏、怒江、迪庆、阿里、铜川、金昌、临夏、甘南、海北、黄南、海南（州）、果洛、玉树、海西、昌吉、博尔塔拉、巴音郭楞、克孜勒苏、伊犁、阿克苏、喀什、和田、塔城、阿勒泰）
- `Lats[338]` / `Lons[338]`：市政府/州府驻地附近坐标（用于坐标仲裁与最近城市）
- `CityKeys[338]` / `CityKeys2[338]`：英文/拼音键（匹配 ipwho/is 与 ip.sb 的 region/city 字段；作第二别名表）
- `CityProvExpect[338]`：期望落省编号（QA `CityAuditFromBatch` 用；Builder 用 `PointInProvinces` 由坐标算出 `cityProvIdx`）

省份编号顺序固定 34 项（`ProvKeys`）：`0 北京 … 3 山西、4 内蒙古、6 吉林、7 黑龙江、8 上海、13 江西、16 湖北、17 湖南、18 广东、20 海南、21 重庆、22 四川、23 贵州、24 云南、25 西藏、26 陕西、27 甘肃、28 青海、30 新疆、31 台湾、32 香港、33 澳门`。

区县表：4 个直辖市（北京 16、天津 16、上海 16、重庆 37，含 2025-11 区划调整：江北/渝北 → 两江新区）与部分重点城市，每行含现名与旧称别名，共 98 名 / 120 条别名。

### 贴图通道（`RA_ProvinceHL.shader`）

- `RA_ChinaMap.png`：浅色分区设色省面 + 细灰省界 + 深色国界 + 地级市细界线，海面透明（露出深色底板）。
- `RA_ChinaProv.png`：`R = 省号+1`，`G = 隔着一条省界对面的省号+1`（用于边框向内/向外收口，避免相邻省份双线压边、断线、毛刺）。
- `RA_ChinaDist.png`：`R = 到省界距离 × DistScale`，`G = 全省内部最大距离 × DistScale`（`DistScale = 4.0`，对应 4096×2920 贴图）。
- 面板材质 `_Index0.._Index15` 指定要框的省份（最多 16 个同时高亮，-100 为空）；`RA_SwitchUI.shader` 负责左侧开关卡片/滑块的圆角与状态着色。

## 4. 生成流程（Builder 做了什么）

1. 读取 `MapData/china_prov.txt` + `prov_anchors.txt`，算出每个城市的 `cityProvIdx`（落省缺失会打 Warning）。
2. 读取/预烘面板专用字体 `Assets/RealityAnchor/Fonts/RA_SIMKAI SDF.asset`（缺字自动补；不足则重建）。
3. 找场景里的 `VRCWorld` 出生点，定位面板（已有 `[现实锚点]` 则沿用旧坐标）。
4. 移除旧面板，创建底板、中国地图面、省份框选层、世界地图面、16+16 个 TMP 文字、显示开关（Collider + RAS_Button）；所有动态文本组件关闭富文本解析（`tmp.richText = false`），玩家名按纯文本渲染，不解析 `<color>` 等标签。
5. 设置材质/贴图/shader 参数，把城市表/区县表/省份表写入面板与 16 个槽的序列化字段，同步 Udon 程序变量。
6. 保存场景，日志输出统计：`省份 34 个，城市归属缺失 0 个`、`字体预烘 N 字符: ok=True，缺字=无`、`城市表 338 条，区县表 98 条`。

## 5. 自检体系

| 层级 | 入口 | 验证内容 |
|---|---|---|
| 编译 | `CompileUdonFromBatch` | UdonSharp 编译无诊断错误、无 `Method is not exposed to Udon` |
| 静态体检 | `RealityAnchorQA.RunFromBatch` | 50 项：层级/缩放/开关碰撞与不重叠/16 槽默认关/程序资产/序列化字段长度/字体缺字=0/贴图尺寸/文案尺寸/遮挡 |
| 数据自检 | `CityAuditFromBatch`、`CityKeyConflictFromBatch`、`GeoAuditFromBatch` | 338 条坐标落省 0 不符、无重名重键、地名仲裁样本复算一致 |
| 运行时 | `RAPlayTest.RunFromBatch`（Play 模式 + ClientSim） | v1.7.0：默认 0 行（不占槽）→ 点开关后 1 行「省 市」并框选对应省份 → 出口标记 → 直辖市到区 → 重点城市到区 → 第四源复核 → 关开关回 0 行并释放槽位；第四源裁决矩阵 8/8；港澳台+新市名 DebugZx 样本逐条比对 |
| 视觉 | `WorldAudit.*FromBatch` | 渲染 16 人预览、世界图、开关近景、省框选等 PNG |
