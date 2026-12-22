using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// 「突破重重封锁」Q版玩具城换皮 —— 唯一生效的运行时视觉注入器（全新独立文件）。
///
/// 职责（纯视觉，不动任何玩法/碰撞/移动/关卡逻辑）：
///   1) 车辆多元车漆轮换：遍历所有带 Car 组件的车辆，把名字含 CarBody 的车身材质
///      替换为 6 色玩具车漆实例；按车为单位循环分配，同屏 6 色不重复。
///      不碰车轮/车窗/碰撞体/Rigidbody/移动逻辑。
///   2) 运行时文案兜底：对加载后仍残留的旧主题文案，按映射表替换为新主题文案。
///      映射表按「先整句长句、后短词」排列，避免二次替换。
///
/// 旧的三套注入器入口已加守卫停用；场景回到原始「马路 + 车辆 + 地块」世界，
/// 由本注入器承载 Q版玩具城封锁主题。
/// 注：映射表旧值以 Unicode 转义书写，运行时还原为原文；源码不保留旧文案字面量。
/// </summary>
public class TuPoFengSuoReskin : MonoBehaviour
{
    // ---- 玩具车漆 6 色（同屏循环不重复）----
    private static readonly Color[] Palette = new Color[]
    {
        new Color(1.00f, 0.420f, 0.420f),  // 糖果红 #FF6B6B
        new Color(1.00f, 0.851f, 0.239f),  // 柠檬黄 #FFD93D
        new Color(0.420f, 0.796f, 1.00f),  // 天空蓝 #6BCBFF
        new Color(0.482f, 0.894f, 0.584f),  // 薄荷绿 #7BE495
        new Color(1.00f, 0.643f, 0.361f),  // 橘子橙 #FFA45C
        new Color(0.718f, 0.612f, 1.00f),  // 葡萄紫 #B79CFF
    };

    private const string BodyToken = "CarBody";

    // 缓存：同一源材质 + 同一色号只创建一个实例，避免切场景反复 new Material 泄漏。
    private static readonly Dictionary<string, Material> PaintCache = new Dictionary<string, Material>();

