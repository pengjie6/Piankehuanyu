using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 「踏浪勇破难关」3D 场景换皮注入器（独立新文件）。
///
/// 约束：不改任何现有代码 / prefab / 场景 / .meta / OPS 配置，
///       不碰碰撞体、Rigidbody、Animator、Car/Pedestrian 的移动逻辑。
///
/// 做法：
/// - 共享材质（Road / Land / Land_Border / LaneLineMat / EscapeTrigger）运行时改内存颜色，
///   全 31 关共用同一批材质，改一次全关卡生效。
/// - 车辆：禁用原出租车模型渲染，挂由基础几何体拼出的冲锋小舟；箭头 SpriteRenderer 保留。
/// - 行人：禁用原模型，挂救生衣巡浪员。
/// - 浪花：固定小尺寸的白色细条，贴在海面与公路交界，避免盖住水面。
/// - 周期巡检：关卡里车辆是运行时实例化的，每秒补处理一次新出现的车/人。
/// </summary>
public static class CoastalWorldReskin
{
    // ---- 配色（Unlit 直出，避免光照把海水洗白）----
    private static readonly Color RoadColor = new Color(0.07f, 0.18f, 0.26f, 1f);
    private static readonly Color SeaColor = new Color(0.035f, 0.42f, 0.55f, 1f);
    private static readonly Color SeaLight = new Color(0.10f, 0.62f, 0.68f, 1f);
    private static readonly Color FoamColor = new Color(0.72f, 0.95f, 0.90f, 1f);
    private static readonly Color LaneColor = new Color(0.88f, 0.98f, 0.95f, 1f);
    private static readonly Color EscapeColor = new Color(1f, 0.76f, 0.30f, 1f);

    private static readonly Color HullColor = new Color(0.06f, 0.62f, 0.68f, 1f);
    private static readonly Color DeckColor = new Color(0.10f, 0.28f, 0.34f, 1f);
    private static readonly Color CabinColor = new Color(0.94f, 0.99f, 0.96f, 1f);
    private static readonly Color TrimColor = new Color(1f, 0.74f, 0.24f, 1f);
    private static readonly Color WakeColor = new Color(0.78f, 0.98f, 0.94f, 1f);
    private static readonly Color VestColor = new Color(1f, 0.42f, 0.20f, 1f);
    private static readonly Color SkinColor = new Color(1f, 0.82f, 0.62f, 1f);
    private static readonly Color HatColor = new Color(0.10f, 0.62f, 0.64f, 1f);

    private const string BoatTag = "CoastalBoatVisual";
    private const string SurvivorTag = "CoastalSurvivorVisual";
    private const string FoamTag = "CoastalFoam";

    private static Material hullMat;
    private static Material deckMat;
    private static Material cabinMat;
    private static Material trimMat;
    private static Material wakeMat;
    private static Material seaMat;
    private static Material vestMat;
    private static Material skinMat;
    private static Material hatMat;
    private static Texture2D waterTexture;
    private static Material landAsset;
    private static CoastalDriver driver;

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

