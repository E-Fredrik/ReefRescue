using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class TrashHighlight : MonoBehaviour
    {
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private float idleMin = 0.22f;
        [SerializeField] private float idleMax = 0.55f;
        [SerializeField] private float focusedIntensity = 1.15f;
        [SerializeField] private float pulseSpeed = 2.4f;

        readonly List<Material> instancedMaterials = new List<Material>();
        TrashItem trashItem;
        float phase;

        public bool IsFocused { get; private set; }

        public static Color ColorFor(Rarity rarity) => rarity switch
        {
            Rarity.Uncommon => new Color(0.35f, 0.95f, 0.65f),
            Rarity.Rare => new Color(1.0f, 0.78f, 0.25f),
            Rarity.Legendary => new Color(1.0f, 0.45f, 0.85f),
            _ => new Color(0.45f, 0.85f, 0.95f)
        };

        public static float ComputeIntensity(
            float time,
            float phase,
            bool focused,
            float min = 0.22f,
            float max = 0.55f,
            float focus = 1.15f,
            float speed = 2.4f)
        {
            if (focused) return focus;
            var t = 0.5f + 0.5f * Mathf.Sin(time * speed + phase);
            return Mathf.Lerp(min, max, t);
        }

        void Start()
        {
            var pos = transform.position;
            phase = pos.x * 1.7f + pos.z * 2.3f;
            trashItem = GetComponent<TrashItem>();

            if (!Application.isPlaying) return;

            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                foreach (var mat in renderer.materials)
                {
                    if (!mat) continue;
                    mat.EnableKeyword("_EMISSION");
                    instancedMaterials.Add(mat);
                }
            }

            ApplyGlow(Time.time);
        }

        void Update()
        {
            if (instancedMaterials.Count > 0) ApplyGlow(Time.time);
        }

        void OnDestroy()
        {
            foreach (var mat in instancedMaterials)
            {
                if (!mat) continue;
                if (Application.isPlaying) Destroy(mat);
                else DestroyImmediate(mat);
            }
            instancedMaterials.Clear();
        }

        public void SetFocused(bool focused)
        {
            if (IsFocused == focused) return;
            IsFocused = focused;
            ApplyGlow(Time.time);
        }

        void ApplyGlow(float time)
        {
            if (instancedMaterials.Count == 0) return;
            if (!trashItem) trashItem = GetComponent<TrashItem>();
            var rarity = trashItem && trashItem.Type ? trashItem.Type.Rarity : Rarity.Common;
            var color = ColorFor(rarity) * ComputeIntensity(time, phase, IsFocused, idleMin, idleMax, focusedIntensity, pulseSpeed);
            foreach (var mat in instancedMaterials)
            {
                if (mat) mat.SetColor(EmissionColorId, color);
            }
        }
    }
}
