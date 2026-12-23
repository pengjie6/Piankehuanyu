using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 「穿障逐光前行」主题注入器（全新独立文件）。
///
/// 设计约束（严格遵守）：
/// - 不修改任何现有代码 / prefab / 场景 / .meta / OPS 配置。
/// - 不改 MonoBehaviour 类名，不动玩法逻辑。
/// - 本文件在既有 ChuangJingReskin 之后注入，覆盖其旧主题文案与配色。
///
/// 主题：黎明渐变 + 发光光柱 + 暗影块 + 光鸟主角。
/// 负责：
/// - 文案：全部换为「穿障逐光前行」语境（关卡/怪物/道具/主角/按钮/结算/分享）。
/// - 配色：深底 + 亮白/暖金文字，青色光晕，保证清晰。
/// - Logo/Header：运行时载入 Resources 下的新图（同名，已被新图替换）。
/// - 图片：把旧主题 sprite 按名字映射到新的同名 sprite（文件已替换，这里做兜底切换）。
/// </summary>
public static class ChuangGuangReskin
{
    private const string GameName = "穿障逐光前行";

    // ---- 新主题色：黎明逐光 ----
    private static readonly Color WarmGlow = new Color(1.00f, 0.94f, 0.78f, 1f);
    private static readonly Color SkyWhite = new Color(0.96f, 0.99f, 1.00f, 1f);
    private static readonly Color PanelDeep = new Color(0.10f, 0.06f, 0.22f, 0.90f);
    private static readonly Color PanelNight = new Color(0.07f, 0.04f, 0.16f, 0.92f);
    private static readonly Color LightCyan = new Color(0.50f, 0.93f, 1.00f, 1f);

    // ---- 上一主题色（ChuangJingReskin 写入的颜色），需覆盖 ----
    private static readonly Color OldAccent = new Color(0.25f, 0.58f, 1.00f, 1f);
    private static readonly Color OldDeep = new Color(0.85f, 0.87f, 1.00f, 1f);
    private static readonly Color OldPanelA = new Color(0.10f, 0.07f, 0.24f, 0.88f);
    private static readonly Color OldPanelB = new Color(0.07f, 0.05f, 0.18f, 0.90f);

    private const float Tol = 0.02f;

    // 精确整句替换（最高优先级）
    private static readonly Dictionary<string, string> Exact =
        new Dictionary<string, string>
        {
            { "闯境跨越险阻", GameName },
            { "片刻欢愉轻松游玩", GameName },
            { "拥堵突围", GameName },
            { "SaveMyPet", GameName },
            { "险阻已跨越！", "逐光成功！" },
            { "轻松过关！", "逐光成功！" },
            { "闯关受阻！", "坠入暗影！" },
            { "撞车啦！", "坠入暗影！" },
            { "再闯一次", "再逐一次光" },
            { "再玩一次", "再逐一次光" },
            { "解锁新挑战！", "点亮新光境！" },
            { "解锁新元素！", "点亮新光境！" },
            { "避开巡境守卫，跨越险阻", "避开暗影块，追光前行" },
            { "撞到行人即失败", "触碰暗影块即失败" },
            { "我在闯境跨越险阻中跨越了重重险阻，快来挑战我吧！", "我在穿障逐光前行中穿过了重重光障，快来一起追光吧！" },
            { "我在SaveMyPet中取得了高分，快来挑战我吧！", "我在穿障逐光前行中追到了曙光，快来一起追光吧！" },
            { "快来试试闯境跨越险阻！", "快来试试穿障逐光前行！" },
            { "快来试试这款有趣的游戏！", "快来试试穿障逐光前行！" },
            { "闯境跨越险阻，一路跨过重重险阻！", "穿障逐光前行，一路穿过重重光障！" },
            { "巡境守卫", "暗影卫" },
            { "行人", "暗影卫" },
            { "双生回廊", "双线光廊" },
            { "双车道", "双线光廊" },
            { "灵车自动转向", "光羽自动转向" },
            { "车辆就近转向", "光羽自动转向" },
            { "星辉", "光晶" },
            { "金币", "光晶" },
            { "观览得星辉", "观影得光晶" },
            { "看广告领奖励", "观影领光晶" },
            { "看广告领复活", "观影续光" },
            { "看广告续关", "观影续光" },
            { "跳过本关", "穿越此障" },
            { "跨越此境", "穿越此障" },
            { "暂不领取", "暂不续光" },
            { "暂不续关", "暂不续光" },
            { "继续闯关", "继续追光" },
            { "继续闯境", "继续追光" },
            { "暂无广告", "暂无奖励" },
            { "暂无奖励", "暂无奖励" },
            { "返回", "返回" },
            { "看广告", "看广告" },
            { "耗 ", "耗 " },
            { " 星辉穿越此障", " 光晶穿越此障" },
            { " 星辉跨越此境", " 光晶穿越此障" },
            { "星辉不足，看广告可以免费跨越", "光晶不足，观影可免费穿越" },
            { "广告没看完或加载失败，再试一次吧", "影片没看完或加载失败，再试一次吧" },
            { "进入侧边栏成功！", "已进入光之回廊！" },
            { "分享成功", "分享成功" },
            { "分享失败或取消", "分享失败或取消" },
        };

