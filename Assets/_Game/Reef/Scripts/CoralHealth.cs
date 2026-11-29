using UnityEngine;

namespace ReefRescue.Reef
{
    public class CoralHealth : MonoBehaviour
    {
        static readonly int HealthId = Shader.PropertyToID("_Health");
        static readonly int WaveOriginId = Shader.PropertyToID("_WaveOrigin");
        static readonly int WaveRadiusId = Shader.PropertyToID("_WaveRadius");
        static readonly int HealthyTintId = Shader.PropertyToID("_HealthyTint");
        static readonly int HueShiftId = Shader.PropertyToID("_HueShift");

        static readonly (Color tint, float hueShift)[] ReefPalette =
        {
            (new Color(1.06f, 0.88f, 0.94f, 1f), 0.00f),   // natural coral rose
            (new Color(1.08f, 0.92f, 0.78f, 1f), -0.06f),  // warm sunset orange
            (new Color(0.96f, 0.86f, 1.12f, 1f), 0.14f),   // reef orchid violet
            (new Color(0.84f, 1.06f, 1.04f, 1f), 0.34f),   // lagoon turquoise
            (new Color(1.08f, 1.00f, 0.76f, 1f), -0.14f),  // marigold gold
            (new Color(1.10f, 0.82f, 0.96f, 1f), 0.08f),   // raspberry magenta
            (new Color(0.86f, 1.08f, 0.92f, 1f), 0.24f),   // seafoam emerald
            (new Color(1.08f, 0.84f, 0.82f, 1f), -0.24f),  // crimson reef bloom
        };

        [SerializeField] private Renderer coral;
        [SerializeField, Range(0f, 1f)] private float health;

        MaterialPropertyBlock block;
        Vector3 waveOrigin;
        float waveRadius;

        public float Health => health;

        public static void ComputeVarietyTint(Vector3 worldPos, out Color tint, out float hueShift)
        {
            var ix = Mathf.RoundToInt(worldPos.x * 3f);
            var iz = Mathf.RoundToInt(worldPos.z * 3f);
            var hash = (uint)(ix * 73856093 ^ iz * 19349663);
            hash ^= hash >> 16;
            var entry = ReefPalette[(int)(hash % (uint)ReefPalette.Length)];
            tint = entry.tint;
            hueShift = entry.hueShift;
        }

        void OnEnable() => Apply();

        void OnValidate() => Apply();

        public void SetHealth(float value)
        {
            health = Mathf.Clamp01(value);
            Apply();
        }

        public void SetWave(Vector3 origin, float radius)
        {
            waveOrigin = origin;
            waveRadius = Mathf.Max(0f, radius);
            Apply();
        }

        void Apply()
        {
            if (!coral) return;
            block ??= new MaterialPropertyBlock();
            ComputeVarietyTint(transform.position, out var tint, out var hueShift);
            block.SetFloat(HealthId, health);
            block.SetVector(WaveOriginId, waveOrigin);
            block.SetFloat(WaveRadiusId, waveRadius);
            block.SetColor(HealthyTintId, tint);
            block.SetFloat(HueShiftId, hueShift);
            coral.SetPropertyBlock(block);
        }
    }
}
