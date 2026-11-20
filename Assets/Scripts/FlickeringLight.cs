using UnityEngine;

public class FlickeringLight : MonoBehaviour
{
    public Light realLight;                 // optional
    public bool flickers = true;            // false = steady light
    public Color emissionColor = new Color(1f, 0.95f, 0.7f);
    public float maxIntensity = 2f;

    Renderer rend;
    MaterialPropertyBlock block;
    float nextChange;
    float currentLevel = 1f;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        Apply();
    }

    void Update()
    {
        if (!flickers) return;

        if (Time.time >= nextChange)
        {
            if (Random.value < 0.15f)
            {
                currentLevel = Random.Range(0f, 0.6f);
                nextChange = Time.time + Random.Range(0.03f, 0.12f);
            }
            else
            {
                currentLevel = 1f;
                nextChange = Time.time + Random.Range(0.2f, 2f);
            }
            Apply();
        }
    }

    void Apply()
    {
        block.SetColor("_EmissionColor", emissionColor * (maxIntensity * currentLevel));
        rend.SetPropertyBlock(block);

        if (realLight != null)
            realLight.intensity = maxIntensity * currentLevel;
    }
}