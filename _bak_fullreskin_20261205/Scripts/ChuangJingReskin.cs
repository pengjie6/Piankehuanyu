using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 「闯境跨越险阻」换皮注入器。
///
/// 设计约束：
/// - 全新独立文件，不修改任何现有代码 / prefab / 场景 / .meta / OPS 配置。
/// - 不改 MonoBehaviour 类名，不动玩法逻辑。
/// - 通过 RuntimeInitializeOnLoadMethod 自动启动，用运行时注入完成文案与主题色换皮。
///
/// 换皮内容：
/// - 文案：主界面、过关结算、失败结算改为「闯境跨越险阻」语境。
/// - 主题色：原暖红/棕主题重映射为挑战紫 / 挑战蓝。
/// - 图片：旧名 Logo 换成新名 Logo，红色头部条换成蓝紫头部条（Resource 里的新图）。
/// </summary>
public static class ChuangJingReskin
{
    // ---- 新主题色：闯关挑战紫 / 蓝 ----
    private static readonly Color AccentBlue = new Color(0.25f, 0.58f, 1.00f, 1f);
    private static readonly Color DeepPurple = new Color(0.18f, 0.14f, 0.40f, 1f);
    private static readonly Color PanelBlue = new Color(0.10f, 0.07f, 0.24f, 0.88f);
    private static readonly Color PanelPurple = new Color(0.07f, 0.05f, 0.18f, 0.90f);

    // ---- 旧主题色（来自原 prefab 配置） ----
    private static readonly Color OldGold = new Color(0.6588235f, 0.4313725f, 0.1254902f, 1f);
    private static readonly Color OldInk = new Color(0.2901961f, 0.227451f, 0.172549f, 1f);
    private static readonly Color OldPanelA = new Color(0.16f, 0.13f, 0.11f, 0.86f);
    private static readonly Color OldPanelB = new Color(0.1f, 0.08f, 0.07f, 0.88f);

    private const float ColorTolerance = 0.02f;

    private static readonly Dictionary<string, string> TextReplacements =
        new Dictionary<string, string>
        {
            { "轻松过关！", "险阻已跨越！" },
            { "撞车啦！", "闯关受阻！" },
            { "再玩一次", "再闯一次" },
            { "解锁新元素！", "解锁新挑战！" },
            { "撞到行人即失败", "避开行人，跨越险阻" },
            { "片刻欢愉轻松游玩", "闯境跨越险阻" },
            { "拥堵突围", "闯境跨越险阻" }
        };

    private static Sprite cachedLogo;
    private static Sprite cachedHeader;
    private static bool logoLoadAttempted;
    private static bool headerLoadAttempted;
    private static ReskinDriver driver;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureDriver();
        Apply();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureDriver();
        Apply();
    }

    private static void EnsureDriver()
    {
        if (driver != null)
        {
            return;
        }

        ReskinDriver found = Object.FindObjectOfType<ReskinDriver>();
        if (found != null)
        {
            driver = found;
            return;
        }

        GameObject host = new GameObject("ChuangJingReskin");
        Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<ReskinDriver>();
    }

    /// <summary>对当前所有已加载场景中的 UI 做一次换皮注入（幂等）。</summary>
    private static void Apply()
    {
        Sprite logo = GetLogo();
        Sprite header = GetHeader();

        Graphic[] graphics = Resources.FindObjectsOfTypeAll<Graphic>();
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null)
            {
                continue;
            }

            GameObject go = graphic.gameObject;
            if (go == null || !go.scene.IsValid())
            {
                continue;
            }

            ApplyText(graphic);
            ApplyColor(graphic);
            ApplySprite(graphic, logo, header);
        }
    }

    private static void ApplyText(Graphic graphic)
    {
        string replacement;

        TMP_Text tmp = graphic as TMP_Text;
        if (tmp != null && !string.IsNullOrEmpty(tmp.text)
            && TextReplacements.TryGetValue(tmp.text, out replacement))
        {
            tmp.text = replacement;
            return;
        }

        Text legacy = graphic as Text;
        if (legacy != null && !string.IsNullOrEmpty(legacy.text)
            && TextReplacements.TryGetValue(legacy.text, out replacement))
        {
            legacy.text = replacement;
        }
    }

    private static void ApplyColor(Graphic graphic)
    {
        Color old = graphic.color;
        Color mapped = MapColor(old);
        if (!NearlyEqual(old, mapped))
        {
            graphic.color = mapped;
        }
    }

    private static Color MapColor(Color c)
    {
        if (NearlyEqual(c, OldGold)) return AccentBlue;
        if (NearlyEqual(c, OldInk)) return DeepPurple;
        if (NearlyEqual(c, OldPanelA)) return PanelBlue;
        if (NearlyEqual(c, OldPanelB)) return PanelPurple;
        return c;
    }

    private static void ApplySprite(Graphic graphic, Sprite logo, Sprite header)
    {
        Image image = graphic as Image;
        if (image == null || image.sprite == null)
        {
            return;
        }

        string name = image.sprite.name;
        if (name == "Logo" && logo != null)
        {
            image.sprite = logo;
        }
        else if (name == "Red_Header" && header != null)
        {
            image.sprite = header;
        }
    }

    private static Sprite GetLogo()
    {
        if (!logoLoadAttempted)
        {
            logoLoadAttempted = true;
            cachedLogo = LoadSprite("ChuangJing_Logo");
        }
        return cachedLogo;
    }

    private static Sprite GetHeader()
    {
        if (!headerLoadAttempted)
        {
            headerLoadAttempted = true;
            cachedHeader = LoadSprite("ChuangJing_Header");
        }
        return cachedHeader;
    }

    /// <summary>
    /// 新图以 Texture2D 形式放在 Resources 下，运行时再切 Sprite，
    /// 这样不需要为新增图片配置 Sprite 导入类型，也不用碰任何 .meta。
    /// </summary>
    private static Sprite LoadSprite(string resourceName)
    {
        Texture2D texture = Resources.Load<Texture2D>(resourceName);
        if (texture == null)
        {
            Debug.LogWarning("[闯境跨越险阻换皮] 找不到新图资源: " + resourceName);
            return null;
        }

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f);
    }

    private static bool NearlyEqual(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) <= ColorTolerance
            && Mathf.Abs(a.g - b.g) <= ColorTolerance
            && Mathf.Abs(a.b - b.b) <= ColorTolerance
            && Mathf.Abs(a.a - b.a) <= ColorTolerance;
    }

    /// <summary>延迟再注入一次，覆盖 Start 里才创建的动态 UI（弹窗等）。</summary>
    private sealed class ReskinDriver : MonoBehaviour
    {
        private void Start()
        {
            Apply();
            StartCoroutine(ApplyLater(0.5f));
            StartCoroutine(ApplyLater(2f));
        }

        private IEnumerator ApplyLater(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            Apply();
        }
    }
}
