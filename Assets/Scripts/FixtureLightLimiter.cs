using UnityEngine;

public class FixtureLightLimiter : MonoBehaviour
{
    public Light realLight;
    public float activeDistance = 24f;   // light is on within this distance
    public float shadowDistance = 10f;   // shadows only within this distance

    static Transform player;
    float nextCheck;

    void Start()
    {
        nextCheck = Time.time + Random.Range(0f, 0.25f);
    }

    void Update()
    {
        if (realLight == null || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.25f;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        float sqr = (transform.position - player.position).sqrMagnitude;
        bool on = sqr < activeDistance * activeDistance;
        realLight.enabled = on;

        if (on)
            realLight.shadows = sqr < shadowDistance * shadowDistance
                ? LightShadows.Hard
                : LightShadows.None;
    }
}