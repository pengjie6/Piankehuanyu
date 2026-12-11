using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 「踏浪勇破难关」换皮注入器（独立新文件）。
/// - 不修改任何现有代码 / prefab / 场景 / .meta / OPS 配置。
/// - 不改动玩法逻辑，只在运行时做文案、配色、精灵与文字可读性注入。
/// - 与旧的 ChuangJingReskin 共存：旧脚本改成的新文案会被本脚本再改写为新主题。
/// </summary>
public static class TaLangReskin
{
    private static readonly Color Aqua = new Color(0.28f, 0.86f, 0.80f, 1f);
    private static readonly Color Foam = new Color(0.93f, 1.00f, 0.98f, 1f);
    private static readonly Color DeepTeal = new Color(0.03f, 0.16f, 0.22f, 0.90f);
    private static readonly Color DeepTeal2 = new Color(0.02f, 0.11f, 0.16f, 0.92f);
    private static readonly Color TextOutline = new Color(0.01f, 0.09f, 0.13f, 0.95f);

    private static readonly Color OldAccentBlue = new Color(0.25f, 0.58f, 1.00f, 1f);
    private static readonly Color OldDeepPurple = new Color(0.85f, 0.87f, 1.00f, 1f);
    private static readonly Color OldPanelBlue = new Color(0.10f, 0.07f, 0.24f, 0.88f);
    private static readonly Color OldPanelPurple = new Color(0.07f, 0.05f, 0.18f, 0.90f);
    private static readonly Color OldGold = new Color(0.6588235f, 0.4313725f, 0.1254902f, 1f);
    private static readonly Color OldInk = new Color(0.2901961f, 0.227451f, 0.172549f, 1f);
    private static readonly Color OldPanelA = new Color(0.16f, 0.13f, 0.11f, 0.86f);
    private static readonly Color OldPanelB = new Color(0.1f, 0.08f, 0.07f, 0.88f);

    private const float Tolerance = 0.025f;

    // 完整文案优先，避免被子串替换拆坏
    private static readonly Dictionary<string, string> Exact =
        new Dictionary<string, string>
        {
            { "闯境跨越险阻", "踏浪勇破难关" },
            { "片刻欢愉轻松游玩", "踏浪勇破难关" },
            { "拥堵突围", "踏浪勇破难关" },
            { "SaveMyPet", "踏浪勇破难关" },
            { "险阻已跨越！", "踏浪破关！" },
            { "轻松过关！", "踏浪破关！" },
            { "闯关受阻！", "触礁啦！" },
            { "撞车啦！", "触礁啦！" },
            { "再闯一次", "再来一浪" },
            { "再玩一次", "再来一浪" },
            { "解锁新挑战！", "新航道解锁！" },
            { "解锁新元素！", "新航道解锁！" },
            { "避开巡境守卫，跨越险阻", "避开巡浪员，破浪前行" },
            { "撞到行人即失败", "避开巡浪员，破浪前行" },
            { "我在闯境跨越险阻中跨越了重重险阻，快来挑战我吧！", "我在踏浪勇破难关中劈波斩浪，快来挑战我吧！" },
            { "我在SaveMyPet中取得了高分，快来挑战我吧！", "我在踏浪勇破难关中劈波斩浪，快来挑战我吧！" },
            { "快来试试闯境跨越险阻！", "快来试试踏浪勇破难关！" },
            { "快来试试这款有趣的游戏！", "快来试试踏浪勇破难关！" },
            { "观览得星辉", "看广告领浪币" },
            { "看广告领奖励", "看广告领浪币" },
            { "看广告获得奖励", "看广告领浪币" },
            { "添加金币", "补充浪币" },
            { "添加星辉", "补充浪币" },
            { "跨越此境", "跃过此浪" },
            { "跳过本关", "跃过此浪" },
            { "暂不续关", "暂不续航" },
            { "暂不领取", "暂不续航" },
            { "继续闯境", "继续踏浪" },
            { "继续闯关", "继续踏浪" },
            { "看广告续关", "看广告续航" },
            { "看广告领复活", "看广告续航" },
            { "灵车自动转向", "舟艇自动转向" },
            { "车辆就近转向", "舟艇自动转向" },
            { "双生回廊", "双航道" },
            { "双车道", "双航道" },
            { "巡境守卫", "巡浪员" },
            { "行人", "巡浪员" },
            { "星辉", "浪币" },
            { "金币", "浪币" },
            { "智勇生存者", "踏浪勇者" },
            { "食神工厂记", "浪尖补给站" },
            { "侧边栏", "航海日志" },
            { "返回", "返航" }
        };

