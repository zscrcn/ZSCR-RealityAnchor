#if UNITY_EDITOR
using System.Text;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

// 仅在编辑器 Play（ClientSim）里存在：验证「显示我的位置」开关
// 默认关（没字没框选）→ 点一下打开（出现我的行、框出我的省）→ 再点一下关闭（消失）。
// 因为整段被 #if UNITY_EDITOR 包住，正式打包的世界里不会有这个物体。
public class RAPlayProbe : MonoBehaviour
{
    public string outPath = "";

    private float t0;
    private int phase = 0;
    private float phaseAt = 0f;
    private StringBuilder sb = new StringBuilder();

    private void Start()
    {
        t0 = Time.time;
        phaseAt = t0 + 16f;
        Log("PROBE 启动：等 16 秒（默认关 → 应没字没框选），再模拟点开关 → 应出现并框出省 → 再点一下 → 应消失");
    }

    private void Update()
    {
        if (Time.time < phaseAt) return;

        if (phase == 0)
        {
            Dump("【第一阶段：进房默认关闭】", 0);
            Log("触发港澳台归属自检：向面板 UdonBehaviour 发 DebugRegionTest");
            SendPanelEvent("DebugRegionTest");
            Log("触发第四源裁决矩阵自检：向面板 UdonBehaviour 发 DebugFourthMatrix");
            SendPanelEvent("DebugFourthMatrix");
            Log("模拟点击开关：向面板 UdonBehaviour 发 ToggleMyShow");
            SendPanelEvent("ToggleMyShow");
            phase = 1;
            phaseAt = Time.time + 14f;
            return;
        }

        if (phase == 1)
        {
            Dump("【第二阶段：打开开关后（等 14 秒查完 IP）】", 1);
            Log("触发出口标记演示：向面板 UdonBehaviour 发 DebugExitDemo");
            SendPanelEvent("DebugExitDemo");
            phase = 15;
            phaseAt = Time.time + 1.6f;
            return;
        }

        if (phase == 15)
        {
            DumpExit();
            Log("触发区县显示演示：向面板 UdonBehaviour 发 DebugDistrictDemo");
            SendPanelEvent("DebugDistrictDemo");
            phase = 16;
            phaseAt = Time.time + 1.6f;
            return;
        }

        if (phase == 16)
        {
            DumpDistrict();
            Log("触发兰州区县显示演示：向面板 UdonBehaviour 发 DebugDistrictDemoGansu");
            SendPanelEvent("DebugDistrictDemoGansu");
            phase = 17;
            phaseAt = Time.time + 1.6f;
            return;
        }

        if (phase == 17)
        {
            DumpDistrictGansu();
            Log("触发第四源兜底演示：向面板 UdonBehaviour 发 DebugFourthDemo");
            SendPanelEvent("DebugFourthDemo");
            phase = 18;
            phaseAt = Time.time + 1.6f;
            return;
        }

        if (phase == 18)
        {
            DumpFourth();
            Log("再点一次开关：关闭");
            SendPanelEvent("ToggleMyShow");
            phase = 2;
            phaseAt = Time.time + 3f;
            return;
        }

        if (phase == 2)
        {
            Dump("【第三阶段：关闭开关后】", 0);
            Finish();
        }
    }

    // 出口标记验证：DebugExitDemo 把本地槽临时写成「日本（出口）」，这里读世界图那一行
    private void DumpExit()
    {
        Log("【出口标记验证：本地槽临时写成 日本（出口）】");
        bool ok = false;
        GameObject root = GameObject.Find("[现实锚点]");
        if (root != null)
        {
            RAS_LocationPanel panel = root.GetComponentInChildren<RAS_LocationPanel>();
            if (panel != null && panel.worldLabels != null)
            {
                for (int i = 0; i < panel.worldLabels.Length; i++)
                {
                    var lb = panel.worldLabels[i];
                    if (lb != null && !string.IsNullOrEmpty(lb.text))
                    {
                        Log("   世界行" + (i + 1) + " = " + lb.text);
                        if (lb.text.Contains("（出口）") && lb.text.Contains("日本")) ok = true;
                    }
                }
            }
        }
        Log("   期望世界行含「日本」和「（出口）」 本阶段判定=" + (ok ? "通过" : "不通过"));
    }

    // 区县显示验证：DebugDistrictDemo 把本地槽临时写成「重庆 渝中区」，这里读面板那一行
    private void DumpDistrict()
    {
        Log("【区县精确显示验证：本地槽临时写成 重庆 渝中区】");
        bool ok = false;
        GameObject root = GameObject.Find("[现实锚点]");
        if (root != null)
        {
            RAS_LocationPanel panel = root.GetComponentInChildren<RAS_LocationPanel>();
            if (panel != null && panel.labels != null)
            {
                for (int i = 0; i < panel.labels.Length; i++)
                {
                    var lb = panel.labels[i];
                    if (lb != null && !string.IsNullOrEmpty(lb.text))
                    {
                        Log("   有字行" + (i + 1) + " = " + lb.text);
                        if (lb.text.Contains("重庆") && lb.text.Contains("渝中区")) ok = true;
                    }
                }
            }
        }
        Log("   期望行含「重庆」和「渝中区」 本阶段判定=" + (ok ? "通过" : "不通过"));
    }

