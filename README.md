# 现实锚点 Reality Anchor

**给 VRChat 世界作者用的房间位置面板。**

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/zscrcn/ZSCR-RealityAnchor?label=release)](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.7.0)

## 为什么做这个

VRChat 房间里想展示“大家来自哪里”，逐个问、手动记或自建服务器都费事。这个项目把定位和显示放进一块世界内的 UdonSharp 面板（VRChat 世界里运行 C# 脚本的组件）：每位玩家用本机公网 IP（网络出口地址）查询归属地，再把结果同步给同房间玩家。

它不需要作者自建服务器或账号系统，默认不显示任何人的位置，只有玩家自己打开开关后才开始查询；地图、标签与开关都在同一个预制体（Prefab，可重复使用的场景对象模板）里，拖进 Unity 场景即可摆放。

## 功能亮点

| 功能 | 一句话说明 | 状态 |
|---|---|---|
| 玩家自主显示位置 | 左侧「显示我的位置」开关默认关闭；玩家打开后才按需占用槽位，关闭即释放 | ✅ 已实现 |
| 四源 IP 定位 | 依次查询四个公开接口，失败或超时自动换源，并对国内城市做复核；主源结果先上图，后台复核完成后自动更新 | ✅ 已实现 |
| 中国地图与省框选 | 框出所有有玩家的省份，标签按省、市、区县分组并自动错行 | ✅ 已实现 |
| 世界地图与出口标记 | 境外或加速器/机房出口显示在右侧世界地图，名字后加「（出口）」 | ✅ 已实现 |
| 16 人多人同步 | 16 个显示槽位按需占用，关闭开关或玩家离场自动释放并重排 | ✅ 已实现 |
| 成品安装包 | Release 提供 `RealityAnchor_v1.7.0.unitypackage`，导入 Unity 即可摆放 | ✅ 已实现 |
| 离线自检工具 | 仓库自带场景体检、地名复算、城市落省检查、Play 模式时间线与离线渲染 | ✅ 已实现 |

### 房间内能做什么

- **玩家侧**：进入世界后默认不占槽；点击左侧「显示我的位置」后才按需占用一个空槽并开始定位，再次点击会清空同步字段、释放槽位并隐藏自己。
- **世界作者侧**：把面板摆在出生点附近或大厅墙面上即可，无需配置后端；可按场景需要整体移动、旋转根节点，也可在 Inspector 中查看槽位字段。
- **同房间玩家**：所有打开开关的玩家都能看到彼此的位置标签；同省、同市或同国的标签会分组错行，所有出现玩家的省份都会被框选。
- **16 人显示上限**：最多同时显示 16 位已打开开关的玩家；未打开开关的人不占槽，关闭开关或离场会自动腾出槽位，不会把旧标签留在图上。

### 隐私与显示开关

- 开关状态 `showMe` 默认是 `false`，并且是 UdonSharp 同步字段（`[UdonSynced]`）；未打开开关的玩家不会被查询、不会占槽，也不会显示（依据：`Assets/RealityAnchor/Scripts/RAS_PlayerSlot.cs:35`、`RAS_LocationPanel.cs:310-313`）。
- 同步到其他玩家客户端的内容只有省、市、区县、国家、出口标记、占位者与开关状态，不包含完整 IP 字符串（依据：`Assets/RealityAnchor/Scripts/RAS_PlayerSlot.cs:13-35`）。
- 关闭开关时会调用 `ReleaseSlot()` 清空同步的省/市/区县/国家/出口字段并释放 `holder`，其他玩家客户端上的旧数据也会被清掉；本机只保留一份不同步的本地缓存，再次打开时直接恢复，不重新请求 IP（依据：`RAS_LocationPanel.cs:1248-1275`、`RAS_PlayerSlot.cs:288-321`）。
- 玩家名以纯文本写入 TextMeshPro：Builder 生成的全部 33 个文本对象均关闭富文本解析（`m_isRichText: 0`），显示名中的 `<`、`>` 等字符不会破坏面板排版（依据：`RealityAnchorBuilder.cs:1382-1384`）。
- 项目没有作者服务器；玩家客户端直接访问四个公开 IP 查询接口，查询结果只保存在当前世界的运行时内存中（依据：`docs/ARCHITECTURE.md:5`、`docs/LOCATION-PIPELINE.md:118-119`）。

## 截图与预览

以下图片均为**示意图**，由仓库内置的 `WorldAudit` 工具离线渲染，不是 VRChat 实机截图；图片全部使用仓库内相对路径。

多人效果示意图：16 人标签分组、同省错行与省份框选。

![多人效果示意图](docs/images/preview_many.png)

世界地图示意图：境外与加速器/机房出口标签，名字后带「（出口）」标记。

![世界地图示意图](docs/images/preview_world.png)

显示开关示意图：面板左侧「显示我的位置」卡片、轨道与滑块。

![显示开关示意图](docs/images/switch_closeup.png)

成品安装包示意图：`RealityAnchor_v1.7.0.unitypackage` 导入干净 Unity 工程后的正面布局。

![成品安装包示意图](docs/images/preview_package.png)

### 如何重新生成预览图

