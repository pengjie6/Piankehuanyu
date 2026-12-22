using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 「踏浪勇破难关」3D 河道换皮注入器（独立新文件）。
///
/// 玩法映射（只换视觉，不动任何玩法逻辑 / 碰撞判定）：
/// - 原来的「马路」(Road 材质) 现在是「河道」——船行驶的区域；
/// - 原来的「地块」(Land 材质) 现在是「河岸」——船不走的地方；
/// - 原来的「车」现在是「冲锋小舟」（程序化建模的真船体网格）；
/// - 原来的「巡逻行人」现在是「游泳的人」（浮在水面），碰撞判定原样保留——撞到仍算失败。
///
/// 约束：不改现有代码 / prefab / 场景 / .meta / OPS 配置；
///       不碰碰撞体、Rigidbody、Animator、Car/Pedestrian 的移动与判定逻辑。
/// </summary>
public static class CoastalWorldReskin
{
    // ---- 河道 / 河岸 / 船 ----
    private static readonly Color RiverColor = new Color(0.045f, 0.40f, 0.62f, 1f);
    private static readonly Color BankColor = new Color(0.42f, 0.62f, 0.36f, 1f);
    private static readonly Color BankSand = new Color(0.78f, 0.70f, 0.45f, 1f);
    private static readonly Color LaneColor = new Color(0.80f, 0.94f, 0.92f, 1f);
    private static readonly Color EscapeColor = new Color(1f, 0.76f, 0.30f, 1f);

    // 船：奶油白船体 + 深色轮廓边 + 橙驾驶舱，和蓝色河道形成强对比，俯视一眼就是船
    private static readonly Color HullColor = new Color(1f, 0.93f, 0.78f, 1f);
    private static readonly Color RimColor = new Color(0.06f, 0.20f, 0.28f, 1f);
    private static readonly Color DeckColor = new Color(0.06f, 0.26f, 0.36f, 1f);
    private static readonly Color CabinColor = new Color(1f, 0.46f, 0.16f, 1f);
    private static readonly Color TrimColor = new Color(0.05f, 0.60f, 0.70f, 1f);
    private static readonly Color FoamColor = new Color(0.88f, 1f, 0.98f, 1f);

    private static readonly Color SwimSkin = new Color(1f, 0.80f, 0.60f, 1f);
    private static readonly Color SwimCap = new Color(0.98f, 0.32f, 0.30f, 1f);
    private static readonly Color SwimRingA = new Color(1f, 0.45f, 0.20f, 1f);
    private static readonly Color SwimRingB = new Color(1f, 0.92f, 0.35f, 1f);

    private const string BoatTag = "CoastalBoatVisual";
    private const string SwimmerTag = "CoastalSwimmerVisual";
    private const string ArrowTag = "CoastalArrowVisual";

