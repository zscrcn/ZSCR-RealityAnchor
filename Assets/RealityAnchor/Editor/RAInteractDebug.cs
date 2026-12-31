using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;
using UdonSharp;

// 按钮点击无效的定位诊断：射线可点击性 + 事件入口 + 字段是否落到 Udon 程序
public static class RAInteractDebug
{
    private static readonly string[] KeyVars = { "target", "eventName", "label", "body", "apiUrl", "cityNames" };

    public static void RunFromBatch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/VRCDefaultWorldScene.unity");
        Physics.SyncTransforms();

        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[DBG] 找不到 [现实锚点] 根"); return; }
        Debug.Log("[DBG] 根 active=" + root.activeInHierarchy
                  + " 世界缩放=" + F(root.transform.lossyScale)
                  + " 位置=" + F(root.transform.position));

        // 1. 根下所有碰撞体（看谁挡在前面）
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var c = t.GetComponent<Collider>();
            if (c == null) continue;
            var b = c.bounds;
            Debug.Log("[DBG] 碰撞体 " + t.name + " " + c.GetType().Name
                      + " enabled=" + c.enabled + " trigger=" + c.isTrigger
                      + " 中心=" + F(b.center) + " 尺寸=" + F(b.size));
        }

        // 2. 逐个按钮
        var buttons = new List<GameObject>();
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            if (mb != null && mb.GetType().Name == "RAS_Button") buttons.Add(mb.gameObject);
        Debug.Log("[DBG] RAS_Button 数量=" + buttons.Count);

        Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
        foreach (var go in buttons)
        {
            var col = go.GetComponent<Collider>();
            var ub = go.GetComponent<UdonBehaviour>();
            if (col == null) { Debug.LogError("[DBG] " + go.name + " 没有 Collider"); continue; }
            var b = col.bounds;

            Debug.Log("[DBG] ===== " + go.name + " active=" + go.activeInHierarchy
                      + " 世界缩放=" + F(go.transform.lossyScale)
                      + " 包围盒=" + F(b.size) + " 中心=" + F(b.center));

            // U# 侧字段（编辑器里读到的就是即将被写进 Udon 程序的值）
            string tv = "?", ev = "?";
            foreach (var mb in go.GetComponents<MonoBehaviour>())
            {
                if (mb == null || mb.GetType().Name != "RAS_Button") continue;
                var ft = mb.GetType().GetField("target");
                var fe = mb.GetType().GetField("eventName");
                var vt = ft != null ? ft.GetValue(mb) as UnityEngine.Object : null;
                tv = vt == null ? "null（未绑定！）" : vt.name + "/" + vt.GetType().Name;
                ev = fe != null ? (string)fe.GetValue(mb) : "?";
            }
            Debug.Log("[DBG]   U#字段 target=" + tv + " eventName=" + ev);

            int hitSelf = 0;
            foreach (var d in dirs)
            {
                Vector3 from = b.center + d * 1.2f;
                var hits = Physics.RaycastAll(from, -d, 2.4f, ~0, QueryTriggerInteraction.Collide);
                if (hits.Length == 0) { Debug.Log("[DBG]   射线" + N(d) + "：没打到任何东西"); continue; }
                Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                var sb = new StringBuilder();
                for (int i = 0; i < hits.Length && i < 4; i++)
                    sb.Append(" [" + i + "]" + hits[i].collider.name + "@" + hits[i].distance.ToString("F3"));
                bool self = hits[0].collider == col;
                if (self) hitSelf++;
                Debug.Log("[DBG]   射线" + N(d) + "：首个=" + (self ? "自己✔" : hits[0].collider.name + "✘") + sb);
            }
            Debug.Log("[DBG]   6 方向首个命中自己=" + hitSelf + "/6");

            if (ub != null) DumpUdonBehaviour(ub, go.name);
        }

        // 3. 面板
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || mb.GetType().Name != "RAS_LocationPanel") continue;
            var ub = mb.GetComponent<UdonBehaviour>();
            Debug.Log("[DBG] ===== 面板 " + mb.gameObject.name);
            if (ub != null) DumpUdonBehaviour(ub, "面板");
            var fb = mb.GetType().GetField("body");
            var vb = fb != null ? fb.GetValue(mb) as UnityEngine.Object : null;
            Debug.Log("[DBG]   面板 U#字段 body=" + (vb == null ? "null（未绑定！）" : vb.name));
        }

        // 4. 两个程序资产的事件表
        DumpProgramAsset("Assets/RealityAnchor/RAS_Button.asset");
        DumpProgramAsset("Assets/RealityAnchor/RAS_LocationPanel.asset");

        Debug.Log("[DBG] 诊断结束");
    }

    private static void DumpUdonBehaviour(UdonBehaviour ub, string tag)
    {
        var sb = new StringBuilder();
        sb.Append("[DBG]   " + tag + " UdonBehaviour enabled=" + ub.enabled
                  + " program=" + (ub.programSource == null ? "无" : ub.programSource.name)
                  + " proximity=" + Field(ub, "proximity")
                  + " interactText=" + Field(ub, "interactText"));
        Debug.Log(sb.ToString());

        var vars = ub.publicVariables;
        var ks = new StringBuilder();
        if (vars == null) ks.Append("publicVariables=null");
        else
        {
            foreach (var n in KeyVars)
            {
                object v;
                if (vars.TryGetVariableValue(n, out v))
                    ks.Append(n + "=" + (v == null ? "null" : v.ToString()) + "; ");
            }
        }
        Debug.Log("[DBG]   " + tag + " Udon程序变量: " + (ks.Length == 0 ? "（全空）" : ks.ToString()));
    }

    private static void DumpProgramAsset(string path)
    {
        var ps = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path);
        if (ps == null) { Debug.LogError("[DBG] 程序资产加载失败: " + path); return; }

        string asmErr = "?";
        var fErr = ps.GetType().GetField("assemblyError", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (fErr != null) asmErr = Convert.ToString(fErr.GetValue(ps));
        Debug.Log("[DBG] 程序资产 " + ps.name + " hasInteractEvent=" + ps.hasInteractEvent
                  + " assemblyError=\"" + (asmErr ?? "") + "\"");

        // 找编译后的 UdonProgram
        object prog = null;
        var t = ps.GetType();
        while (t != null && prog == null)
        {
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (p.Name != "program" && p.Name != "Program") continue;
                try { prog = p.GetValue(ps); } catch { }
                if (prog != null) break;
            }
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (prog != null) break;
                if (f.Name != "program" && f.Name != "serializedUdonProgramAsset") continue;
                try { prog = f.GetValue(ps); } catch { }
            }
            t = t.BaseType;
        }

        if (prog == null) { Debug.LogError("[DBG]   " + ps.name + " 没有找到编译后的 program"); return; }
        Debug.Log("[DBG]   program 类型=" + prog.GetType().Name);

        // EntryPoints：有没有 Interact / OnRelocate 等入口
        var tp = prog.GetType();
        var epProp = tp.GetProperty("EntryPoints", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (epProp != null)
        {
            var eps = epProp.GetValue(prog) as IEnumerable;
            var list = new List<string>();
            if (eps != null) foreach (var k in eps) list.Add(k == null ? "?" : k.ToString());
            Debug.Log("[DBG]   事件入口(" + list.Count + ")=" + string.Join(", ", list.ToArray()));
        }
        else
        {
            Debug.Log("[DBG]   没有 EntryPoints 属性");
        }

        // 公共变量符号
        var stProp = tp.GetProperty("SymbolTable", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (stProp != null)
        {
            var st = stProp.GetValue(prog);
            if (st != null)
            {
                var m = st.GetType().GetMethod("GetPublicVariables", BindingFlags.Public | BindingFlags.Instance);
                if (m != null)
                {
                    var arr = m.Invoke(st, null) as IEnumerable;
                    var l = new List<string>();
                    if (arr != null) foreach (var v in arr) l.Add(v == null ? "?" : v.ToString());
                    Debug.Log("[DBG]   公共变量(" + l.Count + ")=" + string.Join(", ", l.ToArray()));
                }
            }
        }
    }

    private static string Field(object o, string name)
    {
        var t = o.GetType();
        while (t != null)
        {
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) { var v = f.GetValue(o); return v == null ? "null" : v.ToString(); }
            t = t.BaseType;
        }
        return "?";
    }

    private static string N(Vector3 d)
    {
        if (d == Vector3.forward) return "+Z";
        if (d == Vector3.back) return "-Z";
        if (d == Vector3.left) return "-X";
        if (d == Vector3.right) return "+X";
        if (d == Vector3.up) return "+Y";
        return "-Y";
    }

    private static string F(Vector3 v)
    {
        return "(" + v.x.ToString("F3") + "," + v.y.ToString("F3") + "," + v.z.ToString("F3") + ")";
    }
}
