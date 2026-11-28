using System.Collections;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Story
{
    /// <summary>
    /// Drives multi-shot cinematic camera tours with letterbox captions and skip support.
    /// </summary>
    public class StoryCutsceneCamera : MonoBehaviour
    {
        public struct Shot
        {
            public Vector3 startPos;
            public Vector3 endPos;
            public Vector3 startLook;
            public Vector3 endLook;
            public float duration;
            public string eyebrow;
            public string caption;
        }

        [SerializeField] private Camera cutsceneCam;
        [SerializeField] private StoryOverlaysUi overlays;
        [SerializeField] private DiverArms diverArms;

        public bool IsPlaying { get; private set; }

        void Awake()
        {
            if (!cutsceneCam) cutsceneCam = GetComponent<Camera>();
            if (cutsceneCam) cutsceneCam.enabled = false;
        }

        void OnDisable() => StopImmediate();

        public static Shot[] BuildOpeningTourShots()
        {
            return new[]
            {
                new Shot
                {
                    startPos = new Vector3(-28f, 16f, -110f),
                    endPos = new Vector3(22f, 11f, -45f),
                    startLook = new Vector3(0f, 3f, -72f),
                    endLook = new Vector3(0f, 2.5f, -35f),
                    duration = 3.2f,
                    eyebrow = "PELANGI BAY · THE COASTAL TOWN",
                    caption = "Beyond the palm-lined shore sits Pelangi Bay — a coastal town whose livelihood depends on a healthy sea."
                },
                new Shot
                {
                    startPos = new Vector3(24f, 6.5f, -26f),
                    endPos = new Vector3(-22f, 5.5f, -6f),
                    startLook = new Vector3(-4f, 2.2f, -18f),
                    endLook = new Vector3(-2f, 2.0f, -10f),
                    duration = 3.2f,
                    eyebrow = "BEACHFRONT · SHACK, SHOP & TOWER",
                    caption = "Bu Sari's Shack, the Gear Shop, and Pak Hadi's Lifeguard Tower stand quiet along the shore."
                },
                new Shot
                {
                    startPos = new Vector3(-8f, -3.5f, 34f),
                    endPos = new Vector3(-15f, -6.2f, 54f),
                    startLook = new Vector3(-18.5f, -7.8f, 59f),
                    endLook = new Vector3(-18.5f, -7.8f, 59f),
                    duration = 3.0f,
                    eyebrow = "THE SHALLOW LAGOON",
                    caption = "Town runoff from the storm drain and drifted litter have choked the nearshore reef."
                },
                new Shot
                {
                    startPos = new Vector3(12f, -4.5f, 56f),
                    endPos = new Vector3(-2f, 3.2f, 2f),
                    startLook = new Vector3(0f, -5.5f, 44f),
                    endLook = new Vector3(-5.5f, 1.5f, -8f),
                    duration = 3.2f,
                    eyebrow = "YOUR FIRST SHIFT BEGINS",
                    caption = "Ivan is waiting on the sand. Dive in, recover the trash, and help the bleached lagoon bloom again."
                }
            };
        }

        public static Shot[] BuildZone2PreviewShots()
        {
            return new[]
            {
                new Shot
                {
                    startPos = new Vector3(-12f, -5.0f, 52f),
                    endPos = new Vector3(14f, 5.0f, 20f),
                    startLook = new Vector3(-18.5f, -7.8f, 59f),
                    endLook = new Vector3(16f, 1.2f, 16.5f),
                    duration = 2.8f,
                    eyebrow = "ZONE 1 · STORM DRAIN SPILL",
                    caption = "Clear the fresh spill in the lagoon, then board the dock speedboat to head straight out to deeper water."
                },
                new Shot
                {
                    startPos = new Vector3(14f, 6.0f, 70f),
                    endPos = new Vector3(-8f, -8.5f, 134f),
                    startLook = new Vector3(0f, -6f, 118f),
                    endLook = new Vector3(0f, -12f, 144f),
                    duration = 3.2f,
                    eyebrow = "ZONE 2 · CORAL GARDEN",
                    caption = "Follow the runoff trail into the Coral Garden and uncover where Pelangi Bay's litter comes from."
                }
            };
        }

        public IEnumerator PlayShotsRoutine(Shot[] shots, Transform blendEndCamera = null, float endBlendSeconds = 0.65f)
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
                    if (overlays) overlays.ShowCutsceneLetterbox(true, shot.eyebrow, shot.caption, true);

                    var dur = Mathf.Max(0.1f, shot.duration);
                    var elapsed = 0f;
                    while (elapsed < dur)
                    {
                        if (WasSkipPressed(totalElapsed))
                        {
                            skipped = true;
                            break;
                        }

                        var dt = Time.deltaTime;
                        elapsed += dt;
                        totalElapsed += dt;

                        var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                        var pos = Vector3.Lerp(shot.startPos, shot.endPos, t);
                        var look = Vector3.Lerp(shot.startLook, shot.endLook, t);
                        cutsceneCam.transform.position = pos;
                        var dir = look - pos;
                        if (dir.sqrMagnitude > 0.0001f)
                            cutsceneCam.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

                        yield return null;
                    }

                    if (skipped) break;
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
            var space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            var click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return space || click;
        }
    }
}
