using UnityEngine;

// Makes a light waver like a candle flame.
public sealed class Flicker : MonoBehaviour
{
    Light glow; float baseIntensity;
    void Start() { glow = GetComponent<Light>(); baseIntensity = glow.intensity; }
    void Update() { glow.intensity = baseIntensity * (.85f + .15f * Mathf.PerlinNoise(Time.time*6, transform.position.x)); }
}
