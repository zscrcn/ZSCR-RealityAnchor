# 发布文案与 GitHub 仓库设置（PUBLISHING）

本文件集中保存 GitHub 仓库 About、Topics、Release 正文、首次 commit message 与分享文案，方便发版时直接复制。当前仓库已存在并已发布 `v1.6.0`（历史版本 `v1.5.0` 保留在其 Release 页面）；其中的 About/Topics 若尚未设置，可在仓库首页右侧 About 齿轮处按本文件填写。

## 1. 仓库 About 简介（≤160 字符）

```text
VRChat 世界内的位置面板（UdonSharp）：玩家客户端按公网 IP 定位，在中国/世界地图上显示位置；含开箱即用的 .unitypackage 成品包。
```

- 字数：约 77 个字符，满足 GitHub About ≤160 字符限制。
- 不写「官方」「最准」「实时定位」等无法兑现的承诺。
- 仓库 Website 可留空，或填写 Release 页面：`https://github.com/zscrcn/ZSCR-RealityAnchor/releases/latest`。

## 2. 10 个 Topics

GitHub Topics 只能使用小写字母、数字与连字符，最多 20 个。本项目使用以下 10 个：

```text
vrchat
udon
udonsharp
unity
vrchat-world
vrchat-sdk
ip-geolocation
world-map
unity-editor
open-source
```

## 3. 当前 Release 说明（v1.6.0）

- **Tag**：`v1.6.0`
- **Release 标题**：`v1.6.0 — 现实锚点成品安装包`
- **附件**：`RealityAnchor_v1.6.0.unitypackage`
- **Release 正文**（可直接粘贴到 GitHub Release 编辑框）：

````markdown
## 直接下载安装包（推荐，拖进 Unity 即可使用）

- 下载附件：`RealityAnchor_v1.6.0.unitypackage`
- 环境：Unity **2022.3.22f1** + VRChat Worlds SDK **3.10.1** + TextMeshPro **3.0.6**（Windows 已验证）
- 三步使用：
  1. 在 Unity 中导入安装包（`Import All`）；
  2. 把 `Assets/RealityAnchor/RealityAnchor.prefab` 拖进你的世界场景，按需要移动/旋转；
  3. 按 VRChat SDK 流程构建上传，进房后在 VRChat 设置中开启「允许不受信任的链接」，再点击面板左侧「显示我的位置」。

## v1.6.0 亮点

- 世界地图国家/地区落点表由 28 个扩充至 120 个：保留原有 28 个索引与坐标不变，新增 92 个主要国家和地区落点，覆盖欧洲、亚洲、非洲、北美/中美、南美与大洋洲。
- 成品安装包已用更新后的 Builder 重建 prefab 并重新预烘 Noto Sans CJK SC Bold 字体资产（1928 个字符）：120 个国家/地区表随包生效，无需在 Unity 中运行 Builder。
- 自包含 prefab，共 49 个文件：脚本、材质、贴图、Shader、Udon 程序资产、字体与 TMP 最小资源；字体为 SIL OFL 1.1 的 Noto Sans CJK SC Bold，附带许可文件。
- 干净 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1 工程导入验证通过：33 个 TMP 文本使用 Noto 字体与材质，41 个 MeshRenderer、18 个 UdonBehaviour 均无缺失，字体资产 4096×4096，新增国家/地区名称字符可正常取字。
- 16 个玩家槽位，玩家离场自动释放；显示开关默认关闭，不同步完整 IP。

## 已知限制

- 定位只到公网 IP 归属地，加速器/代理/机房出口会显示出口位置并带「（出口）」标记。
- 地图为游戏内示意图，不构成标准地图，不具备审图号。
- Quest / Android 端与其它 Unity/SDK 版本未验证。

## 文档与许可

