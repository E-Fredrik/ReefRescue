using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class TrashHighlight : MonoBehaviour
    {
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int OutlineColorId = Shader.PropertyToID("_Color");
        static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

        [SerializeField] private float idleMin = 0.45f;
        [SerializeField] private float idleMax = 1.05f;
        [SerializeField] private float focusedIntensity = 1.9f;
        [SerializeField] private float pulseSpeed = 2.8f;
        [SerializeField] private float idleOutlineWidth = 0.014f;
        [SerializeField] private float focusedOutlineWidth = 0.024f;
        [SerializeField] private float scannerGlowBoost = 1.8f;
        [SerializeField] private float scannerOutlineBoost = 1.7f;

        readonly List<Material> instancedMaterials = new List<Material>();
        readonly List<GameObject> outlineObjects = new List<GameObject>();
        Material outlineMat;
        TrashItem trashItem;
        float phase;

        public bool IsFocused { get; private set; }

        public static Color ColorFor(Rarity rarity) => rarity switch
        {
            Rarity.Uncommon => new Color(0.22f, 1.0f, 0.45f),
            Rarity.Rare => new Color(1.0f, 0.45f, 0.08f),
            Rarity.Legendary => new Color(1.0f, 0.22f, 0.78f),
            _ => new Color(1.0f, 0.88f, 0.18f)
        };

        public static float ComputeIntensity(
            float time,
            float phase,
            bool focused,
            float min = 0.45f,
            float max = 1.05f,
            float focus = 1.9f,
            float speed = 2.8f)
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

            var meshFilters = GetComponentsInChildren<MeshFilter>(true);
            var skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);

            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                foreach (var mat in renderer.materials)
                {
                    if (!mat) continue;
                    mat.EnableKeyword("_EMISSION");
                    instancedMaterials.Add(mat);
                }
            }

            CreateOutlineMat();
            if (outlineMat)
            {
                foreach (var mf in meshFilters) AddStaticOutline(mf);
                foreach (var smr in skinnedRenderers) AddSkinnedOutline(smr);
            }

            ApplyGlow(Time.time);
        }

        void Update()
        {
            if (instancedMaterials.Count > 0 || outlineMat) ApplyGlow(Time.time);
        }

        void OnDestroy()
        {
            foreach (var go in outlineObjects)
            {
                if (!go) continue;
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            outlineObjects.Clear();

            if (outlineMat)
            {
                if (Application.isPlaying) Destroy(outlineMat);
                else DestroyImmediate(outlineMat);
                outlineMat = null;
            }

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

        void CreateOutlineMat()
        {
            var baseMat = Resources.Load<Material>("M_TrashOutline");
            if (baseMat)
            {
                outlineMat = new Material(baseMat);
                return;
            }
            var shader = Shader.Find("Reef Rescue/Trash Outline");
            if (shader) outlineMat = new Material(shader);
        }

        void AddStaticOutline(MeshFilter source)
        {
            if (!source || !source.sharedMesh) return;
            var sourceRenderer = source.GetComponent<MeshRenderer>();
            if (!sourceRenderer) return;
            var go = new GameObject("HighlightOutline");
            go.transform.SetParent(source.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = source.sharedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = OutlineSlotArray(source.sharedMesh.subMeshCount);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            outlineObjects.Add(go);
        }

        void AddSkinnedOutline(SkinnedMeshRenderer source)
        {
            if (!source || !source.sharedMesh) return;
            var go = new GameObject("HighlightOutline");
            go.transform.SetParent(source.transform, false);
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = source.sharedMesh;
            smr.bones = source.bones;
            smr.rootBone = source.rootBone;
            smr.sharedMaterials = OutlineSlotArray(source.sharedMesh.subMeshCount);
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
            outlineObjects.Add(go);
        }

        Material[] OutlineSlotArray(int subMeshCount)
        {
            var count = Mathf.Max(1, subMeshCount);
            var mats = new Material[count];
            for (var i = 0; i < count; i++) mats[i] = outlineMat;
            return mats;
        }

        void ApplyGlow(float time)
        {
            if (instancedMaterials.Count == 0 && !outlineMat) return;
            if (!trashItem) trashItem = GetComponent<TrashItem>();
            var rarity = trashItem && trashItem.Type ? trashItem.Type.Rarity : Rarity.Common;
            var baseColor = ColorFor(rarity);
            var scan = TrashScanner.Owned;
            var intensity = ComputeIntensity(time, phase, IsFocused, idleMin, idleMax, focusedIntensity, pulseSpeed) * (scan ? scannerGlowBoost : 1f);
            var emission = (IsFocused ? Color.Lerp(baseColor, Color.white, 0.35f) : baseColor) * intensity;

            foreach (var mat in instancedMaterials)
            {
                if (mat) mat.SetColor(EmissionColorId, emission);
            }

            if (outlineMat)
            {
                var pulse01 = 0.5f + 0.5f * Mathf.Sin(time * pulseSpeed + phase);
                var outlineBright = IsFocused ? 2.2f : Mathf.Lerp(1.1f, 1.65f, pulse01);
                var outlineTint = Color.Lerp(baseColor, Color.white, IsFocused ? 0.55f : 0.15f) * outlineBright;
                outlineMat.SetColor(OutlineColorId, outlineTint);
                outlineMat.SetFloat(OutlineWidthId, (IsFocused ? focusedOutlineWidth : idleOutlineWidth) * (scan ? scannerOutlineBoost : 1f));
            }
        }
    }
}
