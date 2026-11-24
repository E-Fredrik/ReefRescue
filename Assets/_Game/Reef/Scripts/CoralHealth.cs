using UnityEngine;

namespace ReefRescue.Reef
{
    public class CoralHealth : MonoBehaviour
    {
        static readonly int HealthId = Shader.PropertyToID("_Health");
        static readonly int WaveOriginId = Shader.PropertyToID("_WaveOrigin");
        static readonly int WaveRadiusId = Shader.PropertyToID("_WaveRadius");

        [SerializeField] private Renderer coral;
        [SerializeField, Range(0f, 1f)] private float health;

        MaterialPropertyBlock block;
        Vector3 waveOrigin;
        float waveRadius;

        public float Health => health;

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
            block.SetFloat(HealthId, health);
            block.SetVector(WaveOriginId, waveOrigin);
            block.SetFloat(WaveRadiusId, waveRadius);
            coral.SetPropertyBlock(block);
        }
    }
}
