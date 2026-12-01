using System.Collections;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Story
{
    public class StoryCutsceneCamera : MonoBehaviour
    {
        [SerializeField] private Camera cutsceneCam;
        [SerializeField] private StoryOverlaysUi overlays;
        [SerializeField] private DiverArms diverArms;
        [SerializeField] private string playingHint = "[Space] or [E] Next · [Backspace] Skip";
        [SerializeField] private string waitingHint = "Press [Space], [E] or Click to continue";
        [SerializeField] private float minimumShotSeconds = 0.3f;

        public bool IsPlaying { get; private set; }
        GameAudioManager audioManager;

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
                    if (overlays)
                    {
                        overlays.ShowCutsceneLetterbox(true, shot.eyebrow, shot.caption, true);
                        overlays.SetCutsceneHint(playingHint, false);
                    }

                    var dur = Mathf.Max(0.1f, shot.duration);
                    var elapsed = 0f;
                    var shotElapsed = 0f;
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
                        if (WasContinuePressed(shotElapsed, minimumShotSeconds))
                        {
                            elapsed = dur;
                            PlayCaptionSound();
                        }
                        else elapsed += dt;
                        ApplyShot(shot, ShotProgress(elapsed, dur));
                        yield return null;
                    }

                    if (skipped) break;
                    ApplyShot(shot, 1f);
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
                        yield return null;
                    }

                    if (skipped) break;
                    PlayCaptionSound();
                }

                if (!skipped && blendEndCamera && endBlendSeconds > 0.01f)
                {
                    if (overlays) overlays.ShowCutsceneLetterbox(false);
                    var startPos = cutsceneCam.transform.position;
                    var startRot = cutsceneCam.transform.rotation;
                    var blendElapsed = 0f;

                    while (blendElapsed < endBlendSeconds)
                    {
                        if (WasSkipPressed(totalElapsed)) break;
                        var dt = Time.deltaTime;
                        blendElapsed += dt;
                        totalElapsed += dt;

                        var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendElapsed / endBlendSeconds));
                        cutsceneCam.transform.position = Vector3.Lerp(startPos, blendEndCamera.position, t);
                        cutsceneCam.transform.rotation = Quaternion.Slerp(startRot, blendEndCamera.rotation, t);
                        yield return null;
                    }
                }
            }
            finally
            {
                StopImmediate();
            }
        }

        void PlayCaptionSound()
        {
            if (!audioManager) audioManager = FindFirstObjectByType<GameAudioManager>();
            if (audioManager) audioManager.PlayOneShot(UiSounds.CaptionNext, 0.6f);
        }

        public static float ShotProgress(float elapsed, float duration) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));

        void ApplyShot(CutsceneShot shot, float t)
        {
            var pos = Vector3.Lerp(shot.startPos, shot.endPos, t);
            var look = Vector3.Lerp(shot.startLook, shot.endLook, t);
            cutsceneCam.transform.position = pos;
            var dir = look - pos;
            if (dir.sqrMagnitude > 0.0001f)
                cutsceneCam.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        public void FocusSpeaker(Transform speaker)
        {
            if (!cutsceneCam || !speaker) return;
            var front = Vector3.ProjectOnPlane(speaker.forward, Vector3.up).normalized;
            if (front.sqrMagnitude < 0.01f) front = Vector3.forward;
            var bounds = new Bounds(speaker.position + Vector3.up * 0.9f, Vector3.up * 1.8f);
            foreach (var renderer in speaker.GetComponentsInChildren<SkinnedMeshRenderer>())
                bounds.Encapsulate(renderer.bounds);
            var target = new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, 0.78f), bounds.center.z);
            var position = target + front * Mathf.Max(1.25f, bounds.size.y);
            cutsceneCam.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-front));
            if (IsPlaying) return;
            IsPlaying = true;
            cutsceneCam.enabled = true;
            ActiveCameraResolver.Push(cutsceneCam);
            if (diverArms) diverArms.SetArmsVisible(false);
        }

        public void StopImmediate()
        {
            IsPlaying = false;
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
