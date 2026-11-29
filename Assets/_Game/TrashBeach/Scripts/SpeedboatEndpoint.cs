using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class SpeedboatEndpoint : MonoBehaviour
    {
        static readonly List<SpeedboatEndpoint> active = new List<SpeedboatEndpoint>();

        [SerializeField] private bool isZone2Endpoint;
        [SerializeField] private ZoneId zone;
        [SerializeField] private bool hasZone;
        [SerializeField] private float interactReach = 4.8f;
        [SerializeField] private float aimDegrees = 54f;
        [SerializeField] private Transform disembarkPoint;
        [SerializeField] private GameObject visualRoot;

        Collider[] colliders;

        public static IReadOnlyList<SpeedboatEndpoint> Active => active;

        public bool IsZone2Endpoint => Zone == ZoneId.CoralGarden;
        public ZoneId Zone => hasZone ? zone : isZone2Endpoint ? ZoneId.CoralGarden : ZoneId.Lagoon;
        public float InteractReach => interactReach;
        public float AimDegrees => aimDegrees;
        public Transform DisembarkPoint => disembarkPoint;
        public GameObject VisualRoot => visualRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        void Awake() => colliders = GetComponentsInChildren<Collider>(true);

        void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
        }

        void OnDisable() => active.Remove(this);

        public Vector3 ClosestPoint(Vector3 eye)
        {
            if (colliders == null || colliders.Length == 0)
                return transform.position;

            var best = transform.position;
            var bestDistSqr = float.MaxValue;
            var found = false;
            for (var i = 0; i < colliders.Length; i++)
            {
                var col = colliders[i];
                if (!col || !col.enabled) continue;
                var pt = col.ClosestPoint(eye);
                var d = (pt - eye).sqrMagnitude;
                if (!found || d < bestDistSqr)
                {
                    best = pt;
                    bestDistSqr = d;
                    found = true;
                }
            }
            return found ? best : transform.position;
        }
    }
}