    // 兰州区县显示验证：DebugDistrictDemoGansu 把本地槽临时写成「甘肃 兰州 城关区」
    private void DumpDistrictGansu()
    {
        Log("【兰州区县显示验证：本地槽临时写成 甘肃 兰州 城关区】");
        bool ok = false;
        GameObject root = GameObject.Find("[现实锚点]");
        if (root != null)
        {
            RAS_LocationPanel panel = root.GetComponentInChildren<RAS_LocationPanel>();
            if (panel != null && panel.labels != null)
            {
                for (int i = 0; i < panel.labels.Length; i++)
                {
                    var lb = panel.labels[i];
                    if (lb != null && !string.IsNullOrEmpty(lb.text))
                    {
                        Log("   有字行" + (i + 1) + " = " + lb.text);
                        if (lb.text.Contains("甘肃") && lb.text.Contains("兰州") && lb.text.Contains("城关区")) ok = true;
                    }
                }
            }
        }
        Log("   期望行含「甘肃」「兰州」「城关区」 本阶段判定=" + (ok ? "通过" : "不通过"));
    }

    // 第四源（ipip.net）兜底验证：模拟「纯真=兰州、ipip=中国 甘肃 白银 移动」，面板应显示「甘肃 白银 · 名字」
    private void DumpFourth()
    {
        Log("【第四源兜底验证：模拟 ipip 返回 中国 甘肃 白银 移动（纯真=兰州）】");
        bool ok = false;
        GameObject root = GameObject.Find("[现实锚点]");
        if (root != null)
        {
            RAS_LocationPanel panel = root.GetComponentInChildren<RAS_LocationPanel>();
            if (panel != null && panel.labels != null)
            {
                for (int i = 0; i < panel.labels.Length; i++)
                {
                    var lb = panel.labels[i];
                    if (lb != null && !string.IsNullOrEmpty(lb.text))
                    {
                        Log("   有字行" + (i + 1) + " = " + lb.text);
                        if (lb.text.Contains("甘肃") && lb.text.Contains("白银") && !lb.text.Contains("兰州")) ok = true;
                    }
                }
            }
        }
        Log("   期望行含「甘肃」「白银」且不含「兰州」 本阶段判定=" + (ok ? "通过" : "不通过"));
    }

    // 必须走 Udon VM 发事件：直接调 C# 代理方法改的是代理自己的旧字段，动不到 Udon 里的同步变量
    private void SendPanelEvent(string evt)
    {
        GameObject root = GameObject.Find("[现实锚点]");
        if (root == null) { Log("找不到面板根"); return; }
        RAS_LocationPanel panel = root.GetComponentInChildren<RAS_LocationPanel>();
        if (panel == null) { Log("找不到 RAS_LocationPanel"); return; }
        UdonBehaviour ub = panel.GetComponent<UdonBehaviour>();
        if (ub == null) { Log("面板没有 UdonBehaviour"); return; }
        ub.SendCustomEvent(evt);
    }

    private int Occupied(out int mine, out int shown, out float idx0)
    {
        int occupied = 0; mine = 0; shown = 0; idx0 = -999f;
        GameObject root = GameObject.Find("[现实锚点]");
        if (root == null) { Log("找不到面板根"); return 0; }

        VRCPlayerApi lp = Networking.LocalPlayer;
        RAS_LocationPanel panel = root.GetComponentInChildren<RAS_LocationPanel>();
        if (panel == null || panel.slots == null) { Log("取不到面板 slots"); return 0; }
        for (int i = 0; i < panel.slots.Length; i++)
        {
            RAS_PlayerSlot s = panel.slots[i];
            if (s == null) continue;
            int h = s.GetHolder();
            bool inRoom = h > 0 && VRCPlayerApi.GetPlayerById(h) != null;
            if (inRoom) occupied++;
            if (lp != null && h == lp.playerId) mine++;
        }

        if (panel.labels != null)
        {
            for (int i = 0; i < panel.labels.Length; i++)
            {
                var lb = panel.labels[i];
                if (lb != null && !string.IsNullOrEmpty(lb.text))
                {
                    shown++;
                    Log("   有字行" + (i + 1) + " = " + lb.text);
                }
            }
        }

        Transform hl = root.transform.Find("面板/地图/省份框选");
        Renderer hr = hl != null ? hl.GetComponent<Renderer>() : null;
        if (hr != null && hr.sharedMaterial != null) idx0 = hr.sharedMaterial.GetFloat("_Index0");
        return occupied;
    }

    private void Dump(string title, int expectShown)
    {
        int mine, shown; float idx0;
        int occupied = Occupied(out mine, out shown, out idx0);
        VRCPlayerApi lp = Networking.LocalPlayer;
        Log(title);
        Log("   本地玩家=" + (lp == null ? "无" : lp.displayName + " id=" + lp.playerId)
            + " 房间人数=" + VRCPlayerApi.GetPlayerCount());
        Log("   被占槽=" + occupied + " 我占的槽数=" + mine + " 有字行数=" + shown + " 框选_Index0=" + idx0);
        bool ok = (shown == expectShown);
        if (expectShown > 0) ok = ok && idx0 >= 0f;
        else ok = ok && idx0 < 0f;
        Log("   期望有字行数=" + expectShown + " 本阶段判定=" + (ok ? "通过" : "不通过"));
    }

    private void Finish()
    {
        Log("PROBE 结束");
        if (!string.IsNullOrEmpty(outPath))
        {
            try { System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8); } catch { }
        }
        enabled = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#endif
    }

    private void Log(string s)
    {
        sb.AppendLine(s);
        Debug.Log("[PLAYTEST] " + s);
        // 每个阶段都落盘一次，万一进程被强杀也留得下进度
        if (!string.IsNullOrEmpty(outPath))
        {
            try { System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8); } catch { }
        }
    }
}
#endif
