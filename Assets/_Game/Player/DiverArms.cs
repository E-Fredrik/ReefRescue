using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Player
{
    public class DiverArms : MonoBehaviour
    {
        static readonly int Swimming = Animator.StringToHash("Swimming");
        static readonly int Grab = Animator.StringToHash("Grab");

        [SerializeField] SwimController swim;
        [SerializeField] Animator animator;
        [SerializeField] InputActionAsset actions;
        [SerializeField] float armSpreadX = 0.055f;
        [SerializeField] float armOutwardYaw = 6.5f;
        [SerializeField] float shoreDropY = 0.045f;
        [SerializeField] float emergeDuration = 0.65f;
        [SerializeField] float handScale = 1.24f;

        InputAction grab;
        Transform leftUpperArm;
        Transform rightUpperArm;
        Transform leftHand;
        Transform rightHand;
        Vector3 baseAnimatorLocalPos;
        Quaternion baseAnimatorLocalRot = Quaternion.identity;
        bool initializedTransforms;
        float swimPosture;
        float emergeTimer;
        float emergeSign = 1f;
        float lastEmergeTime = -10f;
        float suppressStrokeUntil = -10f;
        float walkCycle;
        float toolUsePitch;

        void Awake()
        {
            if (actions)
                grab = actions.FindActionMap("Player", false)?.FindAction("Attack", false);
            CacheRigTransforms();
        }

        void OnEnable()
        {
            if (grab != null) grab.performed += OnGrab;
            if (swim) swim.WaterSplashed += OnWaterSplashed;
        }

        void OnDisable()
        {
            if (grab != null) grab.performed -= OnGrab;
            if (swim) swim.WaterSplashed -= OnWaterSplashed;
        }

        void CacheRigTransforms()
        {
            if (initializedTransforms || !animator) return;
            initializedTransforms = true;
            var animTf = animator.transform;
            baseAnimatorLocalPos = animTf.localPosition;
            baseAnimatorLocalRot = animTf.localRotation;

            foreach (var smr in animTf.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;

            foreach (var tf in animTf.GetComponentsInChildren<Transform>(true))
            {
                if (tf == animTf) continue;
                var n = tf.name.ToLowerInvariant();
                if (!leftUpperArm && (n.Contains("forearm.l") || n.Contains("upperarm.l") || n.Contains("upper_arm.l") || n.Contains("shoulder.l") || n.EndsWith("arm_l") || n.EndsWith("arm.l")))
                    leftUpperArm = tf;
                else if (!rightUpperArm && (n.Contains("forearm.r") || n.Contains("upperarm.r") || n.Contains("upper_arm.r") || n.Contains("shoulder.r") || n.EndsWith("arm_r") || n.EndsWith("arm.r")))
                    rightUpperArm = tf;

                var isFinger = n.Contains("finger") || n.Contains("thumb") || n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky") || n.Contains("tip");
                if (!isFinger)
                {
                    if (!leftHand && (n.Contains("hand.l") || n.Contains("hand_l") || n.Contains("l_hand")))
                        leftHand = tf;
                    else if (!rightHand && (n.Contains("hand.r") || n.Contains("hand_r") || n.Contains("r_hand")))
                        rightHand = tf;
                }
            }
        }

        void OnWaterSplashed(bool enteredWater)
        {
            if (enteredWater) return;
            if (Time.time - lastEmergeTime < 0.85f) return;
            lastEmergeTime = Time.time;
            suppressStrokeUntil = Time.time + 0.45f;
            emergeTimer = emergeDuration;
            emergeSign = -emergeSign;
        }

        void OnGrab(InputAction.CallbackContext context) => PlayGrab();

        public void PlayGrab()
        {
            if (animator) animator.SetTrigger(Grab);
        }

        public void PulseToolUse(float amount = 1f) => toolUsePitch = Mathf.Clamp01(toolUsePitch + amount);

        public void SetArmsVisible(bool visible)
        {
            if (!animator) return;
            foreach (var r in animator.GetComponentsInChildren<Renderer>(true))
                r.enabled = visible;
        }

        void Update()
        {
            if (!animator || !swim) return;
            var stroking = Time.time >= suppressStrokeUntil && IsStroking(swim.IsSwimming, swim.MoveInput);
            animator.SetBool(Swimming, stroking);
            animator.speed = stroking && swim.IsSprinting ? 1.45f : 1f;
        }

        void LateUpdate()
        {
            if (!animator || !swim) return;
            CacheRigTransforms();
            var dt = Time.deltaTime;
            if (dt <= 0f) return;

            swimPosture = Mathf.MoveTowards(swimPosture, swim.IsSwimming ? 1f : 0f, dt * 4.5f);
            toolUsePitch = Mathf.MoveTowards(toolUsePitch, 0f, dt * 4f);

            var offsetPos = new Vector3(0f, Mathf.Lerp(-shoreDropY, 0.015f, swimPosture), Mathf.Lerp(-0.02f, 0.025f, swimPosture));
            var offsetRotEuler = new Vector3(Mathf.Lerp(4f, -3f, swimPosture) - toolUsePitch * 6f, 0f, 0f);

            if (!swim.IsSwimming && swim.MoveInput.sqrMagnitude > 0.01f && swim.IsGrounded)
            {
                walkCycle += dt * (swim.IsSprinting ? 13.5f : 9.5f) * Mathf.Clamp01(swim.MoveInput.magnitude);
                offsetPos.y += Mathf.Sin(walkCycle) * (swim.IsSprinting ? 0.024f : 0.012f);
                offsetPos.x += Mathf.Cos(walkCycle * 0.5f) * 0.016f;
                offsetRotEuler.z += Mathf.Sin(walkCycle * 0.5f) * 2.0f;
            }
            else if (swim.IsSwimming)
            {
                offsetPos.y += Mathf.Sin(Time.time * 2.2f) * 0.014f;
                offsetRotEuler.z += -swim.MoveInput.x * 3.5f;
            }

            if (!swim.IsSwimming && !swim.IsGrounded)
            {
                offsetPos.y += 0.03f;
                offsetRotEuler.x -= 4f;
            }
            offsetPos.y -= swim.LandImpactImpulse * 0.055f;

            if (emergeTimer > 0f)
            {
                emergeTimer = Mathf.Max(0f, emergeTimer - dt);
                var p = 1f - emergeTimer / Mathf.Max(0.01f, emergeDuration);
                var lift = Mathf.Sin(p * Mathf.PI);
                var shake = Mathf.Sin(p * Mathf.PI * 4f) * (1f - p);
                offsetPos.y += lift * 0.075f;
                offsetPos.z += lift * 0.04f;
                offsetRotEuler.x -= lift * 12f;
                offsetRotEuler.z += shake * 10f * emergeSign;
            }

            animator.transform.localPosition = baseAnimatorLocalPos + offsetPos;
            animator.transform.localRotation = baseAnimatorLocalRot * Quaternion.Euler(offsetRotEuler);

            // Spread left and right arms outward laterally in animator/camera space (invariant to bone roll)
            var spreadRight = animator.transform.right;
            var spreadUp = animator.transform.up;
            if (leftUpperArm)
            {
                leftUpperArm.position -= spreadRight * armSpreadX;
                leftUpperArm.rotation = Quaternion.AngleAxis(-armOutwardYaw, spreadUp) * leftUpperArm.rotation;
            }
            if (rightUpperArm)
            {
                rightUpperArm.position += spreadRight * armSpreadX;
                rightUpperArm.rotation = Quaternion.AngleAxis(armOutwardYaw, spreadUp) * rightUpperArm.rotation;
            }
            if (leftHand) leftHand.localScale = Vector3.one * handScale;
            if (rightHand) rightHand.localScale = Vector3.one * handScale;
        }

        public static bool IsStroking(bool swimming, Vector2 moveInput) => swimming && moveInput.sqrMagnitude > 0.01f;
    }
}
