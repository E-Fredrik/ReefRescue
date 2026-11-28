using System;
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
        public bool IsSpilled { get; private set; }

        public event Action<TrashItem> Collected;

        TrashHighlight highlight;

        void Awake()
        {
            if (Application.isPlaying && !TryGetComponent(out highlight))
                highlight = gameObject.AddComponent<TrashHighlight>();
        }

        void OnEnable() => active.Add(this);

        void OnDisable()
        {
            SetFocused(false);
            active.Remove(this);
        }

        public void SetFocused(bool focused)
        {
            if (!highlight) TryGetComponent(out highlight);
            if (highlight) highlight.SetFocused(focused);
        }

        public void Setup(TrashType trashType, ZoneId trashZone, bool spilled = false)
        {
            type = trashType;
            zone = trashZone;
            IsSpilled = spilled;
        }

        public void Collect()
        {
            if (!IsSpilled) GameEvents.RaiseTrashRemoved(zone);
            Collected?.Invoke(this);
            if (IsSpilled) Destroy(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
