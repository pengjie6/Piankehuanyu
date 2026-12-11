using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 游戏内常显的金币数量。
///
/// 背景：原来唯一的金币数字挂在「过关结算 UI」(LevelCompletedUI) 里，
/// 而 GameManager 平时会把这个 UI SetActive(false)，所以游戏过程中玩家根本看不到金币。
/// 这里在常驻 Canvas 上单独建一条金币 HUD，美术直接复用工程里已有的两张图
/// （CoinHolderCorner 白胶囊、Coin 金币），不新增任何资源。
/// </summary>
public class CoinHud : MonoBehaviour
{
    private static CoinHud instance;

    // 尺寸与位置：贴屏幕左上角（喇叭正下方），用绝对锚点，跟画布宽度无关。
    // 之前用「顶边中心 + 偏移」，一旦画布的参考分辨率和竖屏不一致就会算偏，压到「跃过此浪」上。
    private const float PanelWidth = 236f;
    private const float PanelHeight = 74f;
    private const float OffsetX = 20f;      // 距屏幕左边
    private const float OffsetY = -104f;    // 距屏幕顶边（喇叭图标下方）

    private Text valueText;
    private GameManager manager;
    private int lastCoins = int.MinValue;

    public static void Ensure(GameObject context)
    {
        // 编辑器里每次重新编译都会把静态 instance 清空，旧的 CoinHud 对象却还挂在常驻 Canvas 上，
        // 于是又建一个新的 —— 屏幕上就出现两条金币条（旧的压在「跃过此浪」按钮上）。
        // 这里先按「是否挂在 HUD 画布上」判定，把多余的清掉，保证全局只有一条。
        CoinHud[] existing = Object.FindObjectsOfType<CoinHud>(true);
        Canvas hud = FindHudCanvas(context);
        if (hud == null)
        {
            return;
        }

        for (int i = 0; i < existing.Length; i++)
        {
            CoinHud other = existing[i];
            if (other == null)
            {
                continue;
            }
            bool sameCanvas = other.transform.parent == hud.transform;
            if (other == instance && sameCanvas)
            {
                return;   // 已经有一条挂在正确的画布上
            }
            Object.Destroy(other.gameObject);
        }
        instance = null;

        GameObject go = new GameObject("CoinHud", typeof(RectTransform));
        go.layer = hud.gameObject.layer;
        go.transform.SetParent(hud.transform, false);

        instance = go.AddComponent<CoinHud>();
        instance.Build();
    }

    /// <summary>
    /// UIManager 自己是挂在 MANAGERS_AND_UI 根节点下的，根节点不在任何 Canvas 里，
    /// 所以不能直接往上找。改为优先用「跳过本关」按钮所在的 Canvas（就是游戏 HUD 那一层，
    /// 竖屏 1080 宽）—— 用错画布会让金币条跑到「跃过此浪」按钮上。
    /// </summary>
    private static Canvas FindHudCanvas(GameObject context)
    {
        GameObject skipBtn = GameObject.Find("SkipLevelBtn");
        if (skipBtn != null)
        {
            Canvas hudCanvas = skipBtn.GetComponentInParent<Canvas>();
            if (hudCanvas != null)
            {
                return hudCanvas;
            }
        }

        Canvas canvas = context != null ? context.GetComponentInParent<Canvas>() : null;
        if (canvas != null)
        {
            return canvas;
        }

        foreach (Canvas c in Object.FindObjectsOfType<Canvas>())
        {
            if (c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return c;
            }
        }

        return null;
    }

    private void Build()
    {
        Sprite plateSprite = null;
        Sprite coinSprite = null;
        Sprite fallback = null;

        // 从工程里现成的 UI 图片上取 sprite，避免新增美术资源
        foreach (Image img in Resources.FindObjectsOfTypeAll<Image>())
        {
            if (img == null || img.sprite == null)
            {
                continue;
            }

            string n = img.gameObject.name;

            if (plateSprite == null && n == "CoinHolderCorner")
            {
                plateSprite = img.sprite;
            }
            else if (coinSprite == null && n == "Coin")
            {
                coinSprite = img.sprite;
            }

            if (fallback == null)
            {
                fallback = img.sprite;
            }
        }

        if (plateSprite == null)
        {
            plateSprite = fallback;
        }

        RectTransform self = transform as RectTransform;
        self.anchorMin = new Vector2(0f, 1f);
        self.anchorMax = new Vector2(0f, 1f);
        self.pivot = new Vector2(0f, 1f);
        self.anchoredPosition = new Vector2(OffsetX, OffsetY);
        self.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        Image bg = gameObject.AddComponent<Image>();
        bg.sprite = plateSprite;
        bg.type = Image.Type.Simple;
        bg.color = Color.white;
        bg.raycastTarget = false;

        if (coinSprite != null)
        {
            GameObject iconGo = new GameObject("CoinIcon", typeof(RectTransform));
            iconGo.layer = gameObject.layer;

            RectTransform iconRect = iconGo.transform as RectTransform;
            iconRect.SetParent(self, false);
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(50f, 2f);
            iconRect.sizeDelta = new Vector2(68f, 68f);

            Image icon = iconGo.AddComponent<Image>();
            icon.sprite = coinSprite;
            icon.color = Color.white;
            icon.raycastTarget = false;
        }

        GameObject textGo = new GameObject("CoinValue", typeof(RectTransform));
        textGo.layer = gameObject.layer;

        RectTransform textRect = textGo.transform as RectTransform;
        textRect.SetParent(self, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(92f, 0f);
        textRect.offsetMax = new Vector2(-10f, 0f);

        // 这里只显示阿拉伯数字，用内置字体即可（不依赖中文 TMP 字库）
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        valueText = textGo.AddComponent<Text>();
        valueText.font = font;
        valueText.fontSize = 50;
        valueText.fontStyle = FontStyle.Bold;
        valueText.alignment = TextAnchor.MiddleLeft;
        // 底板是深青色，数字必须是亮色才看得清（原来的深褐色数字压上去几乎看不见）
        valueText.color = new Color(0.98f, 1f, 0.97f, 1f);
        valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
        valueText.verticalOverflow = VerticalWrapMode.Overflow;
        valueText.raycastTarget = false;
        valueText.text = "0";
    }

    private void Update()
    {
        if (valueText == null)
        {
            return;
        }

        if (manager == null)
        {
            manager = GameManager.Instance;
        }

        int coins = manager != null ? manager.playerCoins : PlayerPrefs.GetInt("playercoins");

        if (coins != lastCoins)
        {
            lastCoins = coins;
            valueText.text = coins.ToString();
        }
    }
}
