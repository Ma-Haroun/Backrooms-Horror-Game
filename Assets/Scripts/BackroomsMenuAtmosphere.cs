using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Generates subtle animated VHS grain, scanlines, and fluorescent flicker atmosphere on the Main Menu.
/// </summary>
public class BackroomsMenuAtmosphere : MonoBehaviour
{
    [SerializeField] private RawImage grainOverlay;
    [SerializeField] private Image flickerOverlay;
    [SerializeField] private Graphic titleGlowGraphic;

    [Header("Grain & Scanlines")]
    [SerializeField] private float grainAlpha = 0.055f;
    [SerializeField] private float grainFps = 18f;

    [Header("Fluorescent Flicker")]
    [SerializeField] private float minFlickerDarkness = 0.0f;
    [SerializeField] private float maxFlickerDarkness = 0.14f;

    private Texture2D grainTexture;
    private float nextGrainStep;
    private float nextFlickerCheck;
    private float targetDarkness;
    private float currentDarkness;

    private void Awake()
    {
        BuildGrainTexture();
    }

    private void OnDestroy()
    {
        if (grainTexture != null)
        {
            Destroy(grainTexture);
        }
    }

    private void BuildGrainTexture()
    {
        if (grainOverlay == null) return;

        const int size = 128;
        grainTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Point
        };

        Color32[] pixels = new Color32[size * size];
        System.Random rng = new System.Random(1999);
        for (int y = 0; y < size; y++)
        {
            bool scanline = (y % 2) == 0;
            for (int x = 0; x < size; x++)
            {
                byte v = (byte)rng.Next(60, 235);
                byte a = (byte)(scanline ? 225 : 135);
                pixels[y * size + x] = new Color32(v, v, (byte)(v * 0.88f), a);
            }
        }
        grainTexture.SetPixels32(pixels);
        grainTexture.Apply(false, true);

        grainOverlay.texture = grainTexture;
        grainOverlay.color = new Color(1f, 0.96f, 0.82f, grainAlpha);
    }

    private void Update()
    {
        float now = Time.unscaledTime;

        if (grainOverlay != null && now >= nextGrainStep)
        {
            nextGrainStep = now + (1f / Mathf.Max(1f, grainFps));
            Rect r = grainOverlay.uvRect;
            r.x = Random.value;
            r.y = Random.value;
            grainOverlay.uvRect = r;
        }

        if (flickerOverlay != null)
        {
            if (now >= nextFlickerCheck)
            {
                if (Random.value < 0.14f)
                {
                    targetDarkness = Random.Range(maxFlickerDarkness * 0.4f, maxFlickerDarkness);
                    nextFlickerCheck = now + Random.Range(0.04f, 0.11f);
                }
                else
                {
                    targetDarkness = minFlickerDarkness + Mathf.Sin(now * 2.1f) * 0.015f + 0.015f;
                    nextFlickerCheck = now + Random.Range(0.18f, 1.4f);
                }
            }

            currentDarkness = Mathf.Lerp(currentDarkness, targetDarkness, Time.unscaledDeltaTime * 18f);
            Color c = flickerOverlay.color;
            c.a = Mathf.Clamp01(currentDarkness);
            flickerOverlay.color = c;
        }

        if (titleGlowGraphic != null)
        {
            float pulse = 0.88f + 0.12f * Mathf.Sin(now * 1.4f) - currentDarkness * 0.8f;
            Color tc = titleGlowGraphic.color;
            tc.a = Mathf.Clamp(pulse, 0.65f, 1f);
            titleGlowGraphic.color = tc;
        }
    }
}
