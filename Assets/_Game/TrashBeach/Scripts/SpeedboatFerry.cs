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
        [SerializeField] private float rideSeconds = 4.2f;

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

        public static string PromptFor(bool unlocked, bool fromZone2)
        {
            if (!unlocked)
                return "[E] Speedboat locked — Heal Zone 1 Lagoon first";
            return fromZone2
                ? "[E] Ride speedboat to Mainland Dock"
                : "[E] Ride speedboat to Coral Garden";
        }

        void Awake()
        {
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

            PromptCoordinator.Set(this, PromptCoordinator.PrioritySpeedboat, PromptFor(unlocked, endpoint.IsZone2Endpoint));

            var pressed = interact != null
                ? (interact.enabled && interact.WasPressedThisFrame())
                : (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);

            if (!pressed || !PromptCoordinator.TryConsumeInteract(Time.frameCount))
                return;

            if (!unlocked)
            {
                var vol = GameAudioSettings.ScaleSfx(0.75f);
                if (sfx) sfx.PlayOneShot(SortingSounds.Buzz, vol);
                else if (audioManager) audioManager.PlayOneShot(SortingSounds.Buzz, vol);
                if (toast)
                    toast.Show("Speedboat Locked", "Clean all trash and plant all coral in Zone 1 Lagoon first!", 2.8f, null, true);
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
                if (overlays) yield return overlays.FadeRoutine(0f, 1f, 0.22f);

                var eyebrow = toMainland ? "SPEEDBOAT · RETURNING TO MAINLAND" : "SPEEDBOAT · HEADING TO CORAL GARDEN";
                if (overlays) overlays.ShowCutsceneLetterbox(true, eyebrow, "Press [Space] or Click to Skip", true);

                var departure = toMainland ? zone2Endpoint : mainlandEndpoint;
                if (departure && departure.VisualRoot) departure.VisualRoot.SetActive(false);

                var start = toMainland
                    ? (zone2Endpoint ? zone2Endpoint.transform.position : new Vector3(8f, 0f, 136f))
                    : (mainlandEndpoint ? mainlandEndpoint.transform.position : new Vector3(16f, 0f, 16.5f));
                var end = toMainland
                    ? (mainlandEndpoint ? mainlandEndpoint.transform.position : new Vector3(16f, 0f, 16.5f))
                    : (zone2Endpoint ? zone2Endpoint.transform.position : new Vector3(8f, 0f, 136f));
                var control = new Vector3(19f, 0f, 76f);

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

                if (overlays) yield return overlays.FadeRoutine(1f, 0f, 0.22f);

                var duration = Mathf.Max(0.5f, rideSeconds);
                var elapsed = 0f;
                while (elapsed < duration)
                {
                    if (elapsed >= 0.5f && Time.timeScale > 0f && IsSkipPressed())
                        break;

                    elapsed += Time.deltaTime;
                    var u = Mathf.Clamp01(elapsed / duration);
                    EvaluateRoute(start, control, end, u, out var pos, out var tangent);
                    pos.y += Mathf.Sin(elapsed * 4.5f) * 0.06f;

                    var flatTan = new Vector3(tangent.x, 0f, tangent.z);
                    var yawRot = flatTan.sqrMagnitude > 1e-4f
                        ? Quaternion.LookRotation(flatTan.normalized, Vector3.up)
                        : Quaternion.identity;
                    var roll = Mathf.Sin(elapsed * 3.1f) * 3.4f;
                    var pitch = -2.0f + Mathf.Cos(elapsed * 4.2f) * 1.4f;
                    if (transitBoat)
                        transitBoat.transform.SetPositionAndRotation(pos, yawRot * Quaternion.Euler(pitch, 0f, roll));

                    yield return null;
                }

                if (overlays) yield return overlays.FadeRoutine(0f, 1f, 0.22f);

                var destPos = toMainland
                    ? (mainlandEndpoint && mainlandEndpoint.DisembarkPoint ? mainlandEndpoint.DisembarkPoint.position : new Vector3(12.8f, 1.08f, 16.5f))
                    : (zone2Endpoint && zone2Endpoint.DisembarkPoint ? zone2Endpoint.DisembarkPoint.position : new Vector3(5.2f, -1.05f, 136.0f));
                var destRot = Quaternion.Euler(0f, toMainland ? -155f : -22f, 0f);
                if (swim) swim.Teleport(destPos, destRot);

                RestoreRideVisuals();
                if (overlays) yield return overlays.FadeRoutine(1f, 0f, 0.22f);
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