仓库里的示意图都可以用编辑器脚本离线重新生成，不需要打开 VRChat。先在 Unity 中打开仓库副本并确保 Console 没有编译错误，然后执行以下批处理入口（替换 `D:\YourVRCWorld` 为你的工程路径）：

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod WorldAudit.RenderPreviewManyFromBatch -quit -logFile preview_many.log
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod WorldAudit.RenderSwitchCloseupFromBatch -quit -logFile preview_switch.log
```

入口位置在 `Assets/RealityAnchor/Editor/WorldAudit.cs:291` 与 `WorldAudit.cs:267`；完整审计入口 `WorldAudit.RunFromBatch` 位于 `WorldAudit.cs:1045`。预期结果：生成对应的预览 PNG（输出位置以 `WorldAudit` 日志为准），不修改正式定位逻辑。若失败，先检查场景中是否存在 `[现实锚点]`、贴图是否齐全，以及脚本是否有编译错误（`docs/ARCHITECTURE.md:97-105`）。

## 快速开始

### 环境要求

| 组件 | 版本 | 用途 | 依据 |
|---|---|---|---|
| Unity Editor | 2022.3.22f1 | 打开工程、生成面板、打包 VRChat 世界 | `NOTICE.md:15` |
| VRChat Creator Companion（VCC，VRChat 官方工程管理工具） | 当前稳定版（未固定） | 创建并管理 Worlds 工程 | `NOTICE.md:16` |
| VRChat Worlds SDK（含 UdonSharp，上传世界的开发包） | 3.10.1 | UdonSharp 编译、同步、构建上传 | `NOTICE.md:17` |
| TextMeshPro（TMP，Unity 文字渲染组件） | 3.0.6 | 面板文字与字体图集 | `NOTICE.md:18` |

只验证过 PC 端 Windows 上的上述组合。其它 Unity 版本、VRChat SDK 版本以及 Quest / Android 端均**未验证**，不承诺可用（依据：`NOTICE.md:15-18`）。

### 路线 A：直接使用成品安装包（推荐）

适合只想把面板放进世界的作者，不需要改源码或准备字体。

1. 按上表准备 Unity **2022.3.22f1**、VCC 创建的 Worlds 工程、VRChat Worlds SDK **3.10.1** 与 TextMeshPro **3.0.6**（依据：`NOTICE.md:15-18`）。
2. 打开 [Release v1.7.0](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.7.0)，下载资产 `RealityAnchor_v1.7.0.unitypackage`，拖进 Unity 工程窗口后点击 `Import All`；安装包自带自包含 prefab、运行时脚本、字体与 TMP 最小资源（依据：`CHANGELOG.md:31-32`、`NOTICE.md:23-32`）。
3. 在 Project 窗口把 `Assets/RealityAnchor/RealityAnchor.prefab` 拖进你的世界场景。根节点名为 `[现实锚点]`，整块面板可直接移动或旋转；中国地图面约 2.20 m × 1.568 m，整体约 5.2 m × 1.6 m，世界地图在右、显示开关在左（依据：`docs/ARCHITECTURE.md:10-15`、`Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:921-937`）。
4. 按 VRChat SDK 的通常流程执行 **Build & Upload**（构建并上传世界）。预期结果：SDK 控制面板完成上传，Console 没有 `error CS` 编译错误（依据：`NOTICE.md:17`）。
5. 进入房间后，每位玩家在 VRChat 设置中开启「允许不受信任的链接 / Allow Untrusted URLs」，再点击面板左侧「显示我的位置」。预期结果：自己的槽位开始查询，地图上出现本省框选与「省 市 · 玩家 ID」标签（依据：`Assets/RealityAnchor/Scripts/RAS_PlayerSlot.cs:71-94`、`RAS_LocationPanel.cs:1117`、`RAS_PlayerSlot.cs:35`）。

**常见失败排查：**

| 现象 | 可能原因 | 处理方式 |
|---|---|---|
| 导入后文字不显示或材质变粉 | TMP 版本不匹配或有旧版 TextMeshPro 冲突 | 确认使用 TMP 3.0.6；其它 TMP 版本未验证（`NOTICE.md:18`） |
| 显示「定位失败」或无结果 | 未开启不受信任链接、接口不可访问，或已有 16 位玩家打开开关占满槽位 | 先在 VRChat 开启不受信任链接；检查网络；确认当前显示的玩家少于 16 人（`RealityAnchorBuilder.cs:718`、`:817-822`） |
| 点击开关没反应 | 开关的碰撞体 `BoxCollider` 或 `RAS_Button` 被删掉 | 保留开关对象上的碰撞体与 `RAS_Button` 组件（`RealityAnchorBuilder.cs:880-886`） |
| 别人看不到我的位置 | 其他玩家未各自打开开关或未开启不受信任链接 | 每位玩家都需要自行打开开关并允许不受信任链接（`RAS_PlayerSlot.cs:13-35`） |
| 玩家离场后标签还在 | 旧版本或场景被手动改动 | 使用 v1.7.0 成品包；面板会在离场时释放槽位并重排（`RAS_LocationPanel.cs:1110-1115`） |

### 成品安装包里有什么

`RealityAnchor_v1.7.0.unitypackage` 是自包含安装包，共 49 个文件；导入后不需要再手动配置字体或 Udon 程序（依据：`CHANGELOG.md:31-32`）。主要内容包括：

| 内容 | 作用 | 依据 |
|---|---|---|
| `Assets/RealityAnchor/RealityAnchor.prefab` | 整块面板：底板、中国地图、省框选层、世界地图、位置文字与显示开关 | `docs/ARCHITECTURE.md:8-15` |
| 运行时脚本与 Udon 程序资产 | 面板主控、玩家槽位、按钮交互与同步逻辑 | `CHANGELOG.md:31`、`docs/ARCHITECTURE.md:20-55` |
| 材质、贴图与 Shader | 地图显示、省份框选、开关卡片外观 | `docs/ARCHITECTURE.md:81-86` |
| `PackageFonts/` 字体目录 | Noto Sans CJK SC Bold 预烘 TMP 字体、材质与 OFL 许可文本 | `NOTICE.md:23-32` |
| TMP Essential Resources 最小集 | 让干净 Unity 工程也能生成 TextMeshPro 文字网格 | `NOTICE.md:23-32` |
| `RealityAnchor_使用说明.txt` | 安装包随附的简要使用说明 | `NOTICE.md:23-32` |

导入后可以先做三项自检：Console 没有 `error CS`；Project 窗口出现 `Assets/RealityAnchor/RealityAnchor.prefab`；把 prefab 拖进场景后根节点名为 `[现实锚点]` 且能看到地图与显示开关。若缺少字体或文字不显示，回到上表排查 TMP 3.0.6 与 TextMeshPro 冲突（`NOTICE.md:18`）。

### 路线 B：从源码构建

适合需要修改面板布局、数据表、定位规则或重新生成贴图的开发者。源码构建不会自动替你安装字体和第三方素材，请先阅读 `NOTICE.md`。

1. 把仓库的 `Assets/RealityAnchor` 复制到你的 Unity 工程 `Assets/RealityAnchor`，并把 `MapData/china_polys.txt`、`MapData/china_prov.txt`、`MapData/prov_anchors.txt` 放到工程根目录 `MapData/`（与 `Assets/` 平级）（依据：`Assets/RealityAnchor/Editor/RAMapTexture.cs:72-76`、`RealityAnchorBuilder.cs:630,642`）。
2. 准备一个合法授权的中文 TTF，放到 `Assets/TextMesh Pro/Resources/Fonts & Materials/SIMKAI.TTF`，或修改 `Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:1067` 的 `FontSrcPath` 指向你的字体；输出路径由 `RaFontPath` 指定（依据：`RealityAnchorBuilder.cs:1067-1068`）。仓库不提供该商业字体，请自行取得授权，或把字体替换为已授权字体（如项目成品包使用的 Noto 系列）。
3. 修改 Builder 的场景路径常量 `ScenePath`，默认值为 `Assets/Scenes/VRCDefaultWorldScene.unity`（依据：`RealityAnchorBuilder.cs:17`）。
4. 打开该场景，执行菜单 **工具 → 现实锚点 → 生成面板到博物馆场景**（`RealityAnchorBuilder.cs:420`），或在命令行运行批处理入口 `RealityAnchorBuilder.BuildFromBatch`（`RealityAnchorBuilder.cs:432`）：

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" `
  -batchmode -projectPath "D:\YourVRCWorld" `
  -executeMethod RealityAnchorBuilder.BuildFromBatch -quit -logFile build.log
```

5. 预期日志包含 `[RA] 生成完成` 且没有 `error CS`（依据：`RealityAnchorBuilder.cs:909-913`）。Builder 会读取 `MapData`、预烘字体、创建底板/地图/16 个槽位/开关并保存场景（依据：`docs/ARCHITECTURE.md:88-95`）。
6. 生成后按路线 A 第 4、5 步构建并上传世界，进入房间后开启不受信任链接再点击开关。

**常见失败排查：**

