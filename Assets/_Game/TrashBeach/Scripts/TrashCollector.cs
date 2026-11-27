using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.TrashBeach
{
    public class TrashCollector : MonoBehaviour
    {
        [SerializeField] private BagSettings settings;
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private DiverArms arms;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private AudioClip bagFullSound;

        InputAction interact;
        Transform eye;
        TrashItem target;
        string prompt = string.Empty;

        public Bag Bag { get; private set; }

        void Awake()
        {
            Bag = new Bag(settings.StartCapacity);
            interact = actions.FindActionMap("Player", true).FindAction("Interact", true);
        }

        void Start()
        {
            if (Camera.main) eye = Camera.main.transform;
            RaiseBagChanged();
        }

        void OnDisable()
        {
            target = null;
            SetPrompt(string.Empty);
        }

        void Update()
        {
            target = eye && interact.enabled ? FindTarget() : null;
            SetPrompt(PromptFor(target));
            if (target && interact.WasPressedThisFrame()) TryCollect(target);
        }

        public void SetCapacity(int capacity)
        {
            Bag.SetCapacity(capacity);
            RaiseBagChanged();
        }

        public void RaiseBagChanged() => GameEvents.RaiseBagChanged(Bag.Count, Bag.Capacity);

        void TryCollect(TrashItem item)
        {
            if (!Bag.TryAdd(item.Type))
            {
                Play(bagFullSound);
                return;
            }
            item.Collect();
            target = null;
            if (arms) arms.PlayGrab();
            Play(pickupSound);
            RaiseBagChanged();
        }

        string PromptFor(TrashItem item)
        {
            if (!item) return string.Empty;
            return Bag.IsFull ? settings.BagFullPrompt : settings.PickupPrompt(item.Type.DisplayName);
        }

        TrashItem FindTarget()
        {
            TrashItem best = null;
            var bestDistance = float.MaxValue;
            foreach (var item in TrashItem.Active)
            {
                if (!item.Type) continue;
                var position = item.transform.position;
                var distance = Vector3.Distance(eye.position, position);
                if (distance >= bestDistance || !CanReach(eye.position, eye.forward, position, settings.PickupReach, settings.PickupAimDegrees)) continue;
                best = item;
                bestDistance = distance;
            }
            return best;
        }

        void SetPrompt(string text)
        {
            if (text == prompt) return;
            prompt = text;
            GameEvents.RaisePromptChanged(text);
        }

        void Play(AudioClip clip)
        {
            if (audioSource && clip) audioSource.PlayOneShot(clip);
        }

        public static bool CanReach(Vector3 eye, Vector3 forward, Vector3 target, float reach, float aimDegrees)
        {
            var toTarget = target - eye;
            return toTarget.magnitude <= reach && Vector3.Angle(forward, toTarget) <= aimDegrees;
        }
    }
}
