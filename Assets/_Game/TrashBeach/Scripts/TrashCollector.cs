using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.TrashBeach
{
    public class TrashCollector : MonoBehaviour
    {
        [SerializeField] private BagSettings settings;
        [SerializeField] private SortingSettings sorting;
        [SerializeField] private Wallet wallet;
        [SerializeField] private TrashLog log;
        [SerializeField] private StationPanel stationPanel;
        [SerializeField] private ShopPanel shopPanel;
        [SerializeField] private SpillToast card;
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private DiverArms arms;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private AudioClip bagFullSound;

        InputAction interact;
        Transform eye;
        TrashItem target;
        TrashStation station;
        string prompt = string.Empty;

        public Bag Bag { get; private set; }
        public Wallet Wallet => wallet;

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
            SetTarget(null);
            station = null;
            SetPrompt(string.Empty);
        }

        void Update()
        {
            var looking = eye && interact.enabled && !PanelBusy;
            SetTarget(looking ? FindTarget() : null);
            station = looking && !target ? FindStation() : null;
            SetPrompt(target ? PromptFor(target) : StationPrompt(station));
            if (!interact.WasPressedThisFrame()) return;
            if (target) TryCollect(target);
            else if (station && station.Kind == StationKind.Shop && shopPanel) shopPanel.Open();
            else if (station && Bag.Count > 0 && stationPanel) stationPanel.Open(station.Kind, this);
        }

        public void SetCapacity(int capacity)
        {
            Bag.SetCapacity(capacity);
            RaiseBagChanged();
        }

        public void RaiseBagChanged() => GameEvents.RaiseBagChanged(Bag.Count, Bag.Capacity);

        public void PlaySound(AudioClip clip) => Play(clip);

        void SetTarget(TrashItem next)
        {
            if (target == next) return;
            if (target) target.SetFocused(false);
            target = next;
            if (target) target.SetFocused(true);
        }

        void TryCollect(TrashItem item)
        {
            if (!Bag.TryAdd(item.Type))
            {
                Play(bagFullSound ? bagFullSound : TrashSounds.BagFull);
                if (card) card.Show(settings.BagFullTitle, settings.BagFullDetail, settings.CardSeconds, settings.BagIcon, true);
                return;
            }
            var type = item.Type;
            item.Collect();
            if (log) log.Record(type);
            if (card && !card.ShownThisFrame) card.Show(settings.CollectedTitle(type.DisplayName), settings.CollectedDetail(type.Rarity.ToString()), settings.CardSeconds, type.Icon);
            SetTarget(null);
            if (arms) arms.PlayGrab();
            Play(pickupSound ? pickupSound : TrashSounds.Pickup(type.Bin));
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

        bool PanelBusy => (stationPanel && (stationPanel.IsOpen || stationPanel.JustClosed)) || (shopPanel && (shopPanel.IsOpen || shopPanel.JustClosed));

        string StationPrompt(TrashStation near)
        {
            if (!near) return string.Empty;
            if (near.Kind == StationKind.Shop) return shopPanel ? shopPanel.Prompt : string.Empty;
            return sorting ? sorting.Prompt(near.Kind, Bag.Count == 0) : string.Empty;
        }

        TrashStation FindStation()
        {
            if (!sorting) return null;
            TrashStation best = null;
            var bestDistance = float.MaxValue;
            foreach (var candidate in TrashStation.Active)
            {
                var point = candidate.ClosestPoint(eye.position);
                var distance = Vector3.Distance(eye.position, point);
                if (distance >= bestDistance || !CanReach(eye.position, eye.forward, point, sorting.StationReach, sorting.StationAimDegrees)) continue;
                best = candidate;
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
