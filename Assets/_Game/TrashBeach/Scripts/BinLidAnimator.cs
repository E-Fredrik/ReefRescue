using System;
using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class BinLidAnimator : MonoBehaviour
    {
        [Serializable]
        struct BinSlot
        {
            public BinType bin;
            public Animator animator;
            public Transform lidTransform;
            [HideInInspector] public Quaternion closedRot;
            [HideInInspector] public float timer;
        }

        [SerializeField] private float openDurationSeconds = 0.9f;
        [SerializeField] private float openAngleDegrees = 58f;
        [SerializeField] private BinSlot[] slots;

        readonly Dictionary<BinType, int> lookup = new Dictionary<BinType, int>();

        void Awake() => RebuildLookup();

        void OnEnable()
        {
            GameEvents.TrashSorted += OnTrashSorted;
        }

        void OnDisable()
        {
            GameEvents.TrashSorted -= OnTrashSorted;
        }

        void RebuildLookup()
        {
            lookup.Clear();
            if (slots == null || slots.Length == 0)
            {
                AutoDiscoverSlots();
                return;
            }
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i].lidTransform)
                    slots[i].closedRot = slots[i].lidTransform.localRotation;
                lookup[slots[i].bin] = i;
            }
        }

        void AutoDiscoverSlots()
        {
            var discovered = new List<BinSlot>();
            foreach (BinType bin in Enum.GetValues(typeof(BinType)))
            {
                var child = transform.Find("Bin_" + bin);
                if (!child) continue;
                var anim = child.GetComponentInChildren<Animator>(true);
                Transform lid = null;
                foreach (var tf in child.GetComponentsInChildren<Transform>(true))
                {
                    if (tf.name.ToLowerInvariant().Contains("lid"))
                    {
                        lid = tf;
                        break;
                    }
                }
                discovered.Add(new BinSlot
                {
                    bin = bin,
                    animator = anim,
                    lidTransform = lid,
                    closedRot = lid ? lid.localRotation : Quaternion.identity
                });
            }
            slots = discovered.ToArray();
            for (var i = 0; i < slots.Length; i++) lookup[slots[i].bin] = i;
        }

        void OnTrashSorted(BinType bin, bool correct) => OpenLid(bin);

        public void OpenLid(BinType bin)
        {
            if (slots == null || !lookup.TryGetValue(bin, out var idx)) return;
            slots[idx].timer = openDurationSeconds;
            if (slots[idx].animator && slots[idx].animator.runtimeAnimatorController)
                slots[idx].animator.SetTrigger("Open");
        }

        void Update()
        {
            if (slots == null) return;
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i].timer <= 0f) continue;
                slots[i].timer = Mathf.Max(0f, slots[i].timer - Time.unscaledDeltaTime);
                if (slots[i].lidTransform)
                {
                    var p = slots[i].timer / Mathf.Max(0.01f, openDurationSeconds);
                    var openFactor = Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI);
                    slots[i].lidTransform.localRotation = slots[i].closedRot * Quaternion.Euler(-openAngleDegrees * openFactor, 0f, 0f);
                }
            }
        }
    }
}
