using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 「踏浪勇破难关」车漆多样化注入器（全新独立文件，不改任何现有代码/材质/配置）。
///
/// 背景：所有车辆共用 CarBody_Mat，纯金色车漆（原模板同款配色，同质化来源）。
/// 方案：每次场景加载后，遍历所有带 Car 组件的车辆，把车身材质
/// （名字含 CarBody）替换为按序循环的紫蓝主题调色板实例材质。
/// 同屏车辆颜色各异，与换皮主题协调，且不碰车轮/车窗等其他部件。
/// </summary>
public class CarPaintRecolor : MonoBehaviour
{
    /// <summary>车漆调色板：避开原版金色，与紫蓝换皮主题协调，高辨识度。</summary>
    private static readonly Color[] Palette = new Color[]
    {
        new Color(0.207f, 0.780f, 0.941f),  // 亮青
        new Color(0.486f, 0.424f, 0.922f),  // 亮紫
        new Color(0.761f, 0.360f, 0.922f),  // 品红紫
        new Color(0.263f, 0.910f, 0.690f),  // 薄荷绿
        new Color(0.941f, 0.604f, 0.243f),  // 活力橙
        new Color(0.294f, 0.424f, 0.941f),  // 靛蓝
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (true) return; // 20261221 换皮停用
        SceneManager.sceneLoaded += OnSceneLoaded;
        RecolorAll();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RecolorAll();
    }

    private static void RecolorAll()
    {
        Car[] cars = Object.FindObjectsOfType<Car>();
        int paintIndex = 0;

        for (int i = 0; i < cars.Length; i++)
        {
            Car car = cars[i];
            if (car == null)
            {
                continue;
            }

            Renderer[] renderers = car.GetComponentsInChildren<Renderer>();
            for (int j = 0; j < renderers.Length; j++)
            {
                Renderer renderer = renderers[j];
                if (renderer == null || renderer.sharedMaterial == null)
                {
                    continue;
                }

                // 只改车身，不碰车轮/车窗/箭头精灵
                if (!renderer.sharedMaterial.name.Contains("CarBody"))
                {
                    continue;
                }

                // 每车独立材质实例，颜色按序循环
                Material paint = new Material(renderer.sharedMaterial);
                paint.SetColor("_Color", Palette[paintIndex % Palette.Length]);
                renderer.material = paint;
                paintIndex++;
            }
        }
    }
}