| 现象 | 可能原因 | 处理方式 |
|---|---|---|
| 菜单里找不到「现实锚点」 | Editor 脚本有编译错误，或脚本未导入 | 先看 Console 编译错误并解决（`RealityAnchorBuilder.cs:420`、`:462`） |
| 日志出现 `[RA树] 场景里找不到 [现实锚点]` | 尚未运行 Builder 或根节点被改名 | 重新运行 Builder 生成面板（`RealityAnchorBuilder.cs:560-564`） |
| 字体报错或缺字 | `FontSrcPath` 指向的字体不存在、无授权或不含所需汉字 | 修改 `FontSrcPath` 指向合法 TTF 后重新运行 Builder（`RealityAnchorBuilder.cs:1067-1068`） |
| 找不到 `MapData` 数据 | 三个数据文件未放到工程根目录 `MapData/` | 按第 1 步补齐文件（`RAMapTexture.cs:72-76`、`RealityAnchorBuilder.cs:630,642`） |
| UdonSharp 编译失败 | Udon 暴露接口限制或脚本语法错误 | 运行 `RealityAnchorBuilder.CompileUdonFromBatch`（`RealityAnchorBuilder.cs:462`）并根据日志修复 |

### 上传前检查清单

- [ ] Unity 版本为 2022.3.22f1，工程是 VCC Worlds 工程，SDK 为 3.10.1，TMP 为 3.0.6（`NOTICE.md:15-18`）。
- [ ] 面板已在测试世界验证：默认不显示任何人且不占槽，打开开关后显示，关闭开关后隐藏并释放槽位（`RAS_PlayerSlot.cs:35`、`RAS_LocationPanel.cs:1152-1275`）。
- [ ] 已在测试房间验证玩家离场后标签消失；如做多人测试，至少用两个账号确认互相可见（`RAS_LocationPanel.cs:1110-1115`）。
- [ ] 已在世界说明中提醒玩家开启 VRChat 的「允许不受信任的链接」，并说明定位只能到网络出口（`RealityAnchorBuilder.cs:817-822`）。
- [ ] 已阅读 `DISCLAIMER.md` 与 `NOTICE.md`，没有删掉非官方声明、地图示意图声明或第三方授权说明。

## 配置说明

面板本身没有独立配置文件，所有可调参数都保存在 Unity 场景、成品 prefab 或 Builder 常量中。下表列出常用配置项与修改位置。

| 配置项 | 类型 | 默认值 | 是否必填 | 说明 |
|---|---|---|---|---|
| `[现实锚点]` 根节点 Transform | Unity Transform | 成品包默认：位置 (0,0,0)、Y 旋转 180°、缩放 1 | 是 | 拖入场景后整体移动或旋转；面板布局尺寸见 `RealityAnchorBuilder.cs:921-937` |
| `RAS_PlayerSlot.showMe` | bool，`[UdonSynced]` 同步字段 | `false` | 运行时由玩家点击开关 | 控制该槽位是否查询并显示位置；不要改成默认 `true`（`RAS_PlayerSlot.cs:35`） |
| `RAS_PlayerSlot.apiUrl` / `apiUrl2` / `apiUrl3` / `apiUrl4` | `VRCUrl` | 四个公开 IP 接口（见下表） | 是 | 由 Builder 填入；修改需改槽位字段或 Builder 常量，`VRCUrl` 不能在运行时拼接（`RAS_PlayerSlot.cs:71-94`、`RealityAnchorBuilder.cs:817-822`） |
| 玩家槽位数量 | Builder 常量 `SlotCount` | 16 | 固定 | 房间内最多同时显示 16 人；改动需重新生成 prefab（`RealityAnchorBuilder.cs:718`） |
| `RAS_LocationPanel.selfTest` | bool | `false` | 否 | 打开后输出 `[RA自检]` 调试日志，正式上传保持关闭（`RAS_LocationPanel.cs:80`） |
| `FontSrcPath` / `RaFontPath` | string 常量 | `SIMKAI.TTF` / `RA_SIMKAI SDF.asset` | 源码构建必填 | 仅源码 Builder 使用；成品包使用预烘 Noto 字体资产（`RealityAnchorBuilder.cs:1067-1068`） |
| `ScenePath` | string 常量 | `Assets/Scenes/VRCDefaultWorldScene.unity` | 源码构建必填 | Builder 默认打开的场景路径，按你的工程修改（`RealityAnchorBuilder.cs:17`） |
| `RootName` | string 常量 | `[现实锚点]` | 源码构建固定 | Builder 查找与创建面板根节点时使用；改名会触发找不到根节点（`RealityAnchorBuilder.cs:20`、`:560-564`） |

**四个默认 IP 接口：**

| 顺序 | 接口 | 默认地址 | 用途 |
|---|---|---|---|
| 主源 | ipwho.is | `https://ipwho.is/` | 国家、省、市、坐标与机房/托管出口标记 |
| 备源 | api.ip.sb | `https://api.ip.sb/geoip/` | 主源失败或超时后的英文 JSON 降级 |
| 第三源 | 纯真 IP 库 | `https://ip.zxinc.org/api.php?type=json` | 国内城市与区县中文地名复核 |
| 第四源 | ipip.net | `https://myip.ipip.net/` | 纯真未到区县时的地市复核 |

四个地址的来源与顺序见 `docs/LOCATION-PIPELINE.md:7-14`，代码内默认值见 `RealityAnchorBuilder.cs:817-822`。四个域名均不在 VRChat 默认信任列表内，玩家必须开启「允许不受信任的链接」（`docs/LOCATION-PIPELINE.md:14`）。

**配置注意事项：**

- 修改接口地址前，确认新接口无需密钥、返回格式能被当前解析器读取，并同步更新 `docs/LOCATION-PIPELINE.md`、`NOTICE.md` 与 `DISCLAIMER.md` 中的第三方接口说明。
- 不要通过修改 prefab 来绕过 `showMe` 默认关闭逻辑；如果确实需要改默认状态，请同步更新文档并评估隐私影响（`RAS_PlayerSlot.cs:35`）。
- 16 人上限与 `SlotCount` 绑定；增加槽位还要考虑文字对象、标签分组数组、省份高亮索引和 Udon 同步字段容量（`RealityAnchorBuilder.cs:718`、`RAS_LocationPanel.cs:142-143`）。

### 运行时同步字段

每个玩家槽位都是一个独立的 UdonBehaviour，槽位拥有者查询自己的 IP 后写入以下同步字段并请求序列化；面板只读取这些字段来渲染，不读取完整 IP（依据：`Assets/RealityAnchor/Scripts/RAS_PlayerSlot.cs:12-35`）。

