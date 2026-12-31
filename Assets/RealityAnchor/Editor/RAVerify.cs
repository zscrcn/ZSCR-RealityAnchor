using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Data;

// 现实锚点功能验证：把"运行时脚本要做的事"在编辑器里用真实接口数据跑一遍
// 1) 真网络请求 ipwho.is（本机 IP + 指定 IP + 非法 IP）
// 2) 用 VRChat 自带的 VRCJson 解析（和运行时同一套解析器）
// 3) 用同一份 52 城表 + 省份数据算出「框哪个省、显示什么字」
// 4) 检查场景里 Udon 程序变量是否都写进去了
public static class RAVerify
{
    private const string CityProvTable = "MapData/china_prov.txt";

    public static void DataPathFromBatch()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        var provs = RAMapTexture.LoadProvinces(Path.Combine(root, CityProvTable));
        var names = RAMapTexture.ProvinceNames(provs);
        var shorts = new List<string>();
        foreach (var n in names) shorts.Add(RealityAnchorBuilder.ShortProvName(n));
        Debug.Log("[验证] 省份表 " + names.Count + " 个，城市表 " + RealityAnchorBuilder.Cities.Length + " 个");

        // 每个城市落在哪个省
        var cityProv = new int[RealityAnchorBuilder.Cities.Length];
        for (int i = 0; i < cityProv.Length; i++)
            cityProv[i] = RAMapTexture.PointInProvinces(provs, RealityAnchorBuilder.Lats[i], RealityAnchorBuilder.Lons[i]);

        Run("本机真实 IP", "https://ipwho.is/", provs, names, shorts, cityProv);
        Run("指定 IP 成都段", "https://ipwho.is/171.221.0.1", provs, names, shorts, cityProv);
        Run("指定 IP 北京段", "https://ipwho.is/123.125.0.1", provs, names, shorts, cityProv);
        Run("非法参数", "https://ipwho.is/1.2.3", provs, names, shorts, cityProv);

