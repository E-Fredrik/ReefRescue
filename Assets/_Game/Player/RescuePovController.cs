using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Player
{
    public class RescuePovController : MonoBehaviour
    {
        Transform rig;
        Transform towCamera;
        Transform ivan;
        Transform rescueFloat;
        Transform rescueBoat;
        Transform towRope;
        Animator ivanAnimator;
        Transform ivanUpperArm;
        Transform ivanForearm;
        Transform ivanHand;
        static readonly int TalkingHash = Animator.StringToHash("Talking");
        static readonly int TangledHash = Animator.StringToHash("Tangled");
        AudioSource audioSource;
        Vector3 startPos;
        Vector3 endPos;
        float duration;
        float elapsed;
        float strokeTimer;
        bool active;

        public bool IsPlaying => active;

        void Awake()
        {
            rig = transform.Find("Rig");
            if (rig)
            {
                towCamera = rig.Find("TowCamera");
                ivan = rig.Find("Ivan");
                rescueFloat = rig.Find("RescueFloat");
                rescueBoat = rig.Find("RescueBoat");
                towRope = rig.Find("TowRope");
            }
            if (ivan)
            {
                ivanAnimator = ivan.GetComponent<Animator>();
                ivanUpperArm = FindDeep(ivan, "DEF-upper_arm.R");
                ivanForearm = FindDeep(ivan, "DEF-forearm.R");
                ivanHand = FindDeep(ivan, "DEF-hand.R");
            }
            audioSource = GetComponent<AudioSource>();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        public void BeginTow(Vector3 fromWorld, Vector3 toWorld, float towSeconds)
        {
            active = true;
            CutsceneState.SetHudHidden(this, true);
            elapsed = 0f;
            strokeTimer = 0.25f;
            duration = Mathf.Max(0.01f, towSeconds);
            if (ivanAnimator && ivanAnimator.runtimeAnimatorController)
            {
                ivanAnimator.SetBool(TalkingHash, false);
                ivanAnimator.SetBool(TangledHash, false);
                ivanAnimator.Play("Idle", 0, 0f);
            }
            startPos = fromWorld;
            endPos = toWorld;
            ApplyPose(0f);
        }

        public void EndTow()
        {
            active = false;
            CutsceneState.SetHudHidden(this, false);
        }

        void OnDisable() => EndTow();

        void LateUpdate()
        {
            if (!active) return;
            elapsed += Time.deltaTime;
            ApplyPose(Mathf.Clamp01(elapsed / duration));

            strokeTimer -= Time.deltaTime;
            if (strokeTimer <= 0f)
            {
                strokeTimer = 0.85f;
                if (audioSource) audioSource.PlayOneShot(PlayerSounds.SwimStroke, GameAudioSettings.ScaleSfx(0.22f));
            }
        }

        void ApplyPose(float progress)
        {
            var wake = Mathf.Sin(elapsed * 2.1f);
            transform.position = Vector3.Lerp(startPos, endPos, Mathf.SmoothStep(0f, 1f, progress));

            if (rig) rig.localPosition = Vector3.zero;

            if (towCamera)
            {
                var sway = Mathf.Sin(elapsed * 1.45f);
                towCamera.localPosition = new Vector3(sway * 0.025f, 0.16f + wake * 0.035f, -0.12f);
                towCamera.localRotation = Quaternion.Euler(-9f + wake * 2f, 0f, sway * 5f);
            }

            if (rescueBoat)
            {
                var pitch = Mathf.Sin(elapsed * 2.1f + 0.6f) * 2.4f;
                var roll = Mathf.Cos(elapsed * 1.6f) * 2.4f;
                rescueBoat.localPosition = new Vector3(0f, -0.05f + wake * 0.04f, 3.25f);
                rescueBoat.localRotation = Quaternion.Euler(pitch, 0f, roll);

                if (ivan)
                {
                    ivan.position = rescueBoat.TransformPoint(new Vector3(0f, 0.43f, -1.7f));
                    var level = Quaternion.Euler(0f, rescueBoat.eulerAngles.y, 0f);
                    ivan.rotation = level * Quaternion.Euler(0f, Mathf.Sin(elapsed * 0.7f) * 4f, 0f);
                }
            }

            if (rescueFloat)
            {
                rescueFloat.localPosition = new Vector3(0f, -0.14f + wake * 0.03f, 0.52f);
                rescueFloat.localRotation = Quaternion.Euler(8f + wake * 3f, 90f, 90f);
            }

            UpdateTowRope();
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void HoldRope(Vector3 ropeEnd)
        {
            if (!ivanUpperArm || !ivanForearm || !ivanHand) return;
            Aim(ivanUpperArm, ivanForearm, ropeEnd);
            Aim(ivanForearm, ivanHand, ropeEnd);
        }

        static void Aim(Transform bone, Transform child, Vector3 target)
        {
            var current = child.position - bone.position;
            var wanted = target - bone.position;
            if (current.sqrMagnitude < 1e-6f || wanted.sqrMagnitude < 1e-6f) return;
            bone.rotation = Quaternion.FromToRotation(current, wanted) * bone.rotation;
        }

        void UpdateTowRope()
        {
            if (!towRope) return;
            var a = rescueFloat ? rescueFloat.localPosition + new Vector3(0f, 0.08f, 0.08f) : new Vector3(0f, -0.18f, 0.58f);
            if (ivanHand) HoldRope(rig.TransformPoint(a));
            var b = ivanHand ? rig.InverseTransformPoint(ivanHand.position) : rescueBoat ? rig.InverseTransformPoint(rescueBoat.TransformPoint(new Vector3(0f, 0.55f, -3.2f))) : new Vector3(0f, 0.35f, 2.10f);
            var dir = b - a;
            var dist = Mathf.Max(0.1f, dir.magnitude);
            towRope.localPosition = (a + b) * 0.5f;
            towRope.localRotation = Quaternion.FromToRotation(Vector3.up, dir / dist);
            towRope.localScale = new Vector3(0.022f, dist * 0.5f, 0.022f);
        }
    }
}
