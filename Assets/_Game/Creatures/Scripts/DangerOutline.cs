using System.Linq;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class DangerOutline : MonoBehaviour
    {
        [SerializeField] private Material outlineMaterial;

        Renderer[] renderers;
        Material[][] baseMaterials;
        bool subscribed;
        bool shown;

        public bool IsShown => shown;

        void Awake() => Init(outlineMaterial);

        public void Init(Material material)
        {
            outlineMaterial = material;
            renderers = GetComponentsInChildren<Renderer>(true).Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
            baseMaterials = renderers.Select(r => r.sharedMaterials.Where(m => m != outlineMaterial).ToArray()).ToArray();
            shown = false;
            Subscribe();
            Apply(DangerVision.IsOn);
        }

        void OnEnable()
        {
            Subscribe();
            Apply(DangerVision.IsOn);
        }

        void OnDisable()
        {
            if (subscribed)
            {
                DangerVision.Changed -= Apply;
                subscribed = false;
            }
        }

        void Subscribe()
        {
            if (subscribed)
            {
                return;
            }
            DangerVision.Changed += Apply;
            subscribed = true;
        }

        void Apply(bool on)
        {
            if (renderers == null || outlineMaterial == null || on == shown)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                {
                    continue;
                }
                renderers[i].sharedMaterials = on ? baseMaterials[i].Append(outlineMaterial).ToArray() : baseMaterials[i];
            }
            shown = on;
        }
    }
}
