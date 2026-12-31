using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 世界体检：批量统计场景的渲染量、材质纹理、灯光、Udon、VRC 描述符等
public static class WorldAudit
{
    private const string ScenePath = "Assets/Scenes/VRCDefaultWorldScene.unity";

    // 命令行渲染一张面板预览图，用来肉眼确认颜色/文字是否正常
    // 面板周围有什么：用来判断能把面板放大到多大不会插进墙里
    public static void NeighborsFromBatch()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/VRCDefaultWorldScene.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[邻居] 找不到面板"); return; }
        var p0 = root.transform.position;
        Debug.Log("[邻居] 面板中心=" + p0);
        foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
        {
            if (r.transform.IsChildOf(root.transform)) continue;
            var b = r.bounds;
            float dist = Vector3.Distance(b.ClosestPoint(p0), p0);
            if (dist > 8f) continue;
            Debug.Log("[邻居] " + r.name + " center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F2")
                + " 距面板=" + dist.ToString("F2") + " 材质=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "-"));
        }
    }
    private static bool previewSingle = false;
    private static bool previewMany = false;
    private static float previewFont = 0f;
    private static Vector3[] previewBaseScale;
    private static float closeupDist = 0f;
    private static int outW = 1280, outH = 720;
    private static string outNameA = "preview_panel.png";
    private static string outNameB = "preview_panel_back.png";

    // 近距离特写：用来放大检查框线在 texel 级别是否连续、是否压在省界正中
    // 不经过任何渲染/采样，直接用两张原始 PNG 复算着色器的 alpha，看框线本身是不是连续的
    public static void SimulateHighlightFromBatch()
    {
        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        var pt = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        pt.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, "Assets/RealityAnchor/Textures/RA_ChinaProv.png")));
        var dt = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        dt.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, "Assets/RealityAnchor/Textures/RA_ChinaDist.png")));
        int W = pt.width, H = pt.height;
        var pp = pt.GetPixels32(); var dp = dt.GetPixels32();
        var outp = new Color32[W * H];
        float wParam = 3.5f, scale = 8f, target = 28f;   // 甘肃 = 序号 27 → 编号 28
        int on = 0, solid = 0;
        for (int i = 0; i < W * H; i++)
        {
            float id = pp[i].r, other = pp[i].g;
            float dist = dp[i].r / scale, cap = dp[i].g / scale;
            bool onb = Mathf.Abs(id - target) < 0.5f || Mathf.Abs(other - target) < 0.5f;
            float w = Mathf.Min(wParam, cap * 0.62f);
            float a = 0f;
            if (onb)
            {
                on++;
                float t = Mathf.Clamp01((dist - (w - 0.9f)) / 0.9f);
                a = 1f - t * t * (3f - 2f * t);
            }
            if (a > 0.95f) solid++;
            byte v = (byte)(255 - a * 255);
            outp[i] = new Color32(v, v, v, 255);
        }
        var o2 = new Texture2D(W, H, TextureFormat.RGBA32, false);
        o2.SetPixels32(outp); o2.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "sim_gansu.png"), o2.EncodeToPNG());
        Debug.Log("[仿真] on=" + on + " solid=" + solid + " 尺寸=" + W + "x" + H + " 输出 sim_gansu.png");
        // 统计带宽 w 与 cap 的分布，找出线变细/断开的原因
        int[] wHist = new int[36];
        float capMin = 9999f, capMax = -1f, distMax = 0f;
        int n = 0;
        for (int i = 0; i < W * H; i++)
        {
            float id2 = pp[i].r, other2 = pp[i].g;
            bool onb2 = Mathf.Abs(id2 - target) < 0.5f || Mathf.Abs(other2 - target) < 0.5f;
            if (!onb2) continue;
            float cap2 = dp[i].g / 8f, dist2 = dp[i].r / 8f;
            if (cap2 < capMin) capMin = cap2;
            if (cap2 > capMax) capMax = cap2;
            if (dist2 > distMax) distMax = dist2;
            float w2 = Mathf.Min(3.5f, cap2 * 0.62f);
            int b = Mathf.Clamp(Mathf.RoundToInt(w2 * 4f), 0, 35);
            wHist[b]++;
            n++;
        }
        string hs = "";
        for (int b = 0; b < 36; b++) if (wHist[b] > 0) hs += (b * 0.25f) + ":" + wHist[b] + " ";
        Debug.Log("[仿真] 带内像素=" + n + " cap范围=" + capMin + "~" + capMax + " dist最大=" + distMax + " w分布=" + hs);
        // 找「外侧半条线」的空洞：在甘肃外面、离界 6 texel 内，但 G 通道没记到 28 的像素
        var hole = new Color32[W * H];
        int holeCnt = 0, ringCnt = 0;
        for (int i = 0; i < W * H; i++)
        {
            float id3 = pp[i].r, other3 = pp[i].g;
            float dist3 = dp[i].r / 8f;
            bool inside = Mathf.Abs(id3 - target) < 0.5f;
            bool ring = !inside && dist3 < 6f && id3 > 0.5f;
            bool holePx = ring && Mathf.Abs(other3 - target) > 0.5f;
            if (ring) ringCnt++;
            if (holePx) holeCnt++;
            if (inside) hole[i] = new Color32(210, 210, 210, 255);
            else if (holePx) hole[i] = new Color32(255, 0, 0, 255);
            else if (ring) hole[i] = new Color32(40, 120, 255, 255);
            else hole[i] = new Color32(255, 255, 255, 255);
        }
        var o3 = new Texture2D(W, H, TextureFormat.RGBA32, false);
        o3.SetPixels32(hole); o3.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "sim_holes.png"), o3.EncodeToPNG());
        Debug.Log("[仿真] 外圈像素=" + ringCnt + " 其中G通道缺失=" + holeCnt);
        // 核心检验：dist<0.5 的边界像素里，有没有 alpha 不到 0.95 的（= 线中心出现浅色断点）
        int coreTot = 0, coreHole = 0;
        for (int i = 0; i < W * H; i++)
        {
            float dist4 = dp[i].r / 8f;
            if (dist4 >= 0.5f) continue;
            float id4 = pp[i].r, other4 = pp[i].g;
            bool onb4 = Mathf.Abs(id4 - target) < 0.5f || Mathf.Abs(other4 - target) < 0.5f;
            if (!onb4) continue;
            coreTot++;
            float cap4 = dp[i].g / 8f;
            float w4 = Mathf.Min(6f, cap4 * 0.62f);
            float t4 = Mathf.Clamp01((dist4 - (w4 - 0.75f)) / 0.75f);
            float a4 = 1f - t4 * t4 * (3f - 2f * t4);
            if (a4 < 0.95f) coreHole++;
        }
        {
            var core = new Color32[W * H];
            int red = 0, blk = 0;
            for (int i = 0; i < W * H; i++)
            {
                float d5 = dp[i].r / 8f;
                if (d5 >= 1.5f) { core[i] = new Color32(255, 255, 255, 255); continue; }
                float id5 = pp[i].r, oth5 = pp[i].g;
                bool onb5 = Mathf.Abs(id5 - target) < 0.5f || Mathf.Abs(oth5 - target) < 0.5f;
                if (onb5) { core[i] = new Color32(0, 0, 0, 255); blk++; }
                else { core[i] = new Color32(255, 0, 0, 255); red++; }
            }
            var o5 = new Texture2D(W, H, TextureFormat.RGBA32, false);
            o5.SetPixels32(core); o5.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "sim_core.png"), o5.EncodeToPNG());
            Debug.Log("[仿真] 核心覆盖：画线=" + blk + " 缺口=" + red + " 输出 sim_core.png");
        }
        Debug.Log("[仿真] 边界核心像素=" + coreTot + " 其中alpha<0.95=" + coreHole);
        // 沿一条穿过「甘肃(28) / 内蒙(5)」边界的横线，逐像素打印 id / other / dist，看断点到底出在哪
        int dumpY = -1, dumpX = -1;
        for (int y = 100; y < H - 100 && dumpY < 0; y++)
        {
            for (int x = 100; x < W - 100; x++)
            {
                int i = y * W + x;
                if (Mathf.Abs(pp[i].r - 28f) < 0.5f && Mathf.Abs(pp[i + 1].r - 5f) < 0.5f) { dumpY = y; dumpX = x; break; }
            }
        }
        if (dumpY > 0)
        {
            string line = "";
            for (int x = dumpX - 8; x <= dumpX + 8; x++)
            {
                int i = dumpY * W + x;
                line += "[" + pp[i].r + "/" + pp[i].g + " d" + (dp[i].r / 8f).ToString("F1") + "] ";
            }
            Debug.Log("[仿真] 横线 y=" + dumpY + " x=" + (dumpX - 8) + ".." + (dumpX + 8) + " (id/other dist): " + line);
        }
        else Debug.Log("[仿真] 没找到 28|5 相邻的位置");
    }
    // 只留框选层：其它渲染器全部关掉、白底正射，检验框线本身有没有断点
    public static void RenderBandOnlyFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        var panel = root.GetComponentInChildren<RAS_LocationPanel>(true);
        var hlT = root.transform.Find("面板/地图/省份框选");
        var hl = hlT.GetComponent<Renderer>();
        string[] provs = new string[] { "甘肃省", "四川省", "广东省", "新疆维吾尔自治区", "黑龙江省" };
        for (int k = 0; k < 16; k++)
        {
            int idx = -100;
            if (k < provs.Length) { int t2 = System.Array.IndexOf(panel.provNames, provs[k]); if (t2 >= 0) idx = t2; }
            hl.material.SetFloat("_Index" + k, (float)idx);
        }
        int off = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == hl) continue;
            r.enabled = false; off++;
        }
        Debug.Log("[带宽检验] 关掉渲染器=" + off + " 框选材质=" + hl.material.name + " _Width=" + hl.material.GetFloat("_Width")
            + " _MainTex=" + (hl.material.GetTexture("_MainTex") != null ? hl.material.GetTexture("_MainTex").name : "无")
            + " _DistTex=" + (hl.material.GetTexture("_DistTex") != null ? hl.material.GetTexture("_DistTex").name : "无"));

        Bounds b = hl.bounds;
        var camGo = new GameObject("带宽相机");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = b.size.y * 0.5f * 1.02f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(1f, 1f, 1f, 1f);
        cam.nearClipPlane = 0.001f; cam.farClipPlane = 20f;
        camGo.transform.position = b.center + root.transform.forward * 0.9f;
        camGo.transform.rotation = root.transform.rotation;

        int w = 2048, h = Mathf.RoundToInt(2048 * b.size.y / b.size.x);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "band_only.png"), tex.EncodeToPNG());
        Debug.Log("[带宽检验] 已输出 band_only.png " + w + "x" + h);
    }
    // 只渲染「省份框选」这一层：地图面隐藏、白底、正射相机，专门检查框线是否连续完整
    public static void RenderHighlightDebugFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        var panel = root.GetComponentInChildren<RAS_LocationPanel>(true);
        var hlT = root.transform.Find("面板/地图/省份框选");
        var faceT = root.transform.Find("面板/地图/地图面");
        var hl = hlT.GetComponent<Renderer>();
        // 与多人预览同样的 5 个省
        string[] provs = new string[] { "甘肃省", "四川省", "广东省", "新疆维吾尔自治区", "黑龙江省" };
        for (int k = 0; k < 16; k++)
        {
            int idx = -100;
            if (k < provs.Length) { int t2 = System.Array.IndexOf(panel.provNames, provs[k]); if (t2 >= 0) idx = t2; }
            hl.material.SetFloat("_Index" + k, (float)idx);
        }
        var fr = faceT.GetComponent<Renderer>(); fr.enabled = false;
        var baseT = root.transform.Find("面板/底板");
        if (baseT != null) { var br0 = baseT.GetComponent<Renderer>(); if (br0 != null) br0.enabled = false; }
        foreach (var tm in root.GetComponentsInChildren<TMPro.TextMeshPro>(true)) tm.gameObject.SetActive(false);

        Bounds b = hl.bounds;
        var camGo = new GameObject("调试相机");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = b.size.y * 0.5f * 1.02f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.white;
        cam.nearClipPlane = 0.01f; cam.farClipPlane = 10f;
        camGo.transform.position = b.center + root.transform.forward * 1.0f;
        camGo.transform.rotation = root.transform.rotation;

        int w = 2048, h = Mathf.RoundToInt(2048 * b.size.y / b.size.x);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "hilite_debug.png"), tex.EncodeToPNG());
        Debug.Log("[调试] 已输出 hilite_debug.png " + w + "x" + h + " 选中省=" + string.Join(",", provs));
    }
    private static bool hideMapFace = false;
    private static string closeupPath = "面板/地图/位置文字1";
    // 开关近景：看「显示我的位置」底板/滑块/灯/文字
    public static void RenderSwitchCloseupFromBatch()
    {
        previewSingle = false;
        closeupDist = 0.55f;
        outW = 1200; outH = 1200;
        outNameA = "switch_closeup.png"; outNameB = "switch_closeup_back.png";
        closeupPath = "面板/显示开关";
        RenderPreviewFromBatch();
    }
    public static void RenderCloseupNoMapFromBatch() { hideMapFace = true; RenderCloseupFromBatch(); }

    public static void RenderCloseupFromBatch()
    {
        previewSingle = false;
        closeupDist = 0.55f;
        outW = 1600; outH = 1600;
        outNameA = hideMapFace ? "closeup_nomap.png" : "closeup_a.png"; outNameB = hideMapFace ? "closeup_nomap_b.png" : "closeup_b.png";
        RenderPreviewFromBatch();
    }

    // 单人房间的样子（只框一个省、只出一行），用来核对"修好之后应该长什么样"
    public static void RenderPreviewOneFromBatch() { previewSingle = true; RenderPreviewFromBatch(); }

    // 满员（16 人）的样子：16 个人、15 个省，其中甘肃挤了两个人，用来查重行、查东部小省挤在一起会不会叠字
    public static void RenderPreviewManyFromBatch()
    {
        previewMany = true;
        outNameA = "preview_many.png"; outNameB = "preview_many_back.png";
        RenderPreviewFromBatch();
    }

    // 满员 + 小字号（110）对照，看东部挤成一团时缩字能不能把行留在本省旁边
    public static void RenderPreviewManySmallFromBatch()
    {
        previewMany = true;
        previewFont = 110f;
        outNameA = "preview_many_small.png"; outNameB = "preview_many_small_back.png";
        RenderPreviewFromBatch();
    }

    public static void RenderPreviewFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[预览] 找不到面板"); return; }

        // 批处理下 TMP 不会自己更新网格，先强制刷一遍，并打印诊断
        var tmps = root.GetComponentsInChildren<TMPro.TextMeshPro>(true);
        Debug.Log("[预览] TMP 数量=" + tmps.Length);

        // 预览专用：临时把"甘肃"框出来、文字摆到白银，模拟玩家真正定位后的样子。
        // 只改内存里的对象（材质用 .material 生成实例），不写回场景和资产。
        var panel = root.GetComponentInChildren<RAS_LocationPanel>(true);
        var hlT = root.transform.Find("面板/地图/省份框选");
        if (panel != null && hlT != null && panel.provNames != null && panel.cityNames != null)
        {
            int gi = System.Array.IndexOf(panel.provNames, "甘肃省");
            var hl = hlT.GetComponent<Renderer>();
        foreach (var n in new string[] { "面板", "地图", "地图面", "省份框选", "位置文字1" })
        {
            var t = root.transform.Find("面板/" + n);
            if (t == null) t = root.transform.Find("面板/地图/" + n);
            if (t == null) { Debug.Log("[预览] 结构 " + n + " = 缺失"); continue; }
            var rend = t.GetComponent<Renderer>();
            Debug.Log("[预览] 结构 " + n + " parent=" + (t.parent != null ? t.parent.name : "-")
                + " localPos=" + t.localPosition + " localEuler=" + t.localEulerAngles
                + " lossyScale=" + t.lossyScale
                + (rend != null ? " worldBounds=" + rend.bounds.center + "/" + rend.bounds.size : ""));
        }
            // 三个人各框一个省：甘肃 + 四川 + 广东
            if (hl != null)
            {
                string[] hlProv = previewMany
                    ? new string[] { "甘肃省", "四川省", "北京市", "上海市", "广东省", "浙江省", "江苏省", "陕西省", "新疆维吾尔自治区" }
                    : (previewSingle ? new string[] { "甘肃省" } : new string[] { "甘肃省", "四川省", "广东省", "新疆维吾尔自治区", "黑龙江省" });
                for (int k = 0; k < 16; k++)
                {
                    int idx = -100;
                    if (k < hlProv.Length)
                    {
                        int t2 = System.Array.IndexOf(panel.provNames, hlProv[k]);
                        if (t2 >= 0) idx = t2;
                    }
                    hl.material.SetFloat("_Index" + k, (float)idx);
                }
            }

            // 满员（16 人 / 15 个省、甘肃挤两人）或普通六人对照
            if (previewFont > 0f && panel.labels != null)
            {
                for (int k = 0; k < panel.labels.Length; k++)
                    if (panel.labels[k] != null) { panel.labels[k].fontSize = previewFont; panel.labels[k].ForceMeshUpdate(); }
                Debug.Log("[预览] 字号改为 " + previewFont);
            }
            string[] who, provs, citys;
            if (previewMany)
            {
                // 照真实房间的样子来：好友常常集中在同几个城市（白银 3 人、兰州 2 人、成都 2 人……）
                who = new string[] { "张氏传人", "阿猫", "阿狗", "阿猫的室友", "小北", "路人甲", "阿七", "老王", "隔壁老王", "阿飞", "小明", "小张", "Cat_02", "阿李小李", "ZZZ", "阿狗的朋友" };
                provs = new string[] { "甘肃省", "甘肃省", "甘肃省", "甘肃省", "甘肃省", "四川省", "四川省", "北京市", "北京市", "上海市", "广东省", "广东省", "浙江省", "江苏省", "陕西省", "新疆维吾尔自治区" };
                citys = new string[] { "白银", "白银", "白银", "兰州", "兰州", "成都", "成都", "北京", "北京", "上海", "广州", "广州", "杭州", "南京", "西安", "乌鲁木齐" };
            }
            else if (previewSingle)
            {
                who = new string[] { "张氏传人" };
                provs = new string[] { "甘肃省" };
                citys = new string[] { "白银" };
            }
            else
            {
                who = new string[] { "张氏传人", "阿猫", "阿狗", "阿猫的室友", "阿狗的朋友", "小明" };
                provs = new string[] { "甘肃省", "四川省", "广东省", "甘肃省", "新疆维吾尔自治区", "黑龙江省" };
                citys = new string[] { "白银", "成都", "广州", "兰州", "乌鲁木齐", "哈尔滨" };
            }
            if (panel.labels != null && panel.provNames != null)
            {
                var used = new int[panel.provNames.Length];
                // 完全照 RAS_LocationPanel.Render：同省错 RowH、按字宽夹边、再统一排开重叠
                float limY = Mathf.Max(0f, panel.mapHeight * 0.5f - 0.06f);
                int rows = Mathf.Min(panel.labels.Length, who.Length);
                float RowH = rows <= 6 ? 0.048f : (rows <= 10 ? 0.048f * 0.9167f : 0.048f * 0.9f);
                Debug.Log("[预览] 行数=" + rows + " 行距=" + RowH);
                var rSlot = new int[rows];
                var rText = new string[rows];
                var rx = new float[rows];
                var ry = new float[rows];
                var rhw = new float[rows];
                int pn = 0;
                // 先按"省 + 城市"分组（照 RAS_LocationPanel.Render 的合并规则）
                var gProv = new System.Collections.Generic.List<int>();
                var gCity = new System.Collections.Generic.List<int>();
                var gName = new System.Collections.Generic.List<string>();
                var gTotal = new System.Collections.Generic.List<int>();
                var gExtra = new System.Collections.Generic.List<int>();
                var gSlot = new System.Collections.Generic.List<int>();
                for (int k = 0; k < rows; k++)
                {
                    int g = System.Array.IndexOf(panel.provNames, provs[k]);
                    if (g < 0) continue;
                    int ci = panel.cityNames != null ? System.Array.IndexOf(panel.cityNames, citys[k]) : -1;
                    int gw = -1;
                    for (int q = 0; q < gProv.Count; q++) if (gProv[q] == g && gCity[q] == ci) { gw = q; break; }
                    if (gw < 0)
                    {
                        gProv.Add(g); gCity.Add(ci); gName.Add(who[k]);
                        gTotal.Add(1); gExtra.Add(0); gSlot.Add(k);
                    }
                    else
                    {
                        gTotal[gw] = gTotal[gw] + 1;
                        string cand = gName[gw] + "、" + who[k];
                        if (cand.Length <= 22) gName[gw] = cand;
                        else gExtra[gw] = gExtra[gw] + 1;
                    }
                }
                Debug.Log("[预览] 16 人合并成 " + gProv.Count + " 行");

                for (int q = 0; q < gProv.Count; q++)
                {
                    int g = gProv[q];
                    float la = panel.provLats[g], lo = panel.provLons[g];
                    float u = (lo - panel.lonMin) / (panel.lonMax - panel.lonMin);
                    float v = (la - panel.latMin) / (panel.latMax - panel.latMin);
                    string whoTxt = gName[q];
                    if (gExtra[q] > 0) whoTxt = whoTxt + "等" + gTotal[q] + "人";
                    string cs = (gCity[q] >= 0 && panel.cityNames != null && gCity[q] < panel.cityNames.Length) ? panel.cityNames[gCity[q]] : "";
                    string txt = (cs == "" || panel.provShort[g] == cs)
                        ? panel.provShort[g] + " · " + whoTxt
                        : panel.provShort[g] + " " + cs + " · " + whoTxt;
                    float px2 = (0.5f - u) * panel.mapWidth;
                    float py2 = (v - 0.5f) * panel.mapHeight - used[g] * RowH;
                    used[g]++;
                    float hw = 0.024f * (float)txt.Length + 0.012f;
                    float limX = Mathf.Max(0f, panel.mapWidth * 0.5f - hw - 0.02f);
                    px2 = Mathf.Clamp(px2, -limX, limX);
                    py2 = Mathf.Clamp(py2, -limY, limY);
                    rSlot[pn] = gSlot[q]; rText[pn] = txt; rx[pn] = px2; ry[pn] = py2; rhw[pn] = hw;
                    pn++;
                }

                for (int r = 0; r < pn; r++)
                {
                    float limXr = Mathf.Max(0f, panel.mapWidth * 0.5f - rhw[r] - 0.02f);
                    float dxStep = Mathf.Max(0.03f, rhw[r] * 0.45f);
                    float bestScore = 999f, bx = rx[r], by = ry[r];
                    int bestHits = 999;
                    for (int a = 0; a <= 13; a++)
                    {
                        for (int sa = 0; sa < 2; sa++)
                        {
                            if (a == 0 && sa == 1) continue;
                            float cy = ry[r] + (sa == 0 ? a : -a) * RowH;
                            if (cy > limY || cy < -limY) continue;
                            for (int c = 0; c <= 4; c++)
                            {
                                for (int sc = 0; sc < 2; sc++)
                                {
                                    if (c == 0 && sc == 1) continue;
                                    float cx = Mathf.Clamp(rx[r] + (sc == 0 ? c : -c) * dxStep, -limXr, limXr);
                                    int hits = 0;
                                    for (int j = 0; j < r; j++)
                                        if (Mathf.Abs(cx - rx[j]) < rhw[r] + rhw[j] + 0.012f && Mathf.Abs(cy - ry[j]) < RowH * 0.98f) hits++;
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
                    rx[r] = bx; ry[r] = by;
                }
                int overlaps = 0;
                for (int qa = 0; qa < pn; qa++)
                    for (int qb = qa + 1; qb < pn; qb++)
                        if (Mathf.Abs(rx[qa] - rx[qb]) < rhw[qa] + rhw[qb] + 0.012f && Mathf.Abs(ry[qa] - ry[qb]) < RowH * 0.98f) overlaps++;
                Debug.Log("[预览] 摆放后仍重叠的行对=" + overlaps);
                for (int r = 0; r < pn; r++)
                {
                    var p = new Vector3(rx[r], ry[r], 0.012f);
                    var lb = panel.labels[rSlot[r]];
                    lb.rectTransform.anchoredPosition3D = p;
                    lb.transform.localPosition = p;
                    lb.text = rText[r];
                    lb.ForceMeshUpdate();
                    Debug.Log("[预览] 第" + (r + 1) + "行 \"" + lb.text + "\" 摆到 " + p);
                }
                for (int k = rows; k < panel.labels.Length; k++) if (panel.labels[k] != null) panel.labels[k].text = "";

                // 逐字体检：确认每个字在字体里都有字模（缺字会渲染成空隙）
                var body = panel.labels[0];
                var fb = body.font;
                if (fb != null)
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var c in body.text)
                        sb.Append(c).Append('=').Append(fb.HasCharacter(c) ? "有" : "缺").Append(' ');
                    Debug.Log("[预览] 逐字: " + sb);
                    Debug.Log("[预览] 字体页数=" + (fb.atlasTextures != null ? fb.atlasTextures.Length : 0)
                        + " 字符表=" + (fb.characterTable != null ? fb.characterTable.Count : 0)
                        + " 纹理=" + (fb.atlasTexture != null ? fb.atlasTexture.width + "x" + fb.atlasTexture.height : "无"));
                }
            }
            Debug.Log("[预览] 模拟定位：框选=" + (gi >= 0 ? panel.provNames[gi] : "?") + " 省序号=" + gi
                + " 锚点=" + (gi >= 0 && panel.provLats != null ? panel.provLons[gi] + "E " + panel.provLats[gi] + "N" : "无"));
        }
        foreach (var t in tmps)
        {
            t.ForceMeshUpdate();
            var mf = t.GetComponent<MeshFilter>();
            int vc = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.vertexCount : -1;
            Debug.Log("[预览] TMP \"" + t.gameObject.name + "\" text=" + (t.text != null ? t.text.Length.ToString() + "字" : "null")
                + " font=" + (t.font != null ? t.font.name : "null")
                + " mat=" + (t.fontSharedMaterial != null ? t.fontSharedMaterial.name + "/" + t.fontSharedMaterial.shader.name : "null")
                + " 顶点=" + vc
                + " 世界缩放=" + t.transform.lossyScale
                + " 颜色=" + t.color);
        }

        // 用整棵子树的包围盒自动取景，保证面板和按钮都完整入画
        var rs = root.GetComponentsInChildren<Renderer>(true);
        bool hasB = false;
        Bounds b = new Bounds(root.transform.position, Vector3.one);
        foreach (var r in rs)
        {
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
            {
                if (!hasB) { b = r.bounds; hasB = true; }
                else b.Encapsulate(r.bounds);
            }
        }
        Debug.Log("[预览] 面板包围盒 center=" + b.center + " size=" + b.size);

        var camGo = new GameObject("预览相机");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f);
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;

        float aspect = (float)outW / (float)outH;
        float halfV = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float needH = b.size.y * 1.25f;                 // 上下留 12.5% 余量
        float needW = b.size.x * 1.15f / aspect;        // 按宽高比折算
        float dist = Mathf.Max(needH, needW) * 0.5f / Mathf.Tan(halfV);
       
        Vector3 target = b.center;
        if (hideMapFace) { var ffr = root.transform.Find("面板/地图/地图面"); if (ffr != null) { var r5 = ffr.GetComponent<Renderer>(); if (r5 != null) r5.enabled = false; } }
        if (closeupDist > 0f) { dist = closeupDist; var t1 = root.transform.Find(closeupPath); if (t1 == null) t1 = root.transform.Find("面板/地图/位置文字1"); if (t1 != null) target = t1.position; }
        camGo.transform.position = target + root.transform.forward * dist;
        camGo.transform.LookAt(target);
        Debug.Log("[预览] 相机距离=" + dist + " 位置=" + camGo.transform.position);

        foreach (var t in tmps)
            Debug.Log("[预览] TMP世界包围 \"" + t.gameObject.name + "\" size=" + t.bounds.size + " center=" + t.bounds.center);

        int w = outW, h = outH;
        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        string[] suffixes = new string[] { outNameA, outNameB };

        for (int side = 0; side < 2; side++)
        {
            Vector3 look = (side == 0) ? root.transform.forward : -root.transform.forward;
            camGo.transform.position = target + look * dist;
            camGo.transform.LookAt(target);

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            string outPath = System.IO.Path.Combine(dir, suffixes[side]);
            System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[预览] 已输出 " + outPath + "（相机在面板" + (side == 0 ? "+Z" : "-Z") + "侧）");
        }
    }

    // 预览：中国地图 6 人 + 世界地图 3 个境外玩家（模拟开加速器出口在国外）
    public static void RenderWorldPreviewFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[预览] 找不到面板"); return; }
        var panel = root.GetComponentInChildren<RAS_LocationPanel>(true);
        var hlT = root.transform.Find("面板/地图/省份框选");
        var hl = hlT.GetComponent<Renderer>();

        // 含三个直辖市，专门看"北京 北京"这类重复有没有消掉
        string[] provs = { "甘肃省", "甘肃省", "北京市", "上海市", "重庆市", "广东省" };
        string[] citys = { "白银", "兰州", "北京", "上海", "重庆", "广州" };
        string[] who = { "张氏传人", "阿猫", "小明", "阿飞", "老王", "阿狗" };

        for (int k = 0; k < 16; k++)
        {
            int idx = -100;
            if (k < provs.Length)
            {
                int t2 = System.Array.IndexOf(panel.provNames, provs[k]);
                if (t2 >= 0) idx = t2;
            }
            hl.material.SetFloat("_Index" + k, (float)idx);
        }

        // 中国图那 6 行（与运行时同公式 + 同款避让）
        float limY = Mathf.Max(0f, panel.mapHeight * 0.5f - 0.06f);
        float RowH = 0.048f;
        var used = new int[panel.provNames.Length];
        int pn = 0;
        var rx = new float[who.Length];
        var ry = new float[who.Length];
        var rhw = new float[who.Length];
        var rtxt = new string[who.Length];
        for (int k = 0; k < who.Length; k++)
        {
            int g = System.Array.IndexOf(panel.provNames, provs[k]);
            if (g < 0) continue;
            float u = (panel.provLons[g] - panel.lonMin) / (panel.lonMax - panel.lonMin);
            float v = (panel.provLats[g] - panel.latMin) / (panel.latMax - panel.latMin);
            string txt = panel.provShort[g] == citys[k]
                ? panel.provShort[g] + " · " + who[k]
                : panel.provShort[g] + " " + citys[k] + " · " + who[k];
            float hw = 0.024f * (float)txt.Length + 0.012f;
            float limX = Mathf.Max(0f, panel.mapWidth * 0.5f - hw - 0.02f);
            rx[pn] = Mathf.Clamp((0.5f - u) * panel.mapWidth, -limX, limX);
            ry[pn] = Mathf.Clamp((v - 0.5f) * panel.mapHeight - used[g] * RowH, -limY, limY);
            rhw[pn] = hw;
            rtxt[pn] = txt;
            used[g]++;
            pn++;
        }
        for (int r = 0; r < pn; r++)
        {
            float limXr = Mathf.Max(0f, panel.mapWidth * 0.5f - rhw[r] - 0.02f);
            float dxStep = Mathf.Max(0.03f, rhw[r] * 0.45f);
            float best = 999f, bx = rx[r], by = ry[r];
            for (int a = 0; a <= 11; a++)
            {
                for (int sa = 0; sa < 2; sa++)
                {
                    if (a == 0 && sa == 1) continue;
                    float cy = ry[r] + (sa == 0 ? a : -a) * RowH;
                    if (cy > limY || cy < -limY) continue;
                    for (int c = 0; c <= 2; c++)
                    {
                        for (int sc = 0; sc < 2; sc++)
                        {
                            if (c == 0 && sc == 1) continue;
                            float cx = Mathf.Clamp(rx[r] + (sc == 0 ? c : -c) * dxStep, -limXr, limXr);
                            int hits = 0;
                            for (int j = 0; j < r; j++)
                                if (Mathf.Abs(cx - rx[j]) < rhw[r] + rhw[j] + 0.012f && Mathf.Abs(cy - ry[j]) < RowH * 0.98f) hits++;
                            float score = a + 0.6f * c;
                            if (hits == 0 && score < best) { best = score; bx = cx; by = cy; }
                        }
                    }
                }
            }
            rx[r] = bx; ry[r] = by;
        }
        for (int r = 0; r < pn; r++)
        {
            var lb = panel.labels[r];
            if (lb == null) continue;
            lb.text = rtxt[r];
            lb.rectTransform.anchoredPosition3D = new Vector3(rx[r], ry[r], 0.012f);
            lb.transform.localPosition = new Vector3(rx[r], ry[r], 0.012f);
            lb.ForceMeshUpdate();
        }
        for (int k = pn; k < panel.labels.Length; k++) if (panel.labels[k] != null) panel.labels[k].text = "";

        // 世界图压力测试：16 个境外人（日本/美国/新加坡各扎堆几人），验证满员也排得开
        string[] wcodes = { "JP", "JP", "JP", "JP", "US", "US", "US", "SG", "SG", "SG", "DE", "AU", "GB", "KR", "FR", "RU" };
        string[] wwho = { "加速器甲", "加速器乙", "加速器丙", "加速器丁", "海外A", "海外B", "海外C",
                          "东南亚A", "东南亚B", "东南亚C", "德国哥", "澳洲哥", "英国哥", "韩国哥", "法国哥", "俄国哥" };
        if (panel.worldLabels != null && panel.worldNames != null)
        {
            for (int k = 0; k < panel.worldLabels.Length; k++)
                if (panel.worldLabels[k] != null) panel.worldLabels[k].text = "";

            int wn = Mathf.Min(wcodes.Length, panel.worldLabels.Length);
            float RowHw = wn <= 8 ? 0.048f : (wn <= 12 ? 0.048f * 0.9167f : 0.048f * 0.9f);
            float limYw = Mathf.Max(0f, panel.worldMapHeight * 0.5f - RowHw * 0.7f);
            var usedC = new int[panel.worldNames.Length + 1];
            var wx = new float[wn];
            var wy = new float[wn];
            var whw = new float[wn];
            var wtxt = new string[wn];

            for (int k = 0; k < wn; k++)
            {
                int ci = -1;
                int widx = System.Array.IndexOf(RealityAnchorBuilder.WorldCodes, wcodes[k]);
                if (widx >= 0 && panel.worldNames != null && widx < panel.worldNames.Length) ci = widx;
                string txt = (ci >= 0 ? panel.worldNames[ci] : "境外") + " · " + wwho[k];
                // 前 4 个（加速器甲~丁）模拟 exitFlag>0：照运行时规则在名字后缀「（出口）」
                if (k < 4) txt = txt + "（出口）";
                float hw = 0.024f * (float)txt.Length + 0.012f;
                float limXw = Mathf.Max(0f, panel.worldMapWidth * 0.5f - hw - 0.02f);
                float px, py;
                if (ci >= 0)
                {
                    px = (0.5f - panel.worldU[ci]) * panel.worldMapWidth;
                    py = (0.5f - panel.worldV[ci]) * panel.worldMapHeight;
                    int dup = ci < usedC.Length ? usedC[ci] : 0;
                    if (ci < usedC.Length) usedC[ci] = dup + 1;
                    py -= dup * RowHw;
                }
                else { px = 0f; py = -limYw + k * RowHw; }
                wtxt[k] = txt;
                whw[k] = hw;
                wx[k] = Mathf.Clamp(px, -limXw, limXw);
                wy[k] = Mathf.Clamp(py, -limYw, limYw);
            }

            // 避让：同 RAS_LocationPanel.PlaceWorldRows
            for (int r = 0; r < wn; r++)
            {
                float limXr = Mathf.Max(0f, panel.worldMapWidth * 0.5f - whw[r] - 0.02f);
                float dxStep = whw[r] * 1.02f + 0.012f;
                float best = 999f;
                int bestHits = 999;
                float bx = wx[r], by = wy[r];
                for (int a = 0; a <= 13; a++)
                {
                    for (int sa = 0; sa < 2; sa++)
                    {
                        if (a == 0 && sa == 1) continue;
                        float cy = wy[r] + (sa == 0 ? a : -a) * RowHw;
                        if (cy > limYw || cy < -limYw) continue;
                        for (int c = 0; c <= 6; c++)
                        {
                            for (int sc = 0; sc < 2; sc++)
                            {
                                if (c == 0 && sc == 1) continue;
                                float cx = Mathf.Clamp(wx[r] + (sc == 0 ? c : -c) * dxStep, -limXr, limXr);
                                int hits = 0;
                                for (int j = 0; j < r; j++)
                                    if (Mathf.Abs(cx - wx[j]) < whw[r] + whw[j] + 0.01f
                                        && Mathf.Abs(cy - wy[j]) < RowHw) hits++;
                                float score = a + 0.35f * c;
                                if (hits == 0) { if (score < best) { best = score; bx = cx; by = cy; } }
                                else if (best >= 999f && (hits < bestHits || (hits == bestHits && score < best)))
                                { bestHits = hits; bx = cx; by = cy; }
                            }
                        }
                    }
                }
                wx[r] = bx;
                wy[r] = by;
            }

            int wbad = 0, whit = 0;
            for (int r = 0; r < wn; r++)
            {
                if (Mathf.Abs(wx[r]) + whw[r] > panel.worldMapWidth * 0.5f + 0.001f) wbad++;
                if (wy[r] > limYw + 0.001f || wy[r] < -limYw - 0.001f) wbad++;
                for (int j = 0; j < r; j++)
                    if (Mathf.Abs(wx[r] - wx[j]) < whw[r] + whw[j] + 0.01f
                        && Mathf.Abs(wy[r] - wy[j]) < RowHw) whit++;
            }
            Debug.Log("[预览] 世界图 " + wn + " 行 行距=" + RowHw + " 越界=" + wbad + " 重叠对=" + whit);

            for (int k = 0; k < wn; k++)
            {
                var lb = panel.worldLabels[k];
                if (lb == null) continue;
                lb.text = wtxt[k];
                lb.ForceMeshUpdate();
                lb.rectTransform.anchoredPosition3D = new Vector3(wx[k], wy[k], 0.012f);
                lb.transform.localPosition = new Vector3(wx[k], wy[k], 0.012f);
                if (k < 4) Debug.Log("[预览] 世界图 " + wtxt[k] + " 摆到 (" + wx[k] + "," + wy[k] + ")");
            }
        }

        foreach (var t in root.GetComponentsInChildren<TMPro.TextMeshPro>(true)) t.ForceMeshUpdate();

        var rs = root.GetComponentsInChildren<Renderer>(true);
        bool hasB = false;
        Bounds b = new Bounds(root.transform.position, Vector3.one);
        foreach (var r in rs)
        {
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
            {
                if (!hasB) { b = r.bounds; hasB = true; }
                else b.Encapsulate(r.bounds);
            }
        }
        Debug.Log("[预览] 包围盒 center=" + b.center + " size=" + b.size);

        var camGo = new GameObject("预览相机");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f);
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;

        float aspect = (float)outW / (float)outH;
        float halfV = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float needH = b.size.y * 1.25f;
        float needW = b.size.x * 1.15f / aspect;
        float dist = Mathf.Max(needH, needW) * 0.5f / Mathf.Tan(halfV);
        Vector3 target = b.center;
        camGo.transform.position = target + root.transform.forward * dist;
        camGo.transform.LookAt(target);

        int w = outW, h = outH;
        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        string[] suffixes = new string[] { "preview_world.png", "preview_world_back.png" };
        for (int side = 0; side < 2; side++)
        {
            Vector3 look = (side == 0) ? root.transform.forward : -root.transform.forward;
            camGo.transform.position = target + look * dist;
            camGo.transform.LookAt(target);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            string outPath = System.IO.Path.Combine(dir, suffixes[side]);
            System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[预览] 已输出 " + outPath);
        }
    }

    // 只渲染世界图那一块：正交相机正对，用来精确核对"文字有没有落在该国国土上"
    public static void RenderWorldOnlyFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[预览] 找不到面板"); return; }
        var panel = root.GetComponentInChildren<RAS_LocationPanel>(true);
        var wg = root.transform.Find("面板/世界地图");
        if (wg == null) { Debug.LogError("[预览] 找不到 面板/世界地图"); return; }

        // 只标 8 个关键国家（label 只有 8 个），专门核对点位
        for (int k = 0; k < panel.worldLabels.Length; k++)
            if (panel.worldLabels[k] != null) panel.worldLabels[k].text = "";
        string[] keyCodes = new string[] { "JP", "KR", "US", "GB", "DE", "AU", "SG", "RU" };
        for (int k = 0; k < keyCodes.Length && k < panel.worldLabels.Length; k++)
        {
            int ci = System.Array.IndexOf(RealityAnchorBuilder.WorldCodes, keyCodes[k]);
            if (ci < 0) continue;
            float px = (0.5f - panel.worldU[ci]) * panel.worldMapWidth;
            float py = (0.5f - panel.worldV[ci]) * panel.worldMapHeight;
            var lb = panel.worldLabels[k];
            lb.text = keyCodes[k];
            lb.fontSize = 90;
            lb.rectTransform.anchoredPosition3D = new Vector3(px, py, 0.012f);
            lb.transform.localPosition = new Vector3(px, py, 0.012f);
            lb.ForceMeshUpdate();
            Debug.Log("[世界图] " + keyCodes[k] + " u=" + panel.worldU[ci] + " v=" + panel.worldV[ci] + " → " + px + "," + py);
        }

        var faceT = wg.Find("世界图面");
        var rend = faceT.GetComponent<Renderer>();
        Bounds b = rend.bounds;
        var camGo = new GameObject("世界图相机");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = b.size.y * 0.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.15f, 0.15f);
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 20f;
        camGo.transform.position = b.center + root.transform.forward * 0.5f;
        camGo.transform.rotation = Quaternion.LookRotation(-root.transform.forward, root.transform.up);

        int w = 1600, h = Mathf.RoundToInt(1600 * b.size.y / b.size.x);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "world_only.png"), tex.EncodeToPNG());
        Debug.Log("[世界图] 已输出 world_only.png " + w + "x" + h + " 图面世界尺寸=" + b.size);
    }

    // 探针：把一个字摆在三个已知局部坐标，确认"局部 +X"在屏幕上到底是左还是右
    public static void ProbeTextFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        var body = root.GetComponentInChildren<TMPro.TextMeshPro>(true);
        var mapFace = root.transform.Find("面板/地图/地图面");
        var hlT = root.transform.Find("面板/地图/省份框选");

        var camGo = new GameObject("预览相机");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f);
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        Bounds b = mapFace.GetComponent<Renderer>().bounds;
        float dist = (b.size.y * 1.25f) * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        camGo.transform.position = b.center + root.transform.forward * dist;
        camGo.transform.LookAt(b.center);

        body.text = "中";
        body.ForceMeshUpdate();
        Debug.Log("[探针] 相机 pos=" + camGo.transform.position + " 面板中心=" + b.center
            + " 文字localScale=" + body.transform.localScale.ToString("R") + " 文字尺寸=" + body.rectTransform.sizeDelta
            + " 字号=" + body.fontSize + " 对齐=" + body.alignment);

        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        float[] xs = new float[] { -1.0f, 0f, 1.0f };
        for (int k = 0; k < xs.Length; k++)
        {
            var p = new Vector3(xs[k], 0f, 0.03f);
            body.rectTransform.anchoredPosition3D = p;
            body.transform.localPosition = p;
            body.ForceMeshUpdate();
            Debug.Log("[探针] 摆到局部 x=" + xs[k] + " 实际 localPos=" + body.transform.localPosition);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "preview_probe_" + k + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
        }
    }
    // 命令行渲染若干省份的框选效果，确认 _Index 换省份时框线真的跟着换
    public static void RenderPreviewProvincesFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[预览] 找不到面板"); return; }
        var panel = root.GetComponentInChildren<RAS_LocationPanel>(true);
        var hlT = root.transform.Find("面板/地图/省份框选");
        var body = root.GetComponentInChildren<TMPro.TextMeshPro>(true);
        if (panel == null || hlT == null || body == null) { Debug.LogError("[预览] 缺组件"); return; }

        var hl = hlT.GetComponent<Renderer>();
        foreach (var n in new string[] { "面板", "地图", "地图面", "省份框选", "位置文字1" })
        {
            var t = root.transform.Find("面板/" + n);
            if (t == null) t = root.transform.Find("面板/地图/" + n);
            if (t == null) { Debug.Log("[预览] 结构 " + n + " = 缺失"); continue; }
            var rend = t.GetComponent<Renderer>();
            Debug.Log("[预览] 结构 " + n + " parent=" + (t.parent != null ? t.parent.name : "-")
                + " localPos=" + t.localPosition + " localEuler=" + t.localEulerAngles
                + " lossyScale=" + t.lossyScale
                + (rend != null ? " worldBounds=" + rend.bounds.center + "/" + rend.bounds.size : ""));
        }
        string[] targets = new string[] { "广东省", "黑龙江省", "新疆维吾尔自治区", "上海市", "台湾省" };

        var camGo = new GameObject("预览相机");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f);
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;

        var rs = root.GetComponentsInChildren<Renderer>(true);
        bool hasB = false;
        Bounds b = new Bounds(root.transform.position, Vector3.one);
        foreach (var r in rs)
        {
            if (r is MeshRenderer)
            {
                if (!hasB) { b = r.bounds; hasB = true; }
                else b.Encapsulate(r.bounds);
            }
        }
        float dist = Mathf.Max(b.size.y * 1.25f, b.size.x * 1.15f / (1280f / 720f)) * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        camGo.transform.position = b.center + root.transform.forward * dist;
        camGo.transform.LookAt(b.center);

        string dir = System.IO.Directory.GetParent(Application.dataPath).FullName;
        for (int k = 0; k < targets.Length; k++)
        {
            int gi = System.Array.IndexOf(panel.provNames, targets[k]);
            if (gi < 0) { Debug.LogWarning("[预览] 找不到 " + targets[k]); continue; }
            hl.material.SetFloat("_Index0", (float)gi);

            string city = "";
            for (int i = 0; i < panel.cityProvIdx.Length; i++)
            {
                if (panel.cityProvIdx[i] == gi) { city = panel.cityNames[i]; break; }
            }
            string label = panel.provShort[gi] + (city != "" ? " " + city : "") + " · 张氏传人";
            body.text = label;

            float la = panel.provLats[gi], lo = panel.provLons[gi];
            float u = (lo - panel.lonMin) / (panel.lonMax - panel.lonMin);
            float v = (la - panel.latMin) / (panel.latMax - panel.latMin);
            var p = new Vector3((0.5f - u) * panel.mapWidth, (v - 0.5f) * panel.mapHeight, 0.012f);
            body.rectTransform.anchoredPosition3D = p;
            body.transform.localPosition = p;
            body.ForceMeshUpdate();

            Debug.Log("[预览]   校验: 锚点 lon=" + lo + " lat=" + la + " → p=" + p
                + " | body.name=" + body.name + " body.localPos=" + body.transform.localPosition
                + " body.worldPos=" + body.transform.position + " bounds.center=" + body.bounds.center
                + " | TMP 总数=" + root.GetComponentsInChildren<TMPro.TextMeshPro>(true).Length);
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;

            string outPath = System.IO.Path.Combine(dir, "preview_prov_" + k + ".png");
            System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("[预览] " + targets[k] + " 序号=" + gi + " 文案=\"" + label + "\" → " + outPath);
        }
    }

    public static void RunFromBatch()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var roots = scene.GetRootGameObjects();
        int tris = 0, verts = 0, renderers = 0, meshColliders = 0, boxColliders = 0;
        int lights = 0, lightsRealtime = 0, lightsMixed = 0, lightsBaked = 0;
        int audioSources = 0, mirrors = 0, pickups = 0, udons = 0, missingScripts = 0;
        int interactables = 0, canvasCount = 0, particles = 0, animators = 0;
        int gameObjects = 0;

        var mats = new HashSet<Material>();
        var texs = new HashSet<Texture>();
        var shaders = new HashSet<Shader>();
        var bigMeshes = new List<string>();
        var bounds = new Bounds();
        bool boundsInit = false;

        long texPixels = 0;

        foreach (var root in roots)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                gameObjects++;
                var comps = t.GetComponents<Component>();
                for (int i = 0; i < comps.Length; i++)
                    if (comps[i] == null) missingScripts++;

                string tn = t.GetType().Name;
                if (t.GetComponent("VRCMirror") != null) mirrors++;
                if (t.GetComponent("VRCSceneDescriptor") != null || t.GetComponent("VRC_SceneDescriptor") != null)
                    Debug.Log("[审计] 找到世界描述符在: " + t.name);
                if (t.GetComponent("VRCPickup") != null) pickups++;
                if (t.GetComponent("VRCInteractable") != null || t.GetComponent("VRC_Interactable") != null) interactables++;
                if (t.GetComponent("UdonBehaviour") != null) udons++;
            }

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<Renderer>();
                if (mr == null || !mr.enabled) continue;
                renderers++;
                var mesh = mf.sharedMesh;
                if (mesh != null)
                {
                    verts += mesh.vertexCount;
                    int tr = 0;
                    for (int s = 0; s < mesh.subMeshCount; s++) tr += (int)mesh.GetIndexCount(s) / 3;
                    tris += tr;
                    if (tr > 3000) bigMeshes.Add(mesh.name + " (" + tr + " tri) on " + mf.name);
                }
                foreach (var mat in mr.sharedMaterials)
                {
                    if (mat == null) continue;
                    if (mats.Add(mat) && mat.shader != null)
                    {
                        shaders.Add(mat.shader);
                        foreach (var pn in mat.GetTexturePropertyNames())
                        {
                            var tex = mat.GetTexture(pn);
                            if (tex != null && texs.Add(tex))
                                texPixels += (long)tex.width * tex.height;
                        }
                    }
                }
                if (!boundsInit) { bounds = mr.bounds; boundsInit = true; }
                else bounds.Encapsulate(mr.bounds);
            }

            foreach (var sk in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                renderers++;
                var mesh = sk.sharedMesh;
                if (mesh != null) { verts += mesh.vertexCount; tris += mesh.triangles.Length / 3; }
            }

            foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true)) meshColliders++;
            foreach (var bc in root.GetComponentsInChildren<BoxCollider>(true)) boxColliders++;

            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                lights++;
                if (l.lightmapBakeType == LightmapBakeType.Realtime) lightsRealtime++;
                else if (l.lightmapBakeType == LightmapBakeType.Mixed) lightsMixed++;
                else lightsBaked++;
            }

            audioSources += root.GetComponentsInChildren<AudioSource>(true).Length;
            canvasCount += root.GetComponentsInChildren<Canvas>(true).Length;
            particles += root.GetComponentsInChildren<ParticleSystem>(true).Length;
            animators += root.GetComponentsInChildren<Animator>(true).Length;
        }

        Debug.Log("[审计] 物体数=" + gameObjects + " 渲染器=" + renderers + " 三角面=" + tris + " 顶点=" + verts);
        Debug.Log("[审计] 材质=" + mats.Count + " 纹理=" + texs.Count + " 着色器=" + shaders.Count
            + " 纹理像素总量=" + (texPixels / 1000000f).ToString("F1") + " MPix");
        foreach (var s in shaders) Debug.Log("[审计] 着色器: " + s.name);
        Debug.Log("[审计] 灯光=" + lights + " (实时=" + lightsRealtime + " 混合=" + lightsMixed + " 烘焙=" + lightsBaked + ")");
        Debug.Log("[审计] 音频源=" + audioSources + " 镜子=" + mirrors + " 拾取物=" + pickups
            + " 交互物=" + interactables + " UdonBehaviour=" + udons);
        Debug.Log("[审计] 缺失脚本槽=" + missingScripts + " MeshCollider=" + meshColliders + " BoxCollider=" + boxColliders
            + " Canvas=" + canvasCount + " 粒子=" + particles + " Animator=" + animators);

        if (boundsInit)
            Debug.Log("[审计] 场景包围盒 中心=" + bounds.center + " 尺寸=" + bounds.size);

        // 灯光烘焙数据
        var lightingData = AssetDatabase.LoadAssetAtPath<Object>("Assets/Scenes/VRCDefaultWorldScene/LightingData.asset");
        Debug.Log("[审计] 烘焙光照数据(LightingData.asset)=" + (lightingData != null ? "存在" : "不存在"));

        // 遮挡剔除数据
        string occPath = "Assets/Scenes/VRCDefaultWorldScene/OcclusionCullingData.asset";
        Debug.Log("[审计] 遮挡剔除数据=" + (AssetDatabase.LoadAssetAtPath<Object>(occPath) != null ? "已烘焙" : "未烘焙"));

        // 世界描述符关键字段
        foreach (var root in roots)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) continue;
                    string n = c.GetType().Name;
                    if (n.Contains("SceneDescriptor"))
                    {
                        var so = new SerializedObject(c);
                        var it = so.GetIterator();
                        var sb = new StringBuilder();
                        while (it.NextVisible(true))
                        {
                            if (it.propertyType == SerializedPropertyType.ObjectReference)
                                sb.Append(it.name).Append('=').Append(it.objectReferenceValue != null ? it.objectReferenceValue.name : "null").Append("; ");
                            else if (it.propertyType == SerializedPropertyType.ArraySize || it.propertyType == SerializedPropertyType.Integer
                                || it.propertyType == SerializedPropertyType.Float || it.propertyType == SerializedPropertyType.Boolean)
                                sb.Append(it.name).Append('=').Append(it.propertyType == SerializedPropertyType.ArraySize ? it.arraySize.ToString()
                                    : it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString("F2")
                                    : it.propertyType == SerializedPropertyType.Boolean ? it.boolValue.ToString()
                                    : it.intValue.ToString()).Append("; ");
                        }
                        Debug.Log("[审计] 世界描述符字段: " + sb);
                    }
                }
            }
        }

        // 出生点数量
        int spawnCount = 0;
        foreach (var root in roots)
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLower().Contains("spawn")) spawnCount++;

        // 大网格
        bigMeshes.Sort();
        int shown = 0;
        foreach (var s in bigMeshes)
        {
            if (shown++ >= 10) break;
            Debug.Log("[审计] 大网格: " + s);
        }

        // 纹理列表（按分辨率）
        var texList = new List<Texture>(texs);
        texList.Sort((a, b) => (b.width * b.height).CompareTo(a.width * a.height));
        for (int i = 0; i < texList.Count && i < 10; i++)
            Debug.Log("[审计] 大纹理: " + texList[i].name + " " + texList[i].width + "x" + texList[i].height);

        // Udon 程序引用检查
        int brokenUdon = 0;
        foreach (var root in roots)
            foreach (var ub in root.GetComponentsInChildren<VRC.Udon.UdonBehaviour>(true))
                if (ub.programSource == null) brokenUdon++;
        Debug.Log("[审计] 未绑定程序的 UdonBehaviour=" + brokenUdon);

        Debug.Log("[审计] 结束");
    }
}
