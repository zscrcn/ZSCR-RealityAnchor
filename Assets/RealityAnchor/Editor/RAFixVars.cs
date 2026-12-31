using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Udon;
using UdonSharp;
using UdonSharpEditor;

// 把 U# 组件上保存的字段值真正写进 UdonBehaviour 的程序变量（publicVariables），
// 否则运行时 target / body 全是 null，点按钮、刷新文字都不会有任何反应。
public static class RAFixVars
{
    private const string ScenePath = "Assets/Scenes/VRCDefaultWorldScene.unity";
    private static readonly string[] KeyVars = { "target", "eventName", "body", "apiUrl", "cityNames", "tzOffsetSec" };

    public static void RunFromBatch()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("[现实锚点]");
        if (root == null) { Debug.LogError("[FIX] 找不到 [现实锚点]"); return; }

        // 先备份
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string backupDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "SceneBackup");
        Directory.CreateDirectory(backupDir);
        string backup = Path.Combine(backupDir, "VRCDefaultWorldScene_" + stamp + "_beforevars.unity");
        File.Copy(Path.GetFullPath(ScenePath), backup, true);
        Debug.Log("[FIX] 已备份场景 → " + backup);

        var proxies = new List<UdonSharpBehaviour>();
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            var proxy = mb as UdonSharpBehaviour;
            if (proxy != null) proxies.Add(proxy);
        }
        Debug.Log("[FIX] 待同步的 U# 组件=" + proxies.Count);

        int ok = 0, fail = 0;
        foreach (var proxy in proxies)
        {
            var ub = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
            if (ub == null) { Debug.LogError("[FIX] " + proxy.name + " 没有 backing UdonBehaviour"); fail++; continue; }
            try
            {
                UdonSharpEditorUtility.CopyProxyToUdon(proxy);
                ok++;
            }
            catch (Exception e)
            {
                Debug.LogError("[FIX] " + proxy.name + " 同步失败: " + e.Message);
                fail++;
            }
        }
        Debug.Log("[FIX] 同步完成 成功=" + ok + " 失败=" + fail);

        // 核对结果
        foreach (var proxy in proxies)
        {
            var ub = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
            if (ub == null) continue;
            var vars = ub.publicVariables;
            var sb = new StringBuilder();
            int filled = 0;
            foreach (var n in KeyVars)
            {
                object v;
                if (vars != null && vars.TryGetVariableValue(n, out v))
                {
                    string s = v == null ? "null" : v.ToString();
                    if (v != null) filled++;
                    sb.Append(n + "=" + s + "; ");
                }
            }
            Debug.Log("[FIX] " + proxy.GetType().Name + "@" + proxy.gameObject.name
                      + " 有值字段=" + filled + " → " + sb);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        Debug.Log("[FIX] 场景保存=" + saved + "，路径=" + ScenePath);
    }
}
