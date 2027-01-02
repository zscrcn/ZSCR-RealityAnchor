# 贡献指南（CONTRIBUTING）

感谢你愿意改进现实锚点 Reality Anchor。这是一个面向 VRChat 世界作者的 UdonSharp 面板项目，欢迎缺陷修复、定位数据补充、文档改进、兼容性验证和离线工具增强。

## 1. 开始之前

1. 先搜索 [已有 Issue](https://github.com/zscrcn/ZSCR-RealityAnchor/issues)，避免重复报告。
2. 大型改动（新增功能、改同步结构、改地图渲染流程、引入第三方素材）请先开一个 Feature Issue 说明动机、方案与影响范围，再写代码。
3. 参与贡献即表示你同意你的贡献按 [MIT License](LICENSE) 授权；不要提交你无权授权的代码、字体、图片或地图数据。
4. 交流保持就事论事，不人身攻击、不泄露他人隐私。

## 2. 隐私与安全红线

在 Issue、PR、提交说明、日志和截图中都不要出现：

- 真实姓名、学校、单位、家庭住址、个人邮箱、QQ、手机号；
- 完整 IP、带用户名的本机绝对路径、Token、密钥、Cookie、账号 ID；
- 玩家个人信息或未脱敏的 VRChat 日志、截图（截图请先遮住玩家名、头像、房间链接等）。

提交日志前请先脱敏；需要展示定位结果时，用「玩家 A」「示例城市」等中性占位，或把地名区域遮挡。若发现安全问题，请先阅读 [SECURITY.md](SECURITY.md)，不要在公开 Issue 中贴出利用细节或敏感数据。

## 3. 开发环境

已验证环境（Windows）：

| 工具 | 版本 |
|---|---|
| Unity | 2022.3.22f1 |
| VRChat Creator Companion | 当前稳定版（通过 VCC 创建 Worlds 工程） |
| VRChat Worlds SDK（含 UdonSharp） | 3.10.1 |
| TextMeshPro | 3.0.6 |

其它 Unity 版本、Quest/Android 构建与其它 SDK 版本属于**未验证**范围。源码构建还需要自备合法授权的中文 TTF（默认路径见 `Assets/RealityAnchor/Editor/RealityAnchorBuilder.cs:1067`），并准备 `MapData/china_polys.txt`、`MapData/china_prov.txt`、`MapData/prov_anchors.txt`（配置见 [README.md](README.md)）。

## 4. 分支、提交与 PR 规范

1. 从 `main` 切出分支，命名建议：`fix/...`、`feat/...`、`docs/...`、`chore/...`、`refactor/...`。
2. 提交信息使用约定式提交（Conventional Commits）：
   - `fix: 修复玩家离场后槽位残留`
   - `feat: 增加某地区区县别名`
   - `docs: 补充英文 README`
   - `chore: 更新 .gitignore`
3. 一个 PR 尽量只解决一件事，说明「改了什么、为什么改、怎么验证、有什么风险」。使用仓库的 [PR 模板](.github/pull_request_template.md)。
4. 不要提交以下内容：`Library/`、`Temp/`、`Logs/`、`UserSettings/`、`*.unitypackage`、`*.zip`、`*.log`、密钥文件、本地配置、带个人信息的测试数据、`MapData/gj16/`、`MapData/datav/`、`MapData/worldcand/` 原始下载目录、`*.meta`（仓库忽略 `.meta`，让导入时生成）。
5. 不要随意重写历史、强推 `main` 或修改已发布 tag；发布与版本管理由维护者处理。

## 5. 验证清单

提交前请在本地尽量完成以下验证，并在 PR 中写明结果：

1. Unity Console 无编译错误与新增警告；面板生成后 UdonSharp 编译通过。
2. 按 README「路线 B：从源码构建」重新生成 prefab，确认没有破坏原有布局、开关、16 个槽位与同步字段。
3. 运行仓库内的相关批处理检查（入口见 `Assets/RealityAnchor/Editor/`）：
   - `RealityAnchorQA.RunFromBatch`（`RealityAnchorQA.cs:26`）
   - `RealityAnchorQA.GeoAuditFromBatch`（`RealityAnchorQA.cs:435`）
   - `RealityAnchorQA.CityAuditFromBatch`（`RealityAnchorQA.cs:545`）
   - `RAPlayTest.RunFromBatch`（`RAPlayTest.cs:15`）
   - 如改动贴图/预览，再运行 `WorldAudit.RenderPreviewManyFromBatch`（`WorldAudit.cs:291`）
4. 隐私与显示开关相关改动（`RAS_PlayerSlot.cs`、`RAS_LocationPanel.cs`）需说明是否实测了：默认关闭且不占槽、打开后按需占槽并显示、关闭后清空同步字段并隐藏、关闭后本地缓存再次打开免重复查询、玩家离场释放、16 槽满员时第 17 人等待空位、多人同省/同城/同国标签。
5. 不得新增运行时对作者自有服务器的依赖；新增外部接口必须写清域名、请求参数、隐私影响并同步更新 `NOTICE.md` 与 `DISCLAIMER.md`。

## 6. 地图、字体与第三方素材

1. 只接受来源明确、可公开使用的数据或素材；必须记录来源链接、年份、坐标系（如有）、许可类型、衍生关系，并更新 [NOTICE.md](NOTICE.md)。
2. 地图贴图必须声明为「游戏内示意图，不构成标准地图，不具备审图号」；不得使用「官方标准地图」等可能误导的表述，不得提交来源不明的商业底图。
3. 地图渲染改动请同时说明是否影响省份框选、标签防重叠、市界清晰度、南海附图或内存占用；附离线渲染对比图（不得含真实玩家信息）。
4. 不要提交商业字体文件（如 `SIMKAI.TTF`）；如替换默认字体，请确认许可证允许随项目分发并附带许可文本。

## 7. 文档与翻译贡献

- 中文文档为基准；`README.en.md` 是面向英文读者的精简重写，不是逐字直译，篇幅不超过中文版 60%。
- 术语首次出现时用一句通俗的话解释；命令必须可复制，标清版本、权限、预期输出和失败排查。
- 改动行为、配置项、依赖或隐私流向时，同步更新 README、NOTICE、DISCLAIMER（如适用）与 CHANGELOG 的 `Unreleased` 小节。
- 文档中不得出现本机绝对路径中的用户名、个人邮箱、内网 IP 或敏感地理位置示例。

## 8. 评审与合并

维护者会尽量及时查看 Issue 与 PR，但本项目为个人维护的开源项目，不承诺固定响应时间。评审关注：是否解决真实问题、是否破坏现有 16 人同步与默认关闭隐私语义、是否引入未披露的第三方素材或网络依赖、是否通过验证清单。合并后由维护者按 [CHANGELOG.md](CHANGELOG.md) 记录变更。

## 9. 问题咨询

一般问题请使用 GitHub Issues，并附上：Unity 版本、VRChat Worlds SDK 版本、复现步骤、脱敏后的 Console/Player 日志、是否使用成品安装包。不要通过 Issue 发送个人联系方式或要求私下远程操作。
