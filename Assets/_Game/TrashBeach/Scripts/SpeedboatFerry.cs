using System.Collections;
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

            var unlocked = IsUnlocked(
                storyManager ? storyManager.CurrentChapter : StoryChapter.Prologue,
                storyManager && storyManager.RainNightDone,
                (storyManager && storyManager.IsLagoonHealed) || (lagoonZone && lagoonZone.Value >= 0.999f));

            PromptCoordinator.Set(this, PromptCoordinator.PrioritySpeedboat, settings.PromptFor(unlocked, endpoint.IsZone2Endpoint));

            var pressed = interact != null
                ? (interact.enabled && interact.WasPressedThisFrame())
                : (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);

            if (!pressed || !PromptCoordinator.TryConsumeInteract(Time.frameCount))
                return;

            if (!unlocked)
            {
                if (sfx) sfx.PlayOneShot(SortingSounds.Buzz, GameAudioSettings.ScaleSfx(settings.LockedBuzzVolume));
                else if (audioManager) audioManager.PlayOneShot(SortingSounds.Buzz, settings.LockedBuzzVolume);
                if (toast)
                    toast.Show(settings.LockedTitle, settings.LockedDetail, settings.LockedToastSeconds, null, true);
                return;
            }

            rideCoroutine = StartCoroutine(RideRoutine(endpoint.IsZone2Endpoint));
        }

        SpeedboatEndpoint FindTargetEndpoint(Transform eye)
        {
            SpeedboatEndpoint best = null;
            var bestDistance = float.MaxValue;

            Consider(mainlandEndpoint);
            Consider(zone2Endpoint);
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

        IEnumerator RideRoutine(bool toMainland)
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

                if (overlays) overlays.ShowCutsceneLetterbox(true, settings.CaptionFor(toMainland), settings.SkipHint, true);

                var departure = toMainland ? zone2Endpoint : mainlandEndpoint;
                if (departure && departure.VisualRoot) departure.VisualRoot.SetActive(false);

                settings.Route(
                    toMainland,
                    mainlandEndpoint ? mainlandEndpoint.transform : null,
                    zone2Endpoint ? zone2Endpoint.transform : null,
                    out var start,
                    out var control,
                    out var end);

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

                var arrival = toMainland ? mainlandEndpoint : zone2Endpoint;
                var destPos = settings.ArrivalPosition(toMainland, arrival ? arrival.DisembarkPoint : null);
                if (swim) swim.Teleport(destPos, settings.ArrivalRotation(toMainland));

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
            if (mainlandEndpoint && mainlandEndpoint.VisualRoot) mainlandEndpoint.VisualRoot.SetActive(true);
            if (zone2Endpoint && zone2Endpoint.VisualRoot) zone2Endpoint.VisualRoot.SetActive(true);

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
