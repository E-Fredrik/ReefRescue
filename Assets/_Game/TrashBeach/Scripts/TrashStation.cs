using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(Collider))]
    public class TrashStation : MonoBehaviour
    {
        static readonly List<TrashStation> active = new List<TrashStation>();

        [SerializeField] private StationKind kind;

        Collider area;

        public static IReadOnlyList<TrashStation> Active => active;
        public StationKind Kind => kind;

        void Awake() => area = GetComponent<Collider>();

        void OnEnable() => active.Add(this);

        void OnDisable() => active.Remove(this);

        public Vector3 ClosestPoint(Vector3 from) => area.ClosestPoint(from);
    }
}
