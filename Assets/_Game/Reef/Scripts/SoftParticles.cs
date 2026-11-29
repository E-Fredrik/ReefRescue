using UnityEngine;

namespace ReefRescue.Reef
{
    [RequireComponent(typeof(ParticleSystemRenderer))]
    public class SoftParticles : MonoBehaviour
    {
        const int DotSize = 64;

        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        static Texture2D dot;

        Material softened;

        public static Texture2D Dot => dot ? dot : dot = BuildDot(DotSize);

        void Awake()
        {
            var particleRenderer = GetComponent<ParticleSystemRenderer>();
            if (!particleRenderer.sharedMaterial) return;
            softened = new Material(particleRenderer.sharedMaterial) { name = particleRenderer.sharedMaterial.name + " (Soft)" };
            Soften(softened);
            particleRenderer.sharedMaterial = softened;
        }

        void OnDestroy()
        {
            if (softened) Destroy(softened);
        }

        public static void Soften(Material material)
        {
            if (!material) return;
            if (material.HasProperty(BaseMapId)) material.SetTexture(BaseMapId, Dot);
            if (material.HasProperty(MainTexId)) material.SetTexture(MainTexId, Dot);
        }

        public static float Falloff(float distanceFromCentre) => Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(distanceFromCentre));

        static Texture2D BuildDot(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "SoftParticleDot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            var half = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var distance = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Falloff(distance) * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
