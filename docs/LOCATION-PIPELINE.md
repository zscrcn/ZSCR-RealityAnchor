# 定位链路说明 · Reality Anchor

面板的定位全部在玩家自己的客户端上完成（UdonSharp + VRCStringDownloader），不经过任何自有服务器。本文档说明四源链路、地名仲裁规则、覆盖范围与已验证的边界用例。

## 1. 数据源

| 顺序 | 名称 | URL | 返回 | 用途 |
|---|---|---|---|---|
| 主源 | ipwho.is | `https://ipwho.is/` | 英文 JSON（country_code / region / city / latitude / longitude / connection.is_hosting 等） | 给出基础国家、省、市、坐标、机房标记 |
| 备源 | api.ip.sb | `https://api.ip.sb/geoip/` | 英文 JSON | 主源失败/超时降级 |
| 第三源 | 纯真 IP 库 | `https://ip.zxinc.org/api.php?type=json` | JSON，`data.location = 中国–省–市[–区县] [运营商][/单位名]` | 国内「城市级复核」，能到区县 |
| 第四源 | ipip.net | `https://myip.ipip.net/` | 纯文本：`当前 IP：x.x.x.x  来自于：中国 省 市  运营商` | 纯真没到区县时再复核地市 |

> 四个 URL 都在 Builder 里作为常量写入每个槽的 `apiUrl / apiUrl2 / apiUrl3 / apiUrl4` 字段（Udon 不允许运行时 `new VRCUrl(string)`，只能编辑器配置）。四个域名均不在 VRChat 默认信任列表，玩家需在 VRChat 设置里开启「允许不受信任的链接」。

## 2. 主流程

```
点击「显示我的位置」→ 按需占槽（holder = 自己）；未点击开关不占槽
        │
        ▼
BeginLookup（主源 ipwho.is）
        │ 成功：解析 JSON 后先把主源结果写入同步字段并显示到面板
        ├─ country_code 非 CN（且非港澳台）→ 世界地图路径（按国家码/英文国名匹配世界表 → worldIdx，出口则打（出口））
        ├─ country_code = HK / MO / TW → 直接按国家码定省：香港 32 / 澳门 33 / 台湾 31（不再走地名，避免被"最近城市"识别成深圳/珠海）
        └─ CN → 英文地名 + 坐标互检：
               • MatchKey(city) 最长命中 338 城市英文键 → 候选城市
               • MatchKey(region) 命中 34 省英文键 → 候选省
               • 坐标与地名距离 > 500 km → 丢弃地名，只用坐标（例：地名错标时按坐标落到实际所属省份）
               • 无可用地名 → 最近城市（150 km 内）→ 否则最近省份（3000 km 内）
        │ 失败 / 超时 → 切备源 api.ip.sb（同上解析）
        ▼
国内结果 → 第三源纯真后台复核（BeginLookupThird；不清空已显示字段）
        │ location 解析：省、市（token）、区县（区县表）
        ├─ 匹配到区县（di ≥ 0）→ 直接 CommitLookup，不再请求第四源
        └─ 没到区县 / 没给城市 / 失败 → TryFourthOrFinalize
                │ 等 LoadGap ≈ 6 秒（补满同客户端 ~5 秒限流间隔）
                ▼
        第四源 ipip 复核（BeginLookupFourth）
                │ 成功 → 解析 "来自于" 后的中文串 → 同省校验 + ResolveFourthCity 裁决
                │ 失败/超时/乱码 → 回落纯真结果或主源结果（FinalizePending）
                ▼
        CommitLookup(prov, city, district) → 写同步字段并 RequestSerialization
```

### 超时与重试

- `LookupTimeout` 定时器：单跳 15 秒超时；若 `Time.time - reqStart < 14f` 的旧计时器回调直接忽略。
- **迟到回调守卫**：每次发请求记录 `activeUrl = u.Get()`，`OnStringLoadSuccess / OnStringLoadError` 开头判断 `result.Url.Get() != activeUrl` 就丢弃，避免上一跳超时后迟到的 JSON 被当下一源解析（曾导致提前收尾 + 结果退化到省会）。
- 主源/备源都失败进入 `Fail()`：退避后重试（`retries` 计数），超过重试上限保留最终失败态（面板显示「定位失败」）。
- 重试/重查前 `ResetLookupState()` 清掉 `usingSecond/secondTried/usingThird/thirdTried/usingFourth/fourthTried/lookupIp/zxCity/zxProv/zxDist/hasPend/pendProv/pendCity/sawHosting`。

