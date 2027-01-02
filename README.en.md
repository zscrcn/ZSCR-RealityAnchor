# Reality Anchor

**A room location panel for VRChat world creators.**

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/zscrcn/ZSCR-RealityAnchor?label=release)](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.7.0)

## Why this exists

Visitors' origins do not scale by asking or running a backend. This UdonSharp panel resolves each player's public-IP region on the client and syncs only the result: no author server, opt-in visibility, no slot occupied before the player turns the switch on.

## Highlights

- **Opt-in and on-demand**: entering the world occupies no slot; turning the switch on claims one of 16 slots, turning it off clears synced fields, releases the slot and keeps a local non-synced cache for reuse.
- **Four IP sources**: `ipwho.is`, `api.ip.sb`, `ip.zxinc.org`, `myip.ipip.net`; the main result appears first and sources 3/4 refine it in the background.
- **Maps**: China provinces outlined with grouped labels; overseas or exit-node players get an exit tag on the world map, with 120 country/region anchor points.
- **Plain-text labels**: all 33 TextMeshPro objects disable rich-text parsing, so player names cannot inject `<color>` or `<size>` tags.
- **Ready package**: Release `v1.7.0` ships `RealityAnchor_v1.7.0.unitypackage`.

Quest/Android and other versions are unverified.

## Screenshots

`WorldAudit` offline renders.

![multi](docs/images/preview_many.png)
![world](docs/images/preview_world.png)
![package](docs/images/preview_package.png)

## Quick start

### Use the release package (recommended)

1. Use Unity **2022.3.22f1**, a VCC **Worlds** project, VRChat Worlds SDK **3.10.1**, and TMP **3.0.6** (`NOTICE.md:15-18`).
2. Download `RealityAnchor_v1.7.0.unitypackage` from [Release v1.7.0](https://github.com/zscrcn/ZSCR-RealityAnchor/releases/tag/v1.7.0), then `Import All`.
3. Drag `Assets/RealityAnchor/RealityAnchor.prefab` into your scene; root `[现实锚点]` is the panel (~5.2 m × 1.6 m) (`RealityAnchorBuilder.cs:921-937`).
4. Build and upload with the VRChat SDK (`NOTICE.md:17`).
5. In VRChat, enable **Allow Untrusted URLs** and click **显示我的位置**; a province outline and label should appear (`RAS_LocationPanel.cs:1152-1275`, `RAS_PlayerSlot.cs:35`).

Failures: missing text means TMP 3.0.6; lookup needs untrusted URLs and an empty slot (16 players with the switch on occupy all slots, `RealityAnchorBuilder.cs:718`); switch needs `BoxCollider`/`RAS_Button` (`RealityAnchorBuilder.cs:880-886`).

### Build from source

Copy `Assets/RealityAnchor` and `MapData/{china_polys,china_prov,prov_anchors}.txt` into your project, set a licensed TTF at `FontSrcPath` (`RealityAnchorBuilder.cs:1067`), and set `ScenePath` (`RealityAnchorBuilder.cs:17`). Run **工具 → 现实锚点 → 生成面板到博物馆场景** (`RealityAnchorBuilder.cs:420`) or:

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe" -batchmode -projectPath "D:\YourVRCWorld" -executeMethod RealityAnchorBuilder.BuildFromBatch -quit -logFile build.log
```

Expected log: `[RA] 生成完成` (`RealityAnchorBuilder.cs:913`) with no `error CS`.

## Configuration

| Item | Default | Notes |
|---|---|---|
| `[现实锚点]` Transform | (0,0,0), Y 180°, scale 1 (package) | Move/rotate root (`RealityAnchorBuilder.cs:921-937`) |
| `showMe` | `false`, synced | Player-controlled (`RAS_PlayerSlot.cs:35`) |
| `apiUrl`..`apiUrl4` | Four IP endpoints | `VRCUrl`, fixed at build (`RAS_PlayerSlot.cs:71-94`, `RealityAnchorBuilder.cs:817-822`) |
| Slot count | 16 | `SlotCount`; assigned only to players with the switch on (`RealityAnchorBuilder.cs:718`) |
| `selfTest` / `FontSrcPath` | `false` / `SIMKAI.TTF` | Debug / source (`RAS_LocationPanel.cs:80`, `RealityAnchorBuilder.cs:1067-1068`) |

## Examples

**Minimal**: import package, place prefab, build and upload, enable untrusted URLs, click the switch.

**Advanced**: after a source build, run `RealityAnchorQA.RunFromBatch` (`RealityAnchorQA.cs:26`) or `CityAuditFromBatch` (`RealityAnchorQA.cs:545`); not re-run.

## How it works

1. Entering the world claims no slot; clicking the switch calls `ClaimSlot()` (`RAS_LocationPanel.cs:182`).
2. With the switch on, the slot queries the main source first; once parsed, the result is written and synced immediately, then sources 3/4 refine it in the background (`RAS_PlayerSlot.cs:169`, `:534-556`).
3. It syncs region fields, never the full IP (`RAS_PlayerSlot.cs:13-35`); there is no author server.
4. Turning the switch off calls `ReleaseSlot()`, clearing synced fields and releasing the slot; a local non-synced cache lets the next turn-on restore without another IP lookup (`RAS_PlayerSlot.cs:288-321`).
5. Leaving players release their slots (`RAS_LocationPanel.cs:1145`).

## FAQ

- **Nothing appears**: enable untrusted URLs and click the switch.
- **Lookup failed**: untrusted URLs off, endpoints unreachable, or 16 players already have their switches on.
- **Stuck on locating**: the main source failed or timed out; sources 3/4 only run after a result and update in the background.
- **Accelerator shows another place**: lookup sees the exit; hosting exits get an exit tag (`RAS_PlayerSlot.cs:347-358`).

## Limitations

IP-level location only; shared exits resolve to the exit. Untrusted URLs required. At most 16 players can display at once. District data covers four municipalities and selected cities. Maps are illustrative, not standard maps, with no approval number. No standalone app, hosted service, or accounts. v1.7.0 slot/cache behavior is validated in a single-client ClientSim timeline; real multi-account VRChat tests are still recommended.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md); never post IPs, tokens, or unredacted logs. [SECURITY.md](SECURITY.md).

## Credits and dependencies

Unity 2022.3.22f1, VRChat Worlds SDK 3.10.1, TMP 3.0.6; maps from official vector data, DataV.GeoAtlas, GS(2021)5443, plus Natural Earth 1:110m label points for 92 added country/region anchors; packaged Noto Sans CJK SC Bold and TMP Essentials. Licenses: [NOTICE.md](NOTICE.md).

AI disclosure: DeepSeek V4.1 Flash assisted development and docs; the runtime calls no AI model.

## Disclaimer

Not an official VRChat or Unity product. IP location may be inaccurate and is not for navigation, surveying, emergency, or professional use. Maps are illustrative; see [DISCLAIMER.md](DISCLAIMER.md).

## License

Original code and docs are [MIT licensed](LICENSE); third-party assets are outside the MIT grant ([NOTICE.md](NOTICE.md)).
