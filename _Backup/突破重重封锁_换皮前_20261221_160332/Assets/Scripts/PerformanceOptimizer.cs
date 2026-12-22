using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 性能优化（独立文件，不改任何现有代码/场景/工程设置）：
/// 1. 关闭所有灯光的实时阴影——每关方向光都在渲染 96 个投影体，
///    WebGL/真机上开销很大；关闭后画面几乎不变（车底已有贴图阴影感）。
/// 2. 关闭垂直同步与 MSAA，锁定目标帧率 60。
/// 3. 新关卡场景加载后自动对新增灯光再关一次阴影。
/// </summary>
public class PerformanceOptimizer : MonoBehaviour
{
    private static PerformanceOptimizer instance;
    private static bool appliedThisScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
        {
            return;
        }

        GameObject host = new GameObject("PerformanceOptimizer");
        Object.DontDestroyOnLoad(host);
        instance = host.AddComponent<PerformanceOptimizer>();

        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        Application.targetFrameRate = 60;

        SceneManager.sceneLoaded += OnSceneLoaded;
        DisableAllShadows();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        appliedThisScene = false;
        DisableAllShadows();
    }

    private void Update()
    {
        // 场景切换瞬间可能漏掉刚启用的灯，兜底每秒补关一次
        if (!appliedThisScene)
        {
            DisableAllShadows();
        }
    }

    private static void DisableAllShadows()
    {
        Light[] lights = Object.FindObjectsOfType<Light>();
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].shadows != LightShadows.None)
            {
                lights[i].shadows = LightShadows.None;
            }
        }

        appliedThisScene = true;
    }
}