| 同步字段 | 类型 | 默认值 | 含义 |
|---|---|---|---|
| `provIdx` | int | `-100` | 省份序号；`-100` 空槽、`-99` 定位中、`-3` 境外网络、`-2` 失败、`-1` 位置未知、`>=0` 为省序号（`RAS_PlayerSlot.cs:12-13`） |
| `cityIdx` | int | `-1` | 城市表下标，未识别时为 `-1`（`RAS_PlayerSlot.cs:14`） |
| `countryIdx` | int | `-1` | 境外玩家在世界地图上的国家/地区下标，`-1` 表示不在境外（`RAS_PlayerSlot.cs:15-16`） |
| `districtIdx` | int | `-1` | 区县表下标；只有中文地名明确写到区县时才填，不按坐标猜测（`RAS_PlayerSlot.cs:17-20`） |
| `exitFlag` | int | `0` | `1` 表示加速器/机房出口，面板会在名字后加「（出口）」标记（`RAS_PlayerSlot.cs:21-23`） |
| `holder` | int | `0` | 占用该槽位的玩家 ID；`0` 表示空槽。不能用 `Networking.GetOwner` 判断占用，因为进房时场景网络对象所有权可能先归房主（`RAS_PlayerSlot.cs:25-29`） |
| `showMe` | bool | `false` | 玩家是否开启「显示我的位置」；默认关闭，不查询也不显示（`RAS_PlayerSlot.cs:33-35`） |

### 开关交互流程

1. 左侧开关对象带有 `BoxCollider` 与 `RAS_Button`，`RAS_Button` 的 `target` 指向面板，`eventName` 为 `ToggleMyShow`（依据：`RealityAnchorBuilder.cs:880-886`）。
2. 玩家点击后进入 `ToggleMyShow()`；如果本地玩家还没有槽位，此时才调用 `ClaimSlot()` 按需抢空槽，抢到后通过 `ApplyPendingToggle()` 走 `TurnOn()` 写入 `showMe` 并开始定位（依据：`RAS_LocationPanel.cs:1152-1245`）。
3. 槽位所有权变更不是立刻生效，代码通过延迟调用确认所有权，避免设置同步字段时因不是 Owner 而静默失败；抢占途中再次点击关闭会在 `OwnConfirm()` 里直接调用 `ReleaseSlot()` 把槽还回去（依据：`RAS_LocationPanel.cs:247-298`、`RAS_PlayerSlot.cs:288-306`）。
4. 关闭开关后 `TurnOff()` 先把有效结果写入本机不同步缓存，再调用 `ReleaseSlot()` 清空同步字段、把 `holder` 置 0 并释放槽位；再次打开时 `TurnOn()` 用 `RestoreCache()` 直接恢复缓存，不重复查询 IP（依据：`RAS_LocationPanel.cs:1229-1275`、`RAS_PlayerSlot.cs:308-321`）。
5. 玩家离场时面板作废渲染指纹并重排，离场玩家占的槽位按 `holder` 是否还在房间自动视为空槽（依据：`RAS_LocationPanel.cs:1145-1149`、`:650-665`）。

## 使用示例

### 最小可用：直接摆放成品包

1. 从 Release 下载 `RealityAnchor_v1.7.0.unitypackage` 并 `Import All`（`CHANGELOG.md:31-32`）。
2. 把 `Assets/RealityAnchor/RealityAnchor.prefab` 拖进世界场景，摆到玩家出生点附近；不需要改 Inspector 或填写配置。
3. 执行 VRChat SDK 的 **Build & Upload**（`NOTICE.md:17`）。
4. 进入房间，在 VRChat 设置中开启「允许不受信任的链接」，点击面板左侧「显示我的位置」；预期本省被框选，并出现「省 市 · 玩家 ID」标签（`RAS_PlayerSlot.cs:35`、`RAS_LocationPanel.cs:1117`）。

### 进阶用法：源码构建后跑离线体检