- 使用、配置与排查见仓库 [README.md](https://github.com/zscrcn/ZSCR-RealityAnchor/blob/main/README.md)
- 第三方素材与数据来源见 [NOTICE.md](https://github.com/zscrcn/ZSCR-RealityAnchor/blob/main/NOTICE.md)
- 免责声明见 [DISCLAIMER.md](https://github.com/zscrcn/ZSCR-RealityAnchor/blob/main/DISCLAIMER.md)
- 自有代码与文档采用 MIT License；第三方资源不在 MIT 范围内。

本项目是非官方 VRChat 游戏内工具，与 VRChat Inc.、Unity Technologies 无关联，未获其授权或背书。
````

## 4. 首次 commit message（全新初始化仓库时使用）

当前仓库已有提交历史，**不要为了套用这条信息而重写历史**。仅在另建空仓库或重新初始化时作为首次提交说明：

```text
feat: 初始化现实锚点 VRChat 位置面板 v1.6.0

- 导入 UdonSharp 位置面板源码、MapData 与工具脚本
- 支持四源 IP 定位、中国/世界地图显示、16 人槽位与默认关闭显示开关
- 附带 README、NOTICE、DISCLAIMER 与成品安装包发布说明
```

等价的单行命令（会创建新提交；在已有仓库中执行会产生额外提交，勿盲目运行）：

```powershell
git commit -m "feat: 初始化现实锚点 VRChat 位置面板 v1.6.0" -m "- 导入 UdonSharp 位置面板源码、MapData 与工具脚本`n- 支持四源 IP 定位、中国/世界地图显示、16 人槽位与默认关闭显示开关`n- 附带 README、NOTICE、DISCLAIMER 与成品安装包发布说明"
```

## 5. 两条分享文案

### 文案 A：面向 VRChat 玩家/世界作者（短帖）

```text
把「大家来自哪里」做成 VRChat 房间里的地图面板：现实锚点 Reality Anchor 已开源（MIT）。
玩家进房后自己点开开关，客户端按公网 IP 查询归属地并同步给房间内所有人：中国地图框选省份、标签显示省市区，右侧世界地图显示境外/加速器出口。最多 16 人，默认关闭，不需要作者自建服务器。
Release 提供可直接拖进 Unity 的 .unitypackage 成品包；环境要求 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1。
使用前需在 VRChat 开启「允许不受信任的链接」。定位只到公网 IP 级别，地图为游戏内示意图。
仓库与下载：https://github.com/zscrcn/ZSCR-RealityAnchor
```

### 文案 B：面向 Unity / UdonSharp 开发者（技术向）

```text
分享一个 UdonSharp 小项目：ZSCR-RealityAnchor（现实锚点），MIT 开源。
它做的是 VRChat 世界内的位置面板：16 个槽位先到先得，玩家打开开关后由客户端请求四个免参数 IP 接口并做仲裁，只同步省/市/区县/国家/出口标记与开关状态，不同步完整 IP；面板负责省份框选、同城分组防重叠、右侧世界地图与离场重排。
仓库包含 Builder、离线 QA/渲染工具、MapData 与地图贴图生成脚本，Release 有已预烘 Noto 字体和 TMP 最小资源的成品 prefab 包，方便先跑起来再读源码。
已知限制与第三方素材授权写在 README / NOTICE / DISCLAIMER 里；欢迎 Issue 和 PR。
https://github.com/zscrcn/ZSCR-RealityAnchor
```

## 6. 发布前检查清单

- [ ] About 简介已填，Topics 已按第 2 节设置 10 个。
- [ ] Release 附件为最新构建，文件名与正文一致，下载链接可访问。
- [ ] `LICENSE` 被 GitHub 识别为 MIT。
- [ ] README、README.en、DISCLAIMER、NOTICE 中的相对链接与图片路径有效。
- [ ] 仓库中无真实姓名、学校/单位、个人邮箱、本机带用户名的绝对路径、Token、密钥与敏感地理位置示例。
- [ ] `CHANGELOG.md` 已记录当前版本，`Unreleased` 与版本标签一致。
- [ ] 未启用未真实运行的 CI 徽章或虚构 Star、下载量、性能数据。
