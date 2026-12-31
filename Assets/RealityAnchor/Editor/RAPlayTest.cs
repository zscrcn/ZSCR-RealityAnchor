using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 批处理入口：用 ClientSim 真进一次 Play，由场景里的 RAPlayProbe 跑完三阶段自测后自己退出。
// 调用：Unity -batchmode -projectPath <工程> -executeMethod RAPlayTest.RunFromBatch -logFile <log>（不要 -quit）
// 注意：batchmode 下 EditorApplication.playModeStateChanged 不一定回调，
// 所以探针是"进 Play 前先摆进场景"的，不靠回调挂载。
public static class RAPlayTest
{
    private const string ScenePath = "Assets/Scenes/VRCDefaultWorldScene.unity";
    private const string ProbeName = "RAPlayProbe";
    private const string OutPath = "ra_playtest_result.txt";

    public static void RunFromBatch()
    {
        EditorSceneManager.OpenScene(ScenePath);

        GameObject old = GameObject.Find(ProbeName);
        if (old != null) Object.DestroyImmediate(old);

        GameObject go = new GameObject(ProbeName);
        RAPlayProbe probe = go.AddComponent<RAPlayProbe>();
        probe.outPath = System.IO.Path.Combine(
            System.IO.Directory.GetParent(Application.dataPath).FullName, OutPath);
        Debug.Log("[PLAYTEST] 探针已摆进场景 → " + probe.outPath);

        EditorApplication.delayCall += () =>
        {
            Debug.Log("[PLAYTEST] 进入 Play 模式（ClientSim）…");
            EditorApplication.isPlaying = true;
        };
    }
}
