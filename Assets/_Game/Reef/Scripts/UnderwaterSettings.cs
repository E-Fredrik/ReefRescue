using UnityEngine;

namespace ReefRescue.Reef
{
    [CreateAssetMenu(menuName = "Reef Rescue/Underwater Settings")]
    public class UnderwaterSettings : ScriptableObject
    {
        [SerializeField] private float maxDepth = 30f;
        [SerializeField] private Gradient fogColor = new Gradient();
        [SerializeField] private AnimationCurve fogDensity = AnimationCurve.Linear(0f, 0.02f, 1f, 0.09f);
        [SerializeField] private AnimationCurve ambientBrightness = AnimationCurve.Linear(0f, 0.9f, 1f, 0.35f);
        [SerializeField] private AnimationCurve sunBrightness = AnimationCurve.Linear(0f, 0.9f, 1f, 0.1f);

        public Color FogColor(float depth) => fogColor.Evaluate(Normalize(depth));

        public float FogDensity(float depth) => fogDensity.Evaluate(Normalize(depth));

        public Color AmbientColor(float depth) => FogColor(depth) * ambientBrightness.Evaluate(Normalize(depth));

        public float SunBrightness(float depth) => sunBrightness.Evaluate(Normalize(depth));

        float Normalize(float depth) => maxDepth <= 0f ? 1f : Mathf.Clamp01(depth / maxDepth);
    }
}