    // 子串替换（处理运行时拼出来的动态文本）
    private static readonly string[][] Partial =
        new string[][]
        {
            new string[] { "闯境跨越险阻", GameName },
            new string[] { "片刻欢愉轻松游玩", GameName },
            new string[] { "拥堵突围", GameName },
            new string[] { "SaveMyPet", GameName },
            new string[] { "星辉", "光晶" },
            new string[] { "金币", "光晶" },
            new string[] { "巡境守卫", "暗影卫" },
            new string[] { "行人", "暗影卫" },
            new string[] { "双生回廊", "双线光廊" },
            new string[] { "双车道", "双线光廊" },
            new string[] { "跨越此境", "穿越此障" },
            new string[] { "跳过本关", "穿越此障" },
            new string[] { "看广告续关", "观影续光" },
            new string[] { "看广告领复活", "观影续光" },
            new string[] { "暂不续关", "暂不续光" },
            new string[] { "暂不领取", "暂不续光" },
            new string[] { "继续闯境", "继续追光" },
            new string[] { "继续闯关", "继续追光" },
        };

    private static Sprite cachedLogo;
    private static Sprite cachedHeader;
    private static bool spriteLoaded;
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

        GameObject host = new GameObject("ChuangGuangReskin");
        Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<ReskinDriver>();
    }

    private static void Apply()
    {
        if (!spriteLoaded)
        {
            spriteLoaded = true;
            cachedLogo = LoadSprite("ChuangJing_Logo");
            cachedHeader = LoadSprite("ChuangJing_Header");
        }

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
            ApplySprite(graphic);
        }

        ApplyWorldTint();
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
            if (tmp.fontSize < 24f)
            {
                tmp.fontSize = 24f;
            }
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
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
            if (legacy.fontSize < 26)
            {
                legacy.fontSize = 26;
            }
            legacy.horizontalOverflow = HorizontalWrapMode.Overflow;
            legacy.verticalOverflow = VerticalWrapMode.Overflow;

            // 深底上给文字加描边，保证可读
            Outline outline = legacy.GetComponent<Outline>();
            if (outline == null)
            {
                outline = legacy.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = new Color(0.05f, 0.03f, 0.12f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }

    /// <summary>深底 UI 上把偏暗文字提亮成亮白/暖色，保证清晰。</summary>
    private static Color Brighten(Color c)
    {
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (lum >= 0.72f)
        {
            return c;
        }
        float boost = Mathf.Clamp01((0.82f - lum) / 0.82f);
        return new Color(
            Mathf.Lerp(c.r, 1.00f, boost),
            Mathf.Lerp(c.g, 0.96f, boost),
            Mathf.Lerp(c.b, 0.82f, boost),
            c.a);
    }

    private static string Rewrite(string source)
    {
        string replacement;
        if (Exact.TryGetValue(source, out replacement))
        {
            return replacement;
        }

        string result = source;
        for (int i = 0; i < Partial.Length; i++)
        {
            result = result.Replace(Partial[i][0], Partial[i][1]);
        }

        // 关卡名：第 N 关 / 第 N 境 -> 第 N 道光障
        if (result.StartsWith("第 ") && (result.EndsWith(" 关") || result.EndsWith(" 境")))
        {
            result = result.Substring(0, result.Length - 2) + " 道光障";
        }

        return result;
    }

    private static void ApplyColor(Graphic graphic)
    {
        // 只覆盖 Graphic 自身颜色（文本已在 ApplyText 处理）
        if (graphic is Text || graphic is TMP_Text)
        {
            return;
        }
        Color old = graphic.color;
        Color mapped = MapColor(old);
        if (!NearlyEqual(old, mapped))
        {
            graphic.color = mapped;
        }
    }

    private static Color MapColor(Color c)
    {
        if (NearlyEqual(c, OldAccent)) return WarmGlow;
        if (NearlyEqual(c, OldDeep)) return SkyWhite;
        if (NearlyEqual(c, OldPanelA)) return PanelDeep;
        if (NearlyEqual(c, OldPanelB)) return PanelNight;
        return c;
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

    private static Sprite LoadSprite(string resourceName)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourceName);
        if (tex == null)
        {
            return null;
        }
        return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>局内中性色物件偏到黎明暖底，不修改任何 .mat 文件。</summary>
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
            Material[] mats = renderer.sharedMaterials;
            for (int j = 0; j < mats.Length; j++)
            {
                Material mat = mats[j];
                if (mat == null || !mat.HasProperty("_Color"))
                {
                    continue;
                }
                Color c = mat.color;
                float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (sat > 0.12f || c.a < 0.5f || (c.r + c.g + c.b) < 0.24f)
                {
                    continue;
                }
                mat.color = new Color(
                    Mathf.Min(1f, c.r * 0.72f + 0.10f),
                    Mathf.Min(1f, c.g * 0.62f + 0.06f),
                    Mathf.Min(1f, c.b * 0.95f + 0.14f),
                    c.a);
            }
        }
    }

    private static bool NearlyEqual(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) <= Tol
            && Mathf.Abs(a.g - b.g) <= Tol
            && Mathf.Abs(a.b - b.b) <= Tol
            && Mathf.Abs(a.a - b.a) <= Tol;
    }

    /// <summary>延迟重复注入，覆盖晚于本帧才创建的动态 UI（弹窗等）。</summary>
    private sealed class ReskinDriver : MonoBehaviour
    {
        private void Start()
        {
            Apply();
            StartCoroutine(Later(0.5f));
            StartCoroutine(Later(1.5f));
            StartCoroutine(Later(3f));
        }

        private IEnumerator Later(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            Apply();
        }
    }
}
