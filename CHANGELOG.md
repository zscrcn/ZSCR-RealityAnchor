# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/lang/zh-CN/).

## [1.6.0] - 2027-01-02

### Added

- 新增英文精简版 `README.en.md`、`CONTRIBUTING.md`、`SECURITY.md`、`CHANGELOG.md` 与 `docs/PUBLISHING.md`。
- 新增 `.github` 下的 Bug Issue、Feature Issue 与 Pull Request 模板。
- 新增成品安装包预览图 `docs/images/preview_package.png`。
- 世界地图国家/地区落点表由 28 个扩充至 120 个：保留原有 28 个索引与坐标不变，新增 92 个主要国家和地区落点；新落点由 Natural Earth 1:110m 标签点经图面投影标定换算，并完成数组、索引与落点范围离线校验；成品安装包已使用更新后的 Builder 重建 prefab 并重新预烘 Noto 字体（1928 个字符）。

### Changed

- 同步 `README.md`、`README.en.md`、`NOTICE.md` 与 `docs/LOCATION-PIPELINE.md` 中的世界地图落点数量、Natural Earth 数据来源说明和 Builder 行号引用。
- 按 16 节模板重写 `README.md`，补齐每步源码依据、术语解释、示意图标注、统一的功能状态与 AI 辅助说明；同步精简 `README.en.md` 至中文版 60% 以内。
- 完善 `DISCLAIMER.md` 与 `NOTICE.md`，补充数据流向、第三方授权、地图声明、AI 辅助披露与权利通知方式。
- 扩充 `.gitignore`，覆盖构建产物、发布包、日志、本地配置、IDE 文件与密钥文件。

### Fixed

- 重建成品安装包 `RealityAnchor_v1.6.0.unitypackage`（49 个文件）并在干净 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1 工程导入验证：33 个 TMP 文本使用 Noto 字体与材质、41 个 MeshRenderer、18 个 UdonBehaviour 均无缺失，prefab 内 120 项国家/地区表生效；修正文档中与成品包字体、TMP Essential Resources 和 Release 资产不一致的描述。

## [1.5.0] - 2026-12-31

### Added

- 发布开箱即用安装包 `RealityAnchor_v1.5.0.unitypackage`（Release 资产），内含自包含 prefab、运行时脚本、材质、贴图、Shader、Udon 程序资产、字体与 TMP Essential Resources 最小集，共 49 个文件。
- 成品包改用 Noto Sans CJK SC Bold（SIL OFL 1.1）预烘 TMP 字体，并随包附带 `LICENSE-NotoSansCJK.txt` 与 `RealityAnchor_使用说明.txt`。
- 新增成品包使用说明：导入后在干净 VRChat Worlds 工程中即可拖入场景使用，无需额外配置字体。

### Changed

- 调整 `NOTICE.md` 与 `DISCLAIMER.md`，披露成品包内第三方资源（Noto 字体、TMP Essential Resources 最小集）及其授权。
- 更新 Release 正文，增加成品安装包下载链接与三步使用说明。

### Fixed

- 修复干净工程导入时因缺少 TMP 最小资源导致文字不生成网格的问题。
- 清理成品包在干净 Unity 2022.3.22f1 + VRChat Worlds SDK 3.10.1 工程中的字体与材质引用：33 个 TMP 组件均使用 Noto 字体与新材质，41 个 MeshRenderer 无缺失材质或着色器，18 个 UdonBehaviour 程序资产非空。
- 修正开关文字在 TMP 重新生成后不显示的问题（「显示我的位置」ForceMeshUpdate 后字符与网格正常）。

[1.6.0]: https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.6.0
[1.5.0]: https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.5.0
