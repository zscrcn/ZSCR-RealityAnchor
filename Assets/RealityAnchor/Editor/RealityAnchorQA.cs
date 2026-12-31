using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

// 现实锚点可用性体检：结构 / Udon 绑定 / 字体覆盖 / 文案是否溢出 / 交互可达性 / 遮挡
public static class RealityAnchorQA
{
    private const string ScenePath = "Assets/Scenes/VRCDefaultWorldScene.unity";
    private const string ScriptPath = "Assets/RealityAnchor/Scripts/RAS_LocationPanel.cs";
    private const string ButtonScriptPath = "Assets/RealityAnchor/Scripts/RAS_Button.cs";

    private static readonly StringBuilder R = new StringBuilder();

    private static void L(string s)
    {
        Debug.Log("[QA] " + s);
    }

    public static void RunFromBatch()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // ---------- 0) 先把 U# 编译跑一遍，确保运行时用的是最新代码 ----------
        try
        {
            UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });
            L("U# 编译已执行");
        }
        catch (System.Exception e)
        {
            L("U# 编译抛异常: " + e.Message);
        }

        var root = GameObject.Find("[现实锚点]");
        if (root == null) { L("致命：场景里找不到 [现实锚点]"); return; }

        Physics.SyncTransforms();

        // ---------- 1) 结构 ----------
        var panelT = root.transform.Find("面板");
        if (panelT == null) { L("致命：缺少 面板 节点"); return; }
        var panelGo = panelT.gameObject;
        L("层级：根=" + root.name + " 子物体=" + root.GetComponentsInChildren<Transform>(true).Length + " 个");
        L("根缩放=" + root.transform.lossyScale + "（必须接近 1,1,1）");
        L("面板缩放=" + panelGo.transform.lossyScale);

        var body = root.GetComponentInChildren<TextMeshPro>(true);
        L("正文 TMP=" + (body != null ? body.name : "缺失"));

        var buttons = new List<Transform>();
        foreach (Transform t in panelT)
        {
            if (t.name.StartsWith("按钮_")) buttons.Add(t);
        }
        L("按钮数量=" + buttons.Count);

        int missingCollider = 0, missingInteractable = 0, missingUdon = 0;
        foreach (var b in buttons)
        {
            var col = b.GetComponentInChildren<Collider>(true);
            if (col == null) missingCollider++;
            var inter = b.GetComponentInChildren<VRCInteractable>(true);
            if (inter == null) missingInteractable++;
            var ub = b.GetComponentInChildren<UdonBehaviour>(true);
            if (ub == null || ub.programSource == null) missingUdon++;
        }
        L("按钮缺 Collider=" + missingCollider + " 缺 VRCInteractable=" + missingInteractable + " 缺/未绑定 UdonBehaviour=" + missingUdon);

        // 交互体是不是和 UdonBehaviour 在同一个物体上（这是 VRChat SDK3 的要求）
        int splitObjects = 0;
        foreach (var b in buttons)
        {
            var inter = b.GetComponentInChildren<VRCInteractable>(true);
            if (inter == null) continue;
            if (inter.GetComponent<UdonBehaviour>() == null) splitObjects++;
        }
        L("Interactable 与 UdonBehaviour 不同物体的按钮=" + splitObjects + "（应为 0）");

        // ---------- 1.5) 「显示我的位置」开关 ----------
        var switchT = panelT.Find("显示开关");
        if (switchT == null) L("【严重】面板下没有 显示开关 节点");
        else
        {
            var swGo = switchT.gameObject;
            var swCol = swGo.GetComponent<Collider>();
            var swUdon = swGo.GetComponent<UdonBehaviour>();
            var swBtn = swGo.GetComponent<RAS_Button>();
            string swText = "?";
            if (swUdon != null)
            {
                var suso = new SerializedObject(swUdon);
                var pt = suso.FindProperty("interactText");
                if (pt != null) swText = pt.stringValue;
            }
            L("显示开关 localPos=" + switchT.localPosition + " 世界位置=" + switchT.position);
            L("显示开关 Collider=" + (swCol != null ? swCol.GetType().Name : "缺")
                + " UdonBehaviour=" + (swUdon != null && swUdon.programSource != null ? swUdon.programSource.name : "缺")
                + " 交互文字=\"" + swText + "\""
                + " target=" + (swBtn != null && swBtn.target != null ? swBtn.target.gameObject.name : "null（点了没反应）")
                + " eventName=" + (swBtn != null ? swBtn.eventName : "?"));
            if (swCol != null) L("显示开关 碰撞盒 center=" + swCol.bounds.center + " size=" + swCol.bounds.size);
            // 开关不能压到中国图底板：按面板本地坐标看，开关最靠板子的一侧要在底板右缘(≈1.12)之外
            var pmw = FindProp(panelGo, "mapWidth");
            float mapW = pmw != null ? pmw.floatValue : 2.2f;
            float boardRight = (mapW + 0.04f) * 0.5f;
            float swMinX = 999f;
            float swMaxX = -999f;
            foreach (var r in swGo.GetComponentsInChildren<Renderer>(true))
            {
                Vector3 c = panelGo.transform.InverseTransformPoint(r.bounds.center);
                swMinX = Mathf.Min(swMinX, c.x - r.bounds.size.x * 0.5f);
                swMaxX = Mathf.Max(swMaxX, c.x + r.bounds.size.x * 0.5f);
            }
            L("显示开关 本地X范围=" + swMinX.ToString("0.000") + ".." + swMaxX.ToString("0.000")
                + " 底板右缘=" + boardRight.ToString("0.000")
                + (swMinX > boardRight + 0.005f ? "（不重叠✔）" : "【压到中国图底板了！】"));
            // 滑块/指示灯/文字：看默认（关）状态
            var pKnob = FindProp(panelGo, "swKnob");
            var pLamp = FindProp(panelGo, "swLamp");
            L("面板 swKnob=" + (pKnob != null && pKnob.objectReferenceValue != null ? pKnob.objectReferenceValue.name : "缺失")
                + " swLamp=" + (pLamp != null && pLamp.objectReferenceValue != null ? pLamp.objectReferenceValue.name : "缺失"));
            foreach (var t3 in swGo.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (t3 != null) L("显示开关 文字=\"" + t3.text + "\" 字号=" + t3.fontSize + " 颜色=" + t3.color);
            }
        }
        // 16 个玩家槽默认都应该是「不显示」
        int swDefaultOn = 0;
        for (int i = 0; i < 16; i++)
        {
            var slotT = root.transform.Find("玩家槽" + (i + 1));
            if (slotT == null) continue;
            var pShow = FindProp(slotT.gameObject, "showMe");
            if (pShow == null || pShow.boolValue) swDefaultOn++;
        }
        L("16 个玩家槽 showMe 默认开启数=" + swDefaultOn + "（应为 0）");

        // ---------- 2) 面板脚本 & 程序资产 ----------
        var ubPanel = panelGo.GetComponent<UdonBehaviour>();
        L("面板 UdonBehaviour=" + (ubPanel != null ? "有" : "缺失"));
        if (ubPanel != null)
        {
            L("面板 programSource=" + (ubPanel.programSource != null ? ubPanel.programSource.name : "null"));
            var usp = ubPanel.programSource as UdonSharp.UdonSharpProgramAsset;
            if (usp != null)
            {
                // assemblyError 是 internal 字段，反射读
                string err = "";
                var t = usp.GetType();
                while (t != null && err == "")
                {
                    var f = t.GetField("assemblyError", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (f != null) { err = (f.GetValue(usp) as string) ?? ""; break; }
                    t = t.BaseType;
                }
                L("程序资产 assemblyError=\"" + err + "\"（空 = 编译通过）");
                // 用文件时间判断编译产物是否比脚本新（比反射内部字段可靠）
                try
                {
                    string ap = AssetDatabase.GetAssetPath(usp);
                    var fi = new FileInfo(Path.Combine(Root, ap));
                    var fs = new FileInfo(Path.Combine(Root, ScriptPath));
                    L("程序资产=" + ap + " 编译产物时间=" + fi.LastWriteTime.ToString("HH:mm:ss")
                        + " 脚本时间=" + fs.LastWriteTime.ToString("HH:mm:ss")
                        + (fi.LastWriteTime >= fs.LastWriteTime ? "（产物不旧于脚本，运行时用的是新代码）" : "【产物比脚本旧！可能还在跑旧代码】"));
                }
                catch (System.Exception e) { L("程序资产时间检查失败: " + e.Message); }
            }

            object v;
            var pBody = FindProp(panelGo, "body");
            L("序列化字段 body=" + (pBody == null ? "缺失" : (pBody.objectReferenceValue == null ? "null（本版界面无文字，正常）" : pBody.objectReferenceValue.name)));

            var pUrl = FindProp(panelGo, "apiUrl");
            var pUrlStr = pUrl != null ? pUrl.FindPropertyRelative("url") : null;
            L("序列化字段 apiUrl=" + (pUrlStr == null ? "缺失（严重）" : pUrlStr.stringValue));

            var pCity = FindProp(panelGo, "cityNames");
            L("序列化字段 cityNames=" + (pCity == null ? "缺失" : pCity.arraySize + " 个"));
            var pLat = FindProp(panelGo, "cityLats");
            var pLon = FindProp(panelGo, "cityLons");
            L("序列化字段 cityLats=" + (pLat == null ? "缺失" : pLat.arraySize + " 个") + " cityLons=" + (pLon == null ? "缺失" : pLon.arraySize + " 个"));
            if (pCity != null && pLat != null && !(pCity.arraySize == pLat.arraySize && pCity.arraySize == (pLon == null ? 0 : pLon.arraySize)))
                L("【不一致】三个城市数组长度不等，运行时可能越界");

            var pDist = FindProp(panelGo, "districtNames");
            var pDistCity = FindProp(panelGo, "districtCityIdx");
            L("序列化字段 districtNames=" + (pDist == null ? "缺失" : pDist.arraySize + " 个")
                + " districtCityIdx=" + (pDistCity == null ? "缺失" : pDistCity.arraySize + " 个") + "（应为 98 = 京津沪各16 + 重庆37 + 兰州8 + 白银5）");
            if (pDist != null && pDistCity != null && pDist.arraySize != pDistCity.arraySize)
                L("【不一致】区县表两个数组长度不等，运行时可能越界");

            var pBodyCheck = FindProp(panelGo, "body");
            L("序列化字段 body=" + (pBodyCheck == null ? "缺失" : (pBodyCheck.objectReferenceValue == null ? "null（文字不会显示）" : pBodyCheck.objectReferenceValue.name)));

            var pHl = FindProp(panelGo, "provHl");
            L("序列化字段 provHl=" + (pHl == null ? "缺失（框选不会生效）"
                : (pHl.objectReferenceValue == null ? "null（框选不会生效）" : pHl.objectReferenceValue.name)));
            var pShort = FindProp(panelGo, "provShort");
            var pProvIdx = FindProp(panelGo, "cityProvIdx");
            L("序列化字段 provShort=" + (pShort == null ? "缺失" : pShort.arraySize + " 个")
                + " cityProvIdx=" + (pProvIdx == null ? "缺失" : pProvIdx.arraySize + " 个"));
            var pMapSize = FindProp(panelGo, "mapWidth");
            var pMapH = FindProp(panelGo, "mapHeight");
            L("序列化字段 mapWidth=" + (pMapSize == null ? "缺失" : pMapSize.floatValue.ToString("0.00"))
                + " mapHeight=" + (pMapH == null ? "缺失" : pMapH.floatValue.ToString("0.00")) + "（应与地图面世界宽高一致）");
            L("（注：运行时的 publicVariables 表在编辑器里是空的，所以这里读的是组件序列化字段，与场景 YAML 一致）");
        }

        // ---------- 3) 字体覆盖 ----------
        var font = body != null ? body.font : null;
        L("字体=" + (font != null ? font.name : "缺失") + " 图集=" + (font != null && font.atlasTexture != null ? font.atlasTexture.width + "x" + font.atlasTexture.height : "无"));
        foreach (string tn in new[] { "RA_ChinaMap", "RA_ChinaProv", "RA_ChinaDist", "RA_WorldMap", "RA_SwitchCard", "RA_SwitchTrack", "RA_SwitchKnob" })
        {
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RealityAnchor/Textures/" + tn + ".png");
            L("贴图 " + tn + " = " + (t2 == null ? "缺失" : t2.width + "x" + t2.height + " mip=" + t2.mipmapCount));
        }
        if (font != null)
        {
            var need = new HashSet<char>();
            // 只统计真正会渲染出来的文本：四种状态文案 + 按钮文字 + 城市表
            // 富文本标签（<b>、<color=#...>）不是要渲染的字，先剥掉
            Collect(need, StripTags(SamplesJoined()));
            foreach (var b in buttons)
            {
                var bt = b.GetComponentInChildren<TextMeshPro>(true);
                if (bt != null) Collect(need, bt.text ?? "");
            }
            var pCity = FindProp(panelGo, "cityNames");
            if (pCity != null)
            {
                for (int i = 0; i < pCity.arraySize; i++)
                {
                    var e = pCity.GetArrayElementAtIndex(i);
                    Collect(need, e.stringValue);
                }
            }
            var pDist = FindProp(panelGo, "districtNames");
            if (pDist != null)
            {
                for (int i = 0; i < pDist.arraySize; i++)
                {
                    var e = pDist.GetArrayElementAtIndex(i);
                    Collect(need, e.stringValue);
                }
            }
            // 面板里静态摆着的 TMP 文字（例如开关文字「显示我的位置」）
            foreach (var t3 in panelGo.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (t3 != null) Collect(need, t3.text ?? "");
            }

            var miss = new StringBuilder();
            foreach (var c in need)
            {
                if (c == '\n' || c == '\r' || c == ' ' || c == '\t') continue;
                if (!font.HasCharacter(c)) miss.Append(c);
            }
            L("会显示的字符=" + need.Count + " 个，字体缺字=" + (miss.Length == 0 ? "0（全部可显示）" : miss.Length + " 个：" + miss));
        }

        // ---------- 4) 各状态文案是否溢出面板 ----------
        if (body != null)
        {
            var samples = Samples;
            string orig = body.text;
            var sizes = body.transform.lossyScale;
            L("正文世界缩放=" + sizes + "（应约 0.0025）");
            for (int i = 0; i < samples.Length; i++)
            {
                body.text = samples[i];
                body.ForceMeshUpdate();
                var b = body.textBounds;
                float w = b.size.x * Mathf.Abs(sizes.x);
                float h = b.size.y * Mathf.Abs(sizes.y);
                // 文字现在压在地图上，可用宽度就是地图宽度
                float availH = 0.10f;
                L("文案" + i + " 世界尺寸=" + w.ToString("0.00") + "m x " + h.ToString("0.00") + "m"
                    + (w > 2.30f ? " 【超宽！地图宽 2.40m】" : "")
                    + (h > availH ? " 【超高！可用约 " + availH + "m】" : ""));
            }
            body.text = orig;
            body.ForceMeshUpdate();
        }

        // ---------- 5) 交互可达性 ----------
        Vector3 panelCenter = panelGo.transform.position;
        Vector3 fwd = root.transform.forward;
        Vector3 eye = panelCenter + fwd * 1.4f;
        eye.y = 1.6f;
        L("模拟玩家站位=" + eye + "（面板前 1.4m、眼高 1.6m）");
        foreach (var b in buttons)
        {
            var col = b.GetComponentInChildren<Collider>(true);
            if (col == null) continue;
            Vector3 target = col.bounds.center;
            Vector3 dir = target - eye;
            float dist = dir.magnitude;
            RaycastHit hit;
            string block = "无";
            if (Physics.Raycast(eye, dir.normalized, out hit, dist + 0.05f))
            {
                var hb = hit.collider.transform;
                bool isSelf = hb == col.transform || hb.IsChildOf(b) || hb == b;
                if (!isSelf) block = hit.collider.gameObject.name + "（" + hit.distance.ToString("0.00") + "m 处挡住）";
            }
            L("按钮 " + b.name + " 距离=" + dist.ToString("0.00") + "m 尺寸="
                + col.bounds.size.x.ToString("0.00") + "x" + col.bounds.size.y.ToString("0.00")
                + " 遮挡=" + block);
        }

        // ---------- 6) 出生点能不能看到面板 ----------
        var world = GameObject.Find("VRCWorld");
        if (world != null)
        {
            Vector3 sp = world.transform.position + Vector3.up * 1.6f;
            Vector3 tg = panelCenter;
            Vector3 d = tg - sp;
            RaycastHit h2;
            string res = "一路通视";
            if (Physics.Raycast(sp, d.normalized, out h2, d.magnitude - 0.1f))
            {
                res = "被 " + h2.collider.gameObject.name + " 挡在 " + h2.distance.ToString("0.00") + "m 处";
            }
            L("出生点→面板 距离=" + d.magnitude.ToString("0.00") + "m 视线=" + res + "（面板朝向与出生点夹角="
                + Vector3.Angle(-d, fwd).ToString("0") + "°）");
        }

        // ---------- 7) 面板是否插进别的物件 ----------
        var rend = panelGo.GetComponentInChildren<Renderer>(true);
        Bounds pb = rend.bounds;
        var cols = Physics.OverlapBox(pb.center, pb.size * 0.49f, panelGo.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        var foreign = new List<string>();
        foreach (var c in cols)
        {
            if (c.transform.IsChildOf(root.transform)) continue;
            var n = c.gameObject.name;
            if (!foreign.Contains(n))
            {
                foreign.Add(n);
                var cb = c.bounds;
                L("  相交物体 " + n + " 包围盒=" + cb.size + " 中心=" + cb.center);
            }
        }
        L("面板包围盒 " + pb.size + " 与之相交的外部碰撞体=" + (foreign.Count == 0 ? "0（没有穿模）" : foreign.Count + " 个：" + string.Join(", ", foreign.ToArray())));
        L("面板世界坐标=" + panelCenter + "（VRChat 世界边界约 ±1000）");

        // ---------- 8) 场景里其它空 programSource 的 Udon（既有问题，顺带报） ----------
        int emptyUdon = 0;
        var names = new List<string>();
        foreach (var u in Object.FindObjectsOfType<UdonBehaviour>(true))
        {
            if (u.programSource == null)
            {
                emptyUdon++;
                if (names.Count < 8) names.Add(u.gameObject.name);
            }
        }
        L("场景内 programSource 为空的 UdonBehaviour=" + emptyUdon + " 个 " + string.Join(", ", names.ToArray()));

        L("体检结束");
    }

    private static string Root
    {
        get { return Directory.GetParent(Application.dataPath).FullName; }
    }

    // 几个状态的代表性文案（与 RAS_LocationPanel 保持一致），用来量文字会不会撑出地图
    private static readonly string[] Samples = new string[]
    {
        "定位中…… · 张氏传人",
        "定位失败 · 张氏传人",
        "甘肃 白银 · 张氏传人",
        "新疆 乌鲁木齐 · VeryLongPlayerName_1234"
    };

    private static string StripTags(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", "");
    }

    private static string SamplesJoined()    {
        var sb = new StringBuilder();
        foreach (var s in Samples) sb.Append(s);
        return sb.ToString();
    }

    // 在物体的任一组件上找指定名字的序列化字段
    private static SerializedProperty FindProp(GameObject go, string name)
    {
        foreach (var c in go.GetComponents<Component>())
        {
            if (c == null) continue;
            var so = new SerializedObject(c);
            var p = so.FindProperty(name);
            if (p != null) return p;
        }
        return null;
    }

    // 只提取源码里双引号字符串的内容，注释与代码符号不算显示文本
    private static void CollectLiterals(HashSet<char> set, string src)
    {
        bool inStr = false;
        for (int i = 0; i < src.Length; i++)
        {
            char c = src[i];
            if (!inStr)
            {
                if (c == '"') inStr = true;
                continue;
            }
            if (c == '\\') { i++; continue; }
            if (c == '"') { inStr = false; continue; }
            set.Add(c);
        }
    }

    private static void Collect(HashSet<char> set, string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        foreach (var c in s) set.Add(c);
    }
    // 地名仲裁的离线复算：用场景里 panel 上已经注入的同一份表，跑与 RAS_PlayerSlot
    // 完全相同的规则，核对"某个 IP 该落到哪个省/城市"。不用进 Play。
    public static void GeoAuditFromBatch()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var panel = Object.FindObjectOfType<RAS_LocationPanel>();
        if (panel == null) { L("找不到 RAS_LocationPanel"); return; }

        L("=== 地名仲裁复算（城市 " + panel.cityNames.Length + " 条 / 省 " + panel.provNames.Length + " 条）===");

        Audit(panel, "CN", "Gansu Sheng", "Baiyin", 36.06f, 103.84f, "白银/甘肃");
        Audit(panel, "CN", "Gansu Sheng", "Lanzhou", 36.06f, 103.83f, "兰州/甘肃");
        Audit(panel, "CN", "Shanghai", "Shanghai", 36.06f, 103.83f, "兰州/甘肃（地名错标应被坐标否掉）");
        Audit(panel, "CN", "Shaanxi", "Xi'an", 34.26f, 108.94f, "西安/陕西（撇号）");
        Audit(panel, "CN", "Guangxi", "Yulin", 22.63f, 110.15f, "无城市/广西（玉林≠榆林）");
        Audit(panel, "CN", "Nei Mongol", "Hohhot", 40.84f, 111.75f, "呼和浩特/内蒙古");
        Audit(panel, "CN", "Gansu Sheng", "Baiyin", 36.0583f, 104.1708f, "白银/甘肃（坐标精确）");
        Audit(panel, "CN", "Xinjiang Uygur", "Urumqi", 43.83f, 87.62f, "乌鲁木齐/新疆");
        Audit(panel, "CN", "Jiangsu Sheng", "Nanjing", 32.0617f, 118.7778f, "南京/江苏");
        Audit(panel, "HK", "Hong Kong", "Hong Kong", 22.32f, 114.17f, "无城市/香港");
        Audit(panel, "JP", "Tokyo", "Tokyo", 35.68f, 139.69f, "境外(-3)");
    }

    private static void Audit(RAS_LocationPanel p, string cc, string rg, string ct, float la, float lo, string want)
    {
        string res = ResolveGeo(p, cc, rg, ct, la, lo);
        L("  [" + cc + "] " + rg + " / " + ct + " (" + la + "," + lo + ") → " + res + "  期望 " + want);
    }

    private static string ResolveGeo(RAS_LocationPanel p, string cc, string rg, string ct, float la, float lo)
    {
        bool hkmo = (cc == "HK" || cc == "MO" || cc == "TW");
        bool inMainland = (la > 17f && la < 54.5f && lo > 72.5f && lo < 136.5f);
        if (hkmo) inMainland = true;
        else if (cc != "" && cc != "CN") inMainland = false;
        if (!inMainland) return "境外网络(-3)";

        int ciName = AuditKey(ct, RealityAnchorBuilder.CityKeys, RealityAnchorBuilder.CityKeys2);
        int pjName = AuditKey(rg, RealityAnchorBuilder.ProvKeys, RealityAnchorBuilder.ProvKeys2);
        if (ciName >= 0) { if (AuditHav(la, lo, p.cityLats[ciName], p.cityLons[ciName]) > 500f) ciName = -1; }
        if (pjName >= 0) { if (AuditHav(la, lo, p.provLats[pjName], p.provLons[pjName]) > 1500f) pjName = -1; }



        if (ciName >= 0 && pjName >= 0 && p.cityProvIdx[ciName] != pjName)
        {
            float dCity = AuditHav(la, lo, p.cityLats[ciName], p.cityLons[ciName]);
            float dProv = AuditHav(la, lo, p.provLats[pjName], p.provLons[pjName]);
            if (dCity > dProv) ciName = -1;
        }

        int ci = AuditNearestCity(p, la, lo);
        int city = -1;
        int prov = -1;
        if (ciName >= 0) { city = ciName; prov = p.cityProvIdx[ciName]; }
        else if (pjName >= 0) { prov = pjName; }
        else if (ci >= 0) { city = ci; prov = p.cityProvIdx[ci]; }
        else { prov = AuditNearestProv(p, la, lo); }
        string cs = city >= 0 ? p.cityNames[city] : "无城市";
        string ps = (prov >= 0 && prov < p.provNames.Length) ? p.provNames[prov] : "未知省";
        return cs + "/" + ps + " (城市=" + city + " 省=" + prov + ")";
    }

    private static int AuditKey(string raw, string[] keys, string[] keys2)
    {
        if (raw == null || raw == "" || keys == null) return -1;
        string t = raw.ToLower().Replace("'", "").Replace("\u2019", "").Replace("-", "");
        int best = -1; int bestLen = 0;
        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] != null && keys[i] != "" && keys[i].Length > bestLen && t.IndexOf(keys[i]) >= 0) { best = i; bestLen = keys[i].Length; }
            if (keys2 != null && i < keys2.Length && keys2[i] != null && keys2[i] != "" && keys2[i].Length > bestLen && t.IndexOf(keys2[i]) >= 0) { best = i; bestLen = keys2[i].Length; }
        }
        return best;
    }

    private static float AuditHav(float la1, float lo1, float la2, float lo2)
    {
        float R = 6371f;
        float dLat = (la2 - la1) * Mathf.Deg2Rad;
        float dLon = (lo2 - lo1) * Mathf.Deg2Rad;
        float s1 = Mathf.Sin(dLat / 2f); float s2 = Mathf.Sin(dLon / 2f);
        float a = s1 * s1 + Mathf.Cos(la1 * Mathf.Deg2Rad) * Mathf.Cos(la2 * Mathf.Deg2Rad) * s2 * s2;
        if (a > 1f) a = 1f;
        if (a < 0f) a = 0f;
        return 2f * R * Mathf.Atan2(Mathf.Sqrt(a), Mathf.Sqrt(1f - a));
    }

    private static int AuditNearestCity(RAS_LocationPanel p, float la, float lo)
    {
        int best = -1; float bd = 999999f;
        for (int i = 0; i < p.cityNames.Length; i++)
        {
            float d = AuditHav(la, lo, p.cityLats[i], p.cityLons[i]);
            if (d < bd) { bd = d; best = i; }
        }
        if (best >= 0 && bd < 150f) return best;
        return -1;
    }

    private static int AuditNearestProv(RAS_LocationPanel p, float la, float lo)
    {
        int best = -1; float bd = 999999f;
        for (int i = 0; i < p.provLats.Length; i++)
        {
            float d = AuditHav(la, lo, p.provLats[i], p.provLons[i]);
            if (d < bd) { bd = d; best = i; }
        }
        if (best >= 0 && bd < 3000f) return best;
        return -1;
    }
    // 城市表自检：每个坐标落到哪个省，必须等于期望省（坐标写错会框错省）
    public static void CityAuditFromBatch()
    {
        string projRoot = Directory.GetParent(Application.dataPath).FullName;
        var provs = RAMapTexture.LoadProvinces(Path.Combine(projRoot, "MapData", "china_prov.txt"));
        var names = RealityAnchorBuilder.Cities;
        var la = RealityAnchorBuilder.Lats;
        var lo = RealityAnchorBuilder.Lons;
        var exp = RealityAnchorBuilder.CityProvExpect;
        int bad = 0;
        L("=== 城市表自检（" + names.Length + " 条）===");
        for (int i = 0; i < names.Length; i++)
        {
            int got = RAMapTexture.PointInProvinces(provs, la[i], lo[i]);
            if (got != exp[i])
            {
                bad++;
                L("  ✗ " + names[i] + " (" + la[i] + "," + lo[i] + ") 落在省" + got + "，期望省" + exp[i]);
            }
        }
        L("=== 坐标落省不符：" + bad + " 条 ===");
        // 顺带查重名与重键
        for (int i = 0; i < names.Length; i++)
            for (int j = i + 1; j < names.Length; j++)
                if (names[i] == names[j]) L("  ✗ 重名: " + names[i]);
        var keys = RealityAnchorBuilder.CityKeys;
        for (int i = 0; i < keys.Length; i++)
            for (int j = i + 1; j < keys.Length; j++)
                if (keys[i] == keys[j] && keys[i] != "") L("  ✗ 重键: " + keys[i] + " (" + names[i] + "/" + names[j] + ")");
        L("=== 自检结束 ===");
    }

    // 拉丁键里是否有一个是另一个的子串（取最长匹配会串位的隐患）
    public static void CityKeyConflictFromBatch()
    {
        var keys = RealityAnchorBuilder.CityKeys;
        var names = RealityAnchorBuilder.Cities;
        int n = 0;
        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i] == "") continue;
            for (int j = 0; j < keys.Length; j++)
            {
                if (i == j || keys[j] == "") continue;
                if (keys[j].Length < keys[i].Length && keys[i].IndexOf(keys[j]) >= 0)
                {
                    n++; L("  ! 键 " + keys[j] + "(" + names[j] + ") 是 " + keys[i] + "(" + names[i] + ") 的子串");
                }
            }
        }
        L("=== 子串隐患 " + n + " 处（键长不同才取最长，属于设计内，可忽略短键完全被吃的情况）===");
    }
}