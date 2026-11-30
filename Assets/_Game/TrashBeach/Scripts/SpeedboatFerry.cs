using System.Collections;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using ReefRescue.Story;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.TrashBeach
{
    public class SpeedboatFerry : MonoBehaviour
    {
        [SerializeField] private SpeedboatEndpoint mainlandEndpoint;
        [SerializeField] private SpeedboatEndpoint zone2Endpoint;
        [SerializeField] private SpeedboatEndpoint zone3Endpoint;
        [SerializeField] private ZoneHealth gardenZone;
        [SerializeField] private SpeedboatDestinationPanel destinationPanel;
        [SerializeField] private GameObject transitBoat;
        [SerializeField] private Camera transitCamera;
        [SerializeField] private ParticleSystem wakeParticles;
        [SerializeField] private SwimController swim;
        [SerializeField] private DiverArms diverArms;
        [SerializeField] private StoryManager storyManager;
        [SerializeField] private ZoneHealth lagoonZone;
        [SerializeField] private StoryOverlaysUi overlays;
        [SerializeField] private GameAudioManager audioManager;
        [SerializeField] private SpillToast toast;
        [SerializeField] private DialogueBox dialogue;
        [SerializeField] private GameMenus menus;
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private SpeedboatSettings settings;

        InputAction interact;
        Coroutine rideCoroutine;
        bool isRiding;

        public bool IsRiding => isRiding;

        public static bool IsUnlocked(StoryChapter chapter, bool rainNightDone, bool lagoonHealed) =>
            chapter >= StoryChapter.Chapter2_WhereItComesFrom || rainNightDone || lagoonHealed;

        public static void EvaluateRoute(
            Vector3 start,
            Vector3 control,
            Vector3 end,
            float t,
            out Vector3 position,
            out Vector3 tangent)
        {
            var u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            var inv = 1f - u;
            position = inv * inv * start + 2f * inv * u * control + u * u * end;
            var deriv = 2f * inv * (control - start) + 2f * u * (end - control);
            tangent = deriv.sqrMagnitude > 1e-6f ? deriv.normalized : (end - start).normalized;
        }

        void Awake()
        {
            if (!settings) settings = ScriptableObject.CreateInstance<SpeedboatSettings>();
            interact = actions ? actions.FindActionMap("Player", false)?.FindAction("Interact", false) : null;
            if (wakeParticles && !wakeParticles.TryGetComponent<SoftParticles>(out _))
                wakeParticles.gameObject.AddComponent<SoftParticles>();
        }

        void OnDisable()
        {
            PromptCoordinator.Clear(this);
            if (isRiding)
                AbortImmediate();
            else
            {
                CutsceneState.Exit(this);
                if (swim) swim.SetLocked(this, false);
            }
        }

        void Update()
        {
            if (isRiding) return;

            var blocked = CutsceneState.IsActive
                || ModalUiCoordinator.HasOpenModal
                || (dialogue && dialogue.IsOpen)
                || (menus && menus.IsMenuOpen)
                || (swim && swim.IsLocked)
                || DialogueBox.WasJustClosed
                || Time.timeScale <= 0f
                || LifeguardChair.AnyOccupied;

            var cam = ActiveCameraResolver.Current;
            var eye = cam ? cam.transform : null;
            if (blocked || !eye)
            {
                PromptCoordinator.Clear(this);
                return;
            }

            var endpoint = FindTargetEndpoint(eye);
            if (!endpoint)
            {
                PromptCoordinator.Clear(this);
                return;
            }

            var unlocked = LagoonPassed;

            if (destinationPanel && destinationPanel.IsOpen)
            {
                PromptCoordinator.Clear(this);
                return;
            }
            PromptCoordinator.Set(this, PromptCoordinator.PrioritySpeedboat, unlocked ? settings.OpenPrompt : settings.PromptFor(false, endpoint.IsZone2Endpoint));

            var pressed = interact != null
                ? (interact.enabled && interact.WasPressedThisFrame())
                : (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);

            if (!pressed || !PromptCoordinator.TryConsumeInteract(Time.frameCount))
                return;

            if (!unlocked)
            {
                if (sfx) sfx.PlayOneShot(BeachSounds.SpeedboatLocked, GameAudioSettings.ScaleSfx(settings.LockedBuzzVolume));
                else if (audioManager) audioManager.PlayOneShot(BeachSounds.SpeedboatLocked, settings.LockedBuzzVolume);
                if (toast)
                    toast.Show(settings.LockedTitle, settings.LockedDetail, settings.LockedToastSeconds, null, true);
                return;
            }

            OpenDestinations(endpoint);
        }

        bool LagoonPassed => IsUnlocked(
            storyManager ? storyManager.CurrentChapter : StoryChapter.Prologue,
            storyManager && storyManager.RainNightDone,
            (storyManager && storyManager.IsLagoonHealed) || (lagoonZone && lagoonZone.Value >= 0.999f));

        bool GardenHealed => (storyManager && storyManager.CurrentChapter >= StoryChapter.Chapter3_TheGhostNet) || (gardenZone && gardenZone.Value >= 0.999f);

        bool GardenOpen => storyManager ? storyManager.IsZoneOpen(ZoneId.CoralGarden) : LagoonPassed;

        bool DropOffOpen => storyManager ? storyManager.IsZoneOpen(ZoneId.DropOff) : GardenHealed;

        SpeedboatEndpoint EndpointFor(ZoneId zone) => zone switch
        {
            ZoneId.Lagoon => mainlandEndpoint,
            ZoneId.CoralGarden => zone2Endpoint,
            _ => zone3Endpoint,
        };

        void OpenDestinations(SpeedboatEndpoint from)
        {
            var options = new List<SpeedboatDestinationPanel.Option>();
            foreach (ZoneId zone in System.Enum.GetValues(typeof(ZoneId)))
            {
                if (zone == from.Zone || !EndpointFor(zone)) continue;
                var open = SpeedboatSettings.IsDestinationUnlocked(zone, GardenOpen, DropOffOpen);
                var detail = zone == ZoneId.CoralGarden && !open && storyManager && storyManager.TownTalksPending
                    ? settings.GardenTalkDetail
                    : zone == ZoneId.CoralGarden && !open && storyManager && storyManager.StormCleanupPending
                    ? settings.GardenStormDetail
                    : settings.DetailFor(zone, open);
                options.Add(new SpeedboatDestinationPanel.Option(zone, settings.TitleFor(zone), detail, open));
            }
            if (options.Count == 0) return;
            var departure = from.Zone;
            if (!destinationPanel)
            {
                rideCoroutine = StartCoroutine(RideRoutine(departure, options[0].Zone));
                return;
            }
            destinationPanel.Open(options, to => rideCoroutine = StartCoroutine(RideRoutine(departure, to)));
        }

        SpeedboatEndpoint FindTargetEndpoint(Transform eye)
        {
            SpeedboatEndpoint best = null;
            var bestDistance = float.MaxValue;

            Consider(mainlandEndpoint);
            Consider(zone2Endpoint);
            Consider(zone3Endpoint);
            for (var i = 0; i < SpeedboatEndpoint.Active.Count; i++)
                Consider(SpeedboatEndpoint.Active[i]);

            return best;

            void Consider(SpeedboatEndpoint candidate)
            {
                if (!candidate || !candidate.isActiveAndEnabled) return;
                var point = candidate.ClosestPoint(eye.position);
                var dist = Vector3.Distance(eye.position, point);
                if (dist < bestDistance && TrashCollector.CanReach(eye.position, eye.forward, point, candidate.InteractReach, candidate.AimDegrees))
                {
                    best = candidate;
                    bestDistance = dist;
                }
            }
        }

        public void AbortImmediate()
        {
            if (rideCoroutine != null)
            {
                StopCoroutine(rideCoroutine);
                rideCoroutine = null;
            }
            FinishAndCleanup();
        }

        IEnumerator RideRoutine(ZoneId from, ZoneId to)
        {
            isRiding = true;
            PromptCoordinator.Clear(this);
            LifeguardChair.StandUpAny();
            ModalUiCoordinator.CloseAllModals();
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);

            try
            {
                var fade = settings.FadeSeconds;
                if (overlays) yield return overlays.FadeRoutine(0f, 1f, fade);

                if (overlays) overlays.ShowCutsceneLetterbox(true, null, settings.CaptionFor(to), true);
                var departure = EndpointFor(from);
                var arrival = EndpointFor(to);
                SetDockedBoatsVisible(false);
                settings.Route(
                    to == ZoneId.Lagoon,
                    to == ZoneId.Lagoon ? (arrival ? arrival.transform : null) : (departure ? departure.transform : null),
                    to == ZoneId.Lagoon ? (departure ? departure.transform : null) : (arrival ? arrival.transform : null),
                    out var start,
                    out var control,
                    out var end);
                control = settings.RouteControl(from, to, start, end);

                if (transitBoat)
                {
                    EvaluateRoute(start, control, end, 0f, out var initPos, out var initTan);
                    var flatTan = new Vector3(initTan.x, 0f, initTan.z);
                    var initRot = flatTan.sqrMagnitude > 1e-4f
                        ? Quaternion.LookRotation(flatTan.normalized, Vector3.up)
                        : Quaternion.identity;
                    transitBoat.transform.SetPositionAndRotation(initPos, initRot);
                    transitBoat.SetActive(true);
                }

                if (transitCamera)
                {
                    transitCamera.gameObject.SetActive(true);
                    transitCamera.enabled = true;
                    ActiveCameraResolver.Push(transitCamera);
                }

                if (diverArms) diverArms.SetArmsVisible(false);
                if (wakeParticles) wakeParticles.Play(true);
                if (audioManager) audioManager.PlaySpeedboatLoop(true, 1f);

                if (overlays) yield return overlays.FadeRoutine(1f, 0f, fade);

                var duration = settings.RideSeconds;
                var elapsed = 0f;
                while (elapsed < duration)
                {
                    if (elapsed >= settings.SkipAfterSeconds && Time.timeScale > 0f && IsSkipPressed())
                        break;

                    elapsed += Time.deltaTime;
                    var u = Mathf.Clamp01(elapsed / duration);
                    EvaluateRoute(start, control, end, u, out var pos, out var tangent);
                    pos.y += settings.BobOffset(elapsed);

                    var flatTan = new Vector3(tangent.x, 0f, tangent.z);
                    var yawRot = flatTan.sqrMagnitude > 1e-4f
                        ? Quaternion.LookRotation(flatTan.normalized, Vector3.up)
                        : Quaternion.identity;
                    if (transitBoat)
                        transitBoat.transform.SetPositionAndRotation(pos, yawRot * settings.Tilt(elapsed));

                    yield return null;
                }

                if (overlays) yield return overlays.FadeRoutine(0f, 1f, fade);

                var destPos = settings.ArrivalPosition(to == ZoneId.Lagoon, arrival ? arrival.DisembarkPoint : null);
                if (swim) swim.Teleport(destPos, settings.ArrivalRotation(to));

                RestoreRideVisuals();
                if (overlays) yield return overlays.FadeRoutine(1f, 0f, fade);
            }
            finally
            {
                FinishAndCleanup();
            }
        }

        static bool IsSkipPressed()
        {
            var kbSkip = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            var mouseSkip = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return kbSkip || mouseSkip;
        }

        void RestoreRideVisuals()
        {
            SetDockedBoatsVisible(true);

            if (wakeParticles) wakeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (audioManager) audioManager.PlaySpeedboatLoop(false);

            if (transitCamera)
            {
                ActiveCameraResolver.Pop(transitCamera);
                transitCamera.enabled = false;
                transitCamera.gameObject.SetActive(false);
            }
            if (transitBoat) transitBoat.SetActive(false);
            if (overlays) overlays.ShowCutsceneLetterbox(false);
            if (diverArms) diverArms.SetArmsVisible(true);
        }

        void SetDockedBoatsVisible(bool visible)
        {
            foreach (var endpoint in new[] { mainlandEndpoint, zone2Endpoint, zone3Endpoint })
                if (endpoint && endpoint.VisualRoot) endpoint.VisualRoot.SetActive(visible);
        }

        void FinishAndCleanup()
        {
            RestoreRideVisuals();
            if (overlays) overlays.SetFade(0f);
            if (swim) swim.SetLocked(this, false);
            CutsceneState.Exit(this);
            isRiding = false;
            rideCoroutine = null;
        }
    }
}
