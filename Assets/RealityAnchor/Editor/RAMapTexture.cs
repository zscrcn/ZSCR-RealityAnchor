using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

// 把中国边界 + 省级行政区界线光栅化成透明底 PNG，另有第二张"省份编号图"给高亮用
// 数据：MapData\china_polys.txt（国界，单个 MultiPolygon 的所有环）
//       MapData\china_prov.txt（行首 adcode|省名|，后面是环的点）
//
// 样式走常见政区图：浅色陆地 + 细灰省界 + 深色国界，海面留透明（露底板）。
// 南海诸岛不从版图里省掉，但也不占主图那一大片空海，按制图惯例缩到右下角附图里。
public static class RAMapTexture
{
    private const string OutDir = "Assets/RealityAnchor/Textures";
    private const string OutPath = "Assets/RealityAnchor/Textures/RA_ChinaMap.png";
    private const string ProvOutPath = "Assets/RealityAnchor/Textures/RA_ChinaProv.png";
    private const string DistOutPath = "Assets/RealityAnchor/Textures/RA_ChinaDist.png";
    // 贴图实际由 tools/render_official_cn.py 用官方标准地图矢量数据生成（4096x2920）。
    // 这里只保留尺寸常量给面板/材质用；重新跑本类的 RunFromBatch 会用旧的等经纬近似图覆盖官方图，别跑。
    public const float DistScale = 4f;   // 距离场编码：R/255 * 255 / DistScale = 多少 texel（4096 版 = 2048 版的一半）

    // 主图经纬度范围（不含南海那一段，范围以下的岛在附图里）
    public const double LonMin = 73.502355, LonMax = 135.095670;
    public const double LatMin = 17.600000, LatMax = 53.563269;
    private const double CosLat = 0.819152; // cos(35°)，压缩经度方向，避免中国被拉宽

    public const int OutW = 4096;   // 输出贴图宽（= 2048x1460 的 2 倍，细节更清楚）
    public const int OutH = 2920;   // 输出贴图高（比例不变）
    private const int SS = 2;       // 超采样倍数（内部 4096x2920，降采样到输出尺寸）
    private const int NatBorderR = 5;
    private const int ProvBorderR = 2;
    private const float EdgePad = 0.985f;

    // 南海诸岛附图：自带一套经纬度范围和内部栅格位置（放在右下角空海里）
    private const double InLonMin = 105.0, InLonMax = 124.5, InLatMin = 3.0, InLatMax = 21.0;
    private const int InX0 = 3408, InY0 = 48, InX1 = 4048, InY1 = 848;

    private static readonly Color LandA = new Color(0.914f, 0.933f, 0.953f, 1f); // 附图/未定省的陆地
    private static readonly Color ProvLine = new Color(0.478f, 0.545f, 0.627f, 1f); // 7A8BA0
    private static readonly Color NatLine = new Color(0.129f, 0.169f, 0.212f, 1f); // 212B36
    private static readonly Color32 InsetBg = new Color32(252, 253, 255, 232);     // 附图浅底
    private static readonly Color32 InsetLine = new Color32(120, 133, 150, 255);   // 附图细边框

    // 省级行政区填色：常见政区图那套浅粉、浅绿、米黄、浅紫……按省份顺序循环取用
    private static readonly Color[] ProvFill = new Color[]
    {
        new Color(0.969f, 0.788f, 0.871f, 1f), // 浅粉
        new Color(0.804f, 0.937f, 0.776f, 1f), // 浅绿
        new Color(0.984f, 0.961f, 0.769f, 1f), // 米黄
        new Color(0.890f, 0.824f, 0.961f, 1f), // 浅紫
        new Color(0.788f, 0.863f, 0.937f, 1f), // 浅蓝
        new Color(0.906f, 0.969f, 0.784f, 1f), // 黄绿
        new Color(0.984f, 0.867f, 0.722f, 1f), // 浅橙
        new Color(0.788f, 0.937f, 0.890f, 1f), // 浅青
        new Color(0.980f, 0.843f, 0.843f, 1f), // 浅玫瑰
        new Color(0.835f, 0.949f, 0.969f, 1f), // 浅天蓝
    };

    public class ProvGroup
    {
        public string code;
        public string name;
        public List<List<Vector2>> rings = new List<List<Vector2>>();
    }

