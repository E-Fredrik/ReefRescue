using System.Collections;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Story
{
    public class StoryCutsceneCamera : MonoBehaviour
    {
        static readonly float[] FramingAngles = { 28f, 18f, 40f, 10f, 52f };
        static readonly float[] FramingDistances = { 1.7f, 1.4f, 2.1f };

        [SerializeField] private Camera cutsceneCam;
        [SerializeField] private StoryOverlaysUi overlays;
        [SerializeField] private DiverArms diverArms;
        [SerializeField] private string playingHint = "[Space] or [E] Next · [Backspace] Skip";
        [SerializeField] private string waitingHint = "Press [Space], [E] or Click to continue";
        [SerializeField] private float minimumShotSeconds = 0.3f;
        [SerializeField] private float rushSeconds = 0.6f;
        [SerializeField] private float handheldStrength = 1f;
        [SerializeField] private float maxGlideMetres = 12f;
        [SerializeField] private float dissolveOutSeconds = 0.22f;
        [SerializeField] private float dissolveInSeconds = 0.4f;
        [SerializeField] private float minimumEndBlendSeconds = 1.1f;
        [SerializeField] private float speakerPushMetres = 0.3f;
        [SerializeField] private float speakerPushSeconds = 7f;

        public bool IsPlaying { get; private set; }
        GameAudioManager audioManager;
        bool runningShots;
        Transform focusTarget;
        Vector3 focusPosition;
        Vector3 focusLook;
        float focusElapsed;
        float focusSide;
        bool showingCutaway;
        CutsceneShot cutaway;
        float cutawayElapsed;

        void Awake()
        {
            if (!cutsceneCam) cutsceneCam = GetComponent<Camera>();
            if (cutsceneCam) cutsceneCam.enabled = false;
        }

        void OnDisable() => StopImmediate();

        public IEnumerator PlayShotsRoutine(CutsceneShot[] shots, Transform blendEndCamera = null, float endBlendSeconds = 0.65f)
        {
            if (shots == null || shots.Length == 0 || !cutsceneCam) yield break;

            IsPlaying = true;
            runningShots = true;
            focusTarget = null;
            var dissolveAtEnd = false;
            var faded = false;
            try
            {
                cutsceneCam.enabled = true;
                ActiveCameraResolver.Push(cutsceneCam);
                if (diverArms) diverArms.SetArmsVisible(false);

                var totalElapsed = 0f;
                var skipped = false;

                for (var i = 0; i < shots.Length; i++)
                {
                    var shot = shots[i];
                    if (i > 0 && overlays && CinematicMotion.NeedsDissolve(cutsceneCam.transform.position, shot.startPos, maxGlideMetres))
                    {
                        faded = true;
                        yield return overlays.FadeRoutine(0f, 1f, dissolveOutSeconds);
                        ApplyShot(shot, 0f);
                        StartCoroutine(overlays.FadeRoutine(1f, 0f, dissolveInSeconds));
                    }
                    if (overlays)
                    {
                        overlays.ShowCutsceneLetterbox(true, shot.eyebrow, shot.caption, true);
                        overlays.SetCutsceneHint(playingHint, false);
                    }

                    var dur = Mathf.Max(0.1f, shot.duration);
                    var elapsed = 0f;
                    var shotElapsed = 0f;
                    var rate = 1f;
                    var rushed = false;
                    while (elapsed < dur)
                    {
                        if (WasSkipPressed(totalElapsed))
                        {
                            skipped = true;
                            break;
                        }

                        var dt = Time.deltaTime;
                        shotElapsed += dt;
                        totalElapsed += dt;
                        if (!rushed && WasContinuePressed(shotElapsed, minimumShotSeconds))
                        {
                            rushed = true;
                            rate = RushRate(elapsed, dur, rushSeconds);
                            PlayCaptionSound();
                        }
                        elapsed += dt * rate;
                        ApplyShot(shot, ShotProgress(elapsed, dur));
                        yield return null;
                    }

                    if (skipped) break;
                    ApplyShot(shot, 1f);
                    if (rushed) continue;
                    if (overlays) overlays.SetCutsceneHint(waitingHint, true);
                    var waited = 0f;
                    while (!WasContinuePressed(waited, minimumShotSeconds))
                    {
                        if (WasSkipPressed(totalElapsed))
                        {
                            skipped = true;
                            break;
                        }
                        waited += Time.unscaledDeltaTime;
                        ApplyShot(shot, 1f);
                        yield return null;
                    }

                    if (skipped) break;
                    PlayCaptionSound();
                }

                if (!skipped && blendEndCamera)
                {
                    if (overlays) overlays.ShowCutsceneLetterbox(false);
                    if (overlays && CinematicMotion.NeedsDissolve(cutsceneCam.transform.position, blendEndCamera.position, maxGlideMetres))
                    {
                        faded = true;
                        yield return overlays.FadeRoutine(0f, 1f, dissolveOutSeconds);
                        dissolveAtEnd = true;
                    }
                    else if (endBlendSeconds > 0.01f)
                    {
                        var seconds = Mathf.Max(endBlendSeconds, minimumEndBlendSeconds);
                        var startPos = cutsceneCam.transform.position;
                        var startRot = cutsceneCam.transform.rotation;
                        var blendElapsed = 0f;
                        while (blendElapsed < seconds)
                        {
                            if (WasSkipPressed(totalElapsed)) break;
                            var dt = Time.deltaTime;
                            blendElapsed += dt;
                            totalElapsed += dt;
                            var t = CinematicMotion.Ease(blendElapsed / seconds);
                            cutsceneCam.transform.position = Vector3.Lerp(startPos, blendEndCamera.position, t);
                            cutsceneCam.transform.rotation = Quaternion.Slerp(startRot, blendEndCamera.rotation, t);
                            yield return null;
                        }
                    }
                }
            }
            finally
            {
                runningShots = false;
                StopImmediate();
                if (dissolveAtEnd && overlays && isActiveAndEnabled) StartCoroutine(overlays.FadeRoutine(1f, 0f, dissolveInSeconds));
                else if (faded && overlays && isActiveAndEnabled) StartCoroutine(overlays.FadeRoutine(0f, 0f, 0f));
            }
        }

        public static float RushRate(float elapsed, float duration, float rushSeconds) =>
            Mathf.Max(1f, (duration - elapsed) / Mathf.Max(0.05f, rushSeconds));

        void PlayCaptionSound()
        {
            if (!audioManager) audioManager = FindFirstObjectByType<GameAudioManager>();
            if (audioManager) audioManager.PlayOneShot(UiSounds.CaptionNext, 0.6f);
        }

        public static float ShotProgress(float elapsed, float duration) =>
            CinematicMotion.Ease(elapsed / Mathf.Max(0.01f, duration));

        void ApplyShot(CutsceneShot shot, float t)
        {
            var pos = Vector3.Lerp(shot.startPos, shot.endPos, t);
            var look = Vector3.Lerp(shot.startLook, shot.endLook, t);
            cutsceneCam.transform.SetPositionAndRotation(pos, CinematicMotion.Frame(pos, look, Time.unscaledTime, handheldStrength));
            CinematicLens.Focus(cutsceneCam, look);
        }

        public void FocusSpeaker(Transform speaker)
        {
            if (!cutsceneCam || !speaker || runningShots) return;
            if (speaker == focusTarget && IsPlaying && !showingCutaway) return;
            showingCutaway = false;
            var head = SpeakerHead(speaker);
            var listener = Camera.main && Camera.main != cutsceneCam ? Camera.main.transform.position : head + speaker.forward * 2f;
            if (!IsPlaying || focusTarget == null) focusSide = Vector3.Dot(Vector3.Cross(Vector3.up, listener - head), speaker.forward) >= 0f ? 1f : -1f;
            focusPosition = ClearFraming(speaker, head, listener, out focusLook);
            focusTarget = speaker;
            focusElapsed = 0f;
            PlaceSpeakerShot();
            BeginFraming();
        }

        public void ShowCutaway(CutsceneShot shot)
        {
            if (!cutsceneCam || runningShots) return;
            cutaway = shot;
            cutawayElapsed = 0f;
            showingCutaway = true;
            focusTarget = null;
            ApplyShot(cutaway, 0f);
            BeginFraming();
        }

        void BeginFraming()
        {
            CutsceneState.SetHudHidden(this, true);
            if (IsPlaying) return;
            IsPlaying = true;
            cutsceneCam.enabled = true;
            ActiveCameraResolver.Push(cutsceneCam);
            if (diverArms) diverArms.SetArmsVisible(false);
        }

        static Vector3 SpeakerHead(Transform speaker)
        {
            var bounds = new Bounds(speaker.position + Vector3.up * 0.9f, Vector3.up * 1.8f);
            foreach (var renderer in speaker.GetComponentsInChildren<SkinnedMeshRenderer>())
                bounds.Encapsulate(renderer.bounds);
            return new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, 0.86f), bounds.center.z);
        }

        Vector3 ClearFraming(Transform speaker, Vector3 head, Vector3 listener, out Vector3 look)
        {
            var fallback = CinematicMotion.SpeakerFraming(head, listener, focusSide, FramingAngles[0], FramingDistances[0], out look);
            foreach (var side in new[] { focusSide, -focusSide })
            foreach (var distance in FramingDistances)
            foreach (var angle in FramingAngles)
            {
                var position = CinematicMotion.SpeakerFraming(head, listener, side, angle, distance, out var candidateLook);
                if (Blocked(speaker, head, position)) continue;
                focusSide = side;
                look = candidateLook;
                return position;
            }
            return fallback;
        }

        static bool Blocked(Transform speaker, Vector3 head, Vector3 position)
        {
            foreach (var hit in Physics.OverlapSphere(position, 0.25f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(speaker) && !hit.GetComponentInParent<SwimController>()) return true;
            var toCamera = position - head;
            foreach (var hit in Physics.RaycastAll(head, toCamera.normalized, toCamera.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(speaker) && !hit.collider.GetComponentInParent<SwimController>()) return true;
            return false;
        }

        void LateUpdate()
        {
            if (!IsPlaying || runningShots) return;
            if (showingCutaway)
            {
                cutawayElapsed += Time.deltaTime;
                ApplyShot(cutaway, ShotProgress(cutawayElapsed, cutaway.duration));
                return;
            }
            if (!focusTarget) return;
            focusElapsed += Time.deltaTime;
            PlaceSpeakerShot();
        }

        void PlaceSpeakerShot()
        {
            var push = (focusLook - focusPosition).normalized * speakerPushMetres * CinematicMotion.Ease(focusElapsed / speakerPushSeconds);
            var position = focusPosition + push;
            cutsceneCam.transform.SetPositionAndRotation(position, CinematicMotion.Frame(position, focusLook, Time.unscaledTime, handheldStrength * 0.7f));
            CinematicLens.Focus(cutsceneCam, focusLook);
        }

        public void StopImmediate()
        {
            IsPlaying = false;
            focusTarget = null;
            showingCutaway = false;
            CutsceneState.SetHudHidden(this, false);
            if (cutsceneCam)
            {
                ActiveCameraResolver.Pop(cutsceneCam);
                cutsceneCam.enabled = false;
            }
            if (overlays) overlays.ShowCutsceneLetterbox(false);
            if (diverArms) diverArms.SetArmsVisible(true);
        }

        static bool WasSkipPressed(float totalElapsed)
        {
            if (totalElapsed < 0.45f || Time.timeScale <= 0f) return false;
            return Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame;
        }

        static bool WasContinuePressed(float shownSeconds, float minimumSeconds)
        {
            if (shownSeconds < minimumSeconds || Time.timeScale <= 0f) return false;
            var keyboard = Keyboard.current;
            var key = keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame);
            var click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            var pad = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
            return key || click || pad;
        }
    }
}
