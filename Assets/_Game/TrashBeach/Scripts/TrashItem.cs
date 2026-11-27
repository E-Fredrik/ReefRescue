using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class TrashItem : MonoBehaviour
    {
        static readonly List<TrashItem> active = new List<TrashItem>();

        [SerializeField] private TrashType type;
        [SerializeField] private ZoneId zone = ZoneId.Lagoon;

        public static IReadOnlyList<TrashItem> Active => active;
        public TrashType Type => type;
        public ZoneId Zone => zone;

        void OnEnable() => active.Add(this);

        void OnDisable() => active.Remove(this);

        public void Setup(TrashType trashType, ZoneId trashZone)
        {
            type = trashType;
            zone = trashZone;
        }

        public void Collect()
        {
            GameEvents.RaiseTrashRemoved(zone);
            Destroy(gameObject);
        }
    }
}