    /// <summary>Unlit 材质：颜色直出，不受场景灯光/阴影影响，俯视角清晰。</summary>
    private static Material Make(Color color)
    {
        Shader shader = Shader.Find("Unlit/Color");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }
        Material m = new Material(shader);
        m.name = "CoastalMat_" + Mathf.RoundToInt(color.r * 255) + "_" + Mathf.RoundToInt(color.g * 255);
        if (m.HasProperty("_Color")) m.color = color;
        return m;
    }

    private static void BuildMaterials()
    {
        if (hullMat != null) return;
        hullMat = Make(HullColor);
        deckMat = Make(DeckColor);
        cabinMat = Make(CabinColor);
        trimMat = Make(TrimColor);
        wakeMat = Make(WakeColor);
        seaMat = Make(SeaColor);
        vestMat = Make(VestColor);
        skinMat = Make(SkinColor);
        hatMat = Make(HatColor);
        waterTexture = BuildWaterTexture();
    }

    private static void ApplySharedMaterials()
    {
        landAsset = null;
        Material[] all = Resources.FindObjectsOfTypeAll<Material>();
        for (int i = 0; i < all.Length; i++)
        {
            Material m = all[i];
            if (m == null) continue;
            Color target;
            bool hit = true;
            switch (m.name)
            {
                case "Road": target = RoadColor; break;
                case "Land": target = SeaColor; landAsset = m; break;
                case "Land_Border": target = FoamColor; break;
                case "LaneLineMat": target = LaneColor; break;
                case "EscapeTrigger": target = EscapeColor; break;
                default: hit = false; target = Color.white; break;
            }
            if (!hit) continue;
            if (m.HasProperty("_Color")) m.color = target;
            if (landAsset == m)
            {
                // 水面：贴图做波纹，emission 保底不发白
                if (waterTexture != null)
                {
                    m.mainTexture = waterTexture;
                    m.mainTextureScale = new Vector2(2f, 2f);
                }
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.55f);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", SeaColor * 0.35f);
                }
            }
        }
    }

    private static void ApplyVisuals()
    {
        Car[] cars = Object.FindObjectsOfType<Car>();
        for (int i = 0; i < cars.Length; i++) BuildBoat(cars[i].gameObject);
        Pedestrian[] peds = Object.FindObjectsOfType<Pedestrian>();
        for (int i = 0; i < peds.Length; i++) BuildSurvivor(peds[i].gameObject);
        BuildFoam();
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

    /// <summary>把出租车换成冲锋小舟：只禁用模型渲染，碰撞/动画/箭头保留。</summary>
    private static void BuildBoat(GameObject car)
    {
        if (car == null || HasVisual(car, BoatTag)) return;

        Renderer[] renderers = car.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r is MeshRenderer || r is SkinnedMeshRenderer) r.enabled = false;
        }

        Transform root = car.transform;

        // 船身：长方体（青色），俯视是明显的水滴形轮廓
        GameObject hull = Part(PrimitiveType.Cube, BoatTag, root,
            new Vector3(0f, 0.10f, 0f), new Vector3(0.36f, 0.16f, 0.92f), deckMat);
        // 船头：尖楔（用两张斜置方块拼出尖头，青色）
        Part(PrimitiveType.Cube, BoatTag, root,
            new Vector3(-0.10f, 0.11f, 0.50f), new Vector3(0.16f, 0.13f, 0.34f), hullMat,
            new Vector3(0f, -22f, 0f));
        Part(PrimitiveType.Cube, BoatTag, root,
            new Vector3(0.10f, 0.11f, 0.50f), new Vector3(0.16f, 0.13f, 0.34f), hullMat,
            new Vector3(0f, 22f, 0f));
        // 甲板内芯（深色，让船体有层次）
        Part(PrimitiveType.Cube, BoatTag, root,
            new Vector3(0f, 0.19f, -0.02f), new Vector3(0.24f, 0.035f, 0.62f), hullMat);
        // 驾驶舱（白色）
        Part(PrimitiveType.Cube, BoatTag, root,
            new Vector3(0f, 0.27f, -0.12f), new Vector3(0.20f, 0.18f, 0.30f), cabinMat);
        // 金色舷缘
        Part(PrimitiveType.Cube, BoatTag, root,
            new Vector3(0f, 0.195f, 0.05f), new Vector3(0.35f, 0.03f, 0.66f), trimMat);
        // 船尾浪花（小尺寸固定，不再按地块放大）
        for (int k = -1; k <= 1; k += 2)
        {
            Part(PrimitiveType.Sphere, BoatTag, root,
                new Vector3(k * 0.13f, 0.055f, -0.46f), new Vector3(0.13f, 0.03f, 0.22f), wakeMat);
        }
    }

    private static GameObject Part(PrimitiveType type, string tag, Transform parent,
        Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default(Vector3))
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = tag;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localEulerAngles = euler;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;
        return go;
    }

    private static void BuildSurvivor(GameObject ped)
    {
        if (ped == null || HasVisual(ped, SurvivorTag)) return;

        Renderer[] renderers = ped.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] is MeshRenderer || renderers[i] is SkinnedMeshRenderer)
                renderers[i].enabled = false;
        }
        Transform root = ped.transform;
        Part(PrimitiveType.Cube, SurvivorTag, root, new Vector3(0f, 0.34f, 0f), new Vector3(0.26f, 0.40f, 0.18f), vestMat);
        Part(PrimitiveType.Sphere, SurvivorTag, root, new Vector3(0f, 0.64f, 0f), new Vector3(0.19f, 0.19f, 0.19f), skinMat);
        Part(PrimitiveType.Cylinder, SurvivorTag, root, new Vector3(0f, 0.73f, 0f), new Vector3(0.20f, 0.035f, 0.20f), hatMat);
        Part(PrimitiveType.Cylinder, SurvivorTag, root, new Vector3(0f, 0.30f, 0f), new Vector3(0.32f, 0.03f, 0.32f), trimMat);
    }

    /// <summary>公路两侧的细浪花条：固定小尺寸，绝不覆盖整片水面。</summary>
    private static void BuildFoam()
    {
        GameObject marker = GameObject.Find("CoastalFoamRoot");
        if (marker != null) Object.Destroy(marker);
        GameObject root = new GameObject("CoastalFoamRoot");

        Renderer[] renderers = Object.FindObjectsOfType<Renderer>();
        int made = 0;
        for (int i = 0; i < renderers.Length && made < 64; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.gameObject.activeInHierarchy) continue;
            Material m = r.sharedMaterial;
            if (m == null || (m.name != "Land" && m.name != "Land_Border")) continue;
            Bounds b = r.bounds;
            if (b.size.x < 0.2f || b.size.z < 0.2f) continue;
            // 只沿长边放一条细浪花，宽度固定 0.35
            GameObject foam = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(foam.GetComponent<Collider>());
            foam.name = FoamTag;
            foam.transform.SetParent(root.transform, true);
            foam.transform.position = new Vector3(b.center.x, b.max.y + 0.02f, b.center.z + b.extents.z * 0.96f);
            foam.transform.localScale = new Vector3(0.35f, 0.015f, 0.10f);
            foam.GetComponent<MeshRenderer>().sharedMaterial = wakeMat;
            made++;
        }
    }

    private static Texture2D BuildWaterTexture()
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
                float wave = Mathf.Sin(u * 3f + Mathf.Sin(v * 2f) * 1.4f)
                           + Mathf.Sin(v * 5f + u * 0.7f) * 0.5f;
                float k = Mathf.InverseLerp(-1.2f, 1.2f, wave);
                pixels[y * size + x] = new Color(
                    Mathf.Lerp(0.02f, 0.09f, k),
                    Mathf.Lerp(0.22f, 0.55f, k),
                    Mathf.Lerp(0.32f, 0.64f, k), 1f);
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
            // 水波缓慢流动
            if (landAsset != null && landAsset.mainTexture != null)
            {
                offset += Time.deltaTime * 0.01f;
                if (offset > 1f) offset -= 1f;
                landAsset.mainTextureOffset = new Vector2(offset, offset * 0.6f);
            }
            // 车辆/行人是关卡运行时实例化的，周期补处理
            guardTimer += Time.deltaTime;
            if (guardTimer >= 1f)
            {
                guardTimer = 0f;
                Car[] cars = Object.FindObjectsOfType<Car>();
                for (int i = 0; i < cars.Length; i++) BuildBoat(cars[i].gameObject);
                Pedestrian[] peds = Object.FindObjectsOfType<Pedestrian>();
                for (int i = 0; i < peds.Length; i++) BuildSurvivor(peds[i].gameObject);
            }
        }
    }
}
