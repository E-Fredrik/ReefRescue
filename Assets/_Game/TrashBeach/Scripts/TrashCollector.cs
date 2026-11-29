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
        [SerializeField] private Clinic clinic;
        [SerializeField] private SpillToast card;
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private DiverArms arms;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private AudioClip bagFullSound;

        InputAction interact;
        Transform eye;
        SwimController swim;
        TrashItem target;
        TrashStation station;
        LifeguardChair chair;
        string prompt = string.Empty;
        int promptPriority;

        public Bag Bag { get; private set; }
        public Wallet Wallet => wallet;

        void Awake()
        {
            Bag = new Bag(settings.StartCapacity);
            swim = GetComponent<SwimController>();
            interact = actions ? actions.FindActionMap("Player", false)?.FindAction("Interact", false) : null;
        }

        void Start()
        {
            if (Camera.main) eye = Camera.main.transform;
            if (!clinic) clinic = FindAnyObjectByType<Clinic>();
            RaiseBagChanged();
        }

        void OnDisable()
        {
            SetTarget(null);
            station = null;
            chair = null;
            SetPrompt(string.Empty, 0);
        }

        void Update()
        {
            if (!eye && Camera.main) eye = Camera.main.transform;
            var looking = eye
                && interact != null
                && interact.enabled
                && !PanelBusy
                && !CutsceneState.IsActive
                && !ModalUiCoordinator.HasOpenModal
                && Time.timeScale > 0f
                && !ReefRescue.Story.TownsfolkNpc.IsBlockingInteract
                && !ReefRescue.Story.DialogueBox.WasJustClosed;
            SetTarget(looking ? FindTarget() : null);
            station = looking && !target ? FindStation() : null;
            chair = looking && !target && !station ? FindChair() : null;
            if (target)
                SetPrompt(PromptFor(target), PromptCoordinator.PriorityTrash);
            else if (station)
                SetPrompt(StationPrompt(station), PromptCoordinator.PriorityStation);
            else if (chair)
                SetPrompt(chair.SitPrompt, PromptCoordinator.PriorityChair);
            else
                SetPrompt(string.Empty, 0);

            if (!looking || interact == null || !interact.WasPressedThisFrame()) return;
            if (!target && !station && !chair) return;
            if (!PromptCoordinator.TryConsumeInteract(Time.frameCount)) return;
            if (target) TryCollect(target);
            else if (station && station.Kind == StationKind.Shop && shopPanel) shopPanel.Open();
            else if (station && station.Kind == StationKind.Clinic && clinic) clinic.TryHeal();
            else if (station && station.Kind != StationKind.Shop && station.Kind != StationKind.Clinic && Bag.Count > 0 && stationPanel) stationPanel.Open(station.Kind, this);
            else if (chair) chair.TrySit(swim, eye);
        }

        public void SetCapacity(int capacity)
        {
            Bag.SetCapacity(capacity);
            RaiseBagChanged();
        }

        public void RestoreBagItems(System.Collections.Generic.IEnumerable<TrashType> items)
        {
            Bag.TakeAll();
            if (items != null)
                foreach (var t in items)
                    if (t) Bag.TryAdd(t);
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

        public static bool ShouldShowCollectedToast(bool isFirstDiscovery, bool toastShownThisFrame) =>
            !isFirstDiscovery && !toastShownThisFrame;

        void TryCollect(TrashItem item)
        {
            if (!Bag.TryAdd(item.Type))
            {
                Play(bagFullSound ? bagFullSound : TrashSounds.BagFull);
                if (card) card.Show(settings.BagFullTitle, settings.BagFullDetail, settings.CardSeconds, settings.BagIcon, true);
                return;
            }
            var type = item.Type;
            var isFirstDiscovery = log && !log.IsFound(type);
            item.Collect();
            if (log) log.Record(type);
            if (isFirstDiscovery)
            {
                if (card) card.Hide();
            }
            else if (card && ShouldShowCollectedToast(false, card.ShownThisFrame))
            {
                card.Show(settings.CollectedTitle(type.DisplayName), settings.CollectedDetail(type.Rarity.ToString()), settings.CardSeconds, type.Icon);
            }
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

        bool PanelBusy => (stationPanel && (stationPanel.IsOpen || stationPanel.JustClosed))
            || (shopPanel && (shopPanel.IsOpen || shopPanel.JustClosed))
            || LifeguardChair.AnyOccupied;

        string StationPrompt(TrashStation near)
        {
            if (!near) return string.Empty;
            if (near.Kind == StationKind.Shop) return shopPanel ? shopPanel.Prompt : string.Empty;
            if (near.Kind == StationKind.Clinic) return clinic ? clinic.Prompt() : string.Empty;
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
                if (candidate.Kind == StationKind.Clinic &&
                    Physics.Linecast(eye.position, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                best = candidate;
                bestDistance = distance;
            }
            return best;
        }

        LifeguardChair FindChair()
        {
            LifeguardChair best = null;
            var bestDistance = float.MaxValue;
            foreach (var candidate in LifeguardChair.Active)
            {
                if (!candidate || candidate.IsOccupied) continue;
                var point = candidate.SeatWorldPosition;
                var distance = Vector3.Distance(eye.position, point);
                if (distance >= bestDistance || !CanReach(eye.position, eye.forward, point, candidate.Reach, candidate.AimDegrees) || !candidate.HasClearView(eye.position)) continue;
                best = candidate;
                bestDistance = distance;
            }
            return best;
        }

        void SetPrompt(string text, int priority)
        {
            var next = text ?? string.Empty;
            if (next == prompt && priority == promptPriority) return;
            prompt = next;
            promptPriority = priority;
            if (string.IsNullOrEmpty(prompt))
                PromptCoordinator.Clear(this);
            else
                PromptCoordinator.Set(this, priority, prompt);
        }

        void Play(AudioClip clip)
        {
            if (audioSource && clip) audioSource.PlayOneShot(clip, GameAudioSettings.ScaleSfx(1f));
        }

        public static bool CanReach(Vector3 eye, Vector3 forward, Vector3 target, float reach, float aimDegrees)
        {
            var toTarget = target - eye;
            return toTarget.magnitude <= reach && Vector3.Angle(forward, toTarget) <= aimDegrees;
        }
    }
}