    public static void RunFromBatch()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;

        var country = LoadRings(Path.Combine(root, "MapData", "china_polys.txt"));
        if (country.Count == 0) { Debug.LogError("[MAP] 国界数据为空"); return; }
        Debug.Log("[MAP] 国界环=" + country.Count + " 点=" + TotalPoints(country));

        var provs = LoadProvinces(Path.Combine(root, "MapData", "china_prov.txt"));
        Debug.Log("[MAP] 省份数=" + provs.Count + " 首个=" + (provs.Count > 0 ? provs[0].name : ""));

        int W = OutW * SS, H = OutH * SS;

        // ---------- 1) 陆地：主图 + 右下角南海诸岛附图 ----------
        var fill = new bool[W * H];
        FillRegion(country, fill, W, H, LonMin, LonMax, LatMin, LatMax, 0, 0, W, H);
        FillRegion(country, fill, W, H, InLonMin, InLonMax, InLatMin, InLatMax, InX0, InY0, InX1, InY1);
        Debug.Log("[MAP] 主图+" + (InX1 - InX0) + "x" + (InY1 - InY0) + " 附图 栅格=" + W + "x" + H);

        // ---------- 2) 国界：填充区外轮廓 + 加粗 ----------
        var edge = new bool[W * H];
        for (int y = 1; y < H - 1; y++)
        {
            int r = y * W;
            for (int x = 1; x < W - 1; x++)
            {
                if (!fill[r + x]) continue;
                if (!fill[r + x - 1] || !fill[r + x + 1] || !fill[r + x - W] || !fill[r + x + W])
                    edge[r + x] = true;
            }
        }
        var nat = Dilate(edge, W, H, NatBorderR);

        // ---------- 3) 省界：每个像素标上所属省份，再取相邻不同省的像素 ----------
        var labels = new int[W * H];
        for (int i = 0; i < labels.Length; i++) labels[i] = -1;
        var one = new bool[W * H];
        int tag = 0;
        for (int gi = 0; gi < provs.Count; gi++)
        {
            Array.Clear(one, 0, one.Length);
            FillRegion(provs[gi].rings, one, W, H, LonMin, LonMax, LatMin, LatMax, 0, 0, W, H);
            int t = tag++;
            for (int y = 0; y < H; y++)
            {
                int r = y * W;
                for (int x = 0; x < W; x++)
                {
                    if (!one[r + x]) continue;
                    if (x >= InX0 && x < InX1 && y >= InY0 && y < InY1) continue; // 附图区域不参与省界
                    labels[r + x] = t;
                }
            }
        }

        var provMask = new bool[W * H];
        int borderPx = 0;
        for (int y = 1; y < H - 1; y++)
        {
            int r = y * W;
            for (int x = 1; x < W - 1; x++)
            {
                int i = r + x;
                int L = labels[i];
                if (L < 0 || !fill[i]) continue;
                int R = labels[i + 1];
                int U = labels[i - W];
                if (R >= 0 && R != L && fill[i + 1]) { provMask[i] = true; borderPx++; }
                else if (U >= 0 && U != L && fill[i - W]) { provMask[i] = true; borderPx++; }
            }
        }
        provMask = Dilate(provMask, W, H, ProvBorderR);
        Debug.Log("[MAP] 省界像素=" + borderPx + " 省数=" + tag);