    // 运行时拼接的文案走子串替换（旧名 -> 新名）
    private static readonly string[][] Partial =
        new string[][]
        {
            new string[] { "闯境跨越险阻", "踏浪勇破难关" },
            new string[] { "片刻欢愉轻松游玩", "踏浪勇破难关" },
            new string[] { "拥堵突围", "踏浪勇破难关" },
            new string[] { "SaveMyPet", "踏浪勇破难关" },
            new string[] { "星辉", "浪币" },
            new string[] { "金币", "浪币" },
            new string[] { "巡境守卫", "巡浪员" },
            new string[] { "行人", "巡浪员" },
            new string[] { "双生回廊", "双航道" },
            new string[] { "双车道", "双航道" },
            new string[] { "侧边栏", "航海日志" },
            new string[] { "跳过本关", "跃过此浪" },
            new string[] { "跨越此境", "跃过此浪" },
            new string[] { "看广告续关", "看广告续航" },
            new string[] { "看广告领复活", "看广告续航" },
            new string[] { "暂不领取", "暂不续航" },
            new string[] { "暂不续关", "暂不续航" },
            new string[] { "继续闯关", "继续踏浪" },
            new string[] { "继续闯境", "继续踏浪" }
        };

    private static TaLangDriver driver;
    private static Sprite cachedLogo;
    private static Sprite cachedHeader;
    private static bool spritesAttempted;
    private static readonly HashSet<int> Tealized = new HashSet<int>();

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
        TaLangDriver found = Object.FindObjectOfType<TaLangDriver>();
        if (found != null)
        {
            driver = found;
            return;
        }
        GameObject host = new GameObject("TaLangReskin");
        Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<TaLangDriver>();
    }

    internal static void Apply()
    {
        LoadSprites();
        Graphic[] graphics = Resources.FindObjectsOfTypeAll<Graphic>();
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null || !graphic.gameObject.scene.IsValid())
            {
                continue;
            }
            ApplyText(graphic);
            ApplyColor(graphic);
            ApplySprite(graphic);
        }
        TealizeWorld();
        FitVisibleTexts();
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
            tmp.color = Brighten(tmp.color);
            tmp.outlineColor = new Color32(3, 22, 30, 255);
            tmp.outlineWidth = 0.16f;
            if (tmp.fontSize < 24f)
            {
                tmp.fontSize = 24f;
            }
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
            legacy.color = Brighten(legacy.color);
            if (legacy.fontSize < 24)
            {
                legacy.fontSize = 24;
            }
            Outline outline = legacy.GetComponent<Outline>();
            if (outline == null)
            {
                outline = legacy.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = TextOutline;
            outline.effectDistance = new Vector2(1.6f, -1.6f);
        }
    }

    /// <summary>深底板上旧文字统一提亮为泡沫白，保留一点原色相。</summary>
    private static Color Brighten(Color c)
    {
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (lum >= 0.62f)
        {
            return c;
        }
        float boost = Mathf.Clamp01((0.86f - lum) / 0.86f);
        return new Color(
            Mathf.Lerp(c.r, 0.93f, boost),
            Mathf.Lerp(c.g, 1.00f, boost),
            Mathf.Lerp(c.b, 0.98f, boost),
            c.a);
    }

    private static void ApplyColor(Graphic graphic)
    {
        Color c = graphic.color;
        Color mapped = MapColor(c);
        if (!Nearly(c, mapped))
        {
            graphic.color = mapped;
        }
    }

    private static Color MapColor(Color c)
    {
        if (Nearly(c, OldAccentBlue) || Nearly(c, OldGold)) return Aqua;
        if (Nearly(c, OldDeepPurple) || Nearly(c, OldInk)) return Foam;
        if (Nearly(c, OldPanelBlue) || Nearly(c, OldPanelA)) return DeepTeal;
        if (Nearly(c, OldPanelPurple) || Nearly(c, OldPanelB)) return DeepTeal2;
        return c;
    }

    private static void LoadSprites()
    {
        if (spritesAttempted)
        {
            return;
        }
        spritesAttempted = true;
        cachedLogo = Load("ChuangJing_Logo");
        cachedHeader = Load("ChuangJing_Header");
    }

    private static Sprite Load(string name)
    {
        Texture2D texture = Resources.Load<Texture2D>(name);
        if (texture == null)
        {
            return null;
        }
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
    }

    private static void ApplySprite(Graphic graphic)
    {
        Image image = graphic as Image;
        if (image == null || image.sprite == null)
        {
            return;
        }
        string name = image.sprite.name;
        if (name == "Logo" && cachedLogo != null)
        {
            image.sprite = cachedLogo;
        }
        else if (name == "Red_Header" && cachedHeader != null)
        {
            image.sprite = cachedHeader;
        }
    }

    /// <summary>中性灰场景物件一次性偏青绿，不改任何 .mat 文件。</summary>
    private static void TealizeWorld()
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
                Material m = materials[j];
                if (m == null || !m.HasProperty("_Color"))
                {
                    continue;
                }
                int id = m.GetInstanceID();
                if (Tealized.Contains(id))
                {
                    continue;
                }
                Color c = m.color;
                float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b))
                          - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (sat > 0.30f || c.a < 0.5f || (c.r + c.g + c.b) < 0.24f)
                {
                    continue;
                }
                Tealized.Add(id);
                m.color = new Color(
                    Mathf.Clamp01(c.r * 0.45f),
                    Mathf.Clamp01(c.g * 0.95f + 0.03f),
                    Mathf.Clamp01(c.b * 0.98f + 0.02f),
                    c.a);
            }
        }
    }

    private static string Rewrite(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return source;
        }
        string replacement;
        if (Exact.TryGetValue(source, out replacement))
        {
            return replacement;
        }
        string result = ReplaceLevel(source);
        for (int i = 0; i < Partial.Length; i++)
        {
            result = result.Replace(Partial[i][0], Partial[i][1]);
        }
        return result;
    }

    /// <summary>第 N 关 / 第 N 境 -> 第 N 浪（N 可为任意数字，保留原空格）。</summary>
    private static string ReplaceLevel(string s)
    {
        for (int i = 0; i < s.Length - 2; i++)
        {
            if (s[i] != '第')
            {
                continue;
            }
            int j = i + 1;
            while (j < s.Length && (char.IsDigit(s[j]) || s[j] == ' '))
            {
                j++;
            }
            if (j < s.Length && j > i + 1 && (s[j] == '关' || s[j] == '境'))
            {
                string number = s.Substring(i + 1, j - i - 1);
                s = s.Substring(0, i) + "第" + number + "浪" + s.Substring(j + 1);
                i += number.Length + 1;
            }
        }
        return s;
    }

    /// <summary>运行时才更新内容的计数器/弹窗：压缩单行溢出。</summary>
    internal static void FitVisibleTexts()
    {
        TMP_Text[] tmps = Resources.FindObjectsOfTypeAll<TMP_Text>();
        for (int i = 0; i < tmps.Length; i++)
        {
            TMP_Text tmp = tmps[i];
            if (tmp == null || !tmp.gameObject.scene.IsValid()
                || !tmp.gameObject.activeInHierarchy || string.IsNullOrEmpty(tmp.text))
            {
                continue;
            }
            RectTransform rect = tmp.rectTransform;
            if (rect == null || tmp.text.IndexOf('\n') >= 0)
            {
                continue;
            }
            float available = rect.rect.width - tmp.margin.x - tmp.margin.z;
            if (available <= 0f)
            {
                available = rect.rect.width;
            }
            for (int k = 0; k < 18 && available > 0f && tmp.fontSize > 10f; k++)
            {
                if (tmp.preferredWidth <= available * 0.94f)
                {
                    break;
                }
                tmp.fontSize *= 0.9f;
                tmp.ForceMeshUpdate(false, false);
            }
        }
    }

    /// <summary>每秒巡检一次：覆盖运行时动态创建的弹窗文案。</summary>
    internal static void GuardVisibleTexts()
    {
        TMP_Text[] tmps = Resources.FindObjectsOfTypeAll<TMP_Text>();
        for (int i = 0; i < tmps.Length; i++)
        {
            TMP_Text tmp = tmps[i];
            if (tmp == null || !tmp.gameObject.scene.IsValid()
                || !tmp.gameObject.activeInHierarchy || string.IsNullOrEmpty(tmp.text))
            {
                continue;
            }
            string rewritten = Rewrite(tmp.text);
            if (!string.Equals(rewritten, tmp.text))
            {
                tmp.text = rewritten;
                tmp.outlineColor = new Color32(3, 22, 30, 255);
                tmp.outlineWidth = 0.16f;
            }
        }
        Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || !text.gameObject.scene.IsValid()
                || !text.gameObject.activeInHierarchy || string.IsNullOrEmpty(text.text))
            {
                continue;
            }
            string rewritten = Rewrite(text.text);
            if (!string.Equals(rewritten, text.text))
            {
                text.text = rewritten;
            }
        }
    }

    private static bool Nearly(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) <= Tolerance
            && Mathf.Abs(a.g - b.g) <= Tolerance
            && Mathf.Abs(a.b - b.b) <= Tolerance
            && Mathf.Abs(a.a - b.a) <= Tolerance;
    }
}

/// <summary>独立驱动器，负责延迟与周期巡检。</summary>
public sealed class TaLangDriver : MonoBehaviour
{
    private void Start()
    {
        TaLangReskin.Apply();
        StartCoroutine(ApplyLater(0.5f));
        StartCoroutine(ApplyLater(2f));
        StartCoroutine(GuardLoop());
    }

    private IEnumerator ApplyLater(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        TaLangReskin.Apply();
    }

    // 用协程代替 InvokeRepeating：避免混淆器重命名方法后字符串反射失效
    private IEnumerator GuardLoop()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            TaLangReskin.GuardVisibleTexts();
            TaLangReskin.FitVisibleTexts();
        }
    }
}
