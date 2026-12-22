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
    // 深色字（原本就压在浅色/金色底上的文案，例如顶部那个米黄按钮）
    private static readonly Color InkDeep = new Color(0.02f, 0.10f, 0.14f, 1f);
    // 浅色字的提亮目标
    private static readonly Color FoamBright = new Color(0.98f, 1.00f, 0.99f, 1f);
    // 浅色描边（给深色字做一圈极淡的亮边，浅底上也能"立"起来）
    private static readonly Color HaloLight = new Color(1f, 1f, 0.97f, 0.55f);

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
        if (true) return; // 20261221 换皮停用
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
            // 单个对象出错绝不能中断整轮注入：否则后面的 UI 全都保持旧样式
            try
            {
                ApplyText(graphic);
                ApplyColor(graphic);
                ApplySprite(graphic);
            }
            catch (System.Exception)
            {
            }
        }
        TealizeWorld();
        FitVisibleTexts();
        CenterBannerTitles();
        EnlargeTopHud();
        EnlargeSideEntry();
        // 切关卡会重建 HUD Canvas，金币条要跟着补回来（内部保证全局只有一条）。
        // 只在关卡内（有「跃过此浪」按钮）才建，避免主菜单上凭空多一条。
        GameObject skipBtn = GameObject.Find("SkipLevelBtn");
        if (skipBtn != null)
        {
            CoinHud.Ensure(skipBtn);
        }
    }

    /// <summary>
    /// 结算横幅的大标题（「踏浪破关！」「踏浪勇破难关」这类）强制水平/垂直居中，
    /// 并在比底板宽时按比例缩字号 —— 它们靠父级 localScale 放大，字号一变大就顶出底板。
    /// </summary>
    private static void CenterBannerTitles()
    {
        TMP_Text[] tmps = Resources.FindObjectsOfTypeAll<TMP_Text>();
        for (int i = 0; i < tmps.Length; i++)
        {
            TMP_Text t = tmps[i];
            if (t == null || !t.gameObject.scene.IsValid() || !t.gameObject.activeInHierarchy)
            {
                continue;
            }
            if (string.IsNullOrEmpty(t.text) || !t.text.Contains("破关"))
            {
                continue;
            }

            t.horizontalAlignment = HorizontalAlignmentOptions.Center;
            t.verticalAlignment = VerticalAlignmentOptions.Middle;

            RectTransform rect = t.rectTransform;
            RectTransform parent = rect.parent as RectTransform;
            if (parent == null || parent.rect.width < 1f)
            {
                continue;
            }

            float maxWidth = parent.rect.width * 0.92f;
            for (int k = 0; k < 10; k++)
            {
                t.ForceMeshUpdate(false, false);
                if (t.preferredWidth <= maxWidth || t.fontSize <= 6f)
                {
                    break;
                }
                t.fontSize *= 0.92f;
            }
            // 居中的文字不受 rect 宽度影响，但 rect 若被异步改过位置，这里顺手把偏移抹平
            Vector2 pos = rect.anchoredPosition;
            if (Mathf.Abs(pos.x) > 0.01f)
            {
                rect.anchoredPosition = new Vector2(0f, pos.y);
            }
        }
    }

    private const float SideEntryFactor = 1.5f;

    /// <summary>场景里那颗「侧边栏」六边形小图标（cebianBtn）放大一点，手指更好点。</summary>
    private static void EnlargeSideEntry()
    {
        GameObject go = GameObject.Find("cebianBtn");
        if (go == null)
        {
            return;
        }
        RectTransform rt = go.transform as RectTransform;
        if (rt == null)
        {
            return;
        }
        if (!HudScaled.Add(rt.GetInstanceID()))
        {
            return;   // 已经放大过
        }
        Vector3 s = rt.localScale;
        rt.localScale = new Vector3(s.x * SideEntryFactor, s.y * SideEntryFactor, s.z);
        KeepInsideScreen(rt, go.GetComponentInParent<Canvas>());
    }

    private const float HudFactor = 1.16f;

    // 已放大过的控件（InstanceID）——Apply 会重复调用，同一控件只放大一次
    private static readonly HashSet<int> HudScaled = new HashSet<int>();

    /// <summary>
    /// 顶部 HUD 整体放大一档：喇叭图标、金币数量、第 N 浪横幅、跃过此浪、看广告领浪币。
    /// 全部按"看到的文字 / 图片"反查控件根节点，不依赖 GameObject 名字（很多是代码里动态建的）。
    /// </summary>
    private static void EnlargeTopHud()
    {
        TMP_Text[] tmps = Resources.FindObjectsOfTypeAll<TMP_Text>();
        for (int i = 0; i < tmps.Length; i++)
        {
            TMP_Text t = tmps[i];
            if (t == null || !t.gameObject.scene.IsValid() || !t.gameObject.activeInHierarchy)
            {
                continue;
            }
            if (IsHudLabel(t.text))
            {
                ScaleUp(PlateRoot(t.rectTransform), t.canvas);
            }
        }

        Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
        for (int i = 0; i < texts.Length; i++)
        {
            Text t = texts[i];
            if (t == null || !t.gameObject.scene.IsValid() || !t.gameObject.activeInHierarchy)
            {
                continue;
            }
            if (IsHudLabel(t.text))
            {
                ScaleUp(t.rectTransform.parent as RectTransform, t.canvas);
            }
        }

        // 纯图标按钮没有文字，就按贴图名认（工程里就是 SoundOn / SoundOff）
        Image[] images = Resources.FindObjectsOfTypeAll<Image>();
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null || img.sprite == null || !img.gameObject.scene.IsValid()
                || !img.gameObject.activeInHierarchy)
            {
                continue;
            }
            string n = img.sprite.name;
            if (n == "SoundOn" || n == "SoundOff")
            {
                ScaleUp(img.rectTransform, img.canvas);
            }
        }
    }

    private static bool IsHudLabel(string s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return false;
        }
        if (s.Contains("跃过") || s.Contains("跳过"))
        {
            return true;
        }
        if (s.Contains("看广告") && s.Contains("浪币"))
        {
            return true;
        }
        return s.Contains("第") && s.Contains("浪");
    }

    /// <summary>从文字往上找"带底板的那一层"，就是按钮/横幅本体。</summary>
    private static RectTransform PlateRoot(RectTransform textRect)
    {
        if (textRect == null)
        {
            return null;
        }
        Transform t = textRect.parent;
        for (int i = 0; i < 3 && t != null; i++)
        {
            if (t.GetComponent<Image>() != null)
            {
                return t as RectTransform;
            }
            t = t.parent;
        }
        return textRect.parent as RectTransform;
    }

    private static void ScaleUp(RectTransform rt, Canvas canvas)
    {
        if (rt == null)
        {
            return;
        }
        if (!HudScaled.Add(rt.GetInstanceID()))
        {
            return;   // 已经放大过
        }
        Vector3 s = rt.localScale;
        rt.localScale = new Vector3(s.x * HudFactor, s.y * HudFactor, s.z);
        KeepInsideScreen(rt, canvas);
    }

    /// <summary>放大后别顶出屏幕：越界就往回收一点（贴边元素如喇叭、跃过此浪最需要）。</summary>
    private static void KeepInsideScreen(RectTransform rt, Canvas canvas)
    {
        if (rt == null || canvas == null)
        {
            return;
        }
        RectTransform root = canvas.transform as RectTransform;
        if (root == null)
        {
            return;
        }

        Bounds b = new Bounds();
        Rect cr = new Rect();
        try
        {
            b = RectTransformUtility.CalculateRelativeRectTransformBounds(root, rt);
            cr = root.rect;
        }
        catch (System.Exception)
        {
            return;
        }

        const float pad = 6f;
        float dx = 0f;
        float dy = 0f;
        if (b.max.x > cr.xMax - pad) dx = (cr.xMax - pad) - b.max.x;
        else if (b.min.x < cr.xMin + pad) dx = (cr.xMin + pad) - b.min.x;
        if (b.max.y > cr.yMax - pad) dy = (cr.yMax - pad) - b.max.y;
        else if (b.min.y < cr.yMin + pad) dy = (cr.yMin + pad) - b.min.y;

        if (Mathf.Abs(dx) > 240f || Mathf.Abs(dy) > 240f)
        {
            return;   // 数值离谱说明父级有缩放/旋转，宁可不挪也不要挪飞
        }
        if (Mathf.Abs(dx) > 0.01f || Mathf.Abs(dy) > 0.01f)
        {
            rt.anchoredPosition += new Vector2(dx, dy);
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
            // 注意：只把「正文级」的小字抬到 24。结算横幅的标题原本是 11.5 号，
            // 靠 Banner 的 localScale=14 放大，强行改成 24 会让文字比底板宽一倍，
            // 顶出胶囊、看起来"没居中"。所以 18 号以下的标题保持原字号。
            if (tmp.fontSize >= 18f && tmp.fontSize < 24f)
            {
                tmp.fontSize = 24f;
            }
            // 只做"同方向加强"：原本是浅色字就提到接近纯白（配深色描边），
            // 原本是深色字就压到近黑（配淡亮边）。原来的 bug 是把深色字也刷成白色，
            // 压在米黄/浅青底上直接糊成一片 —— 这才是"文字不够明显"的根因。
            StyleTmp(tmp);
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
            if (legacy.fontSize >= 18 && legacy.fontSize < 24)
            {
                legacy.fontSize = 24;
            }
            bool light = UseLightInk(legacy);
            legacy.color = light ? Tint(legacy.color, FoamBright) : Tint(legacy.color, InkDeep);
            legacy.fontStyle = FontStyle.Bold;

            Outline outline = legacy.GetComponent<Outline>();
            if (outline == null)
            {
                outline = legacy.gameObject.AddComponent<Outline>();
            }
            // 浅色字配深描边（越亮越要描），深色字配一圈淡亮边，两种底都清楚
            outline.effectColor = light ? TextOutline : HaloLight;
            float d = light ? 2.4f : 1.3f;
            outline.effectDistance = new Vector2(d, -d);
        }
    }

    /// <summary>
    /// 给一段 TMP 文字做"同方向加强"。
    /// 注意 outlineWidth 的坑：TMP 的 setter 会走 SetOutlineThickness → m_canvasRenderer.SetMaterial，
    /// 而隐藏的弹窗（对象还没 Awake/OnEnable）里 m_canvasRenderer 还是 null，直接 NullReferenceException。
    /// 所以先判 activeInHierarchy，再兜 try/catch；颜色/加粗不依赖 CanvasRenderer，任何时候都能设。
    /// </summary>
    private static void StyleTmp(TMP_Text tmp)
    {
        bool light = UseLightInk(tmp);
        tmp.color = light ? Tint(tmp.color, FoamBright) : Tint(tmp.color, InkDeep);
        tmp.fontStyle = tmp.fontStyle | FontStyles.Bold;

        if (!tmp.gameObject.activeInHierarchy || tmp.font == null)
        {
            return;   // 等它被激活后由巡检补上描边
        }
        try
        {
            tmp.outlineWidth = light ? 0.20f : 0.10f;
            tmp.outlineColor = light ? new Color32(3, 22, 30, 255) : new Color32(252, 255, 250, 160);
        }
        catch (System.Exception)
        {
        }
    }

    /// <summary>
    /// 决定这段文字该用"亮字"还是"深字"。之前只看原字色亮度，结果把深青按钮上的深褐数字
    /// 压得更深（(5,25,36) 压在 (7,44,60) 上），几乎完全看不见。
    /// 现在先看文字身后那块底板的平均亮度：深底一律亮字，浅底一律深字。
    /// </summary>
    private static bool UseLightInk(Graphic text)
    {
        float plate = PlateLuminance(text);
        if (plate >= 0f)
        {
            return plate < 0.48f;
        }
        // 没有底板（直接压在 3D 场景上）：按亮字处理，比压深更安全
        return true;
    }

    /// <summary>文字身后那块 Image 的平均亮度；没有底板返回 -1。</summary>
    private static float PlateLuminance(Graphic text)
    {
        Transform t = text.transform.parent;
        for (int i = 0; i < 4 && t != null; i++)
        {
            Image img = t.GetComponent<Image>();
            if (img != null && img.enabled && img.sprite != null)
            {
                return SpriteLuminance(img.sprite);
            }
            t = t.parent;
        }
        return -1f;
    }

    private static readonly Dictionary<int, float> PlateLumCache = new Dictionary<int, float>();

    /// <summary>
    /// 取 sprite 的平均亮度：把纹理缩到 8x8 再读像素（sprite 一般不可读，直接 GetPixels 会炸）。
    /// 每个 sprite 只算一次，之后走缓存。
    /// </summary>
    private static float SpriteLuminance(Sprite sprite)
    {
        int id = sprite.GetInstanceID();
        float cached;
        if (PlateLumCache.TryGetValue(id, out cached))
        {
            return cached;
        }

        float value = -1f;
        RenderTexture rt = null;
        Texture2D tex = null;
        RenderTexture previous = RenderTexture.active;
        try
        {
            rt = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(sprite.texture, rt);
            RenderTexture.active = rt;

            tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0f, 0f, 8f, 8f), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;

            Color[] px = tex.GetPixels();
            float sum = 0f;
            float weight = 0f;
            for (int i = 0; i < px.Length; i++)
            {
                float a = px[i].a;
                if (a <= 0.06f)
                {
                    continue;
                }
                sum += Luminance(px[i]) * a;
                weight += a;
            }
            if (weight > 0.02f)
            {
                value = sum / weight;
            }
        }
        catch (System.Exception)
        {
            value = -1f;
        }
        finally
        {
            RenderTexture.active = previous;
            if (rt != null)
            {
                RenderTexture.ReleaseTemporary(rt);
            }
            if (tex != null)
            {
                Object.Destroy(tex);
            }
        }

        PlateLumCache[id] = value;
        return value;
    }

    /// <summary>把颜色往目标色拉 70%，保留一点原色相；透明度不低于 0.92（避免"灰蒙蒙看不清"）。</summary>
    private static Color Tint(Color c, Color target)
    {
        const float k = 0.7f;
        return new Color(
            Mathf.Lerp(c.r, target.r, k),
            Mathf.Lerp(c.g, target.g, k),
            Mathf.Lerp(c.b, target.b, k),
            Mathf.Max(c.a, 0.92f));
    }

    private static float Luminance(Color c)
    {
        return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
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
        // 深褐墨色原本就是"浅底上的字"，不能刷白（刷白就糊在米黄/浅青底上看不清），压深即可
        if (Nearly(c, OldInk)) return InkDeep;
        if (Nearly(c, OldDeepPurple)) return Foam;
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
            bool changed = !string.Equals(rewritten, tmp.text);
            if (changed)
            {
                tmp.text = rewritten;
            }
            // 运行时才弹出/刚被激活的文字（描边仍是 0）补一次样式，别让它退回旧观感
            if (changed || tmp.outlineWidth <= 0.001f)
            {
                try
                {
                    StyleTmp(tmp);
                }
                catch (System.Exception)
                {
                }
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