        // ---- 3.5) 每个省的"标注锚点"：像素重心；重心落在省外时，退回到自己像素里离重心最近的那个 ----
        var anchors = ComputeAnchors(labels, W, H, tag);
        var sbA = new System.Text.StringBuilder();
        for (int i = 0; i < provs.Count; i++)
        {
            double lon = LonMin + (anchors[i].x + 0.5) / W * (LonMax - LonMin);
            double lat = LatMin + (anchors[i].y + 0.5) / H * (LatMax - LatMin);
            sbA.Append(provs[i].code).Append('|').Append(provs[i].name).Append('|')
               .Append(lon.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
               .Append(lat.ToString("F6", CultureInfo.InvariantCulture)).Append('\n');
        }
        Directory.CreateDirectory(Path.Combine(root, "MapData"));
        File.WriteAllText(Path.Combine(root, "MapData", "prov_anchors.txt"), sbA.ToString(), new System.Text.UTF8Encoding(false));
        Debug.Log("[MAP] 省级标注锚点已写入 MapData\\prov_anchors.txt（" + provs.Count + " 条）");

        // ---------- 4) 合成地图 + 省份编号图 ----------
        var tex = new Texture2D(OutW, OutH, TextureFormat.RGBA32, false, false);
        var px = new Color32[OutW * OutH];
        var provPx = new Color32[OutW * OutH];
        var noProv = new byte[OutW * OutH];
        var labOut = new byte[OutW * OutH];
        float n = SS * SS;
        int landCount = 0;
        var col = new Color();
        for (int y = 0; y < OutH; y++)
        {
            for (int x = 0; x < OutW; x++)
            {
                float land = 0, natC = 0, provC = 0;
                for (int sy = 0; sy < SS; sy++)
                {
                    int rowOff = (y * SS + sy) * W + x * SS;
                    for (int sx = 0; sx < SS; sx++)
                    {
                        int idx = rowOff + sx;
                        if (fill[idx]) land++;
                        if (nat[idx]) natC++;
                        if (provMask[idx]) provC++;
                    }
                }
                // 省份编号图：R = 序号+1（0 = 不属于任何省），供框选着色器比对
                // 取值改成"超采样的众数"，边界不再只取角落那一个子像素，避免编号边缘出锯齿
                int lab = MajorityLabel(labels, W, x, y);
                labOut[y * OutW + x] = (byte)(lab < 0 ? 0 : lab + 1);

                // 南海诸岛附图：做成一角浅底小方框（制图惯例），不是直接撒在深色底上
                int ix = x * SS, iy = y * SS;
                bool inInset = ix >= InX0 && ix < InX1 && iy >= InY0 && iy < InY1;
                if (inInset)
                {
                    bool frame = ix <= InX0 + 3 || ix >= InX1 - 4 || iy <= InY0 + 3 || iy >= InY1 - 4;
                    if (frame) { px[y * OutW + x] = InsetLine; continue; }
                    if (land <= 0 && natC <= 0) { px[y * OutW + x] = InsetBg; continue; }
                }

                if (land <= 0 && natC <= 0) { px[y * OutW + x] = new Color32(0, 0, 0, 0); continue; }
                if (land > 0) landCount++;

                // 记下"在陆地上、但不属于任何省"的像素：省界缝就出在这里
                if (lab < 0 && !inInset) noProv[y * OutW + x] = 1;

                // 每个省一种浅色（相邻省基本不同），附图和不属于任何省的陆地用底色
                col = lab >= 0 ? ProvFill[lab % ProvFill.Length] : LandA;
                if (provC > 0f) col = Color.Lerp(col, ProvLine, Mathf.Clamp01(provC / n * 1.55f));
                if (natC > 0f) col = Color.Lerp(col, NatLine, Mathf.Clamp01(natC / n * 1.30f));

                float a = Mathf.Clamp01(Mathf.Max(land, natC) / n);
                px[y * OutW + x] = new Color32((byte)(col.r * 255f), (byte)(col.g * 255f), (byte)(col.b * 255f), (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();

        // ---- 4.5) 编号图去毛刺 + 省份边界距离场 ----
        // 编号图直接按像素投票会留下一格一格的台阶和小尖角，描成粗线后全是"毛刺"。
        // 先用 3x3 中值滤两遍把台阶抹平，再由"相邻编号不同"求出边界，算一张边界距离场。
        // 描边改成看距离场（本身连续、可双线性插值），线就顺了，不会跟着像素台阶抖。
        SmoothLabels(labOut, OutW, OutH, 2);
        // 关键修补：省界上的缝
        // 各省多边形按 EdgePad 缩过一点，相邻省之间会留出一两个像素的"无主"空隙（编号 0）。
        // 这些空隙既不满足"本省"，也不一定填得到"对面省"，框线就会在这条缝上断成一串浅色点子。
        // 这里把空隙并给周围出现最多的那个省，省界变成真正的共用边，框线才能连续。
        {
            int[] ox = new int[] { -1, 0, 1, -1, 1, -1, 0, 1 };
            int[] oy = new int[] { -1, -1, -1, 0, 0, 1, 1, 1 };
            int filled = 0;
            for (int pass = 0; pass < 4; pass++)
            {
                var copy = (byte[])labOut.Clone();
                for (int y = 1; y < OutH - 1; y++)
                {
                    for (int x = 1; x < OutW - 1; x++)
                    {
                        int i = y * OutW + x;
                        if (copy[i] != 0) continue;
                        int best = 0, bestCnt = 0;
                        for (int k = 0; k < 8; k++)
                        {
                            byte v = copy[(y + oy[k]) * OutW + (x + ox[k])];
                            if (v == 0) continue;
                            int cnt = 0;
                            for (int m = 0; m < 8; m++) if (copy[(y + oy[m]) * OutW + (x + ox[m])] == v) cnt++;
                            if (cnt > bestCnt) { bestCnt = cnt; best = v; }
                        }
                        if (best != 0 && bestCnt >= 2) { labOut[i] = (byte)best; filled++; }
                    }
                }
            }
            Debug.Log("[MAP] 省界缝隙补齐像素=" + filled);
        }
        // 省界上那一两格原本"谁都不属于"，画出来是一条浅色缝；两省的框线在缝两边各画一条，看着就是"两条黑边中间空一段"。
        // 上面已经把缝并给了相邻省，这里把颜色一并改过去（只改原本是浅底色的，别把省界描线擦掉）。
        {
            int seamFixed = 0;
            for (int i = 0; i < px.Length; i++)
            {
                if (noProv[i] == 0 || labOut[i] == 0) continue;
                Color32 c = px[i];
                if (c.a == 0) continue;
                int la = Mathf.RoundToInt(LandA.r * 255f), lb2 = Mathf.RoundToInt(LandA.g * 255f), lc = Mathf.RoundToInt(LandA.b * 255f);
                int dr = c.r - la, dg = c.g - lb2, db = c.b - lc;
                if (dr * dr + dg * dg + db * db > 1600) continue;
                Color32 cc = ProvFill[(labOut[i] - 1) % ProvFill.Length];
                px[i] = new Color32((byte)(cc.r * 255f), (byte)(cc.g * 255f), (byte)(cc.b * 255f), c.a);
                seamFixed++;
            }
            tex.SetPixels32(px);
            tex.Apply();
            Debug.Log("[MAP] 省界浅色缝已并色像素=" + seamFixed);
        }

        for (int i = 0; i < labOut.Length; i++) provPx[i] = new Color32(labOut[i], 0, 0, 255);

        var boundary = new bool[OutW * OutH];
        int bCnt = 0;
        for (int y = 0; y < OutH; y++)
        {
            for (int x = 0; x < OutW; x++)
            {
                int i = y * OutW + x;
                byte L = labOut[i];
                bool diff = false;
                if (x + 1 < OutW && labOut[i + 1] != L) diff = true;
                if (y + 1 < OutH && labOut[i + OutW] != L) diff = true;
                if (diff && (L != 0 || (x + 1 < OutW && labOut[i + 1] != 0) || (y + 1 < OutH && labOut[i + OutW] != 0)))
                {
                    boundary[i] = true;
                    bCnt++;
                }
            }
        }
        var dist = Chamfer(boundary, OutW, OutH);

        // 边界"对面"是哪个省：框线要以省界为中心、往两边各画一半，
        // 两个相邻的选中省才会连成一条线、中间不留灰缝。
        // 只靠着色器采样编号图在斜边上会漏采（线变成一串小疙瘩），所以在烘焙时算好一张图：
        // 每个像素在 8 texel 内记下隔一道界的另一侧是哪个省编号（对面是海 / 没省就记 0）。
        var other = new byte[OutW * OutH];
        {
            // 原来的做法是"贴着不同编号的格子当种子、再向外扩散 8 格"，先到先得。
            // 两省省界挨得近（甘肃/新疆/内蒙那一带）时，扩散波会互相插队，
            // 于是紧贴甘肃的几格被记成了别省 → 框线在那一段露出一条浅缝。
            // 改成：每个靠界的格子自己由近到远找"第一个编号跟我不一样的格子"，取它的编号。
            // 距离最近的那个不同省，就是"隔一道界、对面那个省"，定义上没有歧义。
            const int MaxR = 10;
            int done = 0;
            for (int y = 0; y < OutH; y++)
            {
                for (int x = 0; x < OutW; x++)
                {
                    int i = y * OutW + x;
                    if (dist[i] > MaxR) continue;
                    byte L = labOut[i];
                    if (L == 0) continue;
                    byte best = 0;
                    for (int r = 1; r <= MaxR && best == 0; r++)
                    {
                        for (int dx = -r; dx <= r && best == 0; dx++)
                        {
                            int yy = y - r;
                            if (yy >= 0) { int xx = x + dx; if (xx >= 0 && xx < OutW) { byte v = labOut[yy * OutW + xx]; if (v != 0 && v != L) { best = v; } } }
                            if (best == 0) { yy = y + r; if (yy < OutH) { int xx = x + dx; if (xx >= 0 && xx < OutW) { byte v = labOut[yy * OutW + xx]; if (v != 0 && v != L) { best = v; } } } }
                        }
                        for (int dy = -r + 1; dy <= r - 1 && best == 0; dy++)
                        {
                            int yy = y + dy;
                            if (yy < 0 || yy >= OutH) continue;
                            int xx = x - r;
                            if (xx >= 0) { byte v = labOut[yy * OutW + xx]; if (v != 0 && v != L) { best = v; } }
                            if (best == 0) { xx = x + r; if (xx < OutW) { byte v = labOut[yy * OutW + xx]; if (v != 0 && v != L) { best = v; } } }
                        }
                    }
                    other[i] = best;
                    if (best != 0) done++;
                }
            }
            Debug.Log("[MAP] 省界对面编号已烘焙（最近邻搜索），覆盖像素=" + done);
        }
        // 编号图：R = 本省编号，G = 隔界对面那侧是哪个省（0 = 没有）
        for (int i = 0; i < provPx.Length; i++) provPx[i] = new Color32(labOut[i], other[i], 0, 255);

        // 每个省"最粗能画多宽"：取该省内部到边界的最大距离，太小的省（上海/港澳）自动收细，
        // 不然整块会被粗线糊成黑疙瘩。G 通道存这个上限。
        var maxIn = new float[256];
        for (int i = 0; i < dist.Length; i++)
        {
            int lb = labOut[i];
            if (lb == 0 || dist[i] > 900f) continue;
            if (dist[i] > maxIn[lb]) maxIn[lb] = dist[i];
        }
        var distPx = new Color32[OutW * OutH];
        for (int i = 0; i < distPx.Length; i++)
        {
            float v = dist[i] * DistScale;
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);
            int lb = labOut[i];
            float cap = lb == 0 ? 255f : Mathf.Clamp(maxIn[lb] * DistScale, 0f, 255f);
            byte g = (byte)Mathf.RoundToInt(cap);
            distPx[i] = new Color32(b, g, 0, 255);
        }
        Debug.Log("[MAP] 编号图已平滑，边界像素=" + bCnt + "，距离场编码 1 texel=" + DistScale + "/255");

        Directory.CreateDirectory(Path.Combine(root, OutDir));
        File.WriteAllBytes(Path.Combine(root, OutPath), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        var ptex = new Texture2D(OutW, OutH, TextureFormat.RGBA32, false, true);
        ptex.SetPixels32(provPx);
        ptex.Apply();
        File.WriteAllBytes(Path.Combine(root, ProvOutPath), ptex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(ptex);

        var dtex = new Texture2D(OutW, OutH, TextureFormat.RGBA32, false, true);
        dtex.SetPixels32(distPx);
        dtex.Apply();
        File.WriteAllBytes(Path.Combine(root, DistOutPath), dtex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(dtex);

        AssetDatabase.Refresh();

        var imp = AssetImporter.GetAtPath(OutPath) as TextureImporter;
        if (imp != null)
        {
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.maxTextureSize = OutW;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        // 编号图必须是「线性、点采样、无 mip」，否则字节值会被插值污染，高亮比对就不准
        var pimp = AssetImporter.GetAtPath(ProvOutPath) as TextureImporter;
        if (pimp != null)
        {
            pimp.sRGBTexture = false;
            pimp.alphaIsTransparency = false;
            pimp.mipmapEnabled = false;
            pimp.wrapMode = TextureWrapMode.Clamp;
            pimp.filterMode = FilterMode.Point;
            pimp.maxTextureSize = OutW;
            pimp.textureCompression = TextureImporterCompression.Uncompressed;
            pimp.SaveAndReimport();
        }

        // 距离场：灰度、线性、双线性、无 mip（双线性插值才能让描边边缘连续，不出台阶）
        var dimp = AssetImporter.GetAtPath(DistOutPath) as TextureImporter;
        if (dimp != null)
        {
            dimp.sRGBTexture = false;
            dimp.alphaIsTransparency = false;
            dimp.mipmapEnabled = false;
            dimp.wrapMode = TextureWrapMode.Clamp;
            dimp.filterMode = FilterMode.Bilinear;
            dimp.maxTextureSize = OutW;
            dimp.textureCompression = TextureImporterCompression.Uncompressed;
            dimp.SaveAndReimport();
        }

        // 把距离场挂到框选材质上（材质里没有这个贴图，描边会变成整块黑）
        var hlPath = "Assets/RealityAnchor/Materials/RA_ProvHL.mat";
        var hlMat = AssetDatabase.LoadAssetAtPath<Material>(hlPath);
        if (hlMat != null)
        {
            var dTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DistOutPath);
            if (dTex != null)
            {
                hlMat.SetTexture("_DistTex", dTex);
                hlMat.SetFloat("_DistScale", DistScale);
                EditorUtility.SetDirty(hlMat);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[MAP] 已把 " + DistOutPath + " 挂到 RA_ProvHL._DistTex 并保存材质");
            }
        }

        Debug.Log("[MAP] 输出 " + OutPath + " 尺寸=" + OutW + "x" + OutH
                  + " 陆地像素占比=" + (landCount / (float)(OutW * OutH)).ToString("P1"));
        Debug.Log("[MAP] 输出 " + ProvOutPath + "（省份编号） 省份数=" + provs.Count);
        Debug.Log("[MAP] 省份表: " + string.Join(" ", ProvinceNames(provs).ToArray()));
    }

    // 超采样块内的众数编号（-1 = 不属于任何省）。四票打平时取左上角，保持稳定。
    private static int MajorityLabel(int[] labels, int W, int x, int y)
    {
        int v0 = labels[(y * SS) * W + x * SS];
        int v1 = labels[(y * SS) * W + x * SS + 1];
        int v2 = labels[(y * SS + 1) * W + x * SS];
        int v3 = labels[(y * SS + 1) * W + x * SS + 1];
        int best = v0, bestN = 0;
        for (int k = 0; k < 4; k++)
        {
            int v = k == 0 ? v0 : k == 1 ? v1 : k == 2 ? v2 : v3;
            int c = 0;
            if (v0 == v) c++;
            if (v1 == v) c++;
            if (v2 == v) c++;
            if (v3 == v) c++;
            if (c > bestN) { bestN = c; best = v; }
        }
        return best;
    }

    // 3x3 中值若干遍：抹掉一格一格的台阶和单像素尖角，省份块状结构不受影响
    private static void SmoothLabels(byte[] lab, int W, int H, int passes)
    {
        var src = new byte[lab.Length];
        var buf = new byte[9];
        for (int p = 0; p < passes; p++)
        {
            Array.Copy(lab, src, lab.Length);
            for (int y = 1; y < H - 1; y++)
            {
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    int k = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            buf[k++] = src[i + dy * W + dx];
                    // 9 个元素插入排序取中值
                    for (int a = 1; a < 9; a++)
                    {
                        byte t = buf[a];
                        int b = a - 1;
                        while (b >= 0 && buf[b] > t) { buf[b + 1] = buf[b]; b--; }
                        buf[b + 1] = t;
                    }
                    lab[i] = buf[4];
                }
            }
        }
    }

    // 边界距离场（倒角变换，1 与 √2 两步）：每个像素到最近边界的距离，单位 texel
    private static float[] Chamfer(bool[] boundary, int W, int H)
    {
        const float INF = 1e9f;
        const float D2 = 1.41421356f;
        var d = new float[W * H];
        for (int i = 0; i < d.Length; i++) d[i] = boundary[i] ? 0f : INF;

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (d[i] == 0f) continue;
                float v = d[i];
                if (x > 0) v = Mathf.Min(v, d[i - 1] + 1f);
                if (y > 0)
                {
                    v = Mathf.Min(v, d[i - W] + 1f);
                    if (x > 0) v = Mathf.Min(v, d[i - W - 1] + D2);
                    if (x < W - 1) v = Mathf.Min(v, d[i - W + 1] + D2);
                }
                d[i] = v;
            }
        }
        for (int y = H - 1; y >= 0; y--)
        {
            for (int x = W - 1; x >= 0; x--)
            {
                int i = y * W + x;
                if (d[i] == 0f) continue;
                float v = d[i];
                if (x < W - 1) v = Mathf.Min(v, d[i + 1] + 1f);
                if (y < H - 1)
                {
                    v = Mathf.Min(v, d[i + W] + 1f);
                    if (x < W - 1) v = Mathf.Min(v, d[i + W + 1] + D2);
                    if (x > 0) v = Mathf.Min(v, d[i + W - 1] + D2);
                }
                d[i] = v;
            }
        }
        return d;
    }

    public static List<string> ProvinceNames(List<ProvGroup> provs)    {
        var names = new List<string>();
        foreach (var g in provs) names.Add(g.name);
        return names;
    }

    // 把 rings 按给定经纬度范围投到栅格矩形 [rx0,ry0)-[rx1,ry1) 里，扫描线填充
    private static void FillRegion(List<List<Vector2>> rings, bool[] mask, int W, int H,
        double lonMin, double lonMax, double latMin, double latMax,
        int rx0, int ry0, int rx1, int ry1)
    {
        var eX1 = new List<double>(); var eY1 = new List<double>();
        var eX2 = new List<double>(); var eY2 = new List<double>();
        BuildEdges(rings, eX1, eY1, eX2, eY2);
        if (eX1.Count == 0) return;

        double geoW = (lonMax - lonMin) * CosLat;
        double geoH = latMax - latMin;
        double scale = Math.Min((rx1 - rx0) / geoW, (ry1 - ry0) / geoH);
        double offX = rx0 + ((rx1 - rx0) - geoW * scale) / 2.0;
        double offY = ry0 + ((ry1 - ry0) - geoH * scale) / 2.0;

        var xs = new List<double>(512);
        for (int row = ry0; row < ry1; row++)
        {
            double latY = (row + 0.5 - offY) / scale + latMin;
            if (latY < latMin || latY > latMax) continue;
            xs.Clear();
            for (int e = 0; e < eX1.Count; e++)
            {
                double y1 = eY1[e], y2 = eY2[e];
                if ((y1 <= latY && y2 > latY) || (y2 <= latY && y1 > latY))
                {
                    double t = (latY - y1) / (y2 - y1);
                    xs.Add(eX1[e] + t * (eX2[e] - eX1[e]));
                }
            }
            if (xs.Count < 2) continue;
            xs.Sort();
            int baseRow = row * W;
            for (int i = 0; i + 1 < xs.Count; i += 2)
            {
                int c0 = (int)Math.Floor((xs[i] - lonMin) * CosLat * scale + offX);
                int c1 = (int)Math.Floor((xs[i + 1] - lonMin) * CosLat * scale + offX);
                if (c1 < c0) { int tmp = c0; c0 = c1; c1 = tmp; }
                if (c0 < rx0) c0 = rx0;
                if (c1 >= rx1) c1 = rx1 - 1;
                for (int c = c0; c <= c1; c++) mask[baseRow + c] = true;
            }
        }
    }

    // 国界文件：每行一个环，点用 "lon,lat" 空格分隔
    private static List<List<Vector2>> LoadRings(string path)
    {
        var rings = new List<List<Vector2>>();
        if (!File.Exists(path)) { Debug.LogError("[MAP] 找不到 " + path); return rings; }
        foreach (var raw in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var pts = ParsePoints(raw);
            if (pts.Count >= 3) rings.Add(pts);
        }
        return rings;
    }

    // 省界文件：每行 "adcode|省名|lon,lat lon,lat ..."
    public static List<ProvGroup> LoadProvinces(string path)
    {
        var groups = new List<ProvGroup>();
        if (!File.Exists(path)) { Debug.LogError("[MAP] 找不到 " + path); return groups; }
        var order = new List<string>();
        var map = new Dictionary<string, ProvGroup>();
        foreach (var raw in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var parts = raw.Split(new[] { '|' }, 3);
            if (parts.Length < 3) continue;
            string code = parts[0];
            string name = parts[1];
            if (string.IsNullOrEmpty(name)) continue;   // 九段线那一类没有名字的要素不要
            var pts = ParsePoints(parts[2]);
            if (pts.Count < 3) continue;
            ProvGroup g;
            if (!map.TryGetValue(code, out g)) { g = new ProvGroup(); g.code = code; g.name = name; map[code] = g; order.Add(code); }
            g.rings.Add(pts);
        }
        foreach (var code in order) groups.Add(map[code]);
        return groups;
    }

    // 点落在哪个省（奇偶规则射线法），返回省份序号，-1 表示不在任何省里
    public static int PointInProvinces(List<ProvGroup> provs, double lat, double lon)
    {
        for (int gi = 0; gi < provs.Count; gi++)
        {
            int cross = 0;
            foreach (var ring in provs[gi].rings)
            {
                for (int i = 0; i < ring.Count; i++)
                {
                    var a = ring[i];
                    var b = ring[(i + 1) % ring.Count];
                    if ((a.y > lat) != (b.y > lat))
                    {
                        double t = (lat - a.y) / (b.y - a.y);
                        double xi = a.x + t * (b.x - a.x);
                        if (xi > lon) cross++;
                    }
                }
            }
            if ((cross & 1) == 1) return gi;
        }
        return -1;
    }

    private static List<Vector2> ParsePoints(string line)
    {
        var pts = new List<Vector2>();
        foreach (var token in line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            int comma = token.IndexOf(',');
            if (comma <= 0) continue;
            float lon, lat;
            if (!float.TryParse(token.Substring(0, comma), NumberStyles.Float, CultureInfo.InvariantCulture, out lon)) continue;
            if (!float.TryParse(token.Substring(comma + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out lat)) continue;
            pts.Add(new Vector2(lon, lat));
        }
        return pts;
    }

    private static void BuildEdges(List<List<Vector2>> rings, List<double> eX1, List<double> eY1, List<double> eX2, List<double> eY2)
    {
        foreach (var ring in rings)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                var a = ring[i];
                var b = ring[(i + 1) % ring.Count];
                if (a.y == b.y) continue;
                eX1.Add(a.x); eY1.Add(a.y); eX2.Add(b.x); eY2.Add(b.y);
            }
        }
    }

    private static int TotalPoints(List<List<Vector2>> rings)
    {
        int t = 0;
        foreach (var r in rings) t += r.Count;
        return t;
    }

    // 每个省在图上的标注点（栅格坐标）：先取像素重心，重心掉在省外就取省内离重心最近的像素
    private static Vector2[] ComputeAnchors(int[] labels, int W, int H, int count)
    {
        var cnt = new int[count];
        var sx = new double[count];
        var sy = new double[count];
        for (int y = 0; y < H; y++)
        {
            int r = y * W;
            for (int x = 0; x < W; x++)
            {
                int L = labels[r + x];
                if (L < 0) continue;
                cnt[L]++; sx[L] += x; sy[L] += y;
            }
        }

        var ax = new double[count];
        var ay = new double[count];
        for (int i = 0; i < count; i++)
        {
            if (cnt[i] > 0) { ax[i] = sx[i] / cnt[i]; ay[i] = sy[i] / cnt[i]; }
        }

        var best = new Vector2[count];
        var bestD = new double[count];
        for (int i = 0; i < count; i++) bestD[i] = double.MaxValue;
        for (int y = 0; y < H; y++)
        {
            int r = y * W;
            for (int x = 0; x < W; x++)
            {
                int L = labels[r + x];
                if (L < 0) continue;
                double dx = x - ax[L], dy = y - ay[L];
                double d = dx * dx + dy * dy;
                if (d < bestD[L]) { bestD[L] = d; best[L] = new Vector2(x, y); }
            }
        }
        return best;
    }

    private static bool[] Dilate(bool[] src, int W, int H, int r)
    {
        var cur = src;
        for (int pass = 0; pass < r; pass++)
        {
            var next = new bool[W * H];
            for (int y = 1; y < H - 1; y++)
            {
                int row = y * W;
                for (int x = 1; x < W - 1; x++)
                {
                    int i = row + x;
                    if (cur[i] || cur[i - 1] || cur[i + 1] || cur[i - W] || cur[i + W]) next[i] = true;
                }
            }
            cur = next;
        }
        return cur;
    }
}
