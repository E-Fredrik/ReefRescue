using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Player
{
    public class GhostNet : MonoBehaviour
    {
        static readonly List<GhostNet> active = new List<GhostNet>();

        [SerializeField] string cutPrompt = "[E] Cut the net";
        [SerializeField, Min(0.1f)] float cutSeconds = 1.5f;
        [SerializeField, Min(0f)] float airCost = 5f;
        [SerializeField, Min(0f)] float sinkSeconds = 1.2f;

        public static IReadOnlyList<GhostNet> Active => active;
        public string CutPrompt => cutPrompt;
        public float CutSeconds => cutSeconds;
        public float AirCost => airCost;
        public bool IsCut { get; private set; }

        public event Action Freed;

        Renderer[] bodies = Array.Empty<Renderer>();

        void Awake() => bodies = GetComponentsInChildren<Renderer>(true);

        void OnEnable()
        {
            if (!IsCut) active.Add(this);
        }

        void OnDisable() => active.Remove(this);

        public Vector3 ClosestPoint(Vector3 from) => TryGetArea(out var area) ? area.ClosestPoint(from) : transform.position;

        public bool TryGetArea(out Bounds area) => TryVisibleBounds(bodies, out area);

        public static bool TryVisibleBounds(IReadOnlyList<Renderer> renderers, out Bounds area)
        {
            area = default;
            var found = false;
            if (renderers == null) return false;
            for (var i = 0; i < renderers.Count; i++)
            {
                var r = renderers[i];
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.size.sqrMagnitude < 1e-6f) continue;
                if (found) area.Encapsulate(b);
                else area = b;
                found = true;
            }
            return found;
        }

        public void Cut()
        {
            if (IsCut) return;
            IsCut = true;
            active.Remove(this);
            Freed?.Invoke();
            if (isActiveAndEnabled && sinkSeconds > 0f) StartCoroutine(SinkAway());
        }

        IEnumerator SinkAway()
        {
            var start = transform.localScale;
            var from = transform.position;
            for (var t = 0f; t < sinkSeconds; t += Time.deltaTime)
            {
                var k = t / sinkSeconds;
                transform.localScale = start * (1f - k * k);
                transform.position = from + Vector3.down * k;
                yield return null;
            }
            gameObject.SetActive(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearActive() => active.Clear();
    }
}
