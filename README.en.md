# Reality Anchor

**A room location panel for VRChat world creators.**

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/zscrcn/ZSCR-RealityAnchor?label=release)](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.5.0)

## Why this exists

Asking visitors where they are from does not scale, and a backend adds cost. This UdonSharp panel resolves each player's public-IP region on the client and syncs only the result: no author server, nobody shown by default, opt-in via a switch.

## Highlights

- **Opt-in**: 16 slots; players enable the switch themselves.
- **Four IP sources**: `ipwho.is`, `api.ip.sb`, `ip.zxinc.org`, `myip.ipip.net`, with fallback.
- **China map**: highlights every province with a player and groups labels by province, city, and district.
- **World map**: shows overseas or exit-node players with an exit tag.
- **Ready package**: Release `v1.5.0` ships `RealityAnchor_v1.5.0.unitypackage`.

Quest/Android and other versions are unverified.

## Screenshots

`WorldAudit` offline renders, not in-game captures.

![multi](docs/images/preview_many.png)
![world](docs/images/preview_world.png)
![switch](docs/images/switch_closeup.png)
![package](docs/images/preview_package.png)

## Quick start

### Use the release package (recommended)

1. Use Unity **2022.3.22f1**, a VCC **Worlds** project, VRChat Worlds SDK **3.10.1**, and TMP **3.0.6**.
2. Download `RealityAnchor_v1.5.0.unitypackage` from [Release v1.5.0](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.5.0), then `Import All`.
3. Drag `Assets/RealityAnchor/RealityAnchor.prefab` into your scene; the root `[现实锚点]` is the whole panel, about 5.2 m × 1.6 m (`RealityAnchorBuilder.cs:885-901`).
4. Build and upload with the VRChat SDK.
5. In VRChat, enable **Allow Untrusted URLs** and click **显示我的位置**; a province outline and label should appear (`RAS_PlayerSlot.cs:71-94`, `RAS_LocationPanel.cs:1117`, `RAS_PlayerSlot.cs:35`).

Common failures: missing text needs TMP 3.0.6; lookup fails with untrusted URLs off, blocked endpoints, or full slots (`RealityAnchorBuilder.cs:682`); a dead switch loses its `BoxCollider` or `RAS_Button` (`RealityAnchorBuilder.cs:844-850`).

### Build from source

Copy `Assets/RealityAnchor` and the three `MapData/*.txt` files into your project, set a licensed Chinese TTF at `FontSrcPath` (`RealityAnchorBuilder.cs:1031`), and set `ScenePath` (`RealityAnchorBuilder.cs:17`). Run **工具 → 现实锚点 → 生成面板到博物馆场景** (`RealityAnchorBuilder.cs:384`) or:

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorBuilder.BuildFromBatch -quit -logFile build.log
```

Expected log: `[RA] 生成完成` (`RealityAnchorBuilder.cs:877`) with no `error CS`.

## Configuration

| Item | Default | Notes |
|---|---|---|
| `[现实锚点]` Transform | (0,0,0), Y 180°, scale 1 (package) | Move/rotate the root (`RealityAnchorBuilder.cs:885-901`) |
| `RAS_PlayerSlot.showMe` | `false`, synced | Player-controlled (`RAS_PlayerSlot.cs:35`) |
| `apiUrl`..`apiUrl4` | Four public IP endpoints | `VRCUrl`; cannot be built at runtime (`RAS_PlayerSlot.cs:71-94`, `RealityAnchorBuilder.cs:781-786`) |
| Slot count | 16 | `SlotCount`; rebuild to change (`RealityAnchorBuilder.cs:682`) |
| `selfTest` / `FontSrcPath` | `false` / `SIMKAI.TTF` | Debug logs; source builds only (`RAS_LocationPanel.cs:80`, `RealityAnchorBuilder.cs:1031-1032`) |

## Examples

**Minimal**: import the package, place the prefab, build and upload, enable untrusted URLs, and click the switch in-game.

**Advanced**: after a source build, run `RealityAnchorQA.RunFromBatch` (`RealityAnchorQA.cs:26`) or `RealityAnchorQA.CityAuditFromBatch` (`RealityAnchorQA.cs:545`); not re-run for this update.

## How it works

1. Each client claims one of 16 slots (`RAS_LocationPanel.cs:176`).
2. With the switch on, the slot queries the four endpoints (`RAS_PlayerSlot.cs:169`).
3. It resolves province/city/district/country and writes synced fields, never the full IP (`RAS_PlayerSlot.cs:13-35`).
4. The panel groups labels and draws outlines (`RAS_LocationPanel.cs:693-960`).
5. A leaving player releases their slot (`RAS_LocationPanel.cs:1110-1115`).

## FAQ

- **Nothing appears**: the switch is off by default; enable untrusted URLs and click it.
- **Lookup failed**: untrusted URLs are off, endpoints unreachable, or 16 slots used.
- **Accelerator shows another place**: IP lookup sees the exit; hosting exits get an exit tag (`RAS_PlayerSlot.cs:347-358`).

## Limitations

IP-level location only; shared exits resolve to the exit. Untrusted URLs are required. District data covers four municipalities and selected cities. Maps are illustrative, not standard maps, with no approval number. No standalone app, hosted service, or accounts are planned.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md); never post IPs, tokens, or unredacted logs. See [SECURITY.md](SECURITY.md).

## Credits and dependencies

Unity 2022.3.22f1, VRChat Worlds SDK 3.10.1, TMP 3.0.6; official vector maps, DataV.GeoAtlas, GS(2021)5443; packaged Noto Sans CJK SC Bold and TMP Essentials; `ipwho.is`, `api.ip.sb`, `ip.zxinc.org`, `myip.ipip.net`. See [NOTICE.md](NOTICE.md).

## Disclaimer

A **VRChat tool**, not an official VRChat or Unity product. IP location may be inaccurate and is not for navigation, surveying, emergency, or professional use. Maps are illustrative. See [DISCLAIMER.md](DISCLAIMER.md).

## License

Original code and docs are [MIT licensed](LICENSE); third-party assets are outside the MIT grant ([NOTICE.md](NOTICE.md)).