## 3. 中文地名匹配

- `MatchCnCity(str)`：遍历 338 条城市短名，取**最长命中**（相同长度取表里靠前的）。短名不带「市/州/地区/盟」后缀。
- **纯真市名段 `CityTokenZx(loc)`**：找第 1、2 个 `–`（U+2013），取第 2 个 `–` 之后到下一个 `–` 或空格之间的片段作为市名段，例如：
  - `中国–内蒙古–包头 电信` → token `包头`
  - `中国–吉林–四平 联通` → token `四平`（不会因为省名也是「吉林」而认成吉林市）
  - `中国–广东–广州–天河区 电信` → token `广州`，区县段 `天河区`
  - `中国–重庆–重庆–渝北区 电信` → token `重庆`，区县别名 → 两江新区
- **纯真不再整串兜底**：`MatchCityInZx` 只认 token，token 抠不出来（如只有省名的一段 `中国–海南 电信`）直接返回 -1。这是为了在加入青海「海南」州之后，不把只写了省名的海南 IP 误认成青海海南州。
- **ipip 市名段 `CityTokenIpip(txt)`**：先去掉 `来自于 / ： / : / 全角空格 / \t\r\n`，按空格分词；取第 3 个词（国家、省、市、运营商），词数只有 3 个时第 3 个词可能是运营商，直接返回空。匹配失败再回退整串 `MatchCnCity`。
- 匹配不到时的兜底：纯真没给城市 → `pendProv/pendCity`（主源仲裁结果）；主源也无城市 → 最近城市（150 km）/ 最近省份（3000 km）。
- 港澳台不走中文地名匹配：`SpecialProvIndex(country_code)` 直判 HK→32、MO→33、TW→31，并沿用机房/出口标记。

## 4. 第四源裁决规则（纯真 vs ipip）

`ResolveFourthCity(loc)` 是纯函数（`FinishFourth` 调它，自检也调它），输入纯真城市 `zxCity`（-1 表示没给）、纯真省 `zxProv`、主源省 `pendProv` 和 ipip 的 location：

1. 解析 ipip 城市 `ic`；没解析出城市 → 返回 `zxCity`；若主源省与纯真省一致则回落到 `zxCity`，否则回落到主源结果。
2. 只接受与**主源省份一致**的 ipip 城市（同省校验，防串省；例如主源在 A 省而 ipip 返回 B 省城市时拒绝）。
3. 裁决：
   - 纯真没给城市 → 用 ipip 城市
   - 纯真 = 省会且 ipip = 同省其他地市 → **信 ipip**（纯真把移动大网段常记到省会，ipip 能分到真实地市）
   - 纯真 = 其他地市 且 ipip = 省会 → **信纯真**（保留更具体记录）
   - 两边都是其他地市且冲突 → **信纯真**（保守，不乱翻）
4. ipip 失败/超时/乱码「中国 移动」→ 回落纯真或主源。

自检矩阵 8 例（`DebugFourthMatrix`，Play 模式下 `第四源裁决矩阵：通过 8/8`）：

| # | 纯真 | ipip | 期望 |
|---|---|---|---|
| ① | 省会 | 地市 B | 地市 B(0) |
| ② | 地市 B | 省会 | 地市 B(0) |
| ③ | 无 | 地市 B | 地市 B(0) |
| ④ | 省会 | 地市 C | 地市 C(3) |
| ⑤ | 地市 D | 地市 C | 地市 D(5) |
| ⑥ | 省会 | 跨省地市 | 省会(1) |
| ⑦ | 无 | 乱码 | -1（回落主源） |
| ⑧ | 无 | 只有运营商 | -1 |

## 5. 数据覆盖