修改数据表、Builder 或定位脚本后，可在 Unity 2022.3.22f1 中运行以下批处理入口（入口来自仓库脚本；本次文档更新未重跑这些源码体检）：

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorBuilder.CompileUdonFromBatch -quit -logFile compile.log
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorQA.RunFromBatch -quit -logFile qa.log
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorQA.CityAuditFromBatch -quit -logFile city.log
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorQA.GeoAuditFromBatch -quit -logFile geo.log
```

入口位置：`RealityAnchorBuilder.cs:462`、`RealityAnchorQA.cs:26`、`RealityAnchorQA.cs:545`、`RealityAnchorQA.cs:435`。预期结果：UdonSharp 编译无诊断错误，QA 场景体检无失败项，城市坐标落省无错误，地名仲裁样本与期望一致。若失败，先检查 `MapData` 文件是否齐全、字体是否缺字，再根据日志中的 `[QA]` 行定位（依据：`docs/ARCHITECTURE.md:99-105`）。仓库记录的历史基线为：城市归属缺失 0、字体缺字 0、338 条城市落省不符 0、第四源裁决矩阵 8/8（依据：`docs/LOCATION-PIPELINE.md:107-113`；该基线是历史记录，本次文档更新未重新运行）。

### 三个典型使用场景

- **世界大厅/出生点**：把面板挂在出生点附近，玩家进房后可自行打开开关，让同房间的人看到自己来自哪里；默认关闭，不强制任何人暴露位置（`RAS_PlayerSlot.cs:35`）。
- **朋友聚会/活动房间**：16 人以内的小房间更适合使用；同城、同省或同国的标签会自动合并错行，不会堆叠在同一行（`docs/ARCHITECTURE.md:26-30`）。
- **带加速器的玩家**：定位只反映网络出口所在地；主源识别为机房/托管出口时会加上「（出口）」提示，境外结果显示在右侧世界地图（`RAS_PlayerSlot.cs:347-358`、`docs/LOCATION-PIPELINE.md:118-119`）。

### 世界作者验收流程

在公开上传前，建议在单独的测试世界完整走一遍以下检查；需要多账号的步骤无法由仓库的 ClientSim 单客户端自动化替代（依据：`docs/LOCATION-PIPELINE.md:114`）。

1. **默认状态**：进入测试房间，确认面板没有显示任何玩家标签，也没有省份被框选；此时没有点击开关的玩家不应触发查询（`RAS_PlayerSlot.cs:35`）。
2. **单人开关**：点击「显示我的位置」，确认自己的槽位出现「省 市 · 玩家 ID」标签，且对应省份被框选；再次点击开关，确认标签与框选消失且槽位被释放；再打开一次应直接恢复上次结果，不再重新请求 IP（`RAS_LocationPanel.cs:1152-1275`）。
3. **多人互见**：用两个账号进入同一测试世界，两个账号分别打开开关，确认双方都能看到对方标签；让其中一个账号离开，确认其标签被清理（`RAS_LocationPanel.cs:1110-1115`、`docs/ARCHITECTURE.md:26-31`）。
4. **同城/同省分组**：用同一出口或相近出口的账号打开开关，确认标签按省、市、区县、出口状态分组并错行，不互相覆盖（`docs/ARCHITECTURE.md:26-30`）。
5. **出口提示**：在有加速器或机房出口的网络下测试时，确认名字后出现「（出口）」且显示在合理的地图区域；没有机房标记的代理可能不会出现该提示，这是已知限制（`RAS_PlayerSlot.cs:347-358`）。
6. **满员与离场**：如条件允许，确认已有 16 位玩家打开开关后第 17 位不会新增显示，且有人关闭开关或离场后新玩家可以重新占槽（`RealityAnchorBuilder.cs:718`）。
7. **日志检查**：测试期间若需把日志发到 Issue，请先删除完整 IP、个人路径与玩家隐私信息；不要把未脱敏的 `Player.log` 直接公开（`DISCLAIMER.md:53-66`）。

### 二次开发建议

- **改布局或尺寸**：调整 `RealityAnchorBuilder.cs:921-937` 里的地图宽度、间距与开关尺寸常量后重新生成 prefab；不要只改场景实例，否则下次运行 Builder 会被覆盖（依据：`docs/ARCHITECTURE.md:88-95`）。
- **改地图数据**：更新 `MapData/` 后先运行 `RAMapTexture.RunFromBatch` 生成贴图与锚点（`RAMapTexture.cs:68`），再运行 Builder。
- **改字体**：源码 Builder 默认读取 `SIMKAI.TTF`，请换成合法授权的字体，或使用成品包内置的 Noto 方案并保留 OFL 许可文件（`RealityAnchorBuilder.cs:1067-1068`、`NOTICE.md:23-32`）。
- **加玩家槽位**：需要同时改槽位数量、标签池、同步字段和压力测试；当前版本固定 16 人，不建议在未验证的情况下直接改大（`RealityAnchorBuilder.cs:718`）。

## 工作原理与目录结构

### 从进房到显示

1. 玩家进入世界后默认不占槽；只有点击「显示我的位置」后，`RAS_LocationPanel` 才为本地玩家按需抢占空槽（`RAS_LocationPanel.cs:182`、`docs/ARCHITECTURE.md:32-40`）。
2. 玩家点击「显示我的位置」后，`RAS_PlayerSlot` 先请求主源 `ipwho.is`，再按结果与网络情况进入备源或国内复核链路（`RAS_PlayerSlot.cs:169`、`docs/LOCATION-PIPELINE.md:16-44`）。
3. 每次请求单跳超时约 15 秒；同一客户端因 VRChat 字符串下载限流，两跳之间保留约 6 秒间隔；迟到的旧回调会按 `activeUrl` 丢弃，避免串源（`RAS_PlayerSlot.cs:132`、`:216`、`docs/LOCATION-PIPELINE.md:48-51`）。
4. 国内主源结果会先立即写入同步字段并显示到面板，再在后台用纯真做中文地名复核；纯真未到区县时等待约 6 秒请求 ipip 复核地市，并按同省校验与裁决规则自动更新，不再让面板一直停在「定位中……」（`RAS_PlayerSlot.cs:534-556`、`docs/LOCATION-PIPELINE.md:26-44`）。
5. 最终只把省、市、区县、国家、出口标记与占位者写入同步字段，不写完整 IP；机房/托管出口会打上出口标记；境外结果映射到世界地图落点（`RAS_PlayerSlot.cs:13-35`、`:347-358`、`docs/LOCATION-PIPELINE.md:94-98`）。
6. 面板主控 `Update()` 约每 0.4 秒调用一次 `Render()`，读取 16 个槽位，跳过已离场或没有结果的槽，按省/市/区县/出口分组生成标签（`RAS_LocationPanel.cs:575`、`:654`、`docs/ARCHITECTURE.md:26-31`）。
7. 有玩家的省份写入高亮材质的 `_Index0.._Index15`，最多同时框选 16 个省份；离场或关闭开关时作废渲染指纹，避免旧标签残留（`RAS_LocationPanel.cs:1123-1149`、`docs/ARCHITECTURE.md:29-31`）。

### 四源仲裁与地名匹配细节

**主源与备源（英文 JSON）**：主源 `ipwho.is` 返回国家码、英文省/市名、经纬度与机房标记；主源失败或超时后切换到 `api.ip.sb/geoip/`。国内结果会把英文地名与坐标互相校验：先在城市表 338 个英文/拼音键里做最长命中匹配，再在 34 个省级键里匹配；如果地名与坐标距离超过约 500 km，则丢弃地名、只按坐标判定；没有可用地名时，优先在 150 km 内找最近城市，再退到 3000 km 内找最近省份（依据：`docs/LOCATION-PIPELINE.md:26-31`、`:53-63`）。

**特别行政区与台湾**：不经过中文地名或最近城市匹配，而是按 `country_code` 直接映射到省级条目，避免被邻近城市规则误判（依据：`docs/LOCATION-PIPELINE.md:24-25`、`:64`、`RAS_PlayerSlot.cs:962`）。

**第三源（中文地名复核）**：国内结果继续请求纯真 IP 库。解析时只取分隔符后的市名段做匹配，而不是用整串文本兜底；这样做是为了避免“只写了省名”的记录被误认成同名的州或城市。如果能在区县表命中区县，就直接提交结果，不再请求第四源（依据：`docs/LOCATION-PIPELINE.md:33-36`、`:53-64`）。

**第四源（地市复核）**：纯真没有给出区县时，等待约 6 秒补满同客户端的下载间隔，再请求 ipip.net；第四源只接受与主源同省的城市。裁决规则是：纯真没给城市时采用 ipip；纯真给的是省会而 ipip 给出同省其他地市时采用 ipip；纯真给出其他地市而 ipip 给省会时保留纯真；两边都是其他地市且冲突时保留纯真。第四源失败、超时或文本异常时，回落到纯真或主源结果（依据：`docs/LOCATION-PIPELINE.md:37-43`、`:66-77`）。

**超时、重试与迟到回调**：每次请求单跳约 15 秒超时；超时或失败后按退避策略重试，超过上限保留「定位失败」状态；重试前会清空上一轮的临时状态。每次发请求都记录 `activeUrl`，回调开头比对 URL，不匹配就丢弃，避免上一源的迟到响应被当成下一源解析（依据：`docs/LOCATION-PIPELINE.md:46-51`、`RAS_PlayerSlot.cs:150-169`、`:216`、`:280`、`:883-906`）。VRChat 对同一客户端的字符串下载约 5 秒限流，因此两跳之间设置约 6 秒间隔；16 人同时进房时请求会排队（`docs/LOCATION-PIPELINE.md:120`、`RAS_PlayerSlot.cs:132`）。

### 面板结构与渲染

面板是单一根节点 `[现实锚点]` 及其整棵子树，移动时只需拖动根节点（依据：`docs/ARCHITECTURE.md:5-16`）：

- **底板**：深色背板，约 2.24 m × 1.608 m；
- **中国地图面**：2.20 m × 1.568 m 的 Quad，贴 `RA_ChinaMap.png`；
- **省份框选层**：同尺寸透明 Quad，使用 `RA_ProvinceHL.shader`；框选索引来自 `RA_ChinaProv.png` 与 `RA_ChinaDist.png` 两个辅助通道；
- **位置文字**：中国图 16 个文字对象、世界图 16 个文字对象，使用 TextMeshPro；
- **显示开关**：左侧卡片、轨道、滑块、「显示我的位置」文字、`BoxCollider` 与 `RAS_Button`。

地图贴图通道与 Shader 用途见 `docs/ARCHITECTURE.md:81-86`；文字格式由面板在运行时根据同步字段拼装，不把完整 IP 写进文字（`RAS_PlayerSlot.cs:13-35`）。

### 数据覆盖

- 省级条目 34 个，中国城市表 338 条（337 个地级行政区 + 1 个补充县级市条目），区县表 98 条并带 120 条旧称别名，覆盖 4 个直辖市与部分重点城市；世界地图有 120 个国家/地区标签落点（原有 28 个，新增 92 个；依据：`NOTICE.md:51-56`）。
- 城市表与区县表以 Builder 序列化数组写入面板；未收录的区县会回落到所属地级市或省级标签，不保证与最新行政区划调整同步（`docs/ARCHITECTURE.md:70-79`、`NOTICE.md:51-56`）。
- 中国地图为自然资源部标准地图服务公开矢量数据二次渲染，市界细线参考公开数据；世界地图为 GS(2021)5443 整理贴图；二者均为游戏内示意图，不构成标准地图，不具备审图号（`NOTICE.md:38-47`）。

### 地图贴图与省框细节

- `RA_ChinaMap.png`：中国政区底图，浅色省份分区设色、细灰省界、深色国界与地级市细界线，海面透明以露出深色底板；像素尺寸为 4096 级（依据：`docs/ARCHITECTURE.md:13`、`:81-83`）。
- `RA_ChinaProv.png`：保存省号与跨一条省界后的邻省编号，用于让相邻省份的框线在省内收口，减少双线压边、断线与毛刺（依据：`docs/ARCHITECTURE.md:83-84`）。
- `RA_ChinaDist.png`：保存到省界的距离与省内最大距离，`DistScale = 4.0`，用于框线宽度与转角计算（依据：`docs/ARCHITECTURE.md:85`）。
- `RA_WorldMap.png`：右侧世界地图贴图，原图约 4096 × 2544；境外与出口玩家按国家/地区落点显示（依据：`docs/ARCHITECTURE.md:13`、`docs/LOCATION-PIPELINE.md:24`）。
- 面板材质通过 `_Index0.._Index15` 指定需要框选的省份编号，空白值为 `-100`；最多同时高亮 16 个省份，也就是所有有玩家且打开开关的省份（依据：`docs/ARCHITECTURE.md:86`、`RAS_LocationPanel.cs:1080-1089`）。
- 左侧开关卡片与滑块由 `RA_SwitchUI.shader` 绘制圆角与开关状态；开关的点击交互由 `RAS_Button` 转发到面板事件（依据：`docs/ARCHITECTURE.md:86`、`RealityAnchorBuilder.cs:880-886`）。

### 维护数据表时的注意点

- 城市表由六张同序数组组成（中文短名、纬度、经度、两组英文/拼音键、期望落省编号），新增或修改时必须六张一起改，长度与顺序保持一致；一般只在末尾追加，避免已有下标偏移（依据：`docs/ARCHITECTURE.md:68-79`、`docs/LOCATION-PIPELINE.md:105`）。
- 英文键匹配采用最长命中；新增短键前先运行 `RealityAnchorQA.CityKeyConflictFromBatch` 检查子串冲突（入口：`RealityAnchorQA.cs:577`；依据：`docs/LOCATION-PIPELINE.md:103`）。
- 中文地名存在省名与市名同词的情况，匹配逻辑依赖分隔符后的市名段与同省校验；新增同名条目时要同时检查第三源与第四源两条路径（依据：`docs/LOCATION-PIPELINE.md:56-64`、`:102`）。
- 修改城市表后运行 `CityAuditFromBatch` 与 `GeoAuditFromBatch`，确认所有城市坐标落在期望省份、地名仲裁样本符合预期（`RealityAnchorQA.cs:545`、`:435`；依据：`docs/ARCHITECTURE.md:102-104`）。
- 地点别名与区县表同样由 Builder 序列化写入面板；只改数据表不重新运行 Builder，运行时不会看到变化（依据：`docs/ARCHITECTURE.md:88-95`）。

### 离线自检体系

| 层级 | 入口 | 作用 | 依据 |
|---|---|---|---|
| Udon 编译 | `RealityAnchorBuilder.CompileUdonFromBatch` | 检查 UdonSharp 编译诊断与未暴露给 Udon 的方法 | `RealityAnchorBuilder.cs:462` |
| 场景体检 | `RealityAnchorQA.RunFromBatch` | 检查层级、缩放、开关碰撞、16 槽默认关闭、字体缺字、贴图与遮挡等 | `RealityAnchorQA.cs:26` |
| 地名复算 | `RealityAnchorQA.GeoAuditFromBatch` | 复算地名仲裁与错标纠正样本 | `RealityAnchorQA.cs:435` |
| 城市落省 | `RealityAnchorQA.CityAuditFromBatch`、`CityKeyConflictFromBatch` | 检查城市坐标是否落在期望省份、英文键是否冲突 | `RealityAnchorQA.cs:545`、`:577` |
| 运行时时间线 | `RAPlayTest.RunFromBatch` | 在 Play 模式/ClientSim 下验证默认 0 行、开关、显示、出口标记、关开关等 | `RAPlayTest.cs:15` |
| 离线预览 | `WorldAudit.RenderPreviewManyFromBatch`、`RenderSwitchCloseupFromBatch` | 渲染多人预览、世界地图与开关近景示意图 | `WorldAudit.cs:291`、`:267` |

### 目录结构

```text
ZSCR-RealityAnchor/
├── README.md / README.en.md / DISCLAIMER.md / NOTICE.md
├── CONTRIBUTING.md / SECURITY.md / CHANGELOG.md / LICENSE
├── .github/ISSUE_TEMPLATE/{bug_report.md,feature_request.md} 与 pull_request_template.md
├── docs/
│   ├── ARCHITECTURE.md            模块、面板结构、自检体系说明
│   ├── LOCATION-PIPELINE.md       四源定位、地名仲裁、数据覆盖与基线
│   ├── PUBLISHING.md              About / Topics / Release / 分享文案
│   └── images/                    README 预览图（均为离线渲染示意图）
├── Assets/RealityAnchor/
│   ├── Scripts/
│   │   ├── RAS_LocationPanel.cs   面板主控：槽位、同步、标签分组、省框选、开关
│   │   ├── RAS_PlayerSlot.cs      单槽定位：四源链路、解析、超时重试、同步字段
│   │   ├── RAS_Button.cs          交互转发组件
│   │   └── RAPlayProbe.cs         编辑器 Play / ClientSim 测试探针
│   ├── Editor/
│   │   ├── RealityAnchorBuilder.cs  数据表、字体预烘、生成面板、批处理入口
│   │   ├── RAMapTexture.cs          读取地图数据、生成省级贴图与锚点
│   │   ├── RealityAnchorQA.cs       场景体检、地名复算、城市落省检查
│   │   ├── WorldAudit.cs            离线预览渲染与场景审计
│   │   ├── RAPlayTest.cs            Play 模式时间线测试入口
│   │   ├── RAFixVars.cs             Udon 字段修复工具
│   │   ├── RAInteractDebug.cs       交互调试工具
│   │   └── RAVerify.cs              数据源与校验工具
│   ├── Shaders/                   RA_ProvinceHL.shader / RA_SwitchUI.shader
│   └── Textures/                  中国地图、省界、区县、世界地图与开关贴图
├── MapData/                       省界与国界多边形、省级标注锚点
└── tools/render_official_cn.py    中国地图贴图生成脚本
```

## FAQ

**Q1：进房后为什么看不到任何位置？**  
开关默认关闭，而且每位玩家必须自己开启 VRChat 的「允许不受信任的链接」并点击「显示我的位置」；未打开开关的人不占槽、不查询、不显示，面板不会替玩家自动打开（`RAS_PlayerSlot.cs:35`、`RealityAnchorBuilder.cs:817-822`）。

**Q2：为什么显示「定位失败」或长时间没有结果？**  
常见原因是未开启不受信任链接、四个公开接口临时不可用、网络无法访问接口，或者已有 16 位玩家打开开关占满槽位。主源结果会先上图，第三/第四源只做后台复核，所以正常情况下不需要等待十几秒才看到标签；如果一直是「定位中」，先确认未开启不受信任链接或接口不可达（`RealityAnchorBuilder.cs:718`、`NOTICE.md:60-70`）。

**Q3：开了加速器，为什么显示的是别的地方？**  
IP 定位只能到网络出口所在地；共享出口、NAT、校园网/公司网、代理、VPN 与游戏加速器都会让结果落到出口城市或国家。主源报告机房/托管出口时会加「（出口）」标记，但不保证覆盖所有代理（`RAS_PlayerSlot.cs:347-358`、`docs/LOCATION-PIPELINE.md:118-119`）。

**Q4：为什么最多只能显示 16 个人？**  
当前版本用 16 个固定槽位、16 个中国图文字对象、16 个世界图文字对象和最多 16 个省份高亮索引；槽位只分配给已打开开关的玩家，未打开开关的人不占槽，第 17 位打开开关的玩家需要等待有人关闭开关或离场（`RealityAnchorBuilder.cs:718`、`docs/ARCHITECTURE.md:24-30`）。

**Q5：同城、同省的人很多时标签会重叠吗？**  
面板会按省、市、区县、出口状态分组，同城/同区县合并，同省或同国家错行排布；不需要玩家手动调整（`docs/ARCHITECTURE.md:26-30`、`RAS_LocationPanel.cs:619`）。

**Q6：为什么有些人定位很快，有些人要等几秒？**  
VRChat 的字符串下载对同一客户端大约有 5 秒限流；请求之间保留约 6 秒间隔，单跳超时 15 秒。现在主源结果一返回就先显示到面板，第三/第四源的复核在后台进行并自动更新，因此不会因为复核排队而长时间停在「定位中……」；如果主源本身拥堵或失败，才需要等待备源/重试（`docs/LOCATION-PIPELINE.md:120`、`RAS_PlayerSlot.cs:534-556`）。

**Q7：源码构建找不到场景或报字体错误怎么办？**  
检查 `ScenePath`（`RealityAnchorBuilder.cs:17`）和 `FontSrcPath`（`RealityAnchorBuilder.cs:1067-1068`）；场景路径要指向你的世界场景，字体要使用合法授权且包含面板所需汉字的 TTF。修改后重新运行 Builder（`RealityAnchorBuilder.cs:420`、`:432`）。

**Q8：导入成品包后文字不显示、材质变粉或开关没反应？**  
确认 Unity 2022.3.22f1、TMP 3.0.6 且没有旧版 TextMeshPro 冲突；不要删除开关上的 `BoxCollider` 与 `RAS_Button`。成品包已内置 TMP 最小资源，其它 TMP 版本未验证（`NOTICE.md:18`、`RealityAnchorBuilder.cs:880-886`）。

**Q9：可以用于 Quest / Android 或其它 Unity、SDK 版本吗？**  
未验证且不承诺。当前只验证过 PC 端 Windows 上的 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1 + TMP 3.0.6（`NOTICE.md:15-18`）。

**Q10：地图是标准地图吗？可以用于正式发布吗？**  
不是。中国地图和世界地图都是游戏内示意图，不构成标准地图，不具备审图号；如果公开世界涉及地图发布，请按所在地要求自行核对并必要时使用经审核的标准地图（`NOTICE.md:38-47`、`DISCLAIMER.md:26-31`）。

**Q11：为什么只有四个直辖市和部分重点城市能精确到区县？**  
区县表目前有 98 条名称与 120 条旧称别名，覆盖 4 个直辖市与部分重点城市；其余地区会回落到地级市或省级标签，这是数据规模与维护成本的选择（`NOTICE.md:51-56`、`docs/LOCATION-PIPELINE.md:94-95`）。

**Q12：项目会收集我的 IP 或上传到作者服务器吗？**  
不会上传到作者服务器；项目没有后端。玩家打开开关后，客户端直接请求四个公开 IP 接口，接口运营方会按常规收到请求来源 IP；其他玩家只会收到省、市、区县、国家、出口标记与显示开关，不会收到完整 IP（`docs/LOCATION-PIPELINE.md:118-119`、`RAS_PlayerSlot.cs:13-35`）。

**Q13：运行时会不会调用 AI 模型？**  
不会。AI 辅助仅用于开发阶段的代码、文档与发布文案整理，面板运行时不连接任何 AI 服务（`DISCLAIMER.md:17`）。

**Q14：可以修改、二次分发或商用吗？**  
自有代码与文档采用 MIT License；地图、字体、TMP Essential Resources、VRChat SDK 等第三方内容不在 MIT 范围内。二次分发时请保留 `LICENSE`、`NOTICE.md` 与 `DISCLAIMER.md`，并自行确认第三方素材的商用许可（`LICENSE`、`NOTICE.md:23-47`）。

**Q15：玩家离场后地图上还留着名字怎么办？**  
当前版本会在 `OnPlayerLeft` 时释放槽位并作废渲染指纹，面板重排后不再显示该玩家；如果仍复现，请确认使用的是 v1.7.0 且没有手动改坏脚本，并带脱敏日志到 GitHub Issues 反馈（`RAS_LocationPanel.cs:1110-1115`、`docs/ARCHITECTURE.md:29-31`）。

## 已知限制与路线图

### 已知限制

- **只到 IP 级别**：不提供 GPS、基站或实名定位；共享出口、NAT、基站、校园网、公司网络、云游戏、代理与加速器都会让位置落到出口所在地，不保证准确率（`docs/LOCATION-PIPELINE.md:118-120`）。
- **必须开启不受信任链接**：四个查询接口域名不在 VRChat 默认信任列表内，玩家需要开启「允许不受信任的链接」，并自行评估该设置的安全影响（`docs/LOCATION-PIPELINE.md:14`、`DISCLAIMER.md:70-71`）。
- **16 人显示上限**：槽位数量固定为 16，且只分配给已打开开关的玩家；已有 16 位玩家打开开关后，第 17 位需要等待空位（`RealityAnchorBuilder.cs:718`）。
- **请求限流与延迟**：同一客户端请求间隔约 6 秒、单跳超时 15 秒；16 人同时进房时可能排队或触发重试（`docs/LOCATION-PIPELINE.md:120`）。
- **接口不保证长期可用**：四个公开接口由第三方运营，可能限流、改字段、停止服务或调整许可；本项目不提供自有代理或兜底服务器（`docs/LOCATION-PIPELINE.md:7-14`、`DISCLAIMER.md:24`）。
- **数据覆盖有限**：中国城市表 338 条、区县表 98 条 / 120 条别名，未收录的县级市和区县会回落；世界地图仅内置 120 个主要国家/地区落点，未收录地区会回落，且不保证与最新区划调整同步（`NOTICE.md:51-56`）。
- **地图为示意图**：中国地图、世界地图均为二次渲染/整理的示意贴图，不构成标准地图，不具备审图号；边界、比例与地名可能与官方标准图存在差异（`NOTICE.md:38-47`）。
- **平台与版本范围有限**：只验证 PC 端 Windows 上的 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1 + TMP 3.0.6；Quest/Android 与其他版本未验证（`NOTICE.md:15-18`）。
- **源码自动化未覆盖真实多人房间**：仓库的 Play 模式测试基于 ClientSim 单客户端时间线，真实 VRChat 多人同房仍需作者用多账号实测（`docs/LOCATION-PIPELINE.md:114`）。
- **不打算做**：独立 App、网页服务、自有服务器、账号系统、定位历史存储、玩家追踪或精确 GPS；也不承诺 Quest 端、其它 Unity/SDK 版本或第三方接口长期可用。

### 兼容性矩阵

| 环境 | 状态 | 依据 |
|---|---|---|
| Windows + Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1 + TMP 3.0.6 | 已验证（仓库记录与成品包验证使用此组合） | `NOTICE.md:15-18`、`CHANGELOG.md:25` |
| macOS / Linux 编辑器 | 未验证 | `NOTICE.md:15-18` |
| Quest / Android 独立端 | 未验证，不承诺 | `NOTICE.md:15-18` |
| 其它 Unity 或 VRChat SDK 版本 | 未验证，不承诺 | `NOTICE.md:15-18` |
| 真实 VRChat 多人同房 | 需作者用多账号实测；仓库自动化仅覆盖 ClientSim 单客户端时间线 | `docs/LOCATION-PIPELINE.md:114` |

### 路线图

- 补充更多区县数据与别名，改善地级市以下的定位覆盖。
- 增加更多离线自检与本地化文档，降低源码构建门槛。
- 根据社区反馈修复兼容性与显示细节问题；不承诺具体发布时间或功能交付。

## 贡献方式

欢迎提交 Issue 与 Pull Request，请先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)；安全与隐私问题见 [SECURITY.md](SECURITY.md)，不要在公开 Issue 中粘贴 IP、Token 或未脱敏日志。

## 致谢与依赖

- **运行环境**：Unity 2022.3.22f1、VRChat Creator Companion、VRChat Worlds SDK 3.10.1（UdonSharp）、TextMeshPro 3.0.6（`NOTICE.md:15-18`）。
- **成品包内置第三方资源**：TMP Essential Resources 最小集（Unity Companion License）、Noto Sans CJK SC Bold（SIL OFL 1.1）及其预烘 TMP 字体/材质（`NOTICE.md:23-32`）。
- **地图与地理数据**：自然资源部标准地图服务公开矢量数据二次渲染、阿里云 DataV.GeoAtlas 市界细线、GS(2021)5443 整理贴图、Natural Earth 1:110m 标签点换算落点；均为游戏内示意图，详细来源、坐标系说明与分发边界见 [NOTICE.md](NOTICE.md)（`NOTICE.md:38-47`）。
- **公开 IP 接口**：`ipwho.is`、`api.ip.sb`、`ip.zxinc.org`、`myip.ipip.net`；与这些运营方无关联，使用受各自条款约束（`NOTICE.md:60-70`）。
- **AI 辅助说明**：代码、文档与发布文案在开发过程中使用 DeepSeek V4.1 Flash 辅助编写、审查与整理；面板运行时不会调用 AI 模型，也不向 AI 服务发送数据（`DISCLAIMER.md:17`）。
- **完整声明**：逐项授权、商标、数据流向与权利通知方式见 [NOTICE.md](NOTICE.md)、[DISCLAIMER.md](DISCLAIMER.md) 与 [SECURITY.md](SECURITY.md)。

## 免责声明

- 本项目是 VRChat 游戏内工具，非 VRChat 或 Unity 官方产品，与二者无关联，未获授权或背书。
- IP 定位仅供游戏内展示，受出口、代理与加速器影响，不保证准确，不可用于导航、测绘、救援等专业用途。
- 地图为游戏内示意图，不构成标准地图、不具备审图号；第三方内容的授权与合规责任由使用者自行确认。
- 完整条款见 [DISCLAIMER.md](DISCLAIMER.md)。

## 许可证

本项目自有代码与文档采用 [MIT License](LICENSE)；地图、字体、SDK、TMP Essential Resources 等第三方内容不在 MIT 范围内，详见 [NOTICE.md](NOTICE.md)。

## 目录

- [为什么做这个](#为什么做这个)
- [功能亮点](#功能亮点)
  - [房间内能做什么](#房间内能做什么)
  - [隐私与显示开关](#隐私与显示开关)
- [截图与预览](#截图与预览)
  - [如何重新生成预览图](#如何重新生成预览图)
- [快速开始](#快速开始)
  - [环境要求](#环境要求)
  - [路线 A：直接使用成品安装包（推荐）](#路线-a直接使用成品安装包推荐)
  - [成品安装包里有什么](#成品安装包里有什么)
  - [路线 B：从源码构建](#路线-b从源码构建)
  - [上传前检查清单](#上传前检查清单)
- [配置说明](#配置说明)
  - [运行时同步字段](#运行时同步字段)
  - [开关交互流程](#开关交互流程)
- [使用示例](#使用示例)
  - [最小可用：直接摆放成品包](#最小可用直接摆放成品包)
  - [进阶用法：源码构建后跑离线体检](#进阶用法源码构建后跑离线体检)
  - [三个典型使用场景](#三个典型使用场景)
  - [世界作者验收流程](#世界作者验收流程)
  - [二次开发建议](#二次开发建议)
- [工作原理与目录结构](#工作原理与目录结构)
  - [从进房到显示](#从进房到显示)
  - [四源仲裁与地名匹配细节](#四源仲裁与地名匹配细节)
  - [面板结构与渲染](#面板结构与渲染)
  - [数据覆盖](#数据覆盖)
  - [地图贴图与省框细节](#地图贴图与省框细节)
  - [维护数据表时的注意点](#维护数据表时的注意点)
  - [离线自检体系](#离线自检体系)
  - [目录结构](#目录结构)
- [FAQ](#faq)
- [已知限制与路线图](#已知限制与路线图)
  - [已知限制](#已知限制)
  - [兼容性矩阵](#兼容性矩阵)
  - [路线图](#路线图)
- [贡献方式](#贡献方式)
- [致谢与依赖](#致谢与依赖)
- [免责声明](#免责声明)
- [许可证](#许可证)