    private static Material hullMat;
    private static Material rimMat;
    private static Material deckMat;
    private static Material cabinMat;
    private static Material trimMat;
    private static Material foamMat;
    private static Material skinMat;
    private static Material capMat;
    private static Material ringAMat;
    private static Material ringBMat;
    private static Texture2D riverTexture;
    private static Material roadAsset;
    private static Mesh cachedHull;
    private static CoastalDriver driver;
    // 被隐藏的原始箭头精灵：巡检时若被游戏重新打开，再关掉一次
    private static readonly List<SpriteRenderer> hiddenOriginals = new List<SpriteRenderer>();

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
        if (driver != null) return;
        CoastalDriver found = Object.FindObjectOfType<CoastalDriver>();
        if (found != null) { driver = found; return; }
        GameObject host = new GameObject("CoastalWorldReskin");
        Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<CoastalDriver>();
    }

    internal static void Apply()
    {
        BuildMaterials();
        ApplySharedMaterials();
        ApplyVisuals();
    }

    private static Material Make(Color color)
    {
        // 用项目里 Land/Road 已验证的 Standard（不透明）——它们渲染的颜色分毫不差；
        // 内置 "Unlit/Color" 在本项目里渲染异常（白色系被染成青色），弃用。
        Shader shader = Shader.Find("Standard");
        if (shader == null && roadAsset != null) shader = roadAsset.shader;
        if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material m = new Material(shader);
        m.name = "Coastal_" + ((int)(color.r * 255)) + "_" + ((int)(color.g * 255)) + "_" + ((int)(color.b * 255));
        if (m.HasProperty("_Color")) m.color = color;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        // 加一点自发光：即使场景光照偏暗也保持颜色鲜亮，不会发黑
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 0.35f);
        }
        return m;
    }

    private static void BuildMaterials()
    {
        if (hullMat != null) return;
        hullMat = Make(HullColor);
        rimMat = Make(RimColor);
        deckMat = Make(DeckColor);
        cabinMat = Make(CabinColor);
        trimMat = Make(TrimColor);
        foamMat = Make(FoamColor);
        skinMat = Make(SwimSkin);
        capMat = Make(SwimCap);
        ringAMat = Make(SwimRingA);
        ringBMat = Make(SwimRingB);
        riverTexture = BuildRiverTexture();
    }

    /// <summary>
    /// 关键映射：Road 材质 = 河道（蓝），Land 材质 = 河岸（绿）。
    /// 两者色相差异大，一眼分清哪里能行船、哪里是岸。
    /// </summary>
    private static void ApplySharedMaterials()
    {
        roadAsset = null;
        Material[] all = Resources.FindObjectsOfTypeAll<Material>();
        for (int i = 0; i < all.Length; i++)
        {
            Material m = all[i];
            if (m == null) continue;
            Color target;
            bool hit = true;
            switch (m.name)
            {
                case "Road": target = RiverColor; roadAsset = m; break;    // 马路 -> 河道
                case "Land": target = BankColor; break;                    // 地块 -> 河岸
                case "Land_Border": target = BankSand; break;              // 岸线 -> 沙滩
                case "LaneLineMat": target = LaneColor; break;             // 车道线 -> 水面航标
                case "EscapeTrigger": target = EscapeColor; break;
                default: hit = false; target = Color.white; break;
            }
            if (!hit) continue;
            if (m.HasProperty("_Color")) m.color = target;

            if (roadAsset == m)
            {
                // 河道：水波纹理 + 微微自发光，颜色稳稳的蓝
                if (riverTexture != null)
                {
                    m.mainTexture = riverTexture;
                    m.mainTextureScale = new Vector2(3f, 3f);
                }
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.62f);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", RiverColor * 0.35f);
                }
            }
        }
    }

    private static void ApplyVisuals()
    {
        HideRoadPaint();
        Car[] cars = Object.FindObjectsOfType<Car>();
        for (int i = 0; i < cars.Length; i++) BuildBoat(cars[i].gameObject);
        Pedestrian[] peds = Object.FindObjectsOfType<Pedestrian>();
        for (int i = 0; i < peds.Length; i++) BuildSwimmer(peds[i].gameObject);
        BuildRiverFoam();
    }

    /// <summary>隐藏车道虚线与斑马线——河里不该有马路标线。按对象名 + 按 LaneLineMat 材质双重保险。</summary>
    private static void HideRoadPaint()
    {
        Renderer[] renderers = Object.FindObjectsOfType<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            string n = renderers[i].gameObject.name;
            bool byName = n == "RoadLine" || n == "RoadLines" || n == "CrossRoadLines";
            Material sm = renderers[i].sharedMaterial;
            bool byMat = sm != null && sm.name.StartsWith("LaneLineMat");
            if (byName || byMat) renderers[i].enabled = false;
        }
    }

    /// <summary>沿河道(Road)边缘铺细白浪花，强化"这是河不是马路"的观感；固定小尺寸，不覆盖水面。</summary>
    private static void BuildRiverFoam()
    {
        if (GameObject.Find("RiverFoamRoot") != null) return;
        GameObject root = new GameObject("RiverFoamRoot");

        Renderer[] renderers = Object.FindObjectsOfType<Renderer>();
        int made = 0;
        for (int i = 0; i < renderers.Length && made < 220; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.gameObject.activeInHierarchy) continue;
            Material m = r.sharedMaterial;
            if (m == null || m.name != "Road") continue;   // 只沿河道铺
            Bounds b = r.bounds;
            if (b.size.x < 0.3f || b.size.z < 0.3f) continue;

            // 沿两条长边，每 0.9 单位放一小簇白沫
            bool alongZ = b.size.z >= b.size.x;
            float length = alongZ ? b.size.z : b.size.x;
            int steps = Mathf.Clamp(Mathf.FloorToInt(length / 0.6f), 1, 60);
            for (int s = 0; s <= steps && made < 220; s++)
            {
                float f = s / (float)steps;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pos = alongZ
                        ? new Vector3(b.center.x + side * b.extents.x, b.max.y + 0.02f, Mathf.Lerp(b.min.z, b.max.z, f))
                        : new Vector3(Mathf.Lerp(b.min.x, b.max.x, f), b.max.y + 0.02f, b.center.z + side * b.extents.z);
                    GameObject foam = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.Destroy(foam.GetComponent<Collider>());
                    foam.name = "RiverFoam";
                    foam.transform.SetParent(root.transform, true);
                    foam.transform.position = pos;
                    foam.transform.localScale = new Vector3(0.16f, 0.02f, 0.16f);
                    foam.GetComponent<MeshRenderer>().sharedMaterial = foamMat;
                    made++;
                    if (made >= 160) break;
                }
            }
        }
    }

    private static bool HasVisual(GameObject root, string tag)
    {
        if (root == null) return false;
        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != root && children[i].name == tag) return true;
        }
        return false;
    }

    /// <summary>
    /// 把出租车换成冲锋小舟：禁用原模型渲染，按原车包围盒自适应生成大小合适的船。
    /// 所有部件挂在一个"归一化"子节点下（局部 1 单位 = 世界 1 单位），避免父级缩放干扰。
    /// </summary>
    private static void BuildBoat(GameObject car)
    {
        if (car == null || HasVisual(car, BoatTag)) return;

        // 先量原车网格的世界包围盒（用于定船的大小），再隐藏原模型渲染
        Bounds cb = new Bounds(car.transform.position, Vector3.zero);
        bool has = false;
        Renderer[] renderers = car.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
            {
                cb.Encapsulate(r.bounds);
                has = true;
                r.enabled = false;   // 只隐藏网格渲染，保留 Animator / Collider / 箭头 SpriteRenderer
            }
        }
        float carLen = has ? Mathf.Max(cb.size.x, cb.size.z) : 2.0f;
        float L = Mathf.Clamp(carLen * 0.95f, 1.0f, 3.0f);    // 船长（世界单位，比上一版小一档）
        float W = L * 0.36f;                                  // 船宽

        Transform root = car.transform;
        Vector3 ls = root.lossyScale;

        // 归一化容器：局部单位 = 世界单位
        GameObject boatRoot = new GameObject(BoatTag);
        boatRoot.transform.SetParent(root, false);
        boatRoot.transform.localScale = new Vector3(
            ls.x != 0f ? 1f / ls.x : 1f, ls.y != 0f ? 1f / ls.y : 1f, ls.z != 0f ? 1f / ls.z : 1f);
        boatRoot.transform.localPosition = new Vector3(0f, 0.04f / (ls.y != 0f ? ls.y : 1f), 0f);

        // 深色轮廓船体（比白船体大一圈、略矮）：给船描一圈清晰的边，
        // 既让轮廓醒目，又让相邻两艘船在视觉上分开不黏连
        GameObject rim = new GameObject("HullRim");
        rim.transform.SetParent(boatRoot.transform, false);
        rim.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        rim.transform.localScale = new Vector3((W * 1.32f) / 0.84f, (L / 2.4f) * 0.85f, (L * 1.14f) / 2.4f);
        MeshFilter rmf = rim.AddComponent<MeshFilter>();
        rmf.sharedMesh = GetHullMesh();
        MeshRenderer rmr = rim.AddComponent<MeshRenderer>();
        rmr.sharedMaterial = rimMat;

        // 船形轮廓网格（局部尺寸 2.4×0.84），按 L/W 缩放
        GameObject hull = new GameObject("Hull");
        hull.transform.SetParent(boatRoot.transform, false);
        hull.transform.localPosition = Vector3.zero;
        hull.transform.localScale = new Vector3(W / 0.84f, L / 2.4f, L / 2.4f);
        MeshFilter mf = hull.AddComponent<MeshFilter>();
        mf.sharedMesh = GetHullMesh();
        MeshRenderer mr = hull.AddComponent<MeshRenderer>();
        mr.sharedMaterial = hullMat;

        float deckTop = 0.30f * (L / 2.4f);

        // 橙色驾驶舱（船尾偏中）
        Part(PrimitiveType.Cube, BoatTag, boatRoot.transform,
            new Vector3(0f, deckTop + 0.11f, -L * 0.16f), new Vector3(W * 0.55f, 0.22f, L * 0.26f), cabinMat);
        // 深色挡风条（驾驶舱前方）
        Part(PrimitiveType.Cube, BoatTag, boatRoot.transform,
            new Vector3(0f, deckTop + 0.15f, -L * 0.16f + L * 0.16f), new Vector3(W * 0.50f, 0.06f, L * 0.05f), deckMat);
        // 船头不再放破浪白沫小球（俯视下就是两个多余的圆点）
        // 不再放船尾尾流方块：它们拖在船后把相邻两艘船"黏"在一起，全部移除

        // 方向箭头（第三次返工，这次彻底解决"偏"的问题）：
        // 1) 偏移的根源有两个 —— 精灵轴心在左下角(0,0)（图形整体偏在第一象限）；
        //    以及上一版为了躲开驾驶舱遮挡把箭头抬到 0.62 高，斜俯视镜头下"抬高"= 屏幕上整体上移。
        // 2) 现在改用"精灵自身网格顶点"算出图形真实中心，按中心对齐船体原点，数学上不可能偏；
        // 3) 高度只留甲板上方 0.02，配合 TaLang/ArrowOverlay 材质（ZTest Always）永远画在最上层，
        //    所以不用再抬高躲遮挡，也就没有"抬高带来的视觉位移"。
        SpriteRenderer[] sprites = car.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < sprites.Length; i++)
        {
            SpriteRenderer src = sprites[i];
            if (src == null || src.sprite == null) continue;
            if (src.gameObject.name == ArrowTag) continue;   // 跳过自己造的副本

            Vector2 glyphCenter;
            Vector2 glyphSize;
            GlyphBounds(src.sprite, out glyphCenter, out glyphSize);
            if (glyphSize.y < 0.0001f) glyphSize.y = Mathf.Max(src.sprite.rect.height / 100f, 0.0001f);
            if (glyphSize.x < 0.0001f) glyphSize.x = Mathf.Max(src.sprite.rect.width / 100f, 0.0001f);

            GameObject go = new GameObject(ArrowTag);
            go.transform.SetParent(boatRoot.transform, false);
            go.transform.rotation = src.transform.rotation;   // 沿用原朝向（含 90° 平躺角度）

            // 尺寸：图形实际长度 ≈ 船长的 62%（明显看得见，又绝不比船大）
            float k = (L * 0.62f) / Mathf.Max(glyphSize.y, 0.0001f);
            go.transform.localScale = new Vector3(k, k, 1f);

            SpriteRenderer nr = go.AddComponent<SpriteRenderer>();
            nr.sprite = src.sprite;
            nr.color = src.color;
            nr.flipX = src.flipX;
            nr.flipY = src.flipY;
            nr.sortingOrder = 100;                             // 画在船体之上
            Material am = ArrowMaterial();
            if (am != null) nr.sharedMaterial = am;

            // 精确居中：图形中心（精灵本地坐标，轴心为原点）→ 世界偏移 → 目标点减去偏移
            float cx = glyphCenter.x * (src.flipX ? -1f : 1f) * k;
            float cy = glyphCenter.y * (src.flipY ? -1f : 1f) * k;
            Vector3 target = boatRoot.transform.TransformPoint(new Vector3(0f, deckTop + 0.02f, 0f));
            go.transform.position = target - go.transform.rotation * new Vector3(cx, cy, 0f);

            src.enabled = false;                // 藏掉原始箭头
            if (!hiddenOriginals.Contains(src)) hiddenOriginals.Add(src);
        }

        DumpDiag(car, L);
    }

    private static Material arrowMat;

    /// <summary>
    /// 箭头材质：TaLang/ArrowOverlay（ZTest Always），天生画在一切之上，
    /// 于是箭头可以贴着甲板放、不必抬高躲遮挡 —— 抬高在斜俯视镜头里就是"整体上移"，永远对不准。
    /// </summary>
    private static Material ArrowMaterial()
    {
        if (arrowMat != null) return arrowMat;
        Shader sh = Shader.Find("TaLang/ArrowOverlay");
        if (sh == null) return null;   // 找不到就退回 SpriteRenderer 默认材质（仍居中，只是会被驾驶舱挡住一点）
        arrowMat = new Material(sh);
        arrowMat.name = "Coastal_ArrowOverlay";
        return arrowMat;
    }

    /// <summary>
    /// 求精灵图形的真实中心与尺寸（精灵本地坐标，原点是轴心）。
    /// 用 Sprite.vertices（Tight 网格 = 图形轮廓）算包围盒，所以哪怕轴心在左下角、
    /// 哪怕图形没画在切片正中，得到的也是"眼睛看到的那个图形"的中心。
    /// </summary>
    private static void GlyphBounds(Sprite sp, out Vector2 center, out Vector2 size)
    {
        bool ok = false;
        center = Vector2.zero;
        size = Vector2.zero;

        try
        {
            Vector2[] v = sp.vertices;
            if (v != null && v.Length > 0)
            {
                Vector2 min = v[0];
                Vector2 max = v[0];
                for (int i = 1; i < v.Length; i++)
                {
                    if (v[i].x < min.x) min.x = v[i].x;
                    if (v[i].y < min.y) min.y = v[i].y;
                    if (v[i].x > max.x) max.x = v[i].x;
                    if (v[i].y > max.y) max.y = v[i].y;
                }
                size = max - min;
                center = (min + max) * 0.5f;
                ok = size.sqrMagnitude > 0.0000001f;
            }
        }
        catch { }

        if (!ok)
        {
            // 兜底：按切片矩形 + 轴心推算（和顶点法只差图形留白，肉眼几乎看不出）
            float ppu = sp.pixelsPerUnit > 0.01f ? sp.pixelsPerUnit : 100f;
            size = new Vector2(sp.rect.width / ppu, sp.rect.height / ppu);
            center = new Vector2((sp.rect.width * 0.5f - sp.pivot.x) / ppu,
                                 (sp.rect.height * 0.5f - sp.pivot.y) / ppu);
        }
    }

    private static bool diagDone;

    /// <summary>一次性诊断：把第一艘船的运行时状态写到项目根目录 coastal_debug.txt，便于远程排查。</summary>
    private static void DumpDiag(GameObject car, float L)
    {
        if (diagDone) return;
        diagDone = true;
        try
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("== CoastalWorldReskin diag " + System.DateTime.Now);
            sb.AppendLine("car=" + car.name + " L=" + L.ToString("F2") + " carY=" + car.transform.position.y.ToString("F2"));
            sb.AppendLine("hullMat shader=" + (hullMat != null && hullMat.shader != null ? hullMat.shader.name : "null")
                + " color=" + (hullMat != null ? hullMat.color.ToString() : "null"));
            sb.AppendLine("road shader=" + (roadAsset != null && roadAsset.shader != null ? roadAsset.shader.name : "null"));
            Renderer[] rs = car.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null) continue;
                string mat = (r.sharedMaterial != null) ? r.sharedMaterial.name : "null";
                sb.AppendLine("R: " + r.GetType().Name + " '" + r.gameObject.name + "' enabled=" + r.enabled
                    + " y=" + r.transform.position.y.ToString("F2") + " mat=" + mat);
            }
            SpriteRenderer[] sr = car.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < sr.Length; i++)
            {
                SpriteRenderer s = sr[i];
                sb.AppendLine("SPR: '" + s.gameObject.name + "' enabled=" + s.enabled + " color=" + s.color
                    + " worldPos=" + s.transform.position                     + " worldH="
                    + ((s.sprite != null ? s.sprite.rect.height / 100f : 0f) * s.transform.lossyScale.y).ToString("F2"));
            }
            string path = Path.Combine(Application.dataPath, "..", "coastal_debug.txt");
            File.WriteAllText(path, sb.ToString());
        }
        catch { }
    }

    private static GameObject Part(PrimitiveType type, string tag, Transform parent,
        Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = tag;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;
        return go;
    }

    /// <summary>
    /// 把巡逻行人换成「游泳的人」：躺平浮在水面（头 + 泳帽 + 救生圈 + 露出的手臂）。
    /// 注意：碰撞体与 Pedestrian 判定完全没动——撞到他仍然算失败。
    /// </summary>
    private static void BuildSwimmer(GameObject ped)
    {
        if (ped == null || HasVisual(ped, SwimmerTag)) return;

        Renderer[] renderers = ped.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] is MeshRenderer || renderers[i] is SkinnedMeshRenderer)
                renderers[i].enabled = false;
        }

        Transform root = ped.transform;

        // 游泳圈：扁平双色圈
        Part(PrimitiveType.Cylinder, SwimmerTag, root,
            new Vector3(0f, 0.05f, 0f), new Vector3(0.42f, 0.03f, 0.42f), ringAMat);
        Part(PrimitiveType.Cylinder, SwimmerTag, root,
            new Vector3(0f, 0.075f, 0f), new Vector3(0.34f, 0.02f, 0.34f), ringBMat);
        // 头 + 泳帽（露出水面）
        Part(PrimitiveType.Sphere, SwimmerTag, root,
            new Vector3(0f, 0.16f, 0.06f), new Vector3(0.17f, 0.17f, 0.17f), skinMat);
        Part(PrimitiveType.Sphere, SwimmerTag, root,
            new Vector3(0f, 0.23f, 0.05f), new Vector3(0.17f, 0.09f, 0.17f), capMat);
        // 露出的手臂
        Part(PrimitiveType.Cube, SwimmerTag, root,
            new Vector3(-0.22f, 0.06f, 0.14f), new Vector3(0.11f, 0.05f, 0.20f), skinMat);
        Part(PrimitiveType.Cube, SwimmerTag, root,
            new Vector3(0.22f, 0.06f, 0.14f), new Vector3(0.11f, 0.05f, 0.20f), skinMat);
    }

    /// <summary>
    /// 程序化船形网格：俯视船形轮廓（平船尾、中部最宽、船头收成尖点）挤出成体。
    /// 甲板用质心扇形三角化（轮廓是凸多边形），全部三角形正反两份，任何角度都可见。
    /// </summary>
    private static Mesh GetHullMesh()
    {
        if (cachedHull != null) return cachedHull;

        // 俯视轮廓 (x, z)：长 2.4、最宽 0.84
        Vector2[] outline =
        {
            new Vector2( 0.30f, -1.20f),
            new Vector2( 0.42f, -0.60f),
            new Vector2( 0.38f,  0.20f),
            new Vector2( 0.22f,  0.70f),
            new Vector2( 0.00f,  1.20f),
            new Vector2(-0.22f,  0.70f),
            new Vector2(-0.38f,  0.20f),
            new Vector2(-0.42f, -0.60f),
            new Vector2(-0.30f, -1.20f),
        };
        const float top = 0.30f;
        const float bottom = 0.02f;
        int n = outline.Length;

        List<Vector3> v = new List<Vector3>(n * 2 + 1);
        for (int i = 0; i < n; i++) v.Add(new Vector3(outline[i].x, top, outline[i].y));
        for (int i = 0; i < n; i++) v.Add(new Vector3(outline[i].x, bottom, outline[i].y));
        int ci = v.Count;
        v.Add(new Vector3(0f, top, -0.15f));   // 甲板质心（扇形中心）

        List<int> t = new List<int>(n * 24);
        // 甲板（双面）
        for (int i = 0; i < n; i++)
        {
            int a = i, b = (i + 1) % n;
            t.Add(ci); t.Add(a); t.Add(b);
            t.Add(ci); t.Add(b); t.Add(a);
        }
        // 侧壁与船底（双面）
        for (int i = 0; i < n; i++)
        {
            int a = i, b = (i + 1) % n;
            int a2 = n + i, b2 = n + (i + 1) % n;
            t.Add(a);  t.Add(a2); t.Add(b2);  t.Add(a);  t.Add(b2); t.Add(b);
            t.Add(a2); t.Add(a);  t.Add(b);   t.Add(a2); t.Add(b);  t.Add(b2);
            t.Add(a2); t.Add(b2); t.Add(b);   t.Add(a2); t.Add(b);  t.Add(a);
            t.Add(b2); t.Add(a2); t.Add(a);   t.Add(b2); t.Add(a);  t.Add(b);
        }

        Mesh mesh = new Mesh();
        mesh.vertices = v.ToArray();
        mesh.triangles = t.ToArray();
        // 关键：正反双份三角形会让 RecalculateNormals 把法线算成零向量，
        // 受光材质（Standard）下整艘船会渲染成黑色。这里显式指定朝上的法线，
        // 得到扁平、均匀的亮色船体。
        Vector3[] normals = new Vector3[v.Count];
        for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
        mesh.normals = normals;
        mesh.RecalculateBounds();
        cachedHull = mesh;
        return mesh;
    }

    /// <summary>河道水波纹理：深蓝到浅蓝的波纹，滚动形成流动感。</summary>
    private static Texture2D BuildRiverTexture()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * Mathf.PI * 2f;
                float v = y / (float)size * Mathf.PI * 2f;
                float wave = Mathf.Sin(u * 3f + Mathf.Sin(v * 2f) * 1.3f)
                           + Mathf.Sin(v * 6f + u * 0.6f) * 0.45f;
                float k = Mathf.InverseLerp(-1.2f, 1.2f, wave);
                // 亮蓝河底 + 亮青波峰：纹理本身明亮，与材质色相乘后仍是鲜亮的河蓝
                pixels[y * size + x] = new Color(
                    Mathf.Lerp(0.30f, 0.68f, k),
                    Mathf.Lerp(0.62f, 0.95f, k),
                    Mathf.Lerp(0.82f, 1.00f, k), 1f);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(true, false);
        return tex;
    }

    private sealed class CoastalDriver : MonoBehaviour
    {
        private float offset;
        private float guardTimer;

        private void Start() { Apply(); }

        private void Update()
        {
            if (roadAsset != null && roadAsset.mainTexture != null)
            {
                offset += Time.deltaTime * 0.012f;
                if (offset > 1f) offset -= 1f;
                roadAsset.mainTextureOffset = new Vector2(offset, offset * 0.5f);
            }
            // 关卡运行时才实例化车/人，周期补处理；标线也要反复隐藏（prefab 实例可能晚生成）
            guardTimer += Time.deltaTime;
            if (guardTimer >= 1f)
            {
                guardTimer = 0f;
                HideRoadPaint();
                Car[] cars = Object.FindObjectsOfType<Car>();
                for (int i = 0; i < cars.Length; i++) BuildBoat(cars[i].gameObject);
                Pedestrian[] peds = Object.FindObjectsOfType<Pedestrian>();
                for (int i = 0; i < peds.Length; i++) BuildSwimmer(peds[i].gameObject);
            }
        }

        /// <summary>
        /// 兜底巡检：原始箭头精灵若被游戏重新启用，再关掉一次；
        /// 同时确保新建的箭头副本保持着色顺序（防被船体盖住）。
        /// </summary>
        private void LateUpdate()
        {
            for (int i = hiddenOriginals.Count - 1; i >= 0; i--)
            {
                SpriteRenderer s = hiddenOriginals[i];
                if (s == null)
                {
                    hiddenOriginals.RemoveAt(i);
                    continue;
                }
                if (s.enabled) s.enabled = false;
            }
        }
    }
}