        // 合成报文：确认经纬度 → 省份 → 文案 这条链对不同省份都对
        Synthetic("成都 四川", 30.5728f, 104.0668f, "成都", provs, names, shorts, cityProv);
        Synthetic("广州 广东", 23.1291f, 113.2644f, "广州", provs, names, shorts, cityProv);
        Synthetic("哈尔滨 黑龙江", 45.8038f, 126.5350f, "哈尔滨", provs, names, shorts, cityProv);
        Synthetic("乌鲁木齐 新疆", 43.8256f, 87.6168f, "乌鲁木齐", provs, names, shorts, cityProv);
        Synthetic("拉萨 西藏", 29.6520f, 91.1721f, "拉萨", provs, names, shorts, cityProv);
        Synthetic("巴黎（境外）", 48.8566f, 2.3522f, "", provs, names, shorts, cityProv);
        Debug.Log("[验证] 数据链路验证结束");
    }

    private static void Run(string tag, string url, List<RAMapTexture.ProvGroup> provs,
        List<string> names, List<string> shorts, int[] cityProv)
    {
        string txt;
        try
        {
            using (var wc = new WebClient())
            {
                wc.Encoding = System.Text.Encoding.UTF8;
                txt = wc.DownloadString(url);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[验证] " + tag + " 下载失败: " + e.Message);
            return;
        }

        DataToken tok;
        if (!VRCJson.TryDeserializeFromJson(txt, out tok) || tok.TokenType != TokenType.DataDictionary)
        {
            Debug.LogError("[验证] " + tag + " VRCJson 解析失败 → 运行时会显示「定位失败」");
            return;
        }
        DataDictionary d = tok.DataDictionary;

        DataToken v;
        if (d.TryGetValue("success", out v) && v.TokenType == TokenType.Boolean && !v.Boolean)
        {
            string msg = "?";
            if (d.TryGetValue("message", out v) && v.TokenType == TokenType.String) msg = v.String;
            Debug.Log("[验证] " + tag + " 接口返回 success=false，message=" + msg + " → 运行时会显示「定位失败」");
            return;
        }

        float la = 0f, lo = 0f;
        string city = "", region = "";
        if (d.TryGetValue("latitude", out v))
        {
            if (v.TokenType == TokenType.Double) la = (float)v.Double;
            else if (v.TokenType == TokenType.Long) la = (float)v.Long;
        }
        if (d.TryGetValue("longitude", out v))
        {
            if (v.TokenType == TokenType.Double) lo = (float)v.Double;
            else if (v.TokenType == TokenType.Long) lo = (float)v.Long;
        }
        if (d.TryGetValue("city", out v) && v.TokenType == TokenType.String) city = v.String;
        if (d.TryGetValue("region", out v) && v.TokenType == TokenType.String) region = v.String;

        Debug.Log("[验证] " + tag + " 报文 " + txt.Length + " 字节；lat=" + la + " lon=" + lo
            + " 接口城市=\"" + city + "\" 省=\"" + region + "\"");
        Map(tag, la, lo, provs, names, shorts, cityProv);
    }

    private static void Synthetic(string tag, float la, float lo, string city,
        List<RAMapTexture.ProvGroup> provs, List<string> names, List<string> shorts, int[] cityProv)
    {
        Map(tag + "（合成）", la, lo, provs, names, shorts, cityProv);
    }

    // 与 RAS_LocationPanel 完全一致的口径：150km 内取最近城市 → 该城市的省 → 省简称 + 城市 + · 玩家ID
    private static void Map(string tag, float la, float lo,
        List<RAMapTexture.ProvGroup> provs, List<string> names, List<string> shorts, int[] cityProv)
    {
        int best = -1;
        float bestD = 999999f;
        for (int i = 0; i < RealityAnchorBuilder.Cities.Length; i++)
        {
            float d = Hav(la, lo, RealityAnchorBuilder.Lats[i], RealityAnchorBuilder.Lons[i]);
            if (d < bestD) { bestD = d; best = i; }
        }
        bool hit = best >= 0 && bestD < 150f;
        int pi = hit ? cityProv[best] : -1;

        string label;
        if (hit) label = (pi >= 0 ? shorts[pi] : "") + " " + RealityAnchorBuilder.Cities[best] + " · 张氏传人";
        else label = "位置未知";

        Debug.Log("[验证]   → " + tag + " 最近城市=" + (best >= 0 ? RealityAnchorBuilder.Cities[best] : "无")
            + " 距离=" + bestD.ToString("0.0") + "km 命中=" + hit
            + " 省份=" + (pi >= 0 ? names[pi] : "无") + " 序号=" + pi
            + " 框选层_Index=" + pi
            + " 文案=\"" + label + "\"");
    }

    private static float Hav(float lat1, float lon1, float lat2, float lon2)
    {
        float R = 6371f;
        float dLat = (lat2 - lat1) * Mathf.Deg2Rad;
        float dLon = (lon2 - lon1) * Mathf.Deg2Rad;
        float s1 = Mathf.Sin(dLat / 2f);
        float s2 = Mathf.Sin(dLon / 2f);
        float a = s1 * s1 + Mathf.Cos(lat1 * Mathf.Deg2Rad) * Mathf.Cos(lat2 * Mathf.Deg2Rad) * s2 * s2;
        if (a > 1f) a = 1f;
        return 2f * R * Mathf.Atan2(Mathf.Sqrt(a), Mathf.Sqrt(1f - a));
    }

    // 场景里的 Udon 程序变量是否齐、值对不对
    public static void VarsFromBatch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VRCDefaultWorldScene.unity", OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[验证] 找不到面板"); return; }
        var panelGo = root.transform.Find("面板").gameObject;
        var ub = panelGo.GetComponent<VRC.Udon.UdonBehaviour>();
        if (ub == null) { Debug.LogError("[验证] 面板没有 UdonBehaviour"); return; }
        Debug.Log("[验证] 程序资产=" + (ub.programSource != null ? ub.programSource.name : "null")
            + " 同步模式=" + ub.SyncMethod);

        var table = ub.publicVariables;
        string[] names = new string[]
        {
            "body", "bodyT", "apiUrl", "cityNames", "cityLats", "cityLons", "cityProvIdx",
            "provNames", "provShort", "provLats", "provLons", "provHl",
            "mapWidth", "mapHeight", "lonMin", "lonMax", "latMin", "latMax"
        };
        int miss = 0;
        foreach (var n in names)
        {
            object val;
            bool ok = table.TryGetVariableValue(n, out val);
            if (!ok) miss++;
            Debug.Log("[验证] 变量 " + n.PadRight(12) + " 存在=" + ok + " 值=" + Describe(val));
        }
        Debug.Log("[验证] 变量缺失数=" + miss + "（应为 0）");

        // 框选材质与地图材质是否挂对
        var hlT = root.transform.Find("面板/地图/省份框选");
        var mapT = root.transform.Find("面板/地图/地图面");
        if (hlT != null)
        {
            var r = hlT.GetComponent<Renderer>();
            var m = r.sharedMaterial;
            Debug.Log("[验证] 框选材质=" + (m != null ? m.name + "/" + m.shader.name : "null")
                + " _Index=" + (m != null && m.HasProperty("_Index") ? m.GetFloat("_Index0").ToString() : "无")
                + " 贴图=" + (m != null && m.GetTexture("_MainTex") != null ? m.GetTexture("_MainTex").name : "null")
                + " queue=" + (m != null ? m.renderQueue : -1));
        }
        else Debug.LogError("[验证] 找不到 省份框选 节点");
        if (mapT != null)
        {
            var m = mapT.GetComponent<Renderer>().sharedMaterial;
            Debug.Log("[验证] 地图材质=" + (m != null ? m.name + "/" + m.shader.name : "null")
                + " 贴图=" + (m != null && m.GetTexture("_MainTex") != null ? m.GetTexture("_MainTex").name + " " + ((Texture2D)m.GetTexture("_MainTex")).width + "x" + ((Texture2D)m.GetTexture("_MainTex")).height : "null"));
        }
        else Debug.LogError("[验证] 找不到 地图面 节点");
    }

    // 多玩家改造的接线核查：面板的 labels/labelT/slots 是否 8 个都连上、每个槽位的同步与数据是否齐
    public static void MultiFromBatch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VRCDefaultWorldScene.unity", OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[多验] 找不到面板"); return; }
        var ub = root.transform.Find("面板").GetComponent<VRC.Udon.UdonBehaviour>();
        var table = ub.publicVariables;

        object v;
        foreach (var n in new string[] { "labels", "labelT", "slots" })
        {
            bool ok = table.TryGetVariableValue(n, out v);
            var arr = v as Array;
            Debug.Log("[多验] 面板 " + n.PadRight(7) + " 存在=" + ok + " 长度=" + (arr != null ? arr.Length : -1));
            if (arr != null)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var it in arr) sb.Append(it != null ? ((UnityEngine.Object)it).name : "null").Append(' ');
                Debug.Log("[多验]   " + n + " = " + sb);
            }
        }

        // 逐个槽位：同步模式、接口地址、城市表、同步变量
        int bad = 0;
        for (int i = 1; i <= 16; i++)
        {
            var go = root.transform.Find("玩家槽" + i);
            if (go == null) { Debug.LogError("[多验] 缺 玩家槽" + i); bad++; continue; }
            var sub = go.GetComponent<VRC.Udon.UdonBehaviour>();
            if (sub == null) { Debug.LogError("[多验] 玩家槽" + i + " 没挂 UdonBehaviour"); bad++; continue; }
            var st = sub.publicVariables;
            object url, names, lats, idx, prov;
            bool hasUrl = st.TryGetVariableValue("apiUrl", out url);
            bool hasNames = st.TryGetVariableValue("cityNames", out names);
            bool hasLats = st.TryGetVariableValue("cityLats", out lats);
            bool hasIdx = st.TryGetVariableValue("cityProvIdx", out idx);
            bool hasProv = st.TryGetVariableValue("provIdx", out prov);
            object holdObj;
            bool hasHold = st.TryGetVariableValue("holder", out holdObj);
            if (!hasHold) bad++;
            string urlTxt = url is VRC.SDKBase.VRCUrl ? ((VRC.SDKBase.VRCUrl)url).Get() : (url != null ? url.ToString() : "null");
            int nl = names is Array ? ((Array)names).Length : -1;
            int ll = lats is Array ? ((Array)lats).Length : -1;
            int il = idx is Array ? ((Array)idx).Length : -1;
            if (!hasUrl || nl != 52 || ll != 52 || il != 52 || !hasProv) bad++;
            Debug.Log("[多验] 玩家槽" + i + " 同步=" + sub.SyncMethod + " apiUrl=" + (hasUrl ? urlTxt : "无")
                + " 城市=" + nl + "/" + ll + "/" + il + " provIdx=" + (hasProv ? prov.ToString() : "无")
                + " holder=" + (hasHold ? holdObj.ToString() : "缺"));
        }
        Debug.Log("[多验] 问题槽位数=" + bad + "（应为 0）");
    }

    private static string Describe(object v)
    {
        if (v == null) return "null";
        var arr = v as Array;
        if (arr != null) return v.GetType().Name + "[" + arr.Length + "]";
        var url = v as VRC.SDKBase.VRCUrl;
        if (url != null) return "VRCUrl(" + url.Get() + ")";
        var comp = v as UnityEngine.Object;
        if (comp != null) return v.GetType().Name + ":" + comp.name;
        return v.ToString();
    }
}