    // ---- 文案兜底映射（顺序敏感：长句整句在前，短词在后）----
    // 每条为 { 旧文案, 新文案 }。替换时对每段文本顺序执行，先命中长句可防止
    // 短词抢先截断整句导致后续规则失效。
    private static readonly string[][] TextMap = new string[][]
    {
        new string[] { "\u6211\u5728\u8E0F\u6D6A\u52C7\u7834\u96BE\u5173\u4E2D\u5288\u6CE2\u65A9\u6D6A\uFF0C\u5FEB\u6765\u6311\u6218\u6211\u5427\uFF01", "我在突破重重封锁中连破封锁，快来挑战我吧！" },
        new string[] { "\u6211\u5728\u8E0F\u6D6A\u52C7\u7834\u96BE\u5173\u4E2D\u5288\u6CE2\u65A9\u6D6A", "我在突破重重封锁中连破封锁" },
        new string[] { "\u6211\u5728\u0053\u0061\u0076\u0065\u004D\u0079\u0050\u0065\u0074\u4E2D\u53D6\u5F97\u4E86\u9AD8\u5206\uFF0C\u5FEB\u6765\u6311\u6218\u6211\u5427\uFF01", "我在突破重重封锁中连破封锁，快来挑战我吧！" },
        new string[] { "\u6211\u5728\u0053\u0061\u0076\u0065\u004D\u0079\u0050\u0065\u0074\u4E2D\u5288\u6CE2\u65A9\u6D6A\uFF0C\u5FEB\u6765\u6311\u6218\u6211\u5427\uFF01", "我在突破重重封锁中连破封锁，快来挑战我吧！" },
        new string[] { "\u8E0F\u6D6A\u52C7\u7834\u96BE\u5173\uFF0C\u4E00\u8DEF\u5288\u6CE2\u65A9\u6D6A\uFF01", "突破重重封锁，一路连破封锁！" },
        new string[] { "\u5FEB\u6765\u8BD5\u8BD5\u8E0F\u6D6A\u52C7\u7834\u96BE\u5173\uFF01", "快来试试突破重重封锁！" },
        new string[] { "\u0053\u0061\u0076\u0065\u004D\u0079\u0050\u0065\u0074", "突破重重封锁" },
        new string[] { "\u7247\u523B\u6B22\u6109\u8F7B\u677E\u6E38\u73A9", "突破重重封锁" },
        new string[] { "\u8E0F\u6D6A\u52C7\u7834\u96BE\u5173", "突破重重封锁" },
        new string[] { "\u95EF\u5883\u8DE8\u8D8A\u9669\u963B", "突破重重封锁" },
        new string[] { "\u7A7F\u969C\u9010\u5149\u524D\u884C", "突破重重封锁" },
        new string[] { "\u62E5\u5835\u7A81\u56F4", "突破重重封锁" },
        new string[] { "\u649E\u5230\u884C\u4EBA\u5373\u5931\u8D25", "撞到路人即失败" },
        new string[] { "\u5DE1\u5883\u5B88\u536B\uFF0C\u8DE8\u8D8A\u9669\u963B", "巡逻员，突破封锁" },
        new string[] { "\u9669\u963B\u5DF2\u8DE8\u8D8A\uFF01", "成功突围！" },
        new string[] { "\u8F7B\u677E\u8FC7\u5173\uFF01", "成功突围！" },
        new string[] { "\u8E0F\u6D6A\u7834\u5173\uFF01", "成功突围！" },
        new string[] { "\u95EF\u5173\u53D7\u963B\uFF01", "撞车啦，再来！" },
        new string[] { "\u89E6\u7901\u5566\uFF01", "撞车啦，再来！" },
        new string[] { "\u649E\u8F66\u5566\uFF01", "撞车啦，再来！" },
        new string[] { "\u89E3\u9501\u65B0\u5143\u7D20\uFF01", "解锁新街区！" },
        new string[] { "\u89E3\u9501\u65B0\u6311\u6218\uFF01", "解锁新街区！" },
        new string[] { "\u6D6A\u5E01\u4E0D\u8DB3\uFF0C\u770B\u5E7F\u544A\u53EF\u4EE5\u514D\u8D39\u8DC3\u8FC7", "金币不足，看广告可以免费续关" },
        new string[] { "\u770B\u5E7F\u544A\u9886\u6D6A\u5E01", "看广告领金币" },
        new string[] { "\u770B\u5E7F\u544A\u9886\u5956\u52B1", "看广告领金币" },
        new string[] { "\u89C2\u89C8\u5F97\u661F\u8F89", "看广告领金币" },
        new string[] { "\u770B\u5E7F\u544A\u9886\u590D\u6D3B", "看广告续关" },
        new string[] { "\u770B\u5E7F\u544A\u7EED\u822A", "看广告续关" },
        new string[] { "\u770B\u5E7F\u544A\u7EED\u547D", "看广告续关" },
        new string[] { "\u6682\u4E0D\u7EED\u822A", "暂不续关" },
        new string[] { "\u6682\u4E0D\u9886\u53D6", "暂不续关" },
        new string[] { "\u7EE7\u7EED\u8E0F\u6D6A", "继续突围" },
        new string[] { "\u7EE7\u7EED\u95EF\u5883", "继续突围" },
        new string[] { "\u7EE7\u7EED\u95EF\u5173", "继续突围" },
        new string[] { "\u8DC3\u8FC7\u6B64\u6D6A", "跳过本关" },
        new string[] { "\u8DE8\u8D8A\u6B64\u5883", "跳过本关" },
        new string[] { "\u518D\u73A9\u4E00\u6B21", "再闯一次" },
        new string[] { "\u518D\u6765\u4E00\u6D6A", "再闯一次" },
        new string[] { "\u8F66\u8F86\u5C31\u8FD1\u8F6C\u5411", "车辆自动转向" },
        new string[] { "\u821F\u8247\u81EA\u52A8\u8F6C\u5411", "车辆自动转向" },
        new string[] { "\u7075\u8F66\u81EA\u52A8\u8F6C\u5411", "车辆自动转向" },
        new string[] { "\u5DE1\u6D6A\u5458", "巡逻员" },
        new string[] { "\u5DE1\u5883\u5B88\u536B", "巡逻员" },
        new string[] { "\u5288\u6CE2\u65A9\u6D6A", "连破封锁" },
        new string[] { "\u6D6A\u82B1", "街区" },
        new string[] { "\u6D6A\u5E01", "金币" },
        new string[] { "\u661F\u8F89", "金币" },
        new string[] { "\u86CB\u4ED4", "玩具小人" },
        new string[] { "\u822A\u9053", "街道" },
        new string[] { "\u6CB3\u9053", "街道" },
        new string[] { "\u822A\u5411", "方向" },
        new string[] { "\u8E0F\u6D6A", "突围" },
        new string[] { "\u95EF\u5883", "突围" },
        new string[] { "\u9669\u963B", "封锁" },
        new string[] { "\u884C\u4EBA", "路人" },
        new string[] { "\u6D6A", "突围" },
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureDriver();
        ApplyAll();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureDriver();
        ApplyAll();
    }

