using UdonSharp;
using UnityEngine;
using TMPro;
using VRC.SDKBase;

// 现实锚点面板：房间里每个玩家占一个「玩家槽」，各自按 IP 定位一次并同步，
// 面板把所有人的位置一起画在地图上（每人一行红字），并框出你自己所在的省。
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class RAS_LocationPanel : UdonSharpBehaviour
{
    [Header("每人的一行字（位置文字1..N）")]
    public TextMeshPro[] labels;
    public Transform[] labelT;

    [Header("玩家槽（玩家槽1..N）")]
    public RAS_PlayerSlot[] slots;

    [Header("文本（兼容旧字段，实际用 labels）")]
    public TextMeshPro body;
    public Transform bodyT;
    public VRCUrl apiUrl;

    [Header("城市表")]
    public string[] cityNames;
    public float[] cityLats;
    public float[] cityLons;

    [Header("省份")]
    public string[] provNames;   // 全称：甘肃省
    public string[] provShort;   // 简称：甘肃
    public int[] cityProvIdx;
    // 直辖市区县表（北京/天津/上海/重庆 的区县）：玩家槽里 districtIdx 命中时显示「重庆 渝中区 · 名字」
    public string[] districtNames;
    public int[] districtCityIdx;
    public Renderer provHl;      // 框选层（RA/ProvinceHighlight）
    public float[] provLats;     // 各省在图上的标注点（文字摆这儿）
    public float[] provLons;

    [Header("地图尺寸换算")]
    public float mapWidth;
    public float mapHeight;
    public float lonMin;
    public float lonMax;
    public float latMin;
    public float latMax;

    // 右侧并排的国家标准世界地图：开加速器出口在境外的玩家画在这张图上
    public TextMeshPro[] worldLabels;
    public Transform[] worldLabelT;
    public float worldMapWidth;
    public float worldMapHeight;
    public string[] worldNames;
    public float[] worldU;   // 国家在图上的归一化位置（左→右 0→1）
    public float[] worldV;   // 上→下 0→1

    // 面板左侧的「显示我的位置」开关：每人只管自己那一份状态（默认关），
    // 打开后自己的位置才会上图，别人也才看得到你。
    public Transform swKnob;   // 开关滑块（圆形旋钮，左右滑动）
    public Renderer swLamp;    // 开关轨道（亮绿=已打开，深色=关闭）
    private const float SwOffX = 0.062f;   // 滑块停左侧 = 关（面板转了 180°，局部 +X 才是玩家看到的左边）
    private const float SwOnX = -0.062f;   // 滑块停右侧 = 开
    private bool swInit = false;
    private bool swShown = false;
    private bool pendingShowToggle = false;   // 还没占到槽时按了开关，抢到槽后再补上这一次点击
    private bool wantShow = false;            // 本地意图：是否想显示位置；只有想显示才去占槽
    // 关掉开关释放槽前，把上一次的有效结果留在本地（不同步、不随槽释放而丢），再打开直接用缓存，不重复查 IP
    private bool cacheValid = false;
    private int cacheProv = -100;
    private int cacheCity = -1;
    private int cacheCountry = -1;
    private int cacheDistrict = -1;
    private int cacheExit = 0;

    // 同省多人时往下错开的行高（米）
    private const float RowBase = 0.048f;
    private float RowH = 0.048f;
    private const float Tick = 0.4f;
    // 加速器/机房出口的玩家：名字后面缀这个小标记，说明这是出口节点位置不是真实所在
    private const string ExitTag = "（出口）";

    private int mySlot = -1;
    private int claimTries = 0;
    private int ensureTries = 0;    // EnsureLookup 的递归次数上限（SetOwner 迟迟不生效时别死循环）
    private float nextEnsure = 0f;  // EnsureLookup 节流，配合面板 0.4 秒的轮询
    private int lastSig = -1999999999;   // 上一帧槽数据的指纹，没变就不重排
    private bool claiming = false;   // 正在抢槽，防止重入导致自己把自己打断
    [Header("自检（正式使用保持关闭）")]
    public bool selfTest = false;

    private float nextTick = 0f;
    private float nextClaim = 0f;   // 自愈重抢槽的冷却
    private int[] hlBuf;           // 这一帧要框出来的省（-100 = 空）
    private float[] hlLast;        // 上次写给材质的 8 个值，变了才重设
    private int hlCount = 0;

    private int[] usedPerProv;     // 同一省份已经用掉几行（跨帧复用，避免 GC）
    private string[] lastText;
    private int[] lastProv;

    // 这一帧要摆的行（先算好，再统一排开重叠）
    private int[] rowSlot;
    private float[] rowX;
    private float[] rowY;
    private float[] rowHW;
    private int pcount = 0;

    // 世界地图那几行的独立排版缓冲。行距跟着境外人数走：人少按 0.048，
    // 人多了必须压紧，否则 16 行会超出世界图上下边界。
    private float WorldRowH = 0.048f;
    private const float WorldRowBase = 0.048f;

    // 同城多人合并一行用的分组缓冲（VRChat 好友经常来自同一个城市，
    // 每人一行会把这种重复撑满整块地图；合并成"小明、小红、小刚"既省行位又都看得见）
    private int[] grpSlot;
    private int[] grpProv;
    private int[] grpCity;
    private int[] grpDist;
    private int[] grpExit;
    private int[] grpTotal;
    private int[] grpExtra;
    private string[] grpNames;
    private int gcount = 0;
    private string[] wLastText;
    private int[] wRowSlot;
    private float[] wRowX;
    private float[] wRowY;
    private float[] wRowHW;
    private int[] wUsedPerCountry;
    private int wCount = 0;

    private void Start()
    {
        int n = provShort != null ? provShort.Length : 0;
        usedPerProv = new int[n + 1];
        int m = labels != null ? labels.Length : 0;
        lastText = new string[m];
        lastProv = new int[m];
        for (int i = 0; i < m; i++) { lastText[i] = ""; lastProv[i] = -1000; }

        hlBuf = new int[16];
        hlLast = new float[16];
        for (int i = 0; i < 16; i++) { hlBuf[i] = -100; hlLast[i] = -999f; }

        rowSlot = new int[16];
        rowX = new float[16];
        rowY = new float[16];
        rowHW = new float[16];

        grpSlot = new int[16];
        grpProv = new int[16];
        grpCity = new int[16];
        grpDist = new int[16];
        grpExit = new int[16];
        grpTotal = new int[16];
        grpExtra = new int[16];
        grpNames = new string[16];

        int wn = worldLabels != null ? worldLabels.Length : 0;
        wLastText = new string[wn];
        wRowSlot = new int[wn];
        wRowX = new float[wn];
        wRowY = new float[wn];
        wRowHW = new float[wn];
        for (int i = 0; i < wn; i++) wLastText[i] = "";
        int cn = worldNames != null ? worldNames.Length : 0;
        wUsedPerCountry = new int[cn + 1];

        // 进房不再自动抢槽：默认关着开关的人不占槽，房间超过 16 人时后来者只要打开开关仍有机会拿槽。
        // 只有玩家点了「显示我的位置」才按需占槽；真正的抢槽错峰在 ClaimSlot 里按 playerId 处理。
        if (selfTest)
        {
            SendCustomEventDelayedSeconds(nameof(SelfTestCheck), 8f);
            SendCustomEventDelayedSeconds(nameof(SelfTestSteal), 14f);
            SendCustomEventDelayedSeconds(nameof(SelfTestCheck), 24f);
            SendCustomEventDelayedSeconds(nameof(DebugLayout16), 10f);
            SendCustomEventDelayedSeconds(nameof(DebugGeoTest), 11f);
            SendCustomEventDelayedSeconds(nameof(SelfTestCheck), 13f);
        }
    }

    // ---------- 抢一个槽（仅按需：玩家打开「显示我的位置」时才调用） ----------
    public void ClaimSlot()
    {
        if (!wantShow) return;
        if (slots == null || slots.Length == 0) return;
        if (Networking.LocalPlayer == null) { Retry(); return; }
        if (claiming) return;   // 上一轮还没落定，别重入

        int myId = Networking.LocalPlayer.playerId;
        int n = slots.Length;

        if (mySlot >= 0 && mySlot < n && slots[mySlot] != null
            && slots[mySlot].GetHolder() == myId && Networking.IsOwner(slots[mySlot].gameObject))
        {
            claimTries = 0;
            return;
        }
        mySlot = -1;

        // 先看看我是不是已经占着某个（重连/重载场景）
        for (int i = 0; i < n; i++)
        {
            if (slots[i] == null) continue;
            if (slots[i].GetHolder() == myId)
            {
                mySlot = i;
                claimTries = 0;
                // 所有权可能被别人临时拿走（VRChat 会在人离开时把所有权转给房主），
                // SetOwner 是异步的，不能紧接着 BeginLookup（会被 IsOwner 挡住），走 EnsureLookup
                ensureTries = 0;
                EnsureLookup();
                return;
            }
        }

        // 关键：不能所有人都从槽 1 开始找。以前 16 个人同时进房全挤在槽 1，
        // 互相 SetOwner 抢夺、抢输的反复重试，每次都重下一遍 IP，
        // 直接把 VRChat "同客户端 5 秒一次" 的下载限流撞爆 —— 这就是"人多就定位失败"的根因。
        // 现在按 playerId 错开首选槽，16 个人各占各的，几乎不撞。
        int start = (myId - 1) % n;
        if (start < 0) start = 0;

        // 找没人占的槽。"占用"看 holder 里那个 playerId 还在不在房间里 ——
        // 不能用 Networking.GetOwner 判断：VRChat 进房时把所有网络物体的所有权都给了房主，
        // 一个玩家会把 16 个槽全当成已占用，面板上就刷出 16 行自己。
        int pick = -1;
        for (int k = 0; k < n; k++)
        {
            int i = start + k;
            if (i >= n) i -= n;
            if (slots[i] == null) continue;
            int h = slots[i].GetHolder();
            if (h <= 0 || VRCPlayerApi.GetPlayerById(h) == null) { pick = i; break; }
        }
        if (pick < 0) { Retry(); return; }   // 房间满员，槽位都占着了

        Networking.SetOwner(Networking.LocalPlayer, slots[pick].gameObject);
        mySlot = pick;
        claiming = true;
        // SetOwner 是网络事件，本地 IsOwner 不一定立刻为真。
        // 以前紧接着写 holder，IsOwner 还是 false 时 TakeSlot 会静默返回，
        // holder 永远写不进去 —— 人多时这是第二个致命点。现在等一会儿再落笔。
        SendCustomEventDelayedSeconds(nameof(OwnConfirm), 0.4f);
    }

    // SetOwner 之后确认所有权，再把 holder 写进去
    public void OwnConfirm()
    {
        if (mySlot < 0 || slots == null || mySlot >= slots.Length || slots[mySlot] == null) { claiming = false; return; }
        if (Networking.LocalPlayer == null) { claiming = false; return; }
        if (selfTest) Debug.Log("[RA自检] OwnConfirm 槽=" + mySlot + " IsOwner=" + Networking.IsOwner(slots[mySlot].gameObject));
        if (!Networking.IsOwner(slots[mySlot].gameObject)) { claiming = false; mySlot = -1; Retry(); return; }
        slots[mySlot].TakeSlot(Networking.LocalPlayer.playerId);
        claimTries = 0;
        claiming = false;
        if (!wantShow)
        {
            // 抢槽途中玩家已经把开关关掉：立刻把槽还回去，不让一个不想显示的人白占槽
            if (Networking.IsOwner(slots[mySlot].gameObject)) slots[mySlot].ReleaseSlot();
            mySlot = -1;
            pendingShowToggle = false;
            lastSig = -1999999999;
            UpdateSwitchVisual();
            return;
        }
        if (pendingShowToggle || !slots[mySlot].GetShowMe())
            SendCustomEventDelayedSeconds(nameof(ApplyPendingToggle), 0.4f);
        SendCustomEventDelayedSeconds(nameof(VerifySlot), 0.8f);
    }

    // 抢完等一下再看：同一瞬间两个人可能都以为抢到了，谁最后成 owner 谁用
    public void VerifySlot()
    {
        if (mySlot < 0 || slots == null || mySlot >= slots.Length || slots[mySlot] == null) { claiming = false; return; }
        if (Networking.LocalPlayer == null) { claiming = false; return; }
        int myId = Networking.LocalPlayer.playerId;
        if (slots[mySlot].GetHolder() == myId)
        {
            // 关键：SetOwner 是网络事件，紧接着调 BeginLookup 时 IsOwner 往往还是 false，
            // BeginLookup 会静默 return —— 这个人就永远停在"定位中"，而且 KeepMySlot
            // 看到 holder 已经是自己就不再管，永远不会自愈。统一走 EnsureLookup。
            ensureTries = 0;
            if (wantShow) EnsureLookup();
            if (pendingShowToggle || (wantShow && !slots[mySlot].GetShowMe()))
            {
                pendingShowToggle = true;
                SendCustomEventDelayedSeconds(nameof(ApplyPendingToggle), 0.2f);
            }
            return;
        }
        if (Networking.IsOwner(slots[mySlot].gameObject))
        {
            // 所有权还在我手上，只是 holder 没写成功，补写一次，不要从头再抢
            claiming = false;
            slots[mySlot].TakeSlot(myId);
            SendCustomEventDelayedSeconds(nameof(VerifySlot), 0.6f);
            return;
        }
        claiming = false;
        mySlot = -1;
        Retry();
    }

    private void Retry()
    {
        if (!wantShow) return;
        if (claiming) return;              // 还在等 SetOwner 确认，别另起一轮
        if (claimTries >= 12) claimTries = 6;   // 满员/抖动时不彻底放弃，只是放慢节奏
        claimTries++;
        SendCustomEventDelayedSeconds(nameof(ClaimSlot), 1.0f + claimTries * 0.6f);
    }

    // 确保"所有权真的到手"之后再开查。SetOwner 之后 IsOwner 要等一个网络往返才为真，
    // 以前紧接着 BeginLookup 会被 IsOwner 判断挡掉，人就永远卡住。这里隔 0.6 秒来一次，
    // 最多 8 次（约 5 秒）就放弃，不会无限递归。
    public void EnsureLookup()
    {
        if (!wantShow) return;
        if (Time.time < nextEnsure) return;   // 面板每 0.4 秒轮询一次，这里节流，别把 SetOwner 刷爆
        nextEnsure = Time.time + 0.8f;
        if (slots == null || Networking.LocalPlayer == null) return;
        if (mySlot < 0 || mySlot >= slots.Length || slots[mySlot] == null) return;
        int myId = Networking.LocalPlayer.playerId;
        if (slots[mySlot].GetHolder() != myId) return;

        if (!Networking.IsOwner(slots[mySlot].gameObject))
        {
            ensureTries++;
            if (ensureTries > 8) { claiming = false; return; }
            Networking.SetOwner(Networking.LocalPlayer, slots[mySlot].gameObject);
            SendCustomEventDelayedSeconds(nameof(EnsureLookup), 0.9f);
            return;
        }
        ensureTries = 0;
        claiming = false;
        // 只有自己把「显示我的位置」打开了才去查 IP；默认关着就不查、也不显示
        if (slots[mySlot].GetShowMe()) slots[mySlot].BeginLookup();
    }

    // ---------- 自检：验证"被抢后会自愈" ----------
    public void SelfTestCheck()
    {
        int h = (mySlot >= 0 && mySlot < slots.Length && slots[mySlot] != null) ? slots[mySlot].GetHolder() : -1;
        int shown = 0;
        for (int i = 0; i < labels.Length; i++) if (labels[i] != null && labels[i].text != null && labels[i].text != "") shown++;
        Debug.Log("[RA自检] 我的槽=" + mySlot + " holder=" + h + " 有字行=" + shown + " 框省=" + hlCount);
        if (labels.Length > 0 && labels[0] != null && labelT != null && labelT.Length > 0 && labelT[0] != null)
            Debug.Log("[RA自检] 行缩放=" + labelT[0].lossyScale + " 首行=" + labels[0].text);
        if (mySlot >= 0 && mySlot < slots.Length && slots[mySlot] != null)
            Debug.Log("[RA自检] 我的省序号=" + slots[mySlot].GetProvIdx() + " 城市序号=" + slots[mySlot].GetCityIdx());
    }

    // 仅在 selfTest 打开时跑：用假数据把满员（16 行）的排版在 Udon VM 里真跑一遍，
    // 探针读不到 Udon 字段，只能从脚本内部打日志证明"满员也不叠字、不越界"
    public void DebugLayout16()
    {
        if (!selfTest) return;
        if (labels == null || provShort == null || provLats == null || provLons == null) return;

        float limY = Mathf.Max(0f, mapHeight * 0.5f - 0.06f);
        pcount = 0;
        RowH = RowBase * 0.85f;   // 满员档
        if (usedPerProv != null) for (int i = 0; i < usedPerProv.Length; i++) usedPerProv[i] = 0;

        for (int k = 0; k < 16; k++)
        {
            int pi = k + 8;   // 东半部连着 16 个省，是最挤的情况
            if (pi >= provShort.Length || pi >= provLats.Length || pi >= provLons.Length) continue;
            int n = 0;
            if (usedPerProv != null && pi < usedPerProv.Length) { n = usedPerProv[pi]; usedPerProv[pi] = n + 1; }
            string txt = provShort[pi] + " 测试 · 玩家" + k.ToString();
            AddRow(k, txt, Uof(provLons[pi]), Vof(provLats[pi]) - n * RowH, limY);
        }
        PlaceRows(limY);

        int bad = 0;
        int hit = 0;
        for (int r = 0; r < pcount; r++)
        {
            if (Mathf.Abs(rowX[r]) + rowHW[r] > mapWidth * 0.5f + 0.001f) bad++;
            if (rowY[r] > limY + 0.001f || rowY[r] < -limY - 0.001f) bad++;
            for (int j = 0; j < r; j++)
            {
                if (Mathf.Abs(rowX[r] - rowX[j]) < rowHW[r] + rowHW[j] + 0.012f
                    && Mathf.Abs(rowY[r] - rowY[j]) < RowH * 0.98f) hit++;
            }
            Debug.Log("[RA自检] 满员行" + (r + 1) + " x=" + rowX[r] + " y=" + rowY[r] + " 半宽=" + rowHW[r]);
        }
        Debug.Log("[RA自检] 满员排版结果：行数=" + pcount + " 重叠对=" + hit + " 越界行=" + bad);
    }

    public void SelfTestSteal()
    {
        if (mySlot < 0 || mySlot >= slots.Length || slots[mySlot] == null) { Debug.Log("[RA自检] 没有槽可抢"); return; }
        int old = mySlot;
        slots[mySlot].holder = 0;
        slots[mySlot].RequestSerialization();
        Debug.Log("[RA自检] 已把槽" + (old + 1) + " 的 holder 清 0，模拟被抢走");
    }

    // 自检用：拿几组真实经纬度验证"就近城市 / 就近省"的归属对不对（不改面板状态）
    public void DebugGeoTest()
    {
        if (!selfTest) return;
        if (slots == null || slots.Length == 0 || slots[0] == null) return;
        slots[0].DebugGeo(36.55f, 104.17f);   // 甘肃白银
        slots[0].DebugGeo(39.73f, 98.49f);    // 甘肃酒泉（离任何表内城市都远）
        slots[0].DebugGeo(29.65f, 91.13f);    // 西藏拉萨
        slots[0].DebugGeo(18.25f, 109.51f);   // 海南三亚
        slots[0].DebugGeo(52.97f, 122.53f);   // 黑龙江漠河

        // 地名匹配：验证 region / city 字符串比坐标更准，且 shanxi/shaanxi、xian/xianyang 不串
        slots[0].DebugText("CN", "Gansu Sheng", "Baiyin", 36.06f, 103.84f);      // 期望 城市0白银 省27甘肃
        slots[0].DebugText("CN", "Gansu Sheng", "Lanzhou", 36.06f, 103.83f);     // 期望 城市1兰州 省27
        slots[0].DebugText("CN", "Shaanxi", "Xianyang", 34.33f, 108.71f);        // 期望 城市13咸阳 省26陕西
        slots[0].DebugText("CN", "Shanxi", "Taiyuan", 37.87f, 112.55f);          // 期望 城市47太原 省3山西
        slots[0].DebugText("CN", "Guangdong Sheng", "Shenzhen", 22.54f, 114.06f); // 期望 城市32深圳 省18广东
        slots[0].DebugText("CN", "Guangxi Zhuangzu Zizhiqu", "Nanning", 22.82f, 108.37f); // 期望 城市43南宁 省19广西
        slots[0].DebugText("HK", "Hong Kong", "Hong Kong", 22.32f, 114.17f);     // 期望 省32香港
        slots[0].DebugText("JP", "Tokyo", "Tokyo", 35.68f, 139.69f);             // 期望 境外(-3)
        // 地名与坐标互相校验的几组（准确性加固）
        slots[0].DebugText("CN", "Shanghai", "Shanghai", 36.06f, 103.83f);       // 地名错标到上海、坐标在兰州 → 期望 城市1兰州 省27（丢地名）
        slots[0].DebugText("CN", "Shaanxi", "Xi'an", 34.26f, 108.94f);           // 撇号 → 期望 城市12西安 省26
        slots[0].DebugText("CN", "Guangxi", "Yulin", 22.63f, 110.15f);           // 玉林/榆林同名 → 期望 省19广西，城市-1
        slots[0].DebugText("CN", "Gansu Sheng", "Baiyin", 36.0583f, 104.1708f);  // 坐标精确落在白银 → 期望 城市0白银 省27
    }

    // 港澳台归属自检（RAPlayProbe 在 Play 里通过 Udon 事件调用）：只打日志、不改槽状态。
    // 覆盖两家 IP 库的真实返回样式 —— 主源 ipwho.is 给 "Hong Kong"/"Macau"，
    // 备源 api.ip.sb 给区名/村名（Kowloon、Central and Western、Our Lady of Carmo、Zhuojiacun），
    // 都要稳定落到 香港(32) / 澳门(33) / 台湾(31)，绝不能掉到广东 深圳 / 广东 珠海。
    public void DebugRegionTest()
    {
        if (slots == null || slots.Length == 0 || slots[0] == null) return;
        Debug.Log("[RA自检] ===== 港澳台归属测试开始 =====");
        slots[0].DebugText("HK", "Hong Kong", "Hong Kong", 22.2783f, 114.1747f);               // 期望 省32 香港
        slots[0].DebugText("HK", "Kowloon", "Hong Kong", 22.2842f, 114.1759f);                  // 备源机房 → 期望 省32 香港
        slots[0].DebugText("HK", "Central and Western", "Sheung Wan", 22.2578f, 114.1657f);    // 备源机房 → 期望 省32 香港
        slots[0].DebugText("HK", "Yuen Long District", "Yuen Long", 22.4531f, 114.0320f);      // 备源家宽 → 期望 省32 香港
        slots[0].DebugText("HK", "Kwai Tsing District", "Kwai Chung", 22.2578f, 114.1657f);    // 备源家宽 → 期望 省32 香港
        slots[0].DebugText("MO", "Macau", "Macau", 22.2006f, 113.5461f);                        // 主源 → 期望 省33 澳门
        slots[0].DebugText("MO", "Our Lady of Carmo", "Zhuojiacun", 22.1592f, 113.5638f);      // 备源 → 期望 省33 澳门
        slots[0].DebugText("TW", "Taipei", "Taipei", 25.0330f, 121.5654f);                      // 期望 省31 台湾
        slots[0].DebugText("TW", "Taiwan", "Taipei", 25.0330f, 121.5654f);                      // 期望 省31 台湾
        // 对照：真在深圳的人不能被误伤，仍应是 省18 广东 / 城市32 深圳
        slots[0].DebugText("CN", "Guangdong Sheng", "Shenzhen", 22.5431f, 114.0579f);
        // 第三源（纯真）中文地名匹配：包头 IP 被 ipwho.is 标成 Hohhot，纯真给「中国–内蒙古–包头」
        slots[0].DebugZx("中国–内蒙古–包头 电信");       // 期望 城市72 包头 省4
        slots[0].DebugZx("中国–内蒙古–呼和浩特 联通");   // 期望 城市46 呼和浩特 省4
        slots[0].DebugZx("中国–内蒙古–乌海 电信");       // 期望 城市73 乌海 省4
        slots[0].DebugZx("中国–甘肃–兰州 电信");         // 期望 城市1 兰州 省27
        slots[0].DebugZx("中国–吉林–吉林 联通");         // 期望 城市92 吉林 省6
        slots[0].DebugZx("中国–湖北–仙桃 联通");         // 期望 城市-1（表里没有仙桃，保持主源结果）
        slots[0].DebugZx("中国–广东–深圳 电信");         // 期望 城市32 深圳 省18
        // 直辖市区县：纯真库写明区县才显示（重庆 2025-11 起撤销江北/渝北、设两江新区，旧称归两江新区）
        slots[0].DebugZx("中国–重庆–重庆–渝中区 电信");   // 期望 城市20 省21 区县=渝中区
        slots[0].DebugZx("中国–重庆–重庆–渝北区 电信");   // 旧称 → 区县=两江新区
        slots[0].DebugZx("中国–重庆–重庆–江北区 联通");   // 旧称 → 区县=两江新区
        slots[0].DebugZx("中国–重庆–重庆–两江新区 电信"); // 现称 → 区县=两江新区
        slots[0].DebugZx("中国–重庆–重庆–丰都县 电信");   // 县 → 区县=丰都县
        slots[0].DebugZx("中国–重庆–重庆 电信");         // 没给区县 → 区县=-（只显示 重庆）
        slots[0].DebugZx("中国–北京–北京–海淀区 联通");   // 期望 城市21 省0 区县=海淀区
        slots[0].DebugZx("中国–上海–上海–浦东新区 电信"); // 期望 城市23 省8 区县=浦东新区
        slots[0].DebugZx("中国–天津–天津–河北区 联通");   // 期望 城市22 省1 区县=河北区
        slots[0].DebugZx("中国–甘肃–兰州 电信");         // 没写区县 → 城市1 省27 区县=-
        // 兰州/白银：纯真库写了区县才显示（"甘肃 兰州 城关区 · 名字" / "甘肃 白银 靖远县 · 名字"）
        slots[0].DebugZx("中国–甘肃–兰州–城关区 电信");   // 期望 城市1 省27 区县=城关区
        slots[0].DebugZx("中国–甘肃–兰州–七里河区 电信"); // 期望 城市1 省27 区县=七里河区
        slots[0].DebugZx("中国–甘肃–兰州–皋兰县 联通");   // 期望 城市1 省27 区县=皋兰县
        slots[0].DebugZx("中国–甘肃–白银–靖远县 电信");   // 期望 城市0 省27 区县=靖远县
        slots[0].DebugZx("中国–甘肃–白银–会宁县 电信");   // 期望 城市0 省27 区县=会宁县
        slots[0].DebugZx("中国–甘肃–白银 电信");         // 只到市 → 区县=-
        slots[0].DebugZx("中国–甘肃–兰州 电信/酒店公用IP段"); // 只到市 → 区县=-
        slots[0].DebugZx("中国–甘肃–白银 电信/国道丹拉路刘白高速公路收费管理处"); // 不能误判白银区 → 区县=-
        // 第四源（ipip.net）返回的省市文本样例（拿掉"来自于："前缀后）：纯真未到区县时用它复核地市
        slots[0].DebugZx("中国 甘肃 白银  移动");   // ipip 真实返回 → 期望 城市=0 白银 省=27
        slots[0].DebugZx("中国 甘肃 兰州  电信");   // → 期望 城市=1 兰州 省=27
        slots[0].DebugZx("中国 甘肃 酒泉  移动");   // → 期望 城市=8 酒泉 省=27
        // 省名与市名同词（吉林）的歧义："中国–吉林–四平"必须认四平，不能被省名里的"吉林"抢走
        slots[0].DebugZx("中国–吉林–四平 联通");    // 期望 城市=93 四平 省=6
        slots[0].DebugZx("中国–吉林–延边 联通");    // 期望 城市=98 延边 省=6
        // 2026-12-31 城市表扩到 338 条（补齐 45 个地级单位）后的新增市名匹配样例
        slots[0].DebugZx("中国–内蒙古–兴安 电信");    // 期望 城市=293 兴安 省=4
        slots[0].DebugZx("中国–内蒙古–锡林郭勒 电信"); // 期望 城市=294 省=4
        slots[0].DebugZx("中国–甘肃–金昌 电信");      // 期望 城市=319 省=27
        slots[0].DebugZx("中国–甘肃–临夏 电信");      // 期望 城市=320 省=27
        slots[0].DebugZx("中国–甘肃–甘南–合作市 电信"); // 期望 城市=321 省=27
        slots[0].DebugZx("中国–青海–海南 电信");      // 期望 城市=324 海南州 省=28
        slots[0].DebugZx("中国–海南 电信");           // 只有省名（海南）→ 期望 城市=-1 省=-1（绝不能认成青海海南州）
        slots[0].DebugZx("中国–海南–海口 电信");      // 期望 城市=44 海口 省=20
        slots[0].DebugZx("中国–四川–甘孜 电信");      // 期望 城市=305 省=22
        slots[0].DebugZx("中国–新疆–伊犁 电信");      // 期望 城市=332 省=30
        slots[0].DebugZx("中国–新疆–喀什 电信");      // 期望 城市=334 省=30
        slots[0].DebugZx("中国 青海 海南  电信");     // ipip 风格 → 期望 城市=324 省=28
        Debug.Log("[RA自检] ===== 港澳台归属测试结束 =====");
    }

    // 出口标记演示（RAPlayProbe 在 Play 里通过 Udon 事件调）：把本地玩家自己的槽临时写成
    // "日本出口"，验证世界图那一行真的渲染成「日本 · 名字（出口）」。只动自己的槽。
    public void DebugExitDemo()
    {
        if (slots == null || Networking.LocalPlayer == null) return;
        if (mySlot < 0 || mySlot >= slots.Length || slots[mySlot] == null) return;
        RAS_PlayerSlot s = slots[mySlot];
        if (s.GetHolder() != Networking.LocalPlayer.playerId) return;
        if (!Networking.IsOwner(s.gameObject)) return;
        s.provIdx = -3;
        s.cityIdx = -1;
        s.countryIdx = 0;   // 日本（countryCodes 第 0 个）
        s.exitFlag = 1;
        s.showMe = true;
        s.RequestSerialization();
        lastSig = -1999999999;
        Render();
        Debug.Log("[RA自检] 出口标记演示：已写入 日本（出口）");
    }

    // 区县显示演示（RAPlayProbe 在 Play 里通过 Udon 事件调）：把本地槽临时写成「重庆 渝中区」，
    // 验证面板那一行真的渲染成「重庆 渝中区 · 名字」。只动自己的槽。
    public void DebugDistrictDemo()
    {
        if (slots == null || Networking.LocalPlayer == null) return;
        if (mySlot < 0 || mySlot >= slots.Length || slots[mySlot] == null) return;
        RAS_PlayerSlot s = slots[mySlot];
        if (s.GetHolder() != Networking.LocalPlayer.playerId) return;
        if (!Networking.IsOwner(s.gameObject)) return;
        if (districtNames == null || districtCityIdx == null || cityProvIdx == null) return;
        int di = -1;
        for (int i = 0; i < districtNames.Length && i < districtCityIdx.Length; i++)
        {
            if (districtNames[i] == "渝中区") { di = i; break; }
        }
        if (di < 0) return;
        int ci = districtCityIdx[di];
        int pi = (ci >= 0 && ci < cityProvIdx.Length) ? cityProvIdx[ci] : -1;
        s.provIdx = pi;
        s.cityIdx = ci;
        s.countryIdx = -1;
        s.exitFlag = 0;
        s.districtIdx = di;
        s.showMe = true;
        s.RequestSerialization();
        lastSig = -1999999999;
        Render();
        Debug.Log("[RA自检] 区县演示：已写入 " + districtNames[di]);
    }

    // 兰州区县显示演示：把本地槽临时写成「甘肃 兰州 城关区」，验证面板渲染成「甘肃 兰州 城关区 · 名字」
    public void DebugDistrictDemoGansu()
    {
        if (slots == null || Networking.LocalPlayer == null) return;
        if (mySlot < 0 || mySlot >= slots.Length || slots[mySlot] == null) return;
        RAS_PlayerSlot s = slots[mySlot];
        if (s.GetHolder() != Networking.LocalPlayer.playerId) return;
        if (!Networking.IsOwner(s.gameObject)) return;
        if (districtNames == null || districtCityIdx == null || cityProvIdx == null) return;
        int di = -1;
        for (int i = 0; i < districtNames.Length && i < districtCityIdx.Length; i++)
        {
            if (districtNames[i] == "城关区") { di = i; break; }
        }
        if (di < 0) return;
        int ci = districtCityIdx[di];
        int pi = (ci >= 0 && ci < cityProvIdx.Length) ? cityProvIdx[ci] : -1;
        s.provIdx = pi;
        s.cityIdx = ci;
        s.countryIdx = -1;
        s.exitFlag = 0;
        s.districtIdx = di;
        s.showMe = true;
        s.RequestSerialization();
        lastSig = -1999999999;
        Render();
        Debug.Log("[RA自检] 区县演示：已写入 " + districtNames[di]);
    }

    // 第四源（ipip.net）兜底演示：模拟 ipip 返回「中国 甘肃 白银 移动」（纯真=兰州），应渲染成「甘肃 白银 · 名字」
    public void DebugFourthDemo()
    {
        if (slots == null || Networking.LocalPlayer == null) return;
        if (mySlot < 0 || mySlot >= slots.Length || slots[mySlot] == null) return;
        RAS_PlayerSlot s = slots[mySlot];
        if (s.GetHolder() != Networking.LocalPlayer.playerId) return;
        s.showMe = true;
        s.DebugFourthBaiyin();
        lastSig = -1999999999;
        Render();
        Debug.Log("[RA自检] 第四源演示：已写入 甘肃 白银");
    }

    // 第四源裁决矩阵自检（只打日志、不改任何状态）
    public void DebugFourthMatrix()
    {
        if (slots == null || slots.Length == 0 || slots[0] == null) return;
        slots[0].DebugFourthMatrix();
    }

    // ---------- 每 0.4 秒刷新一次面板 ----------
    private void Update()
    {
        if (Time.time < nextTick) return;
        nextTick = Time.time + Tick;
        KeepMySlot();
        Render();
        UpdateSwitchVisual();
    }

    // 自愈：槽被别人抢走 / 自己的 holder 被清掉时，隔几秒重新抢一个，
    // 不然这个客户端会一直显示不到自己。
    private void KeepMySlot()
    {
        if (slots == null || Networking.LocalPlayer == null) return;
        if (claiming) return;              // 正在抢/确认，别插手
        if (Time.time < nextClaim) return;

        int myId = Networking.LocalPlayer.playerId;
        if (mySlot >= 0 && mySlot < slots.Length && slots[mySlot] != null)
        {
            if (slots[mySlot].GetHolder() == myId)
            {
                // 占着槽却压根没开始查（provIdx 还是 -100）：这是"人多时有人一直空白"的
                // 真实成因 —— SetOwner 还没生效就开始查，被 IsOwner 挡掉后再也没人来叫它。
                // 只有开关打开了才补查；默认关着的人不该被偷偷查 IP。
                if (slots[mySlot].GetProvIdx() == -100 && slots[mySlot].GetShowMe())
                {
                    ensureTries = 0;
                    EnsureLookup();
                }
                if (wantShow && !slots[mySlot].GetShowMe() && !pendingShowToggle)
                {
                    pendingShowToggle = true;
                    SendCustomEventDelayedSeconds(nameof(ApplyPendingToggle), 0.2f);
                }
                return;   // 还是我的，不用重新抢
            }
            nextClaim = Time.time + 5f;
            mySlot = -1;
            if (wantShow)
            {
                pendingShowToggle = true;
                ClaimSlot();
            }
            return;
        }
        // 按需占槽：没有显示意图的人不抢槽；想显示但槽丢了/正在等待空位才继续抢
        if (mySlot < 0 && wantShow)
        {
            nextClaim = Time.time + 5f;
            pendingShowToggle = true;
            ClaimSlot();
        }
    }

    private void Render()
    {
        if (slots == null || labels == null) return;
        if (Networking.LocalPlayer == null) return;   // 刚进房那一两帧还没有本地玩家，先不画

        // 定位失败的人自动再试一次（冷却和次数上限都在槽里管）。这一步必须在
        // "没变化就跳过"之前 —— 时间在走但数据没变，正是最需要它的时候。
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            if (slots[i].GetShowMe() && slots[i].GetProvIdx() == -2) slots[i].RecoverFailed();
        }

        // 槽里的数据一个字都没变，就没必要每 0.4 秒重排一遍 16 行（Udon VM 上这次重排不便宜）。
        // 但「槽里记的那个人还在不在房间里」也必须算进指纹：有人离开时槽里的 holder / 省份
        // 一个字节都不会变，不把在不在房间算进去的话指纹永远相等，那行幽灵字就会一直留在图上。
        // 「显示我的位置」开关也算进指纹：有人开/关时得马上重排。
        int sig = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            int hh = slots[i].GetHolder();
            sig = sig * 31 + hh;
            sig = sig * 31 + ((hh > 0 && VRCPlayerApi.GetPlayerById(hh) != null) ? 1 : 0);
            sig = sig * 31 + slots[i].GetProvIdx();
            sig = sig * 31 + slots[i].GetCityIdx();
            sig = sig * 31 + slots[i].GetCountryIdx();
            sig = sig * 31 + slots[i].GetDistrictIdx();
            sig = sig * 31 + slots[i].GetExitFlag();
            sig = sig * 31 + (slots[i].GetShowMe() ? 1 : 0);
        }
        if (sig == lastSig) return;
        lastSig = sig;

        if (usedPerProv != null)
        {
            for (int i = 0; i < usedPerProv.Length; i++) usedPerProv[i] = 0;
        }
        int orphanRow = 0;   // "定位中/失败/未知" 这类没有省份的，从地图下沿往上码
        hlCount = 0;
        if (hlBuf != null) for (int i = 0; i < hlBuf.Length; i++) hlBuf[i] = -100;

        float limY = Mathf.Max(0f, mapHeight * 0.5f - 0.06f);
        pcount = 0;
        wCount = 0;
        if (wUsedPerCountry != null)
        {
            for (int i = 0; i < wUsedPerCountry.Length; i++) wUsedPerCountry[i] = 0;
        }

        // 人越多行距越紧（字不变，只是行与行挨近些）。
        // 中国图和世界图各数各的：境外玩家画在右边世界图上，不占中国图的版面。
        int heads = 0;
        int wheads = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            int hh = slots[i].GetHolder();
            if (hh <= 0 || VRCPlayerApi.GetPlayerById(hh) == null) continue;
            if (!slots[i].GetShowMe()) continue;   // 开关没打开的人不占版面、不参与行距计算
            if (slots[i].GetProvIdx() == -3) wheads++; else heads++;
        }
        // 字高 0.04 m，行距必须大于它，否则上下两行会挨在一起糊成一条。
        // 少人 0.048，10 人内 0.044，更多人 0.0432 —— 每一档都比字高留出余量。
        RowH = heads <= 6 ? RowBase : (heads <= 10 ? RowBase * 0.9167f : RowBase * 0.9f);
        WorldRowH = wheads <= 8 ? WorldRowBase : (wheads <= 12 ? WorldRowBase * 0.9167f : WorldRowBase * 0.9f);

        // ---------- 第一遍：把同一个省+同一个城市的人合并成一组 ----------
        // VRChat 好友经常来自同一个城市，16 个人里有五六个"甘肃 兰州"很常见。
        // 每人一行会把地图撑满、还互相压；合并成"兰州 · 小明、小红、小刚"既省行位、
        // 每个人的名字也都还在。
        gcount = 0;
        for (int i = 0; i < slots.Length && i < labels.Length; i++)
        {
            RAS_PlayerSlot s = slots[i];
            TextMeshPro lb = labels[i];
            if (s == null || lb == null) continue;

            // 槽里有没有人，只看 holder 记的 playerId 还在不在房间里
            int holder = s.GetHolder();
            VRCPlayerApi owner = holder > 0 ? VRCPlayerApi.GetPlayerById(holder) : null;
            if (owner == null)
            {
                if (lastProv[i] != -2000) lastProv[i] = -2000;
                continue;
            }

            // 开关没打开：不上地图、不框省、不占行（进房默认所有人都是关的）
            if (!s.GetShowMe())
            {
                lastProv[i] = -2000;
                continue;
            }

            int pi = s.GetProvIdx();
            int ci = s.GetCityIdx();
            int di = s.GetDistrictIdx();
            int ex = s.GetExitFlag();

            // 境外（开加速器出口在国外）：中国图上不出现，改画到右边那块世界地图
            if (pi == -3)
            {
                lastProv[i] = -3;
                AddWorldRow(s.GetCountryIdx(), owner.displayName, ex);
                continue;
            }
            lastProv[i] = pi;

            // 收集要框出来的省：房间里每个有位置的人都框，同省只框一次
            if (pi >= 0 && hlBuf != null && hlCount < hlBuf.Length)
            {
                bool dup = false;
                for (int k = 0; k < hlCount; k++) if (hlBuf[k] == pi) { dup = true; break; }
                if (!dup) { hlBuf[hlCount] = pi; hlCount++; }
            }

            // 定位中/失败/未知：不合并，每人一行，从地图下沿往上码
            if (pi < 0)
            {
                grpSlot[gcount] = i; grpProv[gcount] = pi; grpCity[gcount] = -999; grpDist[gcount] = -1; grpExit[gcount] = 0;
                grpTotal[gcount] = 1; grpExtra[gcount] = 0; grpNames[gcount] = owner.displayName;
                gcount++;
                continue;
            }

            // 出口标记和区县也算进分组键：同一个「重庆」下面不同区县的人不能合并成一行，
            // 同一个「香港」下面本地香港人和走香港节点的加速器玩家也不能合并
            // （一个有「（出口）」一个没有）
            int g = -1;
            for (int k = 0; k < gcount; k++)
                if (grpProv[k] == pi && grpCity[k] == ci && grpDist[k] == di && grpExit[k] == ex) { g = k; break; }

            if (g < 0)
            {
                grpSlot[gcount] = i; grpProv[gcount] = pi; grpCity[gcount] = ci; grpDist[gcount] = di; grpExit[gcount] = ex;
                grpTotal[gcount] = 1; grpExtra[gcount] = 0; grpNames[gcount] = owner.displayName;
                gcount++;
            }
            else
            {
                grpTotal[g] = grpTotal[g] + 1;
                // 一个城市挤十几个人时名字会撑出面板，长度到顶就改成"等N人"
                string cand = grpNames[g] + "、" + owner.displayName;
                if (cand.Length <= 22) grpNames[g] = cand;
                else grpExtra[g] = grpExtra[g] + 1;
            }
        }

        // ---------- 第二遍：一组一行 ----------
        for (int g = 0; g < gcount; g++)
        {
            int pi = grpProv[g];
            int ci = grpCity[g];
            string who = grpNames[g];
            if (grpExtra[g] > 0) who = who + "等" + grpTotal[g] + "人";

            string txt = BuildText(pi, ci, who, grpDist[g], grpExit[g]);
            int si = grpSlot[g];
            if (si < labels.Length && labels[si] != null && lastText[si] != txt)
            {
                labels[si].text = txt;
                lastText[si] = txt;
            }

            float x;
            float y;
            if (pi >= 0 && provLats != null && provLons != null && pi < provLats.Length && pi < provLons.Length)
            {
                int k = 0;
                if (usedPerProv != null && pi < usedPerProv.Length) { k = usedPerProv[pi]; usedPerProv[pi] = k + 1; }
                x = Uof(provLons[pi]);
                y = Vof(provLats[pi]) - k * RowH;
            }
            else
            {
                x = 0f;
                y = -mapHeight * 0.5f + 0.05f + orphanRow * RowH;
                orphanRow++;
            }
            AddRow(si, txt, x, y, limY);
        }

        // 合并之后，原来第二、第三个人占着的 label 要清空，否则会留一个旧名字在上面
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] == null) continue;
            bool used = false;
            for (int g = 0; g < gcount; g++) if (grpSlot[g] == i) { used = true; break; }
            if (!used && lastText[i] != "") { labels[i].text = ""; lastText[i] = ""; }
        }

        PlaceRows(limY);

        for (int r = 0; r < pcount; r++)
        {
            int si = rowSlot[r];
            // Udon 没暴露 TMP.transform，位置只能走单独存的 Transform
            if (labelT != null && si < labelT.Length && labelT[si] != null)
                labelT[si].localPosition = new Vector3(rowX[r], rowY[r], 0.012f);
        }

        // 世界图那几行：先避让排位，再把位置写进 Transform
        PlaceWorldRows();
        for (int r = 0; r < wCount; r++)
        {
            int wi = wRowSlot[r];
            if (worldLabelT != null && wi < worldLabelT.Length && worldLabelT[wi] != null)
                worldLabelT[wi].localPosition = new Vector3(wRowX[r], wRowY[r], 0.012f);
        }
        // 这一帧没被占用的世界行清空（人走了别留 ghost 文字）
        if (worldLabels != null && wLastText != null)
        {
            for (int k = wCount; k < worldLabels.Length && k < wLastText.Length; k++)
            {
                if (wLastText[k] != "")
                {
                    if (worldLabels[k] != null) worldLabels[k].text = "";
                    wLastText[k] = "";
                }
            }
        }

        ApplyHighlight();
    }

    // 世界图收一行：按国家中心点定位，同国多人往下错开，越界往内收
    // ex>0 表示这是加速器/机房出口，名字后加「（出口）」小标记
    private void AddWorldRow(int cw, string who, int ex)
    {
        if (worldLabels == null || wLastText == null) return;
        if (wCount >= worldLabels.Length) return;
        if (worldLabels[wCount] == null) return;

        string nm = (cw >= 0 && worldNames != null && cw < worldNames.Length) ? worldNames[cw] : "";
        string txt = (nm != "") ? (nm + " · " + who) : ("境外 · " + who);
        if (ex > 0) txt = txt + ExitTag;

        int idx = wCount;
        if (wLastText[idx] != txt) { worldLabels[idx].text = txt; wLastText[idx] = txt; }

        float hw = 0.024f * (float)txt.Length + 0.012f;
        float limX = Mathf.Max(0f, worldMapWidth * 0.5f - hw - 0.02f);
        float limY = Mathf.Max(0f, worldMapHeight * 0.5f - WorldRowH * 0.7f);

        float x;
        float y;
        if (cw >= 0 && worldU != null && worldV != null && cw < worldU.Length && cw < worldV.Length)
        {
            x = (0.5f - worldU[cw]) * worldMapWidth;   // 面板正面看过去左右是反的
            y = (0.5f - worldV[cw]) * worldMapHeight;
            int k = 0;
            if (wUsedPerCountry != null && cw < wUsedPerCountry.Length) { k = wUsedPerCountry[cw]; wUsedPerCountry[cw] = k + 1; }
            y -= k * WorldRowH;
        }
        else
        {
            x = 0f;
            y = -limY + wCount * WorldRowH;
        }

        wRowSlot[idx] = idx;
        wRowX[idx] = Mathf.Clamp(x, -limX, limX);
        wRowY[idx] = Mathf.Clamp(y, -limY, limY);
        wRowHW[idx] = hw;
        wCount++;
    }

    // 世界图上国家挨得近（日韩、西欧），同样是往附近空位挪，绝不越界
    private void PlaceWorldRows()
    {
        float limY = Mathf.Max(0f, worldMapHeight * 0.5f - WorldRowH * 0.7f);
        for (int r = 0; r < wCount; r++)
        {
            float limX = Mathf.Max(0f, worldMapWidth * 0.5f - wRowHW[r] - 0.02f);
            // 一档就是"整条字宽"：挪半条字宽根本躲不开（判定用的是两条半宽之和），
            // 以前 dxStep 取 0.45 倍字宽，日本四行怎么挪都算撞，只能一路往下叠。
            float dxStep = wRowHW[r] * 1.02f + 0.012f;
            float best = 999f;
            int bestHits = 999;
            float bx = wRowX[r];
            float by = wRowY[r];
            for (int a = 0; a <= 13; a++)
            {
                for (int sa = 0; sa < 2; sa++)
                {
                    if (a == 0 && sa == 1) continue;
                    float cy = wRowY[r] + (sa == 0 ? a : -a) * WorldRowH;
                    if (cy > limY || cy < -limY) continue;
                    for (int c = 0; c <= 6; c++)
                    {
                        for (int sc = 0; sc < 2; sc++)
                        {
                            if (c == 0 && sc == 1) continue;
                            float cx = Mathf.Clamp(wRowX[r] + (sc == 0 ? c : -c) * dxStep, -limX, limX);
                            int hits = HitWorld(r, cx, cy);
                            // 世界图横向空间富余（1.93 m），欧洲那一小片十几个国家纵向堆起来会糊；
                            // 这里把横向的代价调低，密集区优先左右散开，而不是上下叠死。
                            float score = a + 0.35f * c;
                            if (hits == 0)
                            {
                                if (score < best) { best = score; bx = cx; by = cy; }
                            }
                            else if (best >= 999f && (hits < bestHits || (hits == bestHits && score < best)))
                            {
                                // 实在挪不开（日韩、西欧扎堆）也要给个"压得最少"的位置，不能原地叠死
                                bestHits = hits; bx = cx; by = cy;
                            }
                        }
                    }
                }
            }
            wRowX[r] = bx;
            wRowY[r] = by;
        }
    }

    private int HitWorld(int r, float cx, float cy)
    {
        int hits = 0;
        for (int j = 0; j < r; j++)
        {
            if (Mathf.Abs(cx - wRowX[j]) < wRowHW[r] + wRowHW[j] + 0.01f
                && Mathf.Abs(cy - wRowY[j]) < WorldRowH) hits++;
        }
        return hits;
    }

    // 收一行：文字居中对齐，横向按"半条字宽"留边，长名字不会顶到面板外面
    private void AddRow(int labelIdx, string txt, float x, float y, float limY)
    {
        float hw = 0.024f * (float)txt.Length + 0.012f;
        float limX = Mathf.Max(0f, mapWidth * 0.5f - hw - 0.02f);
        x = Mathf.Clamp(x, -limX, limX);
        y = Mathf.Clamp(y, -limY, limY);

        if (pcount < 16)
        {
            rowSlot[pcount] = labelIdx;
            rowX[pcount] = x;
            rowY[pcount] = y;
            rowHW[pcount] = hw;
            pcount++;
        }
        else if (labelT != null && labelIdx < labelT.Length && labelT[labelIdx] != null)
        {
            labelT[labelIdx].localPosition = new Vector3(x, y, 0.012f);
        }
    }

    // 满员时东部几个小省挤在一起，各写各的就会互相压字。
    // 依次摆：先摆的占住位置，后面的在附近找不压到已有行的空位（上下最多 11 档、左右各 4 档，挑离本省最近的）；
    // 实在挤不开时退而求其次，挑"压得最少"的那个位置，绝不越界。
    private void PlaceRows(float limY)
    {
        for (int r = 0; r < pcount; r++)
        {
            float limXr = Mathf.Max(0f, mapWidth * 0.5f - rowHW[r] - 0.02f);
            float dxStep = Mathf.Max(0.03f, rowHW[r] * 0.45f);
            float bestScore = 999f;
            int bestHits = 999;
            float bx = rowX[r];
            float by = rowY[r];
            for (int a = 0; a <= 13; a++)
            {
                for (int sa = 0; sa < 2; sa++)
                {
                    if (a == 0 && sa == 1) continue;
                    float cy = rowY[r] + (sa == 0 ? a : -a) * RowH;
                    if (cy > limY || cy < -limY) continue;
                    for (int c = 0; c <= 4; c++)
                    {
                        for (int sc = 0; sc < 2; sc++)
                        {
                            if (c == 0 && sc == 1) continue;
                            float cx = Mathf.Clamp(rowX[r] + (sc == 0 ? c : -c) * dxStep, -limXr, limXr);
                            int hits = HitCount(r, cx, cy);
                            // 先纵向、后横向：横向挪太远会让「陕西 西安」跑到北京下面，观感反而更差。
                            float score = a + 0.6f * c;
                            if (hits == 0)
                            {
                                if (score < bestScore) { bestScore = score; bx = cx; by = cy; }
                            }
                            else if (bestScore >= 999f && (hits < bestHits || (hits == bestHits && score < bestScore)))
                            {
                                bestHits = hits; bx = cx; by = cy;
                            }
                        }
                    }
                }
            }
            rowX[r] = bx;
            rowY[r] = by;
        }
    }

    // 第 r 行摆到 (cx, cy) 时，会和已经摆好的第 0..r-1 行压几行
    private int HitCount(int r, float cx, float cy)
    {
        int hits = 0;
        for (int j = 0; j < r; j++)
        {
            float dx = Mathf.Abs(cx - rowX[j]);
            float dy = Mathf.Abs(cy - rowY[j]);
            if (dx < rowHW[r] + rowHW[j] + 0.012f && dy < RowH * 0.98f) hits++;
        }
        return hits;
    }

    private string BuildText(int pi, int ci, string who, int di, int ex)
    {
        if (pi == -99) return "定位中…… · " + who;
        if (pi == -3) return "境外网络 · " + who;
        if (pi == -2) return "定位失败 · " + who;
        if (pi < 0) return "位置未知 · " + who;

        string tail = ex > 0 ? ExitTag : "";
        string ps = (provShort != null && pi < provShort.Length) ? provShort[pi] : "";
        string cs = "";
        if (ci >= 0 && cityNames != null && ci < cityNames.Length) cs = cityNames[ci];
        // 区县（纯真库明确给出时才带）：
        //   直辖市 → 「重庆 渝中区 · 名字」（省市同名只留一个）
        //   兰州/白银 → 「甘肃 兰州 城关区 · 名字」「甘肃 白银 靖远县 · 名字」
        if (di >= 0 && districtNames != null && di < districtNames.Length)
        {
            string dn = districtNames[di];
            if (dn != null && dn != "")
            {
                if (ps != "" && cs != "" && ps != cs) return ps + " " + cs + " " + dn + " · " + who + tail;
                if (ps != "") return ps + " " + dn + " · " + who + tail;
                return dn + " · " + who + tail;
            }
        }
        if (ps != "" && cs != "")
        {
            // 直辖市省名和市名是同一个词（北京/上海/天津/重庆），只留一个，别写成"北京 北京"
            if (ps == cs) return ps + " · " + who + tail;
            return ps + " " + cs + " · " + who + tail;
        }
        if (ps != "") return ps + " · " + who + tail;
        if (cs != "") return cs + " · " + who + tail;
        return "位置未知 · " + who;
    }

    // 经度 → 面板本地 x（面板正面看过去左右是反的，所以要取反）
    private float Uof(float lon)
    {
        if (lonMax <= lonMin) return 0f;
        float u = (lon - lonMin) / (lonMax - lonMin);
        return (0.5f - u) * mapWidth;
    }

    private float Vof(float lat)
    {
        if (latMax <= latMin) return 0f;
        float v = (lat - latMin) / (latMax - latMin);
        return (v - 0.5f) * mapHeight;
    }

    // 把这一帧收集到的省写进材质（16 个槽，空的填 -100），值没变就不动材质
    private void ApplyHighlight()
    {
        if (provHl == null || hlBuf == null || hlLast == null) return;
        bool changed = false;
        for (int i = 0; i < hlLast.Length; i++)
        {
            float v = (i < hlBuf.Length && hlBuf[i] >= 0) ? (float)hlBuf[i] : -100f;
            if (hlLast[i] != v) { hlLast[i] = v; changed = true; }
        }
        if (!changed) return;
        Material m = provHl.material;
        m.SetFloat("_Index0", hlLast[0]);
        m.SetFloat("_Index1", hlLast[1]);
        m.SetFloat("_Index2", hlLast[2]);
        m.SetFloat("_Index3", hlLast[3]);
        m.SetFloat("_Index4", hlLast[4]);
        m.SetFloat("_Index5", hlLast[5]);
        m.SetFloat("_Index6", hlLast[6]);
        m.SetFloat("_Index7", hlLast[7]);
        m.SetFloat("_Index8", hlLast[8]);
        m.SetFloat("_Index9", hlLast[9]);
        m.SetFloat("_Index10", hlLast[10]);
        m.SetFloat("_Index11", hlLast[11]);
        m.SetFloat("_Index12", hlLast[12]);
        m.SetFloat("_Index13", hlLast[13]);
        m.SetFloat("_Index14", hlLast[14]);
        m.SetFloat("_Index15", hlLast[15]);
    }

    // 有人离开房间：槽里的 holder 还记着他、同步数据一个字节都没变，光靠上面指纹里的
    // 「还在不在房间」也得等下一轮 0.4 秒的 Update。这里直接把指纹作废，
    // 下一帧就重排，把走了那人的行字和他的省份框选立刻清掉。
    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        lastSig = -1999999999;
    }

    // ---------- 「显示我的位置」开关：每人自己一份状态，默认关；打开才按需占槽 ----------
    // 玩家点一下左侧开关 → RAS_Button.Interact 转发到这里
    public void ToggleMyShow()
    {
        if (slots == null || Networking.LocalPlayer == null) return;
        int myId = Networking.LocalPlayer.playerId;
        bool currentOn = false;
        if (mySlot >= 0 && mySlot < slots.Length && slots[mySlot] != null)
        {
            if (slots[mySlot].GetHolder() == myId) currentOn = slots[mySlot].GetShowMe();
            else if (claiming) currentOn = wantShow;   // 抢槽途中再点一次视为取消
        }
        bool nv = !currentOn;
        wantShow = nv;
        pendingShowToggle = true;

        if (!nv)
        {
            pendingShowToggle = false;
            if (claiming) return;   // 等 OwnConfirm 落定后看到 wantShow=false 会直接释放槽
            if (mySlot >= 0 && mySlot < slots.Length && slots[mySlot] != null
                && slots[mySlot].GetHolder() == myId)
            {
                RAS_PlayerSlot offSlot = slots[mySlot];
                if (!Networking.IsOwner(offSlot.gameObject))
                {
                    // 所有权暂时不在手上：先要回来，稍后补上这次关闭
                    pendingShowToggle = true;
                    Networking.SetOwner(Networking.LocalPlayer, offSlot.gameObject);
                    SendCustomEventDelayedSeconds(nameof(ApplyPendingToggle), 0.5f);
                    return;
                }
                TurnOff(offSlot);
                return;
            }
            mySlot = -1;
            lastSig = -1999999999;
            UpdateSwitchVisual();
            Render();
            return;
        }

        // 打开：已经有自己的槽就直接打开；没有槽才去按需抢一个
        if (mySlot >= 0 && mySlot < slots.Length && slots[mySlot] != null
            && slots[mySlot].GetHolder() == myId)
        {
            RAS_PlayerSlot onSlot = slots[mySlot];
            if (!Networking.IsOwner(onSlot.gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, onSlot.gameObject);
                SendCustomEventDelayedSeconds(nameof(ApplyPendingToggle), 0.5f);
                return;
            }
            pendingShowToggle = false;
            TurnOn(onSlot);
            return;
        }
        mySlot = -1;
        ClaimSlot();
    }

    public void ApplyPendingToggle()
    {
        if (!pendingShowToggle) return;
        if (slots == null || Networking.LocalPlayer == null) return;
        if (mySlot < 0 || mySlot >= slots.Length || slots[mySlot] == null) return;
        RAS_PlayerSlot s = slots[mySlot];
        if (s.GetHolder() != Networking.LocalPlayer.playerId) return;
        if (!Networking.IsOwner(s.gameObject))
        {
            Networking.SetOwner(Networking.LocalPlayer, s.gameObject);
            SendCustomEventDelayedSeconds(nameof(ApplyPendingToggle), 0.5f);
            return;
        }
        pendingShowToggle = false;
        if (wantShow) TurnOn(s);
        else TurnOff(s);
    }

    private void TurnOn(RAS_PlayerSlot s)
    {
        if (s == null || !Networking.IsOwner(s.gameObject)) return;
        if (cacheValid)
        {
            // 有本地缓存：直接恢复上次结果，不再发 IP 查询
            s.RestoreCache(cacheProv, cacheCity, cacheCountry, cacheDistrict, cacheExit);
        }
        else
        {
            s.SetShowMe(true);
            if (s.GetProvIdx() < 0) s.BeginLookup();
        }
        pendingShowToggle = false;
        lastSig = -1999999999;   // 强制下一帧重排
        UpdateSwitchVisual();
        Render();
    }

    private void TurnOff(RAS_PlayerSlot s)
    {
        if (s == null || !Networking.IsOwner(s.gameObject)) return;
        // 先把有效结果记到本地缓存（不同步），再把槽里的同步字段清空并归还槽位
        int p = s.GetProvIdx();
        if (p >= 0 || p == -3)
        {
            cacheProv = p;
            cacheCity = s.GetCityIdx();
            cacheCountry = s.GetCountryIdx();
            cacheDistrict = s.GetDistrictIdx();
            cacheExit = s.GetExitFlag();
            cacheValid = true;
        }
        else
        {
            cacheValid = false;
        }
        s.ReleaseSlot();
        mySlot = -1;
        pendingShowToggle = false;
        lastSig = -1999999999;
        UpdateSwitchVisual();
        Render();
    }

    // 开关的视觉：滑块左右 + 指示灯颜色，只反映"我自己"的开关状态（每人看自己那份）
    private void UpdateSwitchVisual()
    {
        bool on = false;
        if (slots != null && Networking.LocalPlayer != null
            && mySlot >= 0 && mySlot < slots.Length && slots[mySlot] != null
            && slots[mySlot].GetHolder() == Networking.LocalPlayer.playerId)
            on = slots[mySlot].GetShowMe();
        if (swInit && on == swShown) return;
        swInit = true;
        swShown = on;
        if (swKnob != null)
        {
            Vector3 p = swKnob.localPosition;
            p.x = on ? SwOnX : SwOffX;
            swKnob.localPosition = p;
        }
        if (swLamp != null)
        {
            Color c = new Color(0.09f, 0.115f, 0.16f, 1f);  // 关：深色凹槽
            if (on) c = new Color(0.16f, 0.80f, 0.45f, 1f);  // 开：亮绿
            swLamp.material.SetColor("_Color", c);
        }
    }

    // ---------- 兼容旧入口 ----------
    public void OnRelocate()
    {
        lastSig = -1999999999;   // 强制下一帧重排
        if (mySlot >= 0 && slots != null && mySlot < slots.Length && slots[mySlot].GetShowMe())
            slots[mySlot].BeginLookup();
    }
}