- **城市表 338 条** = 全国 337 个地级行政区（293 地级市 + 7 地区 + 30 自治州 + 3 盟 + 4 直辖市）+ 敦煌（县级市，常用 IP 出现）；不含省直辖县级市（仙桃、潜江、天门、神农架、济源、石河子等）和普通县级市。
- **区县表 98 条 / 120 条别名**：4 个直辖市 85 条（北京 16、天津 16、上海 16、重庆 37；含 2025-11 区划调整：江北/渝北 → 两江新区）+ 部分重点城市 13 条。
- **省份 34 个**：23 省（含台湾，台湾单列 31）+ 5 自治区 + 4 直辖市 + 香港 32 / 澳门 33。
- **境外国家/地区 120 个**（世界地图落点表）：原有 28 个（日本、韩国、朝鲜、新加坡、美国、加拿大、澳大利亚、英国、德国、法国、俄罗斯、印度、巴西、阿根廷、南非、埃及、泰国、越南、马来西亚、菲律宾、印度尼西亚、新西兰、墨西哥、阿联酋、沙特阿拉伯、土耳其、哈萨克斯坦、蒙古）顺序与坐标保持不变；新增 92 个覆盖欧洲 27、亚洲 27、非洲 22、北美/中美 6、南美 8、大洋洲 2，完整清单见 `RealityAnchorBuilder.cs` 的 `WorldCodes` / `WorldNames`。
- **出口/机房标记**：主源 `connection.is_hosting` 或 IP 库特征（`sawHosting`）命中 → 该玩家文字后追加「（出口）」，境外的显示在世界地图。

### 容易踩的坑（维护时注意）

- 城市短名与省名同词：`吉林`（省 & 吉林市）、`海南`（省 & 青海海南州）。前者靠 token 匹配解决；后者靠「纯真只认 token、ipip 带同省校验」解决。新增同词城市时务必检查两条路径。
- 英文键取最长命中：新增键如 `ali`（阿里）⊂ `dalian` / `dali`、`ili`（伊犁）⊂ `jilin` / `guilin`、`xingan`（兴安）⊂ `daxinganling`、`xian`（西安）⊂ `pingxiang` / `xiangxi`、`jian`（吉安）⊂ `nujiang` 都是「长键赢」，属于设计内；不要新增与已有短键等长且互为子串的键（`run CityKeyConflictFromBatch` 可列清单）。
- 三沙市（地级市）坐标位于南海，`MapData/china_prov.txt` 的海南主体多边形未覆盖永兴岛，使用 460000 的西沙小岛多边形内点 `(16.935, 112.339)` 才能通过 `PointInProvinces` 归到海南省。
- 六张表（Cities/Lats/Lons/CityKeys/CityKeys2/CityProvExpect）必须同序同长；新增一律追加到末尾，避免改动既有下标（DebugZx 样例引用了固定索引）。世界地图落点表（`WorldCodes` / `WorldNames` / `WorldU` / `WorldV`）同样必须四张同序同长，新增一律追加到末尾，旧索引不得改动。

## 6. 实测基线（build96）

- 构建：`城市归属缺失 0 个`、`字体预烘 1622 字符 ok=True 缺字=无`、`城市表 338 条`、`区县表 98 条`。
- QA 50 项：无失败/不一致；序列化字段 `cityNames/cityLats/cityLons/cityProvIdx=338`，`会显示的字符=452，字体缺字=0`。
- `CityAuditFromBatch`：338 条 `坐标落省不符：0 条`。
- `GeoAuditFromBatch`：多个地名仲裁与错标纠正样本（含直辖市错标纠正、无城市回落、港澳台与境外等）全部符合期望。
- `RAPlayTest.RunFromBatch`（ClientSim 单客户端）7 段判定全通过 + 第四源矩阵 8/8 + 新增 12 条新市名 DebugZx 样例（兴安、锡林郭勒、金昌、临夏、甘南、海南州、海口、甘孜、伊犁、喀什等）全部命中预期。
- 已知非业务噪声：ClientSim 的 `IsNetworkingSupported cannot be changed...`、HarmonyLib 启动异常各 1 条；真实 VRChat 多人同房未在自动化中覆盖。

## 7. 隐私与限制

- 每个客户端只请求**自己的** IP 归属接口，面板同步的只有 `省 / 市 / 区县 / 出口标记 / 玩家显示名`，不上传 IP 到作者服务器。
- IP 定位只能到「出口 IP 所在地」：共享出口、NAT、基站、校园网、加速器节点都会偏移；开加速器时按出口城市/国家显示并标「（出口）」。
- VRChat 字符串下载同客户端约 5 秒限流；16 人同时进房时请求会排队，最坏情况下个别玩家要等下一跳超时（15 s）后重试才出结果。
