using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Data;
using VRC.SDK3.StringLoading;

// 玩家槽：房间里每个玩家占一个槽，本地按 IP 定位一次，再把「省 + 城市」同步给所有人。
// 只有槽的拥有者写数据，其余人只读 —— 这样每个人都能在面板上看到房间里其他人的位置。
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class RAS_PlayerSlot : UdonSharpBehaviour
{
    // -100 空槽 / -99 定位中 / -3 境外网络（开加速器）/ -2 失败 / -1 位置未知 / >=0 省序号
    [UdonSynced] public int provIdx = -100;
    [UdonSynced] public int cityIdx = -1;
    // 境外玩家落在世界地图哪个国家（-1 = 不在境外），索引对应 countryCodes
    [UdonSynced] public int countryIdx = -1;
    // 直辖市的区县下标（对应 districtNames 表；-1 = 不是直辖市或 IP 库没给到区县）。
    // 只有纯真库的中文 location 明确写出区县名时才填（如 "中国–重庆–重庆–渝中区 电信" → 渝中区），
    // 拿不到就留 -1，面板只显示「重庆」，绝不按坐标瞎猜一个区。
    [UdonSynced] public int districtIdx = -1;
    // 1 = 这次定位的是加速器/机房出口（ipwho.is 的 connection.type=hosting），
    // 面板会在名字后加「（出口）」小标记，区分"出口节点位置"和"玩家真实所在"；0 = 普通
    [UdonSynced] public int exitFlag = 0;

    // 这个槽被谁占着（playerId，0 = 空）。
    // 不能用 Networking.GetOwner 判断占用：VRChat 进房时会把场景里所有网络物体的所有权
    // 先全给房主，GetOwner 永远不是 null，结果一个人就把 16 个槽都当成"已占用"，
    // 面板上刷出 16 行自己。占用必须用这个同步字段判断。
    [UdonSynced] public int holder = 0;

    public int GetHolder() { return holder; }

    // 这个玩家是否把自己的位置显示到地图上（「显示我的位置」开关）。
    // 进房默认关：不查 IP、别人也看不到你，直到你自己点开开关。
    [UdonSynced] public bool showMe = false;

    public bool GetShowMe() { return showMe; }

    // 只有槽的拥有者（就是玩家本人）能改自己的开关
    public void SetShowMe(bool v)
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (showMe == v) return;
        showMe = v;
        RequestSerialization();
    }

    public void TakeSlot(int pid)
    {
        if (!Networking.IsOwner(gameObject)) return;
        // 已经是这个人了：什么都不用做。以前这里每次都 RequestSerialization，
        // 面板的自愈逻辑反复调过来会把同步包刷爆。
        if (holder == pid) return;
        // 换人接手时先把上一任的位置清掉，别让新来的先顶着一个别人的省份显示一帧
        provIdx = -99;
        cityIdx = -1;
        countryIdx = -1;
        exitFlag = 0;
        districtIdx = -1;
        showMe = false;   // 新接手的人默认不显示，要显示得自己点开开关
        busy = false;
        retries = 0;
        recoveries = 0;
        ResetLookupState();
        holder = pid;
        takeTime = Time.time;
        RequestSerialization();
    }

    [Header("定位接口")]
    public VRCUrl apiUrl;

    // 备源：主源解析不出东西（限流/超时/字段变了）时换一家库再查一次，
    // 能少一批"定位失败"。两家对同一个 IP 的判断实测是一致的。
    public VRCUrl apiUrl2;
    private bool usingSecond = false;   // 当前这次查的是备源
    private bool secondTried = false;   // 备源只试一次，不来回切

    // 第三源（纯真 IP 库，ip.zxinc.org）：只用来给国内结果做"城市级复核"。
    // ipwho.is 对国内不少 IP 只到省会级（实测包头电信 203.0.113.46 被标成 Hohhot），
    // 纯真库按国内运营商分配表给到"中国–内蒙古–包头"，拿它把城市改正。
    public VRCUrl apiUrl3;
    private bool usingThird = false;    // 当前这次查的是第三源（纯真）
    private bool thirdTried = false;    // 每个槽每轮定位只复核一次
    private int pendProv = -1;          // 等第三源复核时先存着主源算出的省
    private int pendCity = -1;
    private bool hasPend = false;
    private bool sawHosting = false;    // 这一轮定位里主源是否报过 hosting（切到备源后回调里就没这个字段了，得记住）

    // 第四源（ipip.net，https://myip.ipip.net/，免参数直接返回本机 IP 的中文归属）：
    // 纯真库对电信/联通能细到区县，但对移动网段常只记到省会（实测甘肃移动 203.0.113.45：
    // 纯真="甘肃–兰州 移动"，ipip="中国 甘肃 白银 移动"，人在白银）。所以纯真没到区县时再问一次 ipip 复核地市。
    // 注意：VRCUrl 不能在 Udon 里用字符串拼（new VRCUrl 不被 Udon 暴露），所以只能挑免参数接口，URL 在 builder 里配好。
    public VRCUrl apiUrl4;
    private bool usingFourth = false;
    private bool fourthTried = false;
    private string lookupIp = "";       // 本轮要查的 IP（取自主源/备源的 ip 字段，仅日志用）
    private int zxCity = -1;            // 纯真给出的城市（等 ipip 复核时先存着）
    private int zxProv = -1;
    private int zxDist = -1;

    [Header("城市表")]
    public string[] cityNames;
    public float[] cityLats;
    public float[] cityLons;
    public int[] cityProvIdx;

    [Header("省份回退表：IP 离最近城市太远时，按最近的省中心归省，别显示「位置未知」")]
    public float[] provLats;
    public float[] provLons;

    [Header("IP 库字符串匹配表：region / city 英文拼音 → 省 / 城市（比坐标准）")]
    public string[] cityKeys;
    public string[] cityKeys2;
    public string[] provKeys;
    public string[] provKeys2;

    [Header("境外国家码表：country_code → 世界地图上的国家")]
    public string[] countryCodes;

    [Header("直辖市区县表：区县名 / 上级城市（Cities 下标）/ 别名文本 / 别名对应的区县下标")]
    public string[] districtNames;
    public int[] districtCityIdx;
    public string[] districtAliasText;
    public int[] districtAliasIdx;

    private bool busy = false;
    private int retries = 0;
    // 上一次发起下载的时间。VRChat 的字符串下载对同一客户端有 5 秒限流，
    // 人多时抢槽来回抖动会反复触发下载，一撞限流就必然失败 —— 这里做硬冷却。
    private float lastLoadTime = -999f;
    private const float LoadGap = 6f;
    private float reqStart = -999f;     // 当前这一跳请求的发起时间（判超时计时器是不是旧的）
    private string activeUrl = "";      // 当前这一跳请求的 URL；迟到的旧回调（URL 对不上）直接丢弃

    // 这个槽是什么时候被占下的。十几个人同时进房时，大家一起发下载会把
    // VRChat 的字符串下载限流撞爆，所以要按 playerId 错峰排队。
    private float takeTime = -999f;
    // 定位失败后的自动恢复（网络抖一下就永久显示"失败"太难受）
    private int recoveries = 0;
    private float lastRecover = -999f;

    public int GetProvIdx() { return provIdx; }
    public int GetCityIdx() { return cityIdx; }
    public int GetCountryIdx() { return countryIdx; }
    public int GetExitFlag() { return exitFlag; }
    public int GetDistrictIdx() { return districtIdx; }

    // 新一轮定位开始前把三个源的状态全部归零（换人接手 / 失败恢复 / 清空时调）
    private void ResetLookupState()
    {
        usingSecond = false;
        secondTried = false;
        usingThird = false;
        thirdTried = false;
        usingFourth = false;
        fourthTried = false;
        lookupIp = "";
        zxCity = -1;
        zxProv = -1;
        zxDist = -1;
        hasPend = false;
        pendProv = -1;
        pendCity = -1;
        sawHosting = false;
    }

    // 面板确认"这个槽归我了"之后调用：开始查自己的 IP
    public void BeginLookup()
    {
        // 主源/备源阶段：已经有最终结果就别再下（人多时 KeepMySlot 会反复调到这里，重复下载必撞限流）。
        // 第三/第四源复核阶段（usingThird/usingFourth）允许在已有主源结果的情况下继续后台复核。
        if (provIdx >= 0 && !usingThird && !usingFourth) return;
        if (busy) return;
        if (!Networking.IsOwner(gameObject)) return;
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        if (!showMe) return;

        // 错峰：进房瞬间十几个人一起发下载，会直接撞爆 VRChat 的字符串下载限流，
        // 表现就是"人多的时候一片定位失败"。按 playerId 排到 0.2~2.9 秒之间，一人一个点。
        if (takeTime > 0f)
        {
            float want = 0.2f + (float)((Networking.LocalPlayer.playerId - 1) % 16) * 0.18f;
            if (Time.time - takeTime < want)
            {
                SendCustomEventDelayedSeconds(nameof(BeginLookup), 0.25f);
                return;
            }
        }

        if (Time.time - lastLoadTime < LoadGap)
        {
            SendCustomEventDelayedSeconds(nameof(BeginLookup), LoadGap);
            return;
        }
        lastLoadTime = Time.time;
        reqStart = Time.time;
        busy = true;
        // 复核阶段保留主源已经上图的粗略结果，避免面板从「定位中」等十来秒；
        // 只有第一跳（主源/备源）才清空并显示「定位中……」。
        bool refining = usingThird || usingFourth;
        if (!refining)
        {
            provIdx = -99;
            cityIdx = -1;
            countryIdx = -1;
            exitFlag = 0;
            districtIdx = -1;
            RequestSerialization();
        }

        VRCUrl u = apiUrl;
        if (usingSecond) u = apiUrl2;
        if (usingThird) u = apiUrl3;
        if (usingFourth) u = apiUrl4;
        if (u == null)
        {
            Fail();
            return;
        }
        activeUrl = u.Get();
        VRCStringDownloader.LoadUrl(u, (VRC.Udon.Common.Interfaces.IUdonEventReceiver)this);
        // 下载卡住（没有回调）时兜底，否则会一直停在"定位中"
        SendCustomEventDelayedSeconds(nameof(LookupTimeout), 15f);
    }

    public void LookupTimeout()
    {
        if (!busy) return;               // 已经成功/失败过，忽略
        if (Time.time - reqStart < 14f) return;   // 上一跳请求留下的旧计时器（四源链路约 12~13s），别误伤当前请求
        if (!Networking.IsOwner(gameObject)) return;
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        busy = false;
        // 第三源（纯真复核）超时：记成"纯真没结果"，还能让第四源（ipip）试一次
        if (usingThird)
        {
            usingThird = false;
            zxCity = -1;
            zxProv = -1;
            zxDist = -1;
            TryFourthOrFinalize();
            return;
        }
        // 第四源（ipip 复核）超时：不当作定位失败，用主源/纯真算出的结果收尾
        if (usingFourth) { FinalizePending(); return; }
        Fail();
    }

    // 定位失败后的自动恢复：网络抖一下、DNS 抽一下都会短暂失败，不应该永久停在"定位失败"。
    // 由面板每轮检查时调过来，这里自己做冷却和次数上限，不会无限重试。
    public void RecoverFailed()
    {
        if (provIdx != -2) return;
        if (recoveries >= 3) return;
        if (Time.time - lastRecover < 45f) return;
        if (!Networking.IsOwner(gameObject)) return;
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        recoveries++;
        lastRecover = Time.time;
        retries = 0;
        ResetLookupState();
        busy = false;
        provIdx = -100;
        cityIdx = -1;
        countryIdx = -1;
        exitFlag = 0;
        districtIdx = -1;
        RequestSerialization();
        BeginLookup();
    }

    // 拥有者离开前/重试时清空
    public void ResetSlot()
    {
        if (!Networking.IsOwner(gameObject)) return;
        busy = false;
        retries = 0;
        ResetLookupState();
        provIdx = -100;
        cityIdx = -1;
        countryIdx = -1;
        exitFlag = 0;
        districtIdx = -1;
        showMe = false;
        RequestSerialization();
    }

    // 玩家关掉「显示我的位置」时调用：清空所有同步位置字段并释放槽位。
    // 先在面板里把结果存到本地缓存，这里不保留任何同步数据，别人客户端上的槽数据也会被清掉。
    public void ReleaseSlot()
    {
        if (!Networking.IsOwner(gameObject)) return;
        busy = false;
        retries = 0;
        recoveries = 0;
        ResetLookupState();
        provIdx = -100;
        cityIdx = -1;
        countryIdx = -1;
        exitFlag = 0;
        districtIdx = -1;
        showMe = false;
        holder = 0;
        RequestSerialization();
    }

    // 重新打开开关且本地有缓存时直接恢复上一次结果，不再重新查 IP
    public void RestoreCache(int p, int c, int country, int d, int ex)
    {
        if (!Networking.IsOwner(gameObject)) return;
        ResetLookupState();
        busy = false;
        retries = 0;
        recoveries = 0;
        provIdx = p;
        cityIdx = c;
        countryIdx = country;
        districtIdx = d;
        exitFlag = ex;
        showMe = true;
        RequestSerialization();
    }

    public override void OnStringLoadSuccess(VRC.SDK3.StringLoading.IVRCStringDownload result)
    {
        if (!Networking.IsOwner(gameObject)) return;
        // 换人之后上一任的下载回调还可能到，别把别人的结果写进这个槽
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        // 迟到的旧回调（上一跳超时后才回来）：URL 对不上当前这一跳就丢掉，别搅乱在途的复核链
        if (result == null || result.Url == null || result.Url.Get() != activeUrl) return;
        string txt = result.Result;

        // 第三源（纯真）返回：按中文地名复核国内城市，成功就改正，失败就用主源结果收尾
        if (usingThird)
        {
            FinishThird(txt);
            return;
        }
        // 第四源（ipip.net，免参数）返回：纯真没到区县时的地市复核
        if (usingFourth)
        {
            FinishFourth(txt);
            return;
        }

        DataToken tok;
        if (!VRCJson.TryDeserializeFromJson(txt, out tok) || tok.TokenType != TokenType.DataDictionary)
        {
            Fail();
            return;
        }
        DataDictionary dict = tok.DataDictionary;

        DataToken v;
        // 记下本次的 IP，后面纯真没给城市时要拿它去问第四源
        if (dict.TryGetValue("ip", out v) && v.TokenType == TokenType.String) lookupIp = v.String;
        if (dict.TryGetValue("success", out v))
        {
            if (v.TokenType == TokenType.Boolean && !v.Boolean) { Fail(); return; }
        }

        float la = 0f;
        float lo = 0f;
        bool got = false;
        if (dict.TryGetValue("latitude", out v))
        {
            if (v.TokenType == TokenType.Double) { la = (float)v.Double; got = true; }
            else if (v.TokenType == TokenType.Long) { la = (float)v.Long; got = true; }
        }
        if (dict.TryGetValue("longitude", out v))
        {
            if (v.TokenType == TokenType.Double) lo = (float)v.Double;
            else if (v.TokenType == TokenType.Long) lo = (float)v.Long;
        }
        if (!got || (la == 0f && lo == 0f))
        {
            Fail();
            return;
        }

        int ci = NearestCityIndex(la, lo);

        // 先把 IP 库给的地名字段取出来 —— 这比拼坐标准得多
        string cc = "";
        string rg = "";
        string ct = "";
        if (dict.TryGetValue("country_code", out v) && v.TokenType == TokenType.String) cc = v.String;
        if (dict.TryGetValue("region", out v) && v.TokenType == TokenType.String) rg = v.String;
        if (dict.TryGetValue("city", out v) && v.TokenType == TokenType.String) ct = v.String;

        // 机房租用段（加速器、云电脑、VPS）：ipwho.is 给的 connection.type=hosting。
        // 这种 IP 的城市字段是机房所在地，不是玩家所在地，不能当真城市用。
        // 同时记下"这一轮见过 hosting"：切到备源 api.ip.sb 后返回里没有 connection 字段，
        // 名字后的「（出口）」标记要靠它判断，所以必须记住。
        bool isHosting = false;
        if (dict.TryGetValue("connection", out v) && v.TokenType == TokenType.DataDictionary)
        {
            DataToken hv;
            if (v.DataDictionary.TryGetValue("type", out hv) && hv.TokenType == TokenType.String && hv.String == "hosting")
                isHosting = true;
        }
        if (isHosting) sawHosting = true;

        // 港澳台按 country_code 直接定省（两家 IP 库都会稳定给 HK / MO / TW，比地名稳）。
        // 原因：香港/澳门的 IP 一旦换到备源 api.ip.sb（或主源限流失败后走备源），region/city
        // 给的是区县英文名（Kowloon、Central and Western、Yuen Long District、Our Lady of Carmo…），
        // 英文地名匹配不上，就会掉进下面"最近城市"兜底 —— 而 293 条城市表里没有港澳台，
        // 离香港最近的是深圳、离澳门最近的是珠海，结果港澳玩家老被显示成「广东 深圳」。
        // 所以这里先按国家码把港澳台拦下来：香港→32 香港，澳门→33 澳门，台湾→31 台湾。
        // 机房出口（加速器的港澳台节点）照样带「（出口）」标记。
        int sp = SpecialProvIndex(cc);
        if (sp >= 0)
        {
            cityIdx = -1;
            provIdx = sp;
            countryIdx = -1;
            exitFlag = isHosting ? 1 : 0;
            districtIdx = -1;
            busy = false;
            retries = 0;
            RequestSerialization();
            return;
        }

        // 开加速器的玩家出口 IP 在境外（日本/香港/新加坡/美国），按坐标归省会落到
        // 广东、上海、山东甚至"位置未知"，全是错的。这里先认国家码：
        // 不在中国大陆就标成"境外网络"，不再瞎框一个省。
        bool hkmo = (cc == "HK" || cc == "MO" || cc == "TW" || cc == "hk" || cc == "mo" || cc == "tw");
        bool inMainland = (la > 17f && la < 54.5f && lo > 72.5f && lo < 136.5f);
        if (hkmo)
        {
            inMainland = true;   // 港澳台本身就在省表里，按地名字段正常归省
        }
        else if (cc != "" && cc != "CN" && cc != "cn")
        {
            inMainland = false;
        }
        // 出口在境外/港澳台、而且是机房 IP 段 —— 这就是开加速器或代理的典型特征，
        // 主源看到的是节点所在地，不是玩家所在地。先别急着判成境外，换备源再查一次：
        // 按域名分流时境内直连还能拿到大陆归属，这是把"开加速器的人被判成台湾/东京"
        // 救回来的唯一办法。备源只试一次，不会来回切。
        if (isHosting && !secondTried && apiUrl2 != null && (hkmo || !inMainland))
        {
            usingSecond = true;
            secondTried = true;
            busy = false;
            provIdx = -99;
            cityIdx = -1;
            countryIdx = -1;
            districtIdx = -1;
            lastLoadTime = Time.time - LoadGap;   // 复查不再等 6 秒冷却
            RequestSerialization();
            BeginLookup();
            return;
        }

        if (!inMainland)
        {
            cityIdx = -1;
            provIdx = -3;
            countryIdx = CountryIndexOf(cc);
            // 机房出口（加速器/VPN 节点）才带「（出口）」标记；普通海外家宽不加
            exitFlag = (isHosting || sawHosting) ? 1 : 0;
            districtIdx = -1;
            busy = false;
            retries = 0;
            RequestSerialization();
            return;
        }

        // 归属优先级：城市地名 > 省地名 > 坐标最近城市 > 坐标最近省中心。
        int ciName = MatchKey(ct, cityKeys, cityKeys2);
        int pjName = MatchKey(rg, provKeys, provKeys2);

        // 地名和坐标互相验一遍：IP 库偶尔把整段地址错标到别的省（实测见过把甘肃移动标成上海）。
        // 地名命中的城市离坐标 500 km 以上、命中的省离坐标 1500 km 以上，就认定这个地名是错的。
        if (ciName >= 0 && cityLats != null && cityLons != null && ciName < cityLats.Length)
        {
            if (Haversine(la, lo, cityLats[ciName], cityLons[ciName]) > 500f) ciName = -1;
        }
        if (pjName >= 0 && provLats != null && provLons != null && pjName < provLats.Length)
        {
            if (Haversine(la, lo, provLats[pjName], provLons[pjName]) > 1500f) pjName = -1;
        }
        // 城市和省打架时改用距离仲裁（原来是无条件信省，会把玉林这种同名城市判错）
        if (ciName >= 0 && pjName >= 0 && ProvOfCity(ciName) != pjName)
        {
            float dCity = 999999f;
            float dProv = 999999f;
            if (cityLats != null && cityLons != null && ciName < cityLats.Length)
                dCity = Haversine(la, lo, cityLats[ciName], cityLons[ciName]);
            if (provLats != null && provLons != null && pjName < provLats.Length)
                dProv = Haversine(la, lo, provLats[pjName], provLons[pjName]);
            if (dCity > dProv) ciName = -1;
        }

        // 归属优先级：城市地名 > 省地名 > 坐标最近城市 > 坐标最近省中心。
        int rp;
        int rc;
        if (isHosting && ciName >= 0)
        {
            // 机房出口：只报到省，不给假城市（也不走纯真复核，免得把机房所在城市当真）
            rc = -1;
            rp = ProvOfCity(ciName);
        }
        else if (ciName >= 0)
        {
            rc = ciName;
            rp = ProvOfCity(ciName);
        }
        else if (pjName >= 0)
        {
            rc = -1;
            rp = pjName;
        }
        else if (ci >= 0)
        {
            rc = ci;
            rp = ProvOfCity(ci);
        }
        else
        {
            // 离哪座城市都超过 150 km（西北、藏区常见）：退一步按最近的省中心归省
            rc = -1;
            rp = NearestProvIndex(la, lo);
        }
        FinishMainland(rp, rc, isHosting);
    }

    // 国内结果收尾：先把主源结果立刻上图并同步，再隔几秒（让开 VRChat 字符串下载的 5 秒限流）
    // 用第三源纯真库在后台复核城市 —— ipwho.is 对国内不少 IP 只到省会级（包头→Hohhot），
    // 纯真库按国内运营商分配表给到市，复核成功就把城市改正。复核期间主源结果保持可见，不再从
    // 「定位中」干等十几秒；复核失败/超时也用主源结果收尾。
    private void FinishMainland(int rp, int rc, bool noRefine)
    {
        busy = false;
        retries = 0;
        exitFlag = 0;
        provIdx = rp;
        cityIdx = rc;
        countryIdx = -1;
        districtIdx = -1;
        RequestSerialization();
        if (!noRefine && apiUrl3 != null && !thirdTried)
        {
            thirdTried = true;
            hasPend = true;
            pendProv = rp;
            pendCity = rc;
            // 从上次下载算起补满 LoadGap 再发第三源请求（VRChat 同客户端 5 秒限流，早发必失败）
            float wait = LoadGap - (Time.time - lastLoadTime) + 0.25f;
            if (wait < 0.25f) wait = 0.25f;
            SendCustomEventDelayedSeconds(nameof(BeginLookupThird), wait);
        }
    }

    // 延时到点后切到第三源再走正常的 BeginLookup 流程（后台复核，不遮住已有结果）
    public void BeginLookupThird()
    {
        if (!hasPend) return;
        if (!Networking.IsOwner(gameObject)) return;
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        if (!showMe) return;
        usingThird = true;
        Debug.Log("[RA自检] 第三源复核开始（纯真 ip.zxinc.org）");
        BeginLookup();
    }

    // 第三源（纯真）返回：data.location = "中国–内蒙古–包头 电信"
    // 按中文市名匹配城市表（取最长命中，避免"吉林"这类短名抢位）；匹配到就覆盖主源城市。
    private void FinishThird(string txt)
    {
        usingThird = false;
        busy = false;
        int zc = -1;
        int zp = -1;
        string loc = "";
        DataToken tok;
        if (VRCJson.TryDeserializeFromJson(txt, out tok) && tok.TokenType == TokenType.DataDictionary)
        {
            DataToken dv;
            if (tok.DataDictionary.TryGetValue("data", out dv) && dv.TokenType == TokenType.DataDictionary)
            {
                DataDictionary dd = dv.DataDictionary;
                DataToken lv;
                if (lookupIp == "" && dd.TryGetValue("myip", out lv) && lv.TokenType == TokenType.String) lookupIp = lv.String;
                if (dd.TryGetValue("location", out lv) && lv.TokenType == TokenType.String) loc = lv.String;
                if (loc == "" && dd.TryGetValue("country", out lv) && lv.TokenType == TokenType.String) loc = lv.String;
                if (loc != "")
                {
                    int ci = MatchCityInZx(loc);
                    if (ci >= 0)
                    {
                        int cp = ProvOfCity(ci);
                        if (cp >= 0) { zc = ci; zp = cp; }
                    }
                }
            }
        }
        // 区县（北京/天津/上海/重庆 及 兰州/白银 的区县表）：纯真写到了区县就再往下精确一级
        int di = -1;
        if (zc >= 0 && zp >= 0) di = MatchDistrict(zc, loc);
        string dn = (di >= 0 && districtNames != null && di < districtNames.Length) ? districtNames[di] : "-";
        Debug.Log("[RA自检] 第三源复核返回：loc=\"" + loc + "\" → 城市=" + zc + " 省=" + zp + " 区县=" + dn);
        // 纯真已经细到区县 → 直接信纯真，不再问第四源
        if (zc >= 0 && zp >= 0 && di >= 0)
        {
            CommitLookup(zp, zc, di);
            return;
        }
        zxCity = zc;
        zxProv = zp;
        zxDist = di;
        TryFourthOrFinalize();
    }

    // 落盘一轮定位结果（省/市/区县/出口标记），清挂起态并同步
    private void CommitLookup(int p, int c, int d)
    {
        hasPend = false;
        provIdx = p;
        cityIdx = c;
        exitFlag = 0;
        districtIdx = d;
        retries = 0;
        RequestSerialization();
    }

    // 纯真只到地市（或没匹配到 / 第三源失败超时）：别急着收尾，先问一次第四源（ipip）复核地市。
    private void TryFourthOrFinalize()
    {
        if (!fourthTried)
        {
            fourthTried = true;
            hasPend = true;
            float wait = LoadGap - (Time.time - lastLoadTime) + 0.25f;
            if (wait < 0.25f) wait = 0.25f;
            Debug.Log("[RA自检] 纯真未到区县，排队第四源复核（ipip.net），纯真城市=" + zxCity + " 省=" + zxProv);
            SendCustomEventDelayedSeconds(nameof(BeginLookupFourth), wait);
            return;
        }
        FinishAfterFourth();
    }

    public void BeginLookupFourth()
    {
        if (!hasPend) return;
        if (!Networking.IsOwner(gameObject)) return;
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        if (!showMe) return;
        usingFourth = true;
        Debug.Log("[RA自检] 第四源复核开始（ipip.net myip.ipip.net）");
        BeginLookup();
    }

    // 第四源也没给出可用城市（失败/没城市/不同省）：有纯真结果就用纯真，没有就退回主源
    private void FinishAfterFourth()
    {
        if (zxCity >= 0 && zxProv >= 0)
        {
            CommitLookup(zxProv, zxCity, zxDist);
            return;
        }
        FinalizePending();
    }

    // 第四源（ipip.net）返回纯文本：
    //   当前 IP：203.0.113.45  来自于：中国 甘肃 白银  移动
    // 取"来自于"后面的整段做中文地名匹配。只认和主源省份一致的城市（防串省）。裁决规则：
    //  - 纯真没给出城市 → 用 ipip 的城市；
    //  - 纯真=兰州、ipip=其他地市 → 信 ipip（纯真把移动网段常记到省会，ipip 能分到真实地市，如白银）；
    //  - 纯真=其他地市、ipip=兰州 → 信纯真（保留更具体的记录）；
    //  - 两边都是别的地市且打架 → 信纯真（保守，不乱翻）。
    private void FinishFourth(string txt)
    {
        usingFourth = false;
        busy = false;
        string loc = "";
        int pos = txt.IndexOf("来自于");
        if (pos >= 0) loc = txt.Substring(pos);
        int fc = ResolveFourthCity(loc);
        Debug.Log("[RA自检] 第四源返回：loc=\"" + loc + "\" 纯真城市=" + zxCity + " → 最终城市=" + fc);
        if (fc >= 0)
        {
            int fp = ProvOfCity(fc);
            if (fp >= 0)
            {
                CommitLookup(fp, fc, -1);
                return;
            }
        }
        FinalizePending();
    }

    // 纯计算：给定 ipip 的 loc 文本（"来自于：中国 甘肃 白银  移动"），按上面的规则裁决最终城市下标（-1 = 没有可用结果）
    private int ResolveFourthCity(string loc)
    {
        int ic = -1;
        if (loc != null && loc != "")
        {
            int ci = MatchCityInIpip(loc);
            if (ci >= 0)
            {
                int cp = ProvOfCity(ci);
                if (cp >= 0 && (pendProv < 0 || cp == pendProv)) ic = ci;
            }
        }
        bool hasZx = (zxCity >= 0 && zxProv >= 0);
        int fc = -1;
        if (ic >= 0)
        {
            if (!hasZx) fc = ic;
            else if (zxCity == ic) fc = zxCity;
            else
            {
                int lz = MatchCnCity("兰州");
                if (zxCity == lz) fc = ic;     // 纯真只记到省会 → 信 ipip 的地市
                else fc = zxCity;              // 纯真已是其他地市 → 信纯真
            }
        }
        else if (hasZx)
        {
            fc = zxCity;
        }
        return fc;
    }

    // 纯真库的 location 形如「中国–省–市…」「中国–省–市–区县 电信」：
    // 只认"第二个 – 之后、下一个 – 或空格之前"的市名段（"中国–吉林–四平"要认四平而不是吉林省名的吉林）。
    // 抠不出来（如只有一段的「中国–海南 电信」只有省名，或异常格式）就当作没给城市，绝不拿整串去兜底——
    // 否则「中国–海南 电信」会撞上新加的青海「海南」州。
    private int MatchCityInZx(string loc)
    {
        string tok = CityTokenZx(loc);
        if (tok == "") return -1;
        return MatchCnCity(tok);
    }

    private string CityTokenZx(string loc)
    {
        if (loc == null || loc == "") return "";
        int d1 = loc.IndexOf("–");
        if (d1 < 0) return "";
        int d2 = loc.IndexOf("–", d1 + 1);
        if (d2 < 0) return "";
        string rest = loc.Substring(d2 + 1);
        int cut = rest.Length;
        int sp = rest.IndexOf(" ");
        if (sp >= 0 && sp < cut) cut = sp;
        int d3 = rest.IndexOf("–");
        if (d3 >= 0 && d3 < cut) cut = d3;
        if (cut <= 0) return "";
        return rest.Substring(0, cut);
    }

    // ipip 的文本形如「来自于：中国 甘肃 白银  移动」：第 3 个词是城市（中国 / 省 / 市 / 运营商）。
    // 拿第 3 个词单独匹配；它不是城市（如直辖市只给"中国 北京 联通"时第 3 词是运营商）或匹配不到时，退回整串匹配。
    private int MatchCityInIpip(string loc)
    {
        string tok = CityTokenIpip(loc);
        int ci = -1;
        if (tok != "") ci = MatchCnCity(tok);
        if (ci < 0) ci = MatchCnCity(loc);
        return ci;
    }

    private string CityTokenIpip(string loc)
    {
        if (loc == null || loc == "") return "";
        string s = loc.Replace("来自于", "").Replace("：", " ").Replace(":", " ").Replace("　", " ").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        for (int t = 0; t < 3; t++)
        {
            while (s != "" && s.IndexOf(" ") == 0) s = s.Substring(1);
            if (s == "") return "";
            int sp = s.IndexOf(" ");
            string tok = sp >= 0 ? s.Substring(0, sp) : s;
            if (t == 2) return (sp >= 0) ? tok : "";   // 只有 3 个词时第 3 个多半是运营商，不当城市用
            if (sp < 0) return "";
            s = s.Substring(sp + 1);
        }
        return "";
    }

    // 自检用：纯函数，不改槽状态。按 zxCityName（"-"=纯真无城市）+ ipip 的 loc 文本裁决最终城市下标
    private int DebugFourthResolve(string zxCityName, string ipipLocText)
    {
        int oldZx = zxCity;
        int oldZp = zxProv;
        int oldPend = pendProv;
        int lz = MatchCnCity("兰州");
        pendProv = ProvOfCity(lz);
        int zc = (zxCityName == "-") ? -1 : MatchCnCity(zxCityName);
        zxCity = zc;
        zxProv = (zc >= 0) ? ProvOfCity(zc) : -1;
        int fc = ResolveFourthCity(ipipLocText);
        zxCity = oldZx;
        zxProv = oldZp;
        pendProv = oldPend;
        return fc;
    }

    private int DebugFourthCase(string tag, string zxCityName, string ipipBody, int expect)
    {
        string loc = "来自于：" + ipipBody;
        int fc = DebugFourthResolve(zxCityName, loc);
        bool ok = (fc == expect);
        Debug.Log("[RA自检] 第四源裁决 " + tag + " → 城市=" + fc + " 期望=" + expect + " " + (ok ? "通过" : "不通过"));
        return ok ? 1 : 0;
    }

    // 自检用（RAPlayProbe 在 Play 里发事件调）：第四源裁决矩阵，覆盖 7 种典型组合（只读不改槽状态）
    public void DebugFourthMatrix()
    {
        int lz = MatchCnCity("兰州");
        if (lz < 0) { Debug.Log("[RA自检] 第四源裁决矩阵：找不到兰州"); return; }
        int pass = 0;
        pass += DebugFourthCase("①纯真兰州+ipip白银→白银", "兰州", "中国 甘肃 白银  移动", 0);
        pass += DebugFourthCase("②纯真白银+ipip兰州→白银", "白银", "中国 甘肃 兰州  移动", 0);
        pass += DebugFourthCase("③纯真无+ipip白银→白银", "-", "中国 甘肃 白银  移动", 0);
        pass += DebugFourthCase("④纯真兰州+ipip天水→天水", "兰州", "中国 甘肃 天水  移动", 3);
        pass += DebugFourthCase("⑤纯真定西+ipip天水→定西", "定西", "中国 甘肃 天水  移动", 5);
        pass += DebugFourthCase("⑥纯真兰州+ipip四川成都→兰州(跨省拒)", "兰州", "中国 四川 成都  移动", lz);
        pass += DebugFourthCase("⑦纯真无+ipip乱码→-1(回落主源)", "-", "???", -1);
        pass += DebugFourthCase("⑧纯真无+ipip只有运营商→-1", "-", "中国 移动", -1);
        Debug.Log("[RA自检] 第四源裁决矩阵：通过 " + pass + "/8");
    }

    // 直辖市匹配区县：只在这座城市自己的区县表里找，先认全名（取最长），全名没中再认别名（旧称/简称）。
    // 例如 "中国–重庆–重庆–渝中区 电信" → 渝中区；"…–渝北区 电信" → 两江新区（2025-11 撤销渝北区并入）。
    // 不在表里的文字一律不认，绝不按坐标猜 —— 宁可只显示「重庆」。
    private int MatchDistrict(int cityIdx, string loc)
    {
        if (districtNames == null || districtCityIdx == null || loc == null || loc == "") return -1;
        int best = -1;
        int bestLen = 0;
        for (int i = 0; i < districtNames.Length && i < districtCityIdx.Length; i++)
        {
            if (districtCityIdx[i] != cityIdx) continue;
            string nm = districtNames[i];
            if (nm == null || nm == "") continue;
            if (nm.Length > bestLen && loc.IndexOf(nm) >= 0) { best = i; bestLen = nm.Length; }
        }
        if (best >= 0) return best;
        if (districtAliasText == null || districtAliasIdx == null) return -1;
        for (int i = 0; i < districtAliasText.Length && i < districtAliasIdx.Length; i++)
        {
            string al = districtAliasText[i];
            if (al == null || al.Length == 0) continue;
            int d = districtAliasIdx[i];
            if (d < 0 || d >= districtCityIdx.Length || districtCityIdx[d] != cityIdx) continue;
            if (al.Length > bestLen && loc.IndexOf(al) >= 0) { best = d; bestLen = al.Length; }
        }
        return best;
    }

    // 第三源失败/超时/匹配不到：退回主源先算好的省+城市
    private void FinalizePending()
    {
        usingThird = false;
        usingFourth = false;
        busy = false;
        retries = 0;
        if (hasPend)
        {
            provIdx = pendProv;
            cityIdx = pendCity;
        }
        districtIdx = -1;
        hasPend = false;
        RequestSerialization();
    }

    // 中文地名匹配城市表：把 loc 里出现的城市名找出来，取最长命中（如"吉林"不会抢"吉林市"里的市名）
    private int MatchCnCity(string loc)
    {
        if (loc == null || loc == "" || cityNames == null) return -1;
        int best = -1;
        int bestLen = 0;
        for (int i = 0; i < cityNames.Length; i++)
        {
            string nm = cityNames[i];
            if (nm == null || nm == "") continue;
            if (nm.Length > bestLen && loc.IndexOf(nm) >= 0)
            {
                best = i;
                bestLen = nm.Length;
            }
        }
        return best;
    }

    // 自检用（RAPlayProbe 触发）：不走网络，复现「甘肃移动」真机链路——
    // 主源/纯真给到兰州，ipip.net 返回「中国 甘肃 白银 移动」，应裁决成 甘肃 白银。只动自己的槽。
    public void DebugFourthBaiyin()
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        int lz = MatchCnCity("兰州");
        if (lz < 0) return;
        pendProv = ProvOfCity(lz);
        pendCity = lz;
        hasPend = true;
        provIdx = -99;
        cityIdx = -1;
        districtIdx = -1;
        exitFlag = 0;
        zxCity = lz;
        zxProv = pendProv;
        zxDist = -1;
        string fake = "当前 IP：203.0.113.45  来自于：中国 甘肃 白银  移动";
        Debug.Log("[RA自检] 第四源演示：纯真=兰州，模拟 ipip 返回 中国 甘肃 白银 移动");
        FinishFourth(fake);
    }

    // 自检用：喂一条纯真库的 location 字符串，看能匹配到哪座城市 / 哪个区县（不改槽状态）
    public void DebugZx(string loc)
    {
        int ci = (loc != null && loc.IndexOf("–") >= 0) ? MatchCityInZx(loc) : MatchCityInIpip(loc);
        int pv = ci >= 0 ? ProvOfCity(ci) : -1;
        int di = ci >= 0 ? MatchDistrict(ci, loc) : -1;
        string dn = (di >= 0 && districtNames != null && di < districtNames.Length) ? districtNames[di] : "-";
        Debug.Log("[RA自检] 地名匹配 \"" + loc + "\" → 城市=" + ci + " 省=" + pv + " 区县=" + dn);
    }

    public override void OnStringLoadError(VRC.SDK3.StringLoading.IVRCStringDownload result)
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (Networking.LocalPlayer == null || holder != Networking.LocalPlayer.playerId) return;
        // 错过时的旧请求报错不影响当前这一跳
        if (result != null && result.Url != null && result.Url.Get() != activeUrl) return;
        busy = false;
        // 第三源报错：记成"纯真没结果"，还能让第四源（ipip）试一次
        if (usingThird)
        {
            usingThird = false;
            zxCity = -1;
            zxProv = -1;
            zxDist = -1;
            TryFourthOrFinalize();
            return;
        }
        // 第四源报错：不当作定位失败，用主源/纯真算出的结果收尾
        if (usingFourth) { FinalizePending(); return; }
        Fail();
    }

    // 失败：先自动重试两次（网络抖动、DNS 抖动很常见），实在不行才显示"定位失败"
    private void Fail()
    {
        busy = false;
        if (usingThird)
        {
            usingThird = false;
            zxCity = -1;
            zxProv = -1;
            zxDist = -1;
            TryFourthOrFinalize();
            return;
        }
        if (usingFourth) { FinalizePending(); return; }
        // 主源这一趟没拿到可用数据，先换备源查一次再谈失败
        if (!usingSecond && !secondTried && apiUrl2 != null)
        {
            usingSecond = true;
            secondTried = true;
            provIdx = -99;
            cityIdx = -1;
            districtIdx = -1;
            RequestSerialization();
            SendCustomEventDelayedSeconds(nameof(BeginLookup), 1.5f);
            return;
        }
        if (retries < 2 && apiUrl != null)
        {
            retries++;
            provIdx = -99;
            cityIdx = -1;
            districtIdx = -1;
            RequestSerialization();
            SendCustomEventDelayedSeconds(nameof(BeginLookup), 6f);
            return;
        }
        provIdx = -2;
        cityIdx = -1;
        districtIdx = -1;
        RequestSerialization();
    }

    private float Haversine(float lat1, float lon1, float lat2, float lon2)
    {
        float R = 6371f;
        float dLat = (lat2 - lat1) * Mathf.Deg2Rad;
        float dLon = (lon2 - lon1) * Mathf.Deg2Rad;
        float s1 = Mathf.Sin(dLat / 2f);
        float s2 = Mathf.Sin(dLon / 2f);
        float a = s1 * s1 + Mathf.Cos(lat1 * Mathf.Deg2Rad) * Mathf.Cos(lat2 * Mathf.Deg2Rad) * s2 * s2;
        if (a > 1f) a = 1f;
        if (a < 0f) a = 0f;
        return 2f * R * Mathf.Atan2(Mathf.Sqrt(a), Mathf.Sqrt(1f - a));
    }

    // country_code → 港澳台对应的省序号（HK→香港 32，MO→澳门 33，TW→台湾 31）。
    // 不写死数字：去 provKeys / provKeys2 里按关键词找，省表顺序万一变了也不会错位。
    private int SpecialProvIndex(string cc)
    {
        if (cc == null || cc == "") return -1;
        string t = cc.ToUpper();
        string k1 = "";
        string k2 = "";
        if (t == "HK") { k1 = "hong kong"; k2 = "hongkong"; }
        else if (t == "MO") { k1 = "macao"; k2 = "macau"; }
        else if (t == "TW") { k1 = "taiwan"; k2 = ""; }
        else return -1;
        if (provKeys == null) return -1;
        for (int i = 0; i < provKeys.Length; i++)
        {
            if (provKeys[i] == k1) return i;
            if (k2 != "" && provKeys2 != null && i < provKeys2.Length && provKeys2[i] == k2) return i;
        }
        return -1;
    }

    // 国家码 → 世界地图索引（严格两位码匹配，避免 shanxi 那种串位问题）
    private int CountryIndexOf(string cc)
    {
        if (cc == null || cc == "" || countryCodes == null) return -1;
        string t = cc.ToUpper();
        for (int i = 0; i < countryCodes.Length; i++)
        {
            if (countryCodes[i] == t) return i;
        }
        return -1;
    }

    // 地名字符串匹配：把 region / city 转小写，看命中哪个关键词。
    // 取"最长命中"——否则 shanxi 会把 shaanxi 抢走、xian 会把 xianyang 抢走。
    private int MatchKey(string raw, string[] keys, string[] keys2)
    {
        if (raw == null || raw == "" || keys == null) return -1;
        // ipwho.is 对西安给的是 "Xi'an"，撇号会让 "xian" 匹配不上；连字符同理
        string t = raw.ToLower().Replace("'", "").Replace("’", "").Replace("-", "");
        int best = -1;
        int bestLen = 0;
        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] != null && keys[i] != "" && keys[i].Length > bestLen && t.IndexOf(keys[i]) >= 0)
            {
                best = i;
                bestLen = keys[i].Length;
            }
            if (keys2 != null && i < keys2.Length && keys2[i] != null && keys2[i] != ""
                && keys2[i].Length > bestLen && t.IndexOf(keys2[i]) >= 0)
            {
                best = i;
                bestLen = keys2[i].Length;
            }
        }
        return best;
    }

    private int NearestCityIndex(float la, float lo)
    {
        if (cityNames == null || cityNames.Length == 0) return -1;
        if (cityLats == null || cityLons == null) return -1;
        int best = -1;
        float bestD = 999999f;
        for (int i = 0; i < cityNames.Length; i++)
        {
            if (i >= cityLats.Length || i >= cityLons.Length) break;
            float d = Haversine(la, lo, cityLats[i], cityLons[i]);
            if (d < bestD) { bestD = d; best = i; }
        }
        if (best >= 0 && bestD < 150f) return best;
        return -1;
    }

    // 不限距离的最近省中心（IP 定位只到运营商出口，落到省内任意位置都算对）
    private int NearestProvIndex(float la, float lo)
    {
        if (provLats == null || provLons == null) return -1;
        int best = -1;
        float bestD = 999999f;
        for (int i = 0; i < provLats.Length; i++)
        {
            if (i >= provLons.Length) break;
            float d = Haversine(la, lo, provLats[i], provLons[i]);
            if (d < bestD) { bestD = d; best = i; }
        }
        if (best >= 0 && bestD < 3000f) return best;
        return -1;
    }

    private int ProvOfCity(int ci)
    {
        if (ci < 0 || cityProvIdx == null || ci >= cityProvIdx.Length) return -1;
        return cityProvIdx[ci];
    }

    // 自检用：模拟一次 IP 库字段解析（不改槽状态）
    public void DebugText(string cc, string rg, string ct, float la, float lo)
    {
        // 与正式路径第一步完全一致：港澳台按国家码直判（改一处必须同步另一处）
        int sp = SpecialProvIndex(cc);
        if (sp >= 0)
        {
            Debug.Log("[RA自检] " + cc + " / " + rg + " / " + ct + " → 港澳台直判 城市=-1 省=" + sp);
            return;
        }

        bool hkmo = (cc == "HK" || cc == "MO" || cc == "TW");
        bool inMainland = (la > 17f && la < 54.5f && lo > 72.5f && lo < 136.5f);
        if (hkmo) inMainland = true;
        else if (cc != "" && cc != "CN") inMainland = false;

        if (!inMainland)
        {
            Debug.Log("[RA自检] " + cc + " / " + rg + " / " + ct + " → 境外网络(-3)");
            return;
        }
        int ciName = MatchKey(ct, cityKeys, cityKeys2);
        int pjName = MatchKey(rg, provKeys, provKeys2);
        // 与正式路径同一套仲裁（改一处必须同步另一处）
        if (ciName >= 0 && cityLats != null && cityLons != null && ciName < cityLats.Length)
        {
            if (Haversine(la, lo, cityLats[ciName], cityLons[ciName]) > 500f) ciName = -1;
        }
        if (pjName >= 0 && provLats != null && provLons != null && pjName < provLats.Length)
        {
            if (Haversine(la, lo, provLats[pjName], provLons[pjName]) > 1500f) pjName = -1;
        }
        int ci = NearestCityIndex(la, lo);
        if (ciName >= 0 && pjName >= 0 && ProvOfCity(ciName) != pjName)
        {
            float dCity = Haversine(la, lo, cityLats[ciName], cityLons[ciName]);
            float dProv = Haversine(la, lo, provLats[pjName], provLons[pjName]);
            if (dCity > dProv) ciName = -1;
        }
        int city = -1;
        int prov = -1;
        if (ciName >= 0) { city = ciName; prov = ProvOfCity(ciName); }
        else if (pjName >= 0) { prov = pjName; }
        else if (ci >= 0) { city = ci; prov = ProvOfCity(ci); }
        else { prov = NearestProvIndex(la, lo); }
        Debug.Log("[RA自检] " + cc + " / " + rg + " / " + ct + " → 城市=" + city + " 省=" + prov);
    }

    // 自检用：喂一组经纬度，看会落到哪个城市 / 哪个省（不改槽的状态）
    public void DebugGeo(float la, float lo)
    {
        int ci = NearestCityIndex(la, lo);
        int pj = ci >= 0 ? ProvOfCity(ci) : NearestProvIndex(la, lo);
        Debug.Log("[RA自检] 坐标 " + la + "," + lo + " → 城市=" + ci + " 省=" + pj);
    }
}