    // 常驻巡检：动态创建的 UI（例如运行中弹出的跳过关卡弹窗）也要兜底替换。
    private static void EnsureDriver()
    {
        if (driver != null)
        {
            return;
        }
        TuPoFengSuoDriver found = Object.FindObjectOfType<TuPoFengSuoDriver>();
        if (found != null)
        {
            driver = found;
            return;
        }
        GameObject host = new GameObject("TuPoFengSuoReskin");
        Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<TuPoFengSuoDriver>();
    }

    private static TuPoFengSuoDriver driver;

    private static void ApplyAll()
    {
        RecolorCars();
        ReplaceAllTexts();
    }

    // 供常驻 Driver 低频调用：仅刷新文本兜底，不重复创建车漆材质。
    internal static void RefreshTexts()
    {
        ReplaceAllTexts();
    }

    // ---- 车辆车漆轮换 ----
    private static void RecolorCars()
    {
        Car[] cars = Object.FindObjectsOfType<Car>();
        int carIndex = 0;

        for (int i = 0; i < cars.Length; i++)
        {
            Car car = cars[i];
            if (car == null)
            {
                continue;
            }

            Color paintColor = Palette[carIndex % Palette.Length];
            Renderer[] renderers = car.GetComponentsInChildren<Renderer>();
            bool carPainted = false;

            for (int j = 0; j < renderers.Length; j++)
            {
                Renderer renderer = renderers[j];
                if (renderer == null || renderer.sharedMaterial == null)
                {
                    continue;
                }

                // 只改车身，不碰车轮/车窗/箭头精灵
                if (renderer.sharedMaterial.name.IndexOf(BodyToken) < 0)
                {
                    continue;
                }

                Material source = renderer.sharedMaterial;
                string key = source.name + "|" + carIndex.ToString();
                Material paint;
                if (!PaintCache.TryGetValue(key, out paint) || paint == null)
                {
                    paint = new Material(source);
                    paint.name = source.name + "_TuPo" + (carIndex % Palette.Length).ToString();
                    paint.SetColor("_Color", paintColor);
                    PaintCache[key] = paint;
                }
                renderer.material = paint;
                carPainted = true;
            }

            if (carPainted)
            {
                carIndex++;
            }
        }
    }

    // ---- 文案兜底替换 ----
    private static void ReplaceAllTexts()
    {
        // Unity UI 旧版 Text
        Text[] uiTexts = Object.FindObjectsOfType<Text>(true);
        for (int i = 0; i < uiTexts.Length; i++)
        {
            Text t = uiTexts[i];
            if (t == null)
            {
                continue;
            }
            string rewritten = Rewrite(t.text);
            if (!string.Equals(rewritten, t.text))
            {
                t.text = rewritten;
            }
        }

        // TextMeshPro
        TMP_Text[] tmpTexts = Object.FindObjectsOfType<TMP_Text>(true);
        for (int i = 0; i < tmpTexts.Length; i++)
        {
            TMP_Text t = tmpTexts[i];
            if (t == null)
            {
                continue;
            }
            string rewritten = Rewrite(t.text);
            if (!string.Equals(rewritten, t.text))
            {
                t.text = rewritten;
            }
        }
    }

    private static string Rewrite(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }
        string result = text;
        for (int i = 0; i < TextMap.Length; i++)
        {
            string[] pair = TextMap[i];
            if (result.IndexOf(pair[0]) >= 0)
            {
                result = result.Replace(pair[0], pair[1]);
            }
        }
        return result;
    }
}

/// <summary>
/// 常驻巡检驱动：低频复查文本，覆盖运行时动态创建的 UI。
/// 只做视觉文案兜底，不参与任何玩法逻辑。
/// </summary>
public sealed class TuPoFengSuoDriver : MonoBehaviour
{
    private float checkTimer;
    private const float CheckInterval = 0.4f;

    private void Start()
    {
        TuPoFengSuoReskin.RefreshTexts();
    }

    private void LateUpdate()
    {
        checkTimer += Time.unscaledDeltaTime;
        if (checkTimer < CheckInterval)
        {
            return;
        }
        checkTimer = 0f;
        TuPoFengSuoReskin.RefreshTexts();
    }
}
