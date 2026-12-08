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
    // 深底面板上用亮薰衣草色，保证换皮后文字仍然清晰
    private static readonly Color DeepPurple = new Color(0.85f, 0.87f, 1.00f, 1f);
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
            { "撞到行人即失败", "避开巡境守卫，跨越险阻" },
            { "片刻欢愉轻松游玩", "闯境跨越险阻" },
            { "拥堵突围", "闯境跨越险阻" },
            { "SaveMyPet", "闯境跨越险阻" },
            { "我在SaveMyPet中取得了高分，快来挑战我吧！", "我在闯境跨越险阻中跨越了重重险阻，快来挑战我吧！" },
            { "快来试试这款有趣的游戏！", "快来试试闯境跨越险阻！" },
            { "行人", "巡境守卫" },
            { "双车道", "双生回廊" },
            { "车辆就近转向", "灵车自动转向" },
            { "金币", "星辉" },
            { "看广告领奖励", "观览得星辉" },
            { "看广告领复活", "看广告续关" },
            { "跳过本关", "跨越此境" },
            { "暂不领取", "暂不续关" },
            { "继续闯关", "继续闯境" },
            { "暂无广告", "暂无奖励" }
        };

    // 动态拼出来的文本（例如「第 1 关」「花 100 金币跳过本关」）走子串替换
    private static readonly string[][] PartialReplacements =
        new string[][]
        {
            new string[] { "SaveMyPet", "闯境跨越险阻" },
            new string[] { "金币", "星辉" },
            new string[] { "行人", "巡境守卫" },
            new string[] { "双车道", "双生回廊" },
            new string[] { "跳过本关", "跨越此境" },
            new string[] { "片刻欢愉轻松游玩", "闯境跨越险阻" },
            new string[] { "拥堵突围", "闯境跨越险阻" },
            new string[] { "看广告领复活", "看广告续关" },
            new string[] { "暂不领取", "暂不续关" }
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

        ApplyWorldTint();
        FixOverflowingText();
    }

    /// <summary>
    /// SDK 复活横幅（如「看广告领复活」）原本贴着屏幕右边缘、文字被切。
    /// 只针对这类横幅：缩短文案后若右边缘仍超出父容器，就往左收一点；字号压到安全值。
    /// 其他 UI 一律不碰，避免误伤正常右对齐元素。
    /// </summary>
    private static void FixOverflowingText()
    {
        Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || !text.gameObject.scene.IsValid()
                || string.IsNullOrEmpty(text.text))
            {
                continue;
            }

            string content = text.text;
            if (content.IndexOf("广告") < 0 && content.IndexOf("闯关") < 0)
            {
                continue;
            }

            if (text.fontSize > 30)
            {
                text.fontSize = 30;
            }

            RectTransform rect = text.rectTransform;
            RectTransform parent = text.transform.parent as RectTransform;
            if (rect == null || parent == null || parent.rect.width <= 0f)
            {
                continue;
            }

            // 用锚点归一化坐标判断是否越过父容器右边界（0~1 之间为正常）
            float right = rect.anchorMax.x;
            Vector2 offset = rect.offsetMax;
            if (right > 0.98f && offset.x > 0f)
            {
                // 右边缘超出父容器：把右偏移收回来
                rect.offsetMax = new Vector2(Mathf.Min(0f, offset.x - 12f), offset.y);
            }
        }
    }

    /// <summary>
    /// 局内地图/道路/场景物件大多是中性灰材质，运行时统一偏到深蓝紫，
    /// 不修改任何 .mat 文件，也不影响碰撞与玩法逻辑。
    /// </summary>
    private static void ApplyWorldTint()
    {
        Renderer[] renderers = Resources.FindObjectsOfTypeAll<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.gameObject.scene.IsValid())
            {
                continue;
            }

            Material[] materials = renderer.sharedMaterials;
            for (int j = 0; j < materials.Length; j++)
            {
                Material material = materials[j];
                if (material == null || !material.HasProperty("_Color"))
                {
                    continue;
                }

                Color c = material.color;
                float saturation = Mathf.Max(c.r, Mathf.Max(c.g, c.b))
                                 - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (saturation > 0.12f || c.a < 0.5f || (c.r + c.g + c.b) < 0.24f)
                {
                    continue;
                }

                material.color = new Color(
                    c.r * 0.62f,
                    c.g * 0.58f,
                    Mathf.Min(1f, c.b * 1.25f + 0.12f),
                    c.a);
            }
        }
    }

    private static void ApplyText(Graphic graphic)
    {
        TMP_Text tmp = graphic as TMP_Text;
        if (tmp != null && !string.IsNullOrEmpty(tmp.text))
        {
            string rewritten = Rewrite(tmp.text);
            if (!string.Equals(rewritten, tmp.text))
            {
                tmp.text = rewritten;
            }
            tmp.color = BrightenForDarkUI(tmp.color);
            ImproveReadability(tmp);
            return;
        }

        Text legacy = graphic as Text;
        if (legacy != null && !string.IsNullOrEmpty(legacy.text))
        {
            string rewritten = Rewrite(legacy.text);
            if (!string.Equals(rewritten, legacy.text))
            {
                legacy.text = rewritten;
            }
            legacy.color = BrightenForDarkUI(legacy.color);
            if (legacy.fontSize < 26)
            {
                legacy.fontSize = 26;
            }
        }
    }

    /// <summary>
    /// 换皮后 UI 底板整体变深，任何偏暗的文字都统一提亮成亮白蓝，
    /// 避免旧色文字落在深色底板上看不清。
    /// </summary>
    private static Color BrightenForDarkUI(Color c)
    {
        float luminance = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (luminance >= 0.58f)
        {
            return c;
        }

        // 保留原色相倾向，但整体抬到高亮
        float boost = Mathf.Clamp01((0.78f - luminance) / 0.78f);
        return new Color(
            Mathf.Lerp(c.r, 0.92f, boost),
            Mathf.Lerp(c.g, 0.95f, boost),
            Mathf.Lerp(c.b, 1.00f, boost),
            c.a);
    }

    private static string Rewrite(string source)
    {
        string replacement;
        if (TextReplacements.TryGetValue(source, out replacement))
        {
            return replacement;
        }

        string result = source;
        for (int i = 0; i < PartialReplacements.Length; i++)
        {
            result = result.Replace(PartialReplacements[i][0], PartialReplacements[i][1]);
        }

        // 关卡名：第 N 关 -> 第 N 境
        if (result.StartsWith("第 ") && result.EndsWith(" 关"))
        {
            result = result.Substring(0, result.Length - 2) + " 境";
        }

        return result;
    }

    /// <summary>深底 UI 上小字容易看不清，统一提一个下限。</summary>
    private static void ImproveReadability(TMP_Text tmp)
    {
        if (tmp.fontSize < 24)
        {
            tmp.fontSize = 24;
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
