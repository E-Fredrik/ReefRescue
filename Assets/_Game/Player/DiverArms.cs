using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace ReefRescue.Player
{
    public class DiverArms : MonoBehaviour
    {
        public const float MaxArmForwardZ = 0.105f;

        static readonly int Swimming = Animator.StringToHash("Swimming");
        static readonly float[] FingerCurlWeights = { 62f, 74f, 56f };
        static readonly float[] ThumbCurlWeights = { 40f, 44f, 34f };
        static readonly string[] FingerNames = { "index", "middle", "ring", "pinky" };

        struct BonePose
        {
            public Vector3 localPosition;
            public Quaternion localRotation;
            public Vector3 localScale;
        }

        [SerializeField] SwimController swim;
        [SerializeField] Animator animator;
        [SerializeField] InputActionAsset actions;
        [SerializeField] float armSpreadX = 0.055f;
        [SerializeField] float armOutwardYaw = 6.5f;
        [SerializeField] float shoreDropY = 0.045f;
        [SerializeField] float emergeDuration = 0.65f;
        [SerializeField] float grabDuration = 0.44f;
        [SerializeField] float handScale = 1.24f;
        [SerializeField] float flinchDuration = 0.32f;
        [SerializeField, Min(0.001f)] float firstPersonNearPlane = 0.005f;

        Camera firstPersonCamera;
        UniversalAdditionalCameraData worldData;
        bool postProcessing;

        InputAction grab;
        InputAction rightGrab;
        bool grabLeft;
        bool queuedLeft;
        bool cutterWanted;
        bool cutting;
        float cutterDraw;
        float cutPhase;
        [SerializeField] float cutterDrawSeconds = 0.6f;

        public bool CutterReady => !heldCutter || cutterDraw >= 1f;
        public bool CutterVisible => heldCutter && CutterShown(cutterDraw);

        public static bool CutterShown(float draw) => draw >= 0.45f;

        public static Vector3 CutterArmOffset(float draw)
        {
            var pocket = new Vector3(0.06f, -0.08f, -0.07f);
            var hold = new Vector3(0f, 0f, 0.03f);
            if (draw <= 0f) return Vector3.zero;
            if (draw < 0.45f) return Vector3.Lerp(Vector3.zero, pocket, Mathf.SmoothStep(0f, 1f, draw / 0.45f));
            return Vector3.Lerp(pocket, hold, Mathf.SmoothStep(0f, 1f, (draw - 0.45f) / 0.55f));
        }

        public void SetCutterOut(bool wanted) => cutterWanted = wanted;

        public void SetCutting(bool on) => cutting = on;
        PlayerHealth health;
        float flinchTimer;
        float flinchSign = 1f;
        Transform leftUpperArm;
        Transform rightUpperArm;
        Transform leftHand;
        Transform rightHand;
        readonly Transform[][] rightFingers =
        {
            new Transform[3],
            new Transform[3],
            new Transform[3],
            new Transform[3]
        };
        readonly Transform[] rightThumb = new Transform[3];
        readonly Transform[][] leftFingers =
        {
            new Transform[3],
            new Transform[3],
            new Transform[3],
            new Transform[3]
        };
        readonly Transform[] leftThumb = new Transform[3];
        readonly List<Transform> drivenBones = new List<Transform>();
        readonly List<BonePose> restPoses = new List<BonePose>();
        readonly List<BonePose> heldPoses = new List<BonePose>();
        Vector3 baseAnimatorLocalPos;
        Quaternion baseAnimatorLocalRot = Quaternion.identity;
        bool initializedTransforms;
        float swimPosture;
        float surfaceSwimBlend;
        float surfaceSwimPhase;
        float seatedBlend;
        float airborneBlend;
        float airVelY;
        float walkBobBlend;
        float smoothedLandDip;
        Vector3 currentOffsetPos;
        Vector3 currentOffsetRotEuler;
        bool hasSmoothedOffset;
        bool grabActive;
        float grabElapsed;
        float grabCooldownTimer;
        bool grabQueued;
        float emergeTimer;
        float emergeSign = 1f;
        float lastEmergeTime = -10f;
        float suppressStrokeUntil = -10f;
        float walkCycle;
        float toolUsePitch;
        Transform heldTorch;
        Transform heldCutter;

        public void SetToolGrip(Transform torch, Transform cutter)
        {
            heldTorch = torch;
            heldCutter = cutter;
            if (!firstPersonCamera) return;
            var layer = LayerMask.NameToLayer("FirstPerson");
            SetRendererLayer(torch, layer);
            SetRendererLayer(cutter, layer);
        }

        public bool IsSeated { get; private set; }
        public bool IsSeatedAtCounter { get; private set; }

        public void SetSeated(bool seated, bool atCounter = false)
        {
            IsSeated = seated;
            IsSeatedAtCounter = seated && atCounter;
        }

        void Awake()
        {
            if (actions)
                grab = actions.FindActionMap("Player", false)?.FindAction("Attack", false);
            rightGrab = new InputAction("GrabRight", InputActionType.Button, "<Mouse>/rightButton");
            if (swim) health = swim.GetComponent<PlayerHealth>();
            CacheRigTransforms();
            ConfigureFirstPersonCamera();
        }

        void ConfigureFirstPersonCamera()
        {
            if (!animator) return;
            var worldCamera = animator.GetComponentInParent<Camera>();
            var layer = LayerMask.NameToLayer("FirstPerson");
            if (!worldCamera || layer < 0) return;
            var worldCameraData = worldCamera.GetUniversalAdditionalCameraData();
            if (worldCameraData.cameraStack == null) return;

            var firstPersonView = new GameObject("First Person Camera");
            firstPersonView.transform.SetParent(worldCamera.transform, false);
            firstPersonCamera = firstPersonView.AddComponent<Camera>();
            firstPersonCamera.CopyFrom(worldCamera);
            firstPersonCamera.cullingMask = 1 << layer;
            firstPersonCamera.nearClipPlane = firstPersonNearPlane;
            firstPersonCamera.useOcclusionCulling = false;

            var firstPersonData = firstPersonCamera.GetUniversalAdditionalCameraData();
            firstPersonData.renderType = CameraRenderType.Overlay;
            firstPersonData.renderShadows = worldCameraData.renderShadows;
            firstPersonData.antialiasing = worldCameraData.antialiasing;
            firstPersonData.volumeLayerMask = worldCameraData.volumeLayerMask;
            firstPersonData.volumeTrigger = worldCamera.transform;
            worldCameraData.cameraStack.Add(firstPersonCamera);
            worldCamera.cullingMask &= ~(1 << layer);
            worldData = worldCameraData;
            postProcessing = worldCameraData.renderPostProcessing;
            SetOverlayActive(true);

            SetRendererLayer(animator.transform, layer);
            SetRendererLayer(heldTorch, layer);
            SetRendererLayer(heldCutter, layer);
        }

        void SetOverlayActive(bool active)
        {
            if (!firstPersonCamera) return;
            firstPersonCamera.enabled = active;
            firstPersonCamera.GetUniversalAdditionalCameraData().renderPostProcessing = active && postProcessing;
            worldData.renderPostProcessing = !active && postProcessing;
        }

        static void SetRendererLayer(Transform root, int layer)
        {
            if (!root || layer < 0) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.gameObject.layer = layer;
        }

        void OnEnable()
        {
            if (grab != null) grab.performed += OnGrab;
            if (rightGrab != null)
            {
                rightGrab.performed += OnRightGrab;
                rightGrab.Enable();
            }
            if (swim) swim.WaterSplashed += OnWaterSplashed;
            if (health) health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (grab != null) grab.performed -= OnGrab;
            if (rightGrab != null)
            {
                rightGrab.performed -= OnRightGrab;
                rightGrab.Disable();
            }
            if (swim) swim.WaterSplashed -= OnWaterSplashed;
            if (health) health.Damaged -= OnDamaged;
            ResetPose();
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
                {
                    leftUpperArm = tf;
                    Drive(tf);
                }
                else if (!rightUpperArm && (n.Contains("forearm.r") || n.Contains("upperarm.r") || n.Contains("upper_arm.r") || n.Contains("shoulder.r") || n.EndsWith("arm_r") || n.EndsWith("arm.r")))
                {
                    rightUpperArm = tf;
                    Drive(tf);
                }

                var isFinger = n.Contains("finger") || n.Contains("thumb") || n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky") || n.Contains("tip");
                if (!isFinger)
                {
                    if (!leftHand && (n.Contains("hand.l") || n.Contains("hand_l") || n.Contains("l_hand")))
                    {
                        leftHand = tf;
                        Drive(tf);
                    }
                    else if (!rightHand && (n.Contains("hand.r") || n.Contains("hand_r") || n.Contains("r_hand")))
                    {
                        rightHand = tf;
                        Drive(tf);
                    }
                }
                else if (n.EndsWith(".r") || n.EndsWith("_r"))
                {
                    CacheFingerBone(n, tf, rightFingers, rightThumb);
                }
                else if (n.EndsWith(".l") || n.EndsWith("_l"))
                {
                    CacheFingerBone(n, tf, leftFingers, leftThumb);
                }
            }
        }

        void Drive(Transform tf)
        {
            drivenBones.Add(tf);
            restPoses.Add(CapturePose(tf));
        }

        static BonePose CapturePose(Transform tf) =>
            new BonePose { localPosition = tf.localPosition, localRotation = tf.localRotation, localScale = tf.localScale };

        void ApplyPoses(List<BonePose> poses)
        {
            for (var i = 0; i < poses.Count; i++)
            {
                var tf = drivenBones[i];
                if (!tf) continue;
                tf.localPosition = poses[i].localPosition;
                tf.localRotation = poses[i].localRotation;
                tf.localScale = poses[i].localScale;
            }
        }

        void HoldCurrentPose()
        {
            heldPoses.Clear();
            for (var i = 0; i < drivenBones.Count; i++)
                heldPoses.Add(drivenBones[i] ? CapturePose(drivenBones[i]) : default);
        }

        void CacheFingerBone(string lowerName, Transform tf, Transform[][] fingers, Transform[] thumb)
        {
            for (var f = 0; f < FingerNames.Length; f++)
            {
                for (var j = 0; j < 3; j++)
                {
                    var prefix = $"{FingerNames[f]}{j + 1}";
                    if (lowerName.StartsWith(prefix))
                    {
                        fingers[f][j] = tf;
                        Drive(tf);
                    }
                }
            }
            for (var j = 0; j < 3; j++)
            {
                if (lowerName.StartsWith($"thumb{j + 1}"))
                {
                    thumb[j] = tf;
                    Drive(tf);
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

        void OnGrab(InputAction.CallbackContext context) => GrabFromInput(true);

        void OnRightGrab(InputAction.CallbackContext context) => GrabFromInput(false);

        void OnDestroy() => rightGrab?.Dispose();

        void GrabFromInput(bool leftHand)
        {
            if (!swim || swim.IsLocked || Time.timeScale <= 0f || CutsceneState.IsActive || ModalUiCoordinator.HasOpenModal || IsSeated)
                return;
            PlayGrab(leftHand);
        }

        void OnDamaged(float amount)
        {
            flinchTimer = flinchDuration;
            flinchSign = -flinchSign;
        }

        public void PlayGrab(bool leftHand = false)
        {
            if (TryTriggerGrab(grabActive, grabElapsed, grabDuration, grabCooldownTimer, ref grabQueued))
            {
                grabActive = true;
                grabElapsed = 0f;
                grabLeft = leftHand;
            }
            else if (grabQueued) queuedLeft = leftHand;
        }

        public void PulseToolUse(float amount = 1f) => toolUsePitch = Mathf.Clamp01(toolUsePitch + amount);

        public void ResetPose()
        {
            grabActive = false;
            grabElapsed = 0f;
            grabCooldownTimer = 0f;
            grabQueued = false;
            emergeTimer = 0f;
            flinchTimer = 0f;
            toolUsePitch = 0f;
            hasSmoothedOffset = false;
            currentOffsetPos = Vector3.zero;
            currentOffsetRotEuler = Vector3.zero;
            smoothedLandDip = 0f;
            surfaceSwimBlend = 0f;
            seatedBlend = 0f;
            airborneBlend = 0f;
            walkBobBlend = 0f;
            heldPoses.Clear();
            ApplyPoses(restPoses);
            if (initializedTransforms && animator)
            {
                animator.transform.localPosition = baseAnimatorLocalPos;
                animator.transform.localRotation = baseAnimatorLocalRot;
            }
        }

        public void SetArmsVisible(bool visible)
        {
            if (visible) ResetPose();
            SetOverlayActive(visible);
            if (!animator) return;
            foreach (var r in animator.GetComponentsInChildren<Renderer>(true))
                r.enabled = visible;
        }

        void Update()
        {
            if (!animator || !swim) return;
            CacheRigTransforms();
            if (Time.deltaTime > 0f)
                ApplyPoses(restPoses);
            var stroking = !IsSeated && Time.time >= suppressStrokeUntil && IsStrokingUnderwater(swim.IsSwimming, swim.IsUnderwater, swim.MoveInput);
            animator.SetBool(Swimming, stroking);
            animator.speed = stroking && swim.IsSprinting ? 1.45f : 1f;
        }

        void LateUpdate() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (!animator || !swim) return;
            CacheRigTransforms();
            if (dt <= 0f)
            {
                ApplyPoses(heldPoses);
                return;
            }

            var moving = swim.MoveInput.sqrMagnitude > 0.01f;
            var surfaceActive = !IsSeated && IsSurfaceSwimming(swim.IsSwimming, swim.IsUnderwater);
            swimPosture = Mathf.MoveTowards(swimPosture, !IsSeated && swim.IsSwimming && swim.IsUnderwater ? 1f : 0f, dt * 4.5f);
            surfaceSwimBlend = StepBlend(surfaceSwimBlend, surfaceActive ? 1f : 0f, 8.5f, dt);
            seatedBlend = StepBlend(seatedBlend, IsSeated ? 1f : 0f, 6.5f, dt);
            toolUsePitch = Mathf.MoveTowards(toolUsePitch, 0f, dt * 4f);

            if (surfaceSwimBlend > 0.01f)
                surfaceSwimPhase += dt * (moving ? (swim.IsSprinting ? 7.2f : 5.4f) : 2.3f);

            var inAirTarget = !IsSeated && !swim.IsSwimming && !swim.IsGrounded ? 1f : 0f;
            airborneBlend = StepBlend(airborneBlend, inAirTarget, inAirTarget > airborneBlend ? 9.5f : 6.0f, dt);

            var airVelTarget = !IsSeated && !swim.IsSwimming && !swim.IsGrounded
                ? Mathf.Clamp(swim.CurrentVelocity.y / 9f, -1f, 1f)
                : 0f;
            airVelY = StepBlend(airVelY, airVelTarget, 7.5f, dt);

            var walkingNow = !IsSeated && !swim.IsSwimming && swim.IsGrounded && moving;
            walkBobBlend = StepBlend(walkBobBlend, walkingNow ? 1f : 0f, walkingNow ? 6.5f : 9.0f, dt);

            var targetPos = new Vector3(0f, Mathf.Lerp(-shoreDropY, 0.015f, swimPosture), Mathf.Lerp(-0.02f, 0.025f, swimPosture));
            var targetRotEuler = new Vector3(Mathf.Lerp(4f, -3f, swimPosture) - toolUsePitch * 6f, 0f, 0f);

            if (!IsSeated && swim.IsSwimming && swim.IsUnderwater)
            {
                targetPos.y += Mathf.Sin(Time.time * 2.2f) * 0.014f;
                targetRotEuler.z += -swim.MoveInput.x * 3.5f;
            }
            else if (!IsSeated && !swim.IsSwimming)
            {
                if (walkBobBlend > 0.005f)
                {
                    var moveFactor = Mathf.Max(0.25f, Mathf.Clamp01(swim.MoveInput.magnitude));
                    walkCycle += dt * (swim.IsSprinting ? 13.5f : 9.5f) * moveFactor;
                    targetPos.y += Mathf.Sin(walkCycle) * (swim.IsSprinting ? 0.024f : 0.012f) * walkBobBlend;
                    targetPos.x += Mathf.Cos(walkCycle * 0.5f) * 0.016f * walkBobBlend;
                    targetRotEuler.z += Mathf.Sin(walkCycle * 0.5f) * 2.0f * walkBobBlend;
                }

                targetPos.y += airborneBlend * (0.024f - airVelY * 0.016f);
                targetRotEuler.x += airborneBlend * (-3.5f + airVelY * 2.5f);
            }

            EvaluateSurfaceSwim(
                surfaceSwimPhase,
                moving,
                swim.MoveInput.magnitude,
                out var surfRootOff,
                out var surfRootEuler,
                out var surfLeftOff,
                out var surfRightOff,
                out var surfLeftEuler,
                out var surfRightEuler);
            if (surfaceSwimBlend > 0.005f)
            {
                targetPos += surfRootOff * surfaceSwimBlend;
                targetRotEuler += surfRootEuler * surfaceSwimBlend;
                ApplySurfaceLookUpCompensation(swim.Pitch, surfaceSwimBlend, ref targetPos, ref targetRotEuler);
            }

            EvaluateSeatedPose(
                Time.time,
                IsSeatedAtCounter,
                out var seatRootOff,
                out var seatRootEuler,
                out var seatLeftOff,
                out var seatRightOff,
                out var seatLeftEuler,
                out var seatRightEuler,
                out var seatFingerCurl);
            if (seatedBlend > 0.005f)
            {
                targetPos = Vector3.Lerp(targetPos, seatRootOff, seatedBlend);
                targetRotEuler = Vector3.Lerp(targetRotEuler, seatRootEuler, seatedBlend);
            }

            smoothedLandDip = StepBlend(smoothedLandDip, swim.LandImpactImpulse, 13f, dt);
            if (!IsSeated)
            {
                targetPos.y -= smoothedLandDip * 0.048f;
                targetRotEuler.x += smoothedLandDip * 2.5f;
            }

            if (emergeTimer > 0f)
            {
                emergeTimer = Mathf.Max(0f, emergeTimer - dt);
                var p = 1f - emergeTimer / Mathf.Max(0.01f, emergeDuration);
                var lift = Mathf.Sin(p * Mathf.PI);
                var shake = Mathf.Sin(p * Mathf.PI * 4f) * (1f - p);
                targetPos.y += lift * 0.075f;
                targetPos.z += lift * 0.04f;
                targetRotEuler.x -= lift * 12f;
                targetRotEuler.z += shake * 10f * emergeSign;
            }

            if (flinchTimer > 0f)
            {
                flinchTimer = Mathf.Max(0f, flinchTimer - dt);
                var flinch = FlinchAmount(1f - flinchTimer / Mathf.Max(0.01f, flinchDuration));
                targetPos.y -= flinch * 0.05f;
                targetPos.z -= flinch * 0.07f;
                targetRotEuler.x += flinch * 14f;
                targetRotEuler.z += flinch * 6f * flinchSign;
            }

            if (!hasSmoothedOffset)
            {
                currentOffsetPos = targetPos;
                currentOffsetRotEuler = targetRotEuler;
                hasSmoothedOffset = true;
            }
            else
            {
                var tLerp = 1f - Mathf.Exp(-14f * dt);
                currentOffsetPos = Vector3.Lerp(currentOffsetPos, targetPos, tLerp);
                currentOffsetRotEuler = new Vector3(
                    Mathf.LerpAngle(currentOffsetRotEuler.x, targetRotEuler.x, tLerp),
                    Mathf.LerpAngle(currentOffsetRotEuler.y, targetRotEuler.y, tLerp),
                    Mathf.LerpAngle(currentOffsetRotEuler.z, targetRotEuler.z, tLerp));
            }

            animator.transform.localPosition = baseAnimatorLocalPos + currentOffsetPos;
            animator.transform.localRotation = baseAnimatorLocalRot * Quaternion.Euler(currentOffsetRotEuler);

            var spreadRight = animator.transform.right;
            var spreadUp = animator.transform.up;
            var spreadForward = animator.transform.forward;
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

            if (surfaceSwimBlend > 0.005f)
            {
                ApplyArmEuler(leftUpperArm, leftHand, surfLeftEuler * surfaceSwimBlend, spreadRight, spreadUp, spreadForward);
                ApplyArmEuler(rightUpperArm, rightHand, surfRightEuler * surfaceSwimBlend, spreadRight, spreadUp, spreadForward);
            }

            if (seatedBlend > 0.005f)
            {
                ApplyArmEuler(leftUpperArm, leftHand, seatLeftEuler * seatedBlend, spreadRight, spreadUp, spreadForward);
                ApplyArmEuler(rightUpperArm, rightHand, seatRightEuler * seatedBlend, spreadRight, spreadUp, spreadForward);
                var curl = seatFingerCurl * seatedBlend;
                if (!heldTorch)
                    CurlFingerChain(leftFingers, curl, spreadRight);
                if (!grabActive && !CutterVisible)
                    CurlFingerChain(rightFingers, curl, spreadRight);
            }

            if (grabCooldownTimer > 0f)
                grabCooldownTimer = Mathf.Max(0f, grabCooldownTimer - dt);

            var leftArmCamOff = (surfLeftOff * (surfaceSwimBlend > 0.005f ? surfaceSwimBlend : 0f))
                              + (seatLeftOff * (seatedBlend > 0.005f ? seatedBlend : 0f));
            var rightArmCamOff = (surfRightOff * (surfaceSwimBlend > 0.005f ? surfaceSwimBlend : 0f))
                               + (seatRightOff * (seatedBlend > 0.005f ? seatedBlend : 0f));

            if (grabActive)
            {
                grabElapsed += dt;
                var gt = grabElapsed / Mathf.Max(0.05f, grabDuration);
                if (gt >= 1f)
                {
                    grabActive = false;
                    grabCooldownTimer = 0.12f;
                }
                else
                {
                    EvaluateGrab(gt, out var armOff, out var handEuler, out var fingerCurl, out var thumbCurl, out var leftBrace);
                    var brace = new Vector3(0f, -0.016f * leftBrace, -0.022f * leftBrace);
                    if (grabLeft)
                    {
                        rightArmCamOff += brace;
                        leftArmCamOff += MirrorArmOffset(armOff);
                        ApplyGrabHandAndFingers(leftHand, leftFingers, leftThumb, MirrorHandEuler(handEuler), fingerCurl, thumbCurl, spreadRight, spreadUp, spreadForward);
                    }
                    else
                    {
                        leftArmCamOff += brace;
                        rightArmCamOff += armOff;
                        if (!CutterVisible)
                            ApplyGrabHandAndFingers(rightHand, rightFingers, rightThumb, handEuler, fingerCurl, thumbCurl, spreadRight, spreadUp, spreadForward);
                    }
                }
            }

            if (!grabActive && grabCooldownTimer <= 0f && grabQueued
                && swim && !swim.IsLocked && !IsSeated && !CutsceneState.IsActive && !ModalUiCoordinator.HasOpenModal && Time.timeScale > 0f)
            {
                grabQueued = false;
                grabActive = true;
                grabElapsed = 0f;
                grabLeft = queuedLeft;
            }

            cutterDraw = Mathf.MoveTowards(cutterDraw, cutterWanted && heldCutter ? 1f : 0f, dt / Mathf.Max(0.05f, cutterDrawSeconds));
            if (heldCutter)
            {
                rightArmCamOff += CutterArmOffset(cutterDraw);
                var shown = CutterShown(cutterDraw);
                if (heldCutter.gameObject.activeSelf != shown) heldCutter.gameObject.SetActive(shown);
                if (cutting && cutterDraw >= 1f)
                {
                    cutPhase += dt * 14f;
                    var saw = Mathf.Sin(cutPhase);
                    rightArmCamOff += new Vector3(0f, saw * 0.008f, saw * 0.03f);
                }
            }

            ReachToward(leftUpperArm, leftHand, ClampArmOffset(leftArmCamOff), spreadRight, spreadUp, spreadForward);
            ReachToward(rightUpperArm, rightHand, ClampArmOffset(rightArmCamOff), spreadRight, spreadUp, spreadForward);

            var view = animator.transform.parent;
            ApplyToolGrip(heldTorch, leftHand, leftFingers, leftThumb, 0.62f, view, spreadRight);
            if (CutterVisible) ApplyToolGrip(heldCutter, rightHand, rightFingers, rightThumb, 0.74f, view, spreadRight);
            HoldCurrentPose();
        }

        static void ApplyToolGrip(Transform tool, Transform hand, Transform[][] fingers, Transform[] thumb,
            float curl, Transform view, Vector3 right)
        {
            if (!tool || !hand) return;
            if (view)
                hand.rotation = Quaternion.FromToRotation(tool.up, view.forward) * hand.rotation;

            var middle = fingers[1];
            if (middle[0] && middle[1] && middle[2])
            {
                var axis = Vector3.Cross(middle[1].position - middle[0].position, middle[2].position - middle[1].position);
                if (axis.sqrMagnitude > 1e-8f) right = axis.normalized;
            }
            CurlFingerChain(fingers, curl, right);
            if (!middle[1]) return;

            var target = middle[1].position;
            for (var i = 0; i < thumb.Length - 1; i++)
            {
                var joint = thumb[i];
                var next = thumb[i + 1];
                if (!joint || !next) continue;

                var bend = Quaternion.FromToRotation(next.position - joint.position, target - joint.position);
                joint.rotation = Quaternion.RotateTowards(Quaternion.identity, bend, 28f) * joint.rotation;
            }
        }

        static void ReachToward(
            Transform arm,
            Transform hand,
            Vector3 offsetCamSpace,
            Vector3 spreadRight,
            Vector3 spreadUp,
            Vector3 spreadForward)
        {
            if (!arm || !hand || offsetCamSpace.sqrMagnitude < 1e-8f) return;
            var reach = hand.position - arm.position;
            var target = reach + spreadRight * offsetCamSpace.x + spreadUp * offsetCamSpace.y + spreadForward * offsetCamSpace.z;
            arm.rotation = Quaternion.FromToRotation(reach, target) * arm.rotation;
        }

        static void ApplyArmEuler(
            Transform arm,
            Transform hand,
            Vector3 eulerCamSpace,
            Vector3 spreadRight,
            Vector3 spreadUp,
            Vector3 spreadForward)
        {
            if (arm)
            {
                var delta = Quaternion.AngleAxis(eulerCamSpace.y, spreadUp)
                          * Quaternion.AngleAxis(eulerCamSpace.x, spreadRight)
                          * Quaternion.AngleAxis(eulerCamSpace.z, spreadForward);
                arm.rotation = delta * arm.rotation;
            }
            if (hand)
            {
                var handDelta = Quaternion.AngleAxis(eulerCamSpace.y * 0.35f, spreadUp)
                              * Quaternion.AngleAxis(eulerCamSpace.x * 0.35f, spreadRight);
                hand.rotation = handDelta * hand.rotation;
            }
        }

        static void CurlFingerChain(Transform[][] fingers, float curlAmount, Vector3 fallbackAxis)
        {
            if (curlAmount <= 0.001f) return;
            var axis = fallbackAxis;
            var indexBase = fingers[0][0];
            var pinkyBase = fingers[3][0];
            if (indexBase && pinkyBase)
            {
                var span = pinkyBase.position - indexBase.position;
                if (span.sqrMagnitude > 1e-6f)
                {
                    axis = span.normalized;
                    if (Vector3.Dot(axis, fallbackAxis) < 0f) axis = -axis;
                }
            }
            for (var f = 0; f < fingers.Length; f++)
            {
                for (var j = 0; j < 3; j++)
                {
                    var bone = fingers[f][j];
                    if (!bone) continue;
                    bone.rotation = Quaternion.AngleAxis(FingerCurlWeights[j] * curlAmount, axis) * bone.rotation;
                }
            }
        }

        public static Vector3 MirrorArmOffset(Vector3 offset) => new Vector3(-offset.x, offset.y, offset.z);

        public static Vector3 MirrorHandEuler(Vector3 euler) => new Vector3(euler.x, -euler.y, -euler.z);

        void ApplyGrabHandAndFingers(
            Transform hand,
            Transform[][] fingers,
            Transform[] thumb,
            Vector3 handEuler,
            float fingerCurl,
            float thumbCurl,
            Vector3 spreadRight,
            Vector3 spreadUp,
            Vector3 spreadForward)
        {
            if (hand)
            {
                var handDelta = Quaternion.AngleAxis(handEuler.y, spreadUp)
                              * Quaternion.AngleAxis(handEuler.x, spreadRight)
                              * Quaternion.AngleAxis(handEuler.z, spreadForward);
                hand.rotation = handDelta * hand.rotation;
            }

            var indexBase = fingers[0][0];
            var pinkyBase = fingers[3][0];
            var knuckleAxis = spreadRight;
            if (indexBase && pinkyBase)
            {
                var span = pinkyBase.position - indexBase.position;
                if (span.sqrMagnitude > 1e-6f)
                {
                    knuckleAxis = span.normalized;
                    if (Vector3.Dot(knuckleAxis, spreadRight) < 0f) knuckleAxis = -knuckleAxis;
                }
            }

            for (var f = 0; f < fingers.Length; f++)
            {
                for (var j = 0; j < 3; j++)
                {
                    var bone = fingers[f][j];
                    if (!bone) continue;
                    var deg = FingerCurlWeights[j] * fingerCurl;
                    bone.rotation = Quaternion.AngleAxis(deg, knuckleAxis) * bone.rotation;
                }
            }

            var midBase = fingers[1][0];
            var palmTarget = (midBase && pinkyBase)
                ? (midBase.position + pinkyBase.position) * 0.5f - spreadUp * 0.045f
                : (hand ? hand.position + spreadForward * 0.05f - spreadUp * 0.04f : Vector3.zero);

            for (var j = 0; j < 3; j++)
            {
                var bone = thumb[j];
                if (!bone) continue;
                var nextPos = j < 2 && thumb[j + 1]
                    ? thumb[j + 1].position
                    : bone.position + (thumb[Mathf.Max(0, j - 1)] ? (bone.position - thumb[Mathf.Max(0, j - 1)].position) : spreadForward * 0.03f);
                var dir = (nextPos - bone.position).normalized;
                var toPalm = (palmTarget - bone.position).normalized;
                var axis = Vector3.Cross(dir, toPalm);
                if (axis.sqrMagnitude < 1e-5f) axis = spreadUp;
                else axis.Normalize();
                bone.rotation = Quaternion.AngleAxis(ThumbCurlWeights[j] * thumbCurl, axis) * bone.rotation;
            }
        }

        public static Vector3 ClampArmOffset(Vector3 offset) => new Vector3(
            Mathf.Clamp(offset.x, -0.10f, 0.10f),
            Mathf.Clamp(offset.y, -0.08f, 0.06f),
            Mathf.Clamp(offset.z, -0.07f, MaxArmForwardZ));

        public static bool TryTriggerGrab(bool isActive, float elapsed, float duration, float cooldownRemaining, ref bool queued)
        {
            if (!isActive && cooldownRemaining <= 0f)
            {
                queued = false;
                return true;
            }
            if (!isActive && cooldownRemaining > 0f)
            {
                queued = true;
                return false;
            }
            if (elapsed >= duration * 0.55f)
                queued = true;
            return false;
        }

        public static float StepBlend(float current, float target, float sharpness, float dt)
        {
            if (dt <= 0f) return current;
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-Mathf.Max(0.01f, sharpness) * dt));
        }

        public static void EvaluateGrab(
            float t,
            out Vector3 armOffsetCamSpace,
            out Vector3 handEulerCamSpace,
            out float fingerCurl,
            out float thumbCurl,
            out float leftBrace)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0.28f)
            {
                var u = Mathf.SmoothStep(0f, 1f, t / 0.28f);
                armOffsetCamSpace = Vector3.Lerp(Vector3.zero, new Vector3(-0.082f, 0.036f, 0.102f), u);
                handEulerCamSpace = Vector3.Lerp(Vector3.zero, new Vector3(-8f, -14f, -34f), u);
                fingerCurl = Mathf.Lerp(0f, -0.18f, u);
                thumbCurl = Mathf.Lerp(0f, -0.20f, u);
                leftBrace = u;
            }
            else if (t <= 0.50f)
            {
                var u = Mathf.SmoothStep(0f, 1f, (t - 0.28f) / 0.22f);
                armOffsetCamSpace = Vector3.Lerp(new Vector3(-0.082f, 0.036f, 0.102f), new Vector3(-0.082f, 0.020f, 0.092f), u);
                handEulerCamSpace = Vector3.Lerp(new Vector3(-8f, -14f, -34f), new Vector3(12f, -14f, -44f), u);
                fingerCurl = Mathf.Lerp(-0.18f, 1.0f, u);
                thumbCurl = Mathf.Lerp(-0.20f, 1.0f, u);
                leftBrace = 1.0f;
            }
            else if (t <= 0.76f)
            {
                var u = Mathf.SmoothStep(0f, 1f, (t - 0.50f) / 0.26f);
                armOffsetCamSpace = Vector3.Lerp(new Vector3(-0.082f, 0.020f, 0.092f), new Vector3(-0.03f, -0.065f, -0.055f), u);
                handEulerCamSpace = Vector3.Lerp(new Vector3(12f, -14f, -44f), new Vector3(6f, -8f, -18f), u);
                fingerCurl = 1.0f;
                thumbCurl = 1.0f;
                leftBrace = Mathf.Lerp(1.0f, 0.45f, u);
            }
            else
            {
                var u = Mathf.SmoothStep(0f, 1f, (t - 0.76f) / 0.24f);
                armOffsetCamSpace = Vector3.Lerp(new Vector3(-0.03f, -0.065f, -0.055f), Vector3.zero, u);
                handEulerCamSpace = Vector3.Lerp(new Vector3(6f, -8f, -18f), Vector3.zero, u);
                fingerCurl = Mathf.Lerp(1.0f, 0f, u);
                thumbCurl = Mathf.Lerp(1.0f, 0f, u);
                leftBrace = Mathf.Lerp(0.45f, 0f, u);
            }
            armOffsetCamSpace = ClampArmOffset(armOffsetCamSpace);
        }

        public static float FlinchAmount(float progress) =>
            progress <= 0f || progress >= 1f ? 0f : Mathf.Sin(Mathf.Sqrt(progress) * Mathf.PI);

        public static bool IsStroking(bool swimming, Vector2 moveInput) => swimming && moveInput.sqrMagnitude > 0.01f;

        public static bool IsSurfaceSwimming(bool swimming, bool underwater) => swimming && !underwater;

        public static void ApplySurfaceLookUpCompensation(
            float pitchDegrees,
            float surfaceBlend,
            ref Vector3 rootOffset,
            ref Vector3 rootEuler)
        {
            if (surfaceBlend <= 0.005f || pitchDegrees >= -8f) return;
            var lookUp01 = Mathf.InverseLerp(-8f, -65f, pitchDegrees);
            rootEuler.x += lookUp01 * 38f * surfaceBlend;
            rootOffset.y -= lookUp01 * 0.14f * surfaceBlend;
            rootOffset.z -= lookUp01 * 0.03f * surfaceBlend;
        }

        public static bool IsStrokingUnderwater(bool swimming, bool underwater, Vector2 moveInput) =>
            swimming && underwater && moveInput.sqrMagnitude > 0.01f;

        public static void EvaluateSurfaceSwim(
            float phase,
            bool moving,
            float moveMag,
            out Vector3 rootOffset,
            out Vector3 rootEuler,
            out Vector3 leftArmOff,
            out Vector3 rightArmOff,
            out Vector3 leftArmEuler,
            out Vector3 rightArmEuler)
        {
            rootOffset = new Vector3(0f, -0.155f, 0.055f);
            rootEuler = new Vector3(17f, 0f, 0f);

            if (moving)
            {
                var amp = Mathf.Clamp(moveMag, 0.35f, 1f);
                EvaluateSurfaceStrokeSide(-1f, phase, amp, out leftArmOff, out leftArmEuler);
                EvaluateSurfaceStrokeSide(1f, phase + Mathf.PI, amp, out rightArmOff, out rightArmEuler);
                rootEuler.z += Mathf.Sin(phase) * 5.5f * amp;
                rootOffset.y += Mathf.Cos(phase * 2f) * 0.012f * amp;
            }
            else
            {
                var scull = Mathf.Sin(phase);
                var dip = Mathf.Cos(phase);
                leftArmOff = new Vector3(-0.032f * scull, -0.014f * dip, 0.022f * scull);
                rightArmOff = new Vector3(0.032f * scull, -0.014f * dip, 0.022f * scull);
                leftArmEuler = new Vector3(8f * dip, -12f * scull, -10f * scull);
                rightArmEuler = new Vector3(8f * dip, 12f * scull, 10f * scull);
                rootOffset.y += scull * 0.014f;
            }
        }

        static void EvaluateSurfaceStrokeSide(float sideSign, float phase, float amp, out Vector3 armOff, out Vector3 armEuler)
        {
            var reach = Mathf.Sin(phase);
            var dip = Mathf.Cos(phase);
            armOff = new Vector3(
                sideSign * (0.018f + 0.022f * Mathf.Max(0f, -dip)),
                -0.024f * Mathf.Max(0f, -dip) + 0.014f * Mathf.Max(0f, dip),
                0.105f * reach) * amp;
            armEuler = new Vector3(
                14f * reach + 8f * dip,
                -sideSign * 10f * reach,
                sideSign * 12f * dip) * amp;
        }

        public static void EvaluateSeatedPose(
            float time,
            bool atCounter,
            out Vector3 rootOffset,
            out Vector3 rootEuler,
            out Vector3 leftArmOff,
            out Vector3 rightArmOff,
            out Vector3 leftArmEuler,
            out Vector3 rightArmEuler,
            out float fingerCurl)
        {
            var breath = Mathf.Sin(time * 1.65f);
            if (atCounter)
            {
                rootOffset = new Vector3(0f, -0.062f + breath * 0.004f, 0.058f);
                rootEuler = new Vector3(8f + breath * 0.8f, 0f, 0f);
                leftArmOff = new Vector3(0.028f, -0.018f, 0.045f);
                rightArmOff = new Vector3(-0.028f, -0.018f, 0.045f);
                leftArmEuler = new Vector3(14f, 16f, 8f);
                rightArmEuler = new Vector3(14f, -16f, -8f);
                fingerCurl = 0.28f;
            }
            else
            {
                rootOffset = new Vector3(0f, -0.105f + breath * 0.005f, -0.015f);
                rootEuler = new Vector3(11f + breath * 1.0f, 0f, 0f);
                leftArmOff = new Vector3(-0.024f, -0.030f, 0.012f);
                rightArmOff = new Vector3(0.024f, -0.030f, 0.012f);
                leftArmEuler = new Vector3(16f, -8f, -10f);
                rightArmEuler = new Vector3(16f, 8f, 10f);
                fingerCurl = 0.34f;
            }
        }
    }
}
