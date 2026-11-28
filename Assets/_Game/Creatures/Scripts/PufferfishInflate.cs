using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class PufferfishInflate : MonoBehaviour
    {
        [SerializeField] private CreatureStats stats;
        [SerializeField] private string blendShapeName = "Inflate";
        [SerializeField] private bool inflated;

        readonly InflateState state = new InflateState();
        SkinnedMeshRenderer body;
        Animator animator;
        int blendShapeIndex = -1;
        float blendShapeMaxWeight = 100f;

        public float Inflation => state.Value;

        public float ShapeWeight => state.Eased;

        public bool IsInflated => inflated;

        public bool HasBlendShape => blendShapeIndex >= 0;

        void Awake() => Init(stats);

        public void Init(CreatureStats creatureStats)
        {
            stats = creatureStats;
            animator = GetComponent<Animator>();
            body = null;
            blendShapeIndex = -1;
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null)
                {
                    continue;
                }
                int index = skin.sharedMesh.GetBlendShapeIndex(blendShapeName);
                if (index >= 0)
                {
                    body = skin;
                    blendShapeIndex = index;
                    int lastFrame = skin.sharedMesh.GetBlendShapeFrameCount(index) - 1;
                    blendShapeMaxWeight = lastFrame >= 0 ? skin.sharedMesh.GetBlendShapeFrameWeight(index, lastFrame) : 100f;
                    break;
                }
            }
            state.Snap(inflated ? 1f : 0f);
            Apply();
        }

        void Update()
        {
            if (CutsceneState.IsActive) return;
            Advance(Time.deltaTime);
        }

        void LateUpdate()
        {
            Apply();
        }

        public void SetInflated(bool value)
        {
            inflated = value;
        }

        public void Tick(float deltaTime)
        {
            Advance(deltaTime);
            Apply();
        }

        void Advance(float deltaTime)
        {
            if (stats == null)
            {
                return;
            }
            state.SetTarget(inflated ? 1f : 0f);
            state.Step(deltaTime, stats.PufferfishInflateSeconds, stats.PufferfishDeflateSeconds);
        }

        void Apply()
        {
            if (body != null && blendShapeIndex >= 0)
            {
                body.SetBlendShapeWeight(blendShapeIndex, state.Eased * blendShapeMaxWeight);
            }
            if (animator != null && stats != null)
            {
                animator.speed = Mathf.Lerp(1f, stats.PufferfishSwimSpeedWhenInflated, state.Eased);
            }
        }
    }
}
