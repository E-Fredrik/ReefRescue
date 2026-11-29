using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class SwimController : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] InputActionAsset actions;
        [SerializeField] Transform cameraPivot;
        [SerializeField] float waterSurfaceY;
        [SerializeField] float walkSpeed = 4.2f;
        [SerializeField] float swimSpeed = 3.2f;
        [SerializeField] float verticalSwimSpeed = 2.6f;
        [SerializeField] float lookSensitivity = 0.1f;
        [SerializeField] float stickLookDegreesPerSecond = 150f;
        [SerializeField] float gravity = -24f;
        [SerializeField] float maxPitch = 85f;
        [SerializeField] LayerMask groundMask = 1;
        [SerializeField] float groundProbeLift = 0.5f;

        [Header("Jump")]
        [SerializeField] float jumpSpeed = 9.0f;
        [SerializeField] float fallGravityMultiplier = 1.25f;
        [SerializeField] float coyoteSeconds = 0.12f;
        [SerializeField] float jumpBufferSeconds = 0.12f;

        [Header("Land Crouch")]
        [SerializeField] float standHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.0f;
        [SerializeField] float crouchCameraY = 0.85f;
        [SerializeField] float crouchSpeedMultiplier = 0.58f;

        [Header("Diving Posture")]
        [SerializeField] float diveHeight = 1.0f;
        [SerializeField] float diveCameraY = 0.72f;
        [SerializeField] float diveEnterDepth = 0.75f;
        [SerializeField] float diveExitDepth = 0.45f;

        [Header("Buoyancy & Camera Feel")]
        [SerializeField] float swimAcceleration = 7.2f;
        [SerializeField] float waterDrag = 2.4f;
        [SerializeField] float hoverBobAmplitude = 0.14f;
        [SerializeField] float hoverBobFrequency = 1.35f;
        [SerializeField] float surfaceBuoyancy = 5.5f;
        [SerializeField] float plungeDamping = 0.65f;

        public event Action<bool> UnderwaterChanged;
        public event Action Jumped;
        public event Action Landed;
        public event Action<bool> WaterSplashed;

        public bool IsSwimming { get; private set; }
        public bool IsUnderwater { get; private set; }
        public bool IsAtSurface { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsDiving { get; private set; }
        public bool IsExhausted => staminaExhausted;
        public bool IsGrounded => body && body.isGrounded;
        public float SpeedMultiplier { get; private set; } = 1f;
        public Vector2 MoveInput { get; private set; }
        public Vector3 CurrentVelocity { get; private set; }
        public float StaminaNormalized => stats && stats.maxStamina > 0f ? Mathf.Clamp01(stamina / stats.maxStamina) : 1f;
        public float WaterExitImpulse { get; private set; }
        public float LandImpactImpulse { get; private set; }
        public float WaterSurfaceY => waterSurfaceY;
        public bool IsLocked => locks.Count > 0;
        public float Pitch => pitch;

        readonly HashSet<object> locks = new HashSet<object>();
        readonly Collider[] headroomColliders = new Collider[8];
        readonly RaycastHit[] groundHits = new RaycastHit[16];
        InputActionMap playerMap;
        CharacterController body;
        InputAction move;
        InputAction look;
        InputAction up;
        InputAction down;
        InputAction sprint;
        Vector3 swimVelocity;
        Vector3 knockbackVelocity;
        Vector3 baseCameraLocalPos;
        bool hasBaseCameraPos;
        float currentCameraHeight = 1.6f;
        float pitch;
        float fallSpeed;
        float coyoteTimer;
        float jumpBufferTimer;
        bool wasGrounded;
        float stamina = 100f;
        float regenDelayTimer;
        bool staminaExhausted;
        float cameraTrauma;
        float breachTimer;
        float swimToggleCooldown;
        float splashEventCooldown;
        float walkBobPhase;
        float currentRoll;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            if (!stats) stats = ScriptableObject.CreateInstance<PlayerStats>();
            stamina = stats.maxStamina;
            if (body) standHeight = Mathf.Max(1.4f, body.height);
            if (cameraPivot)
            {
                baseCameraLocalPos = cameraPivot.localPosition;
                hasBaseCameraPos = true;
                currentCameraHeight = baseCameraLocalPos.y;
            }
            playerMap = actions ? actions.FindActionMap("Player", false) : null;
            if (playerMap == null) return;
            move = playerMap.FindAction("Move", false);
            look = playerMap.FindAction("Look", false);
            up = playerMap.FindAction("Jump", false);
            down = playerMap.FindAction("Crouch", false);
            sprint = playerMap.FindAction("Sprint", false);
        }

        void Start() => ForceGroundSnap();

        void OnEnable() => ApplyControlState(!IsLocked);

        void OnDisable() => ApplyControlState(false);

        public void SetLocked(object source, bool locked)
        {
            if (source == null) return;
            var wasLocked = IsLocked;
            if (locked) locks.Add(source);
            else locks.Remove(source);
            if (wasLocked != IsLocked && isActiveAndEnabled) ApplyControlState(!IsLocked);
        }

        void ApplyControlState(bool playerHasControl)
        {
            if (!playerHasControl)
            {
                MoveInput = Vector2.zero;
                IsSprinting = false;
            }
            if (playerHasControl) playerMap?.Enable();
            else playerMap?.Disable();
            Cursor.lockState = playerHasControl ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playerHasControl;
        }

        public void SetSpeedMultiplier(float multiplier) => SpeedMultiplier = Mathf.Max(0f, multiplier);

        public void ApplyKnockback(Vector3 impulse)
        {
            knockbackVelocity += impulse;
            if (IsSwimming) swimVelocity += impulse * 0.35f;
            else if (impulse.y > 0.1f && body && body.isGrounded)
                fallSpeed = Mathf.Max(fallSpeed, impulse.y);
        }

        public void AddCameraShake(float trauma) => cameraTrauma = Mathf.Clamp01(cameraTrauma + Mathf.Max(0f, trauma));

        public void SetPitchAndYaw(float yaw, float targetPitch)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            pitch = Mathf.Clamp(targetPitch, -maxPitch, maxPitch);
            if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void Teleport(Vector3 position, Quaternion facing)
        {
            if (body) body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, facing.eulerAngles.y, 0f));
            if (body)
            {
                body.height = standHeight;
                body.center = new Vector3(0f, standHeight * 0.5f, 0f);
                body.enabled = true;
            }
            IsCrouching = false;
            pitch = 0f;
            fallSpeed = 0f;
            swimVelocity = Vector3.zero;
            knockbackVelocity = Vector3.zero;
            CurrentVelocity = Vector3.zero;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            stamina = stats.maxStamina;
            staminaExhausted = false;
            regenDelayTimer = 0f;
            cameraTrauma = 0f;
            breachTimer = 0f;
            swimToggleCooldown = 0f;
            splashEventCooldown = 0f;
            currentRoll = 0f;
            currentCameraHeight = hasBaseCameraPos ? baseCameraLocalPos.y : 1.6f;
            if (cameraPivot)
            {
                cameraPivot.localRotation = Quaternion.identity;
                if (hasBaseCameraPos) cameraPivot.localPosition = baseCameraLocalPos;
            }
            if (position.y > waterSurfaceY - 0.15f)
                ForceGroundSnap();
            var bodyY = transform.position.y + (body ? body.center.y : 0.9f);
            IsSwimming = IsBelowSurface(bodyY, waterSurfaceY);
            if (cameraPivot) UpdateUnderwater(IsBelowSurface(cameraPivot.position.y, waterSurfaceY));
            GetComponentInChildren<DiverArms>(true)?.ResetPose();
        }

        public const float SwimEnterDepth = 0.24f;

        public static bool CanStandAt(float feetY, float bodyCenterHeight, float surfaceY) =>
            !IsBelowSurface(feetY + bodyCenterHeight, surfaceY - SwimEnterDepth);

        public void ForceGroundSnap()
        {
            Physics.SyncTransforms();
            var centerY = body ? body.center.y : 0.9f;
            if (!CanStandAt(transform.position.y, centerY, waterSurfaceY)) return;
            if (!TryFindGroundBelow(transform.position, out var bestGroundY)) return;
            if (!CanStandAt(bestGroundY, centerY, waterSurfaceY)) return;
            var wasEnabled = body && body.enabled;
            if (body) body.enabled = false;
            var p = transform.position;
            transform.position = new Vector3(p.x, bestGroundY + 0.01f, p.z);
            fallSpeed = 0f;
            if (body && wasEnabled) body.enabled = true;
            Physics.SyncTransforms();
            var bodyY = transform.position.y + (body ? body.center.y : 0.9f);
            IsSwimming = IsBelowSurface(bodyY, waterSurfaceY - SwimEnterDepth);
            if (cameraPivot)
                UpdateUnderwater(IsBelowSurface(transform.position.y + currentCameraHeight, waterSurfaceY));
        }

        bool TryFindGroundBelow(Vector3 feet, out float groundY)
        {
            groundY = feet.y;
            var count = Physics.RaycastNonAlloc(feet + Vector3.up * groundProbeLift, Vector3.down, groundHits, 16f, groundMask, QueryTriggerInteraction.Ignore);
            var nearest = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
                nearest = hit.distance;
                groundY = hit.point.y;
            }
            return nearest < float.MaxValue;
        }

        void Update() => Step(Time.deltaTime);

        void Step(float dt)
        {
            if (dt <= 0f) return;
            if (!body || !body.enabled)
            {
                CurrentVelocity = Vector3.zero;
                return;
            }
            var hasControl = !IsLocked;
            if (swimToggleCooldown > 0f) swimToggleCooldown = Mathf.Max(0f, swimToggleCooldown - dt);
            if (splashEventCooldown > 0f) splashEventCooldown = Mathf.Max(0f, splashEventCooldown - dt);

            if (hasControl && look != null)
                Look(LookDelta(look.ReadValue<Vector2>(), look.activeControl?.device is Pointer, lookSensitivity, stickLookDegreesPerSecond, dt));

            var input = MoveInput = hasControl && move != null ? move.ReadValue<Vector2>() : Vector2.zero;
            var upPressed = hasControl && up != null && up.IsPressed();
            var upTriggered = hasControl && up != null && up.WasPressedThisFrame();
            var downPressed = hasControl && down != null && down.IsPressed();
            var keyboard = hasControl ? Keyboard.current : null;
            var ctrlPressed = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
            var wantsSprint = (hasControl && sprint != null && sprint.IsPressed())
                || (keyboard != null && keyboard.leftShiftKey.isPressed);

            var bodyY = transform.position.y + (body ? body.center.y : 0.9f);
            var wantsDive = WantsDiveFromSurface(downPressed, pitch, input.y);
            var canExitToGround = CanExitWaterToGround(
                TryFindGroundBelow(transform.position, out var belowGroundY),
                belowGroundY,
                standHeight,
                waterSurfaceY)
                || (upTriggered && HasClimbableLedgeAhead(transform.position));

            var threshold = IsSwimming ? waterSurfaceY + 0.14f : waterSurfaceY - SwimEnterDepth;
            var nextSwimming = IsBelowSurface(bodyY, threshold);
            if (IsSwimming && !nextSwimming && !canExitToGround)
                nextSwimming = true;

            if (nextSwimming != IsSwimming && swimToggleCooldown <= 0f)
            {
                IsSwimming = nextSwimming;
                swimToggleCooldown = 0.55f;
                if (IsSwimming)
                {
                    IsCrouching = false;
                    swimVelocity = new Vector3(CurrentVelocity.x, fallSpeed * plungeDamping, CurrentVelocity.z);
                    RaiseWaterSplash(true);
                }
                else
                {
                    fallSpeed = Mathf.Max(0f, swimVelocity.y);
                    WaterExitImpulse = 1f;
                    breachTimer = 0.65f;
                    RaiseWaterSplash(false);
                }
            }

            var wantsCrouch = !IsSwimming && (ctrlPressed || downPressed);
            var hasHeadroom = true;
            if (!IsSwimming && IsCrouching && !wantsCrouch)
                hasHeadroom = HasStandHeadroom();
            IsCrouching = ComputeCrouchState(IsSwimming, wantsCrouch, IsCrouching, hasHeadroom);
            var wasDiving = IsDiving;
            IsDiving = ComputeDivingState(IsSwimming, IsDiving, bodyY, waterSurfaceY, diveEnterDepth, diveExitDepth);
            if (wasDiving && !IsDiving && !HasStandHeadroom()) IsDiving = true;

            if (body)
            {
                var targetHeight = IsCrouching ? crouchHeight : IsDiving ? diveHeight : standHeight;
                if (Mathf.Abs(body.height - targetHeight) > 0.005f)
                {
                    var prevHeight = body.height;
                    var nextHeight = Mathf.MoveTowards(prevHeight, targetHeight, dt * 8f);
                    body.height = nextHeight;
                    body.center = new Vector3(0f, nextHeight * 0.5f, 0f);
                    // Preserve diver torso height when expanding capsule on surfacing so surfacing never pops into air.
                    if (IsSwimming && !IsGrounded)
                    {
                        var deltaH = nextHeight - prevHeight;
                        var feetDrop = deltaH * 0.5f;
                        if (feetDrop <= 0f || !TryFindGroundBelow(transform.position, out var floorY) || transform.position.y - feetDrop > floorY + 0.05f)
                            transform.position -= Vector3.up * feetDrop;
                    }
                }
            }

            bodyY = transform.position.y + (body ? body.center.y : 0.9f);
            IsAtSurface = IsSwimming && bodyY >= waterSurfaceY - 0.42f && !wantsDive;
            if (cameraPivot)
            {
                var eyePosY = transform.position.y + currentCameraHeight;
                UpdateUnderwater(IsBelowSurface(eyePosY, waterSurfaceY));
            }

            var vertical = (upPressed ? 1f : 0f) - (downPressed ? 1f : 0f);
            var moving = input.sqrMagnitude > 0.01f || (IsSwimming && Mathf.Abs(vertical) > 0.01f);
            IsSprinting = StepStamina(
                ref stamina, stats.maxStamina, wantsSprint && !IsCrouching, moving, IsSwimming, dt,
                ref regenDelayTimer, ref staminaExhausted,
                stats.landSprintDrain, stats.swimSprintDrain, stats.staminaRegen, stats.staminaRegenDelay, stats.exhaustedRecoverFraction);

            var vel = IsSwimming
                ? SwimVelocity(input, vertical, upTriggered, downPressed, canExitToGround, dt)
                : WalkVelocity(input, upTriggered, bodyY, dt);

            vel += knockbackVelocity;
            knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, 1f - Mathf.Exp(-7f * dt));
            CurrentVelocity = vel;

            body.Move(vel * dt);
            if (hasControl) ApplyCameraMotion(input, dt);
        }

        bool HasStandHeadroom()
        {
            if (!body) return true;
            var r = Mathf.Max(0.18f, body.radius - 0.06f);
            var center = transform.position + Vector3.up * (standHeight - r - 0.04f);
            var count = Physics.OverlapSphereNonAlloc(center, r, headroomColliders, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var c = headroomColliders[i];
                if (!c || c.transform == transform || c.transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }

        bool HasClimbableLedgeAhead(Vector3 feet)
        {
            var probeOrigin = feet + transform.forward * 0.85f + Vector3.up * 1.4f;
            var count = Physics.RaycastNonAlloc(probeOrigin, Vector3.down, groundHits, 2.2f, groundMask, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.point.y >= waterSurfaceY - 0.55f) return true;
            }
            return false;
        }

        public static bool WantsDiveFromSurface(bool downPressed, float pitchDegrees, float forwardInput) =>
            downPressed || (pitchDegrees >= 22f && forwardInput > 0.15f);

        public static bool CanExitWaterToGround(bool hasGroundBelow, float groundY, float standHeight, float surfaceY) =>
            hasGroundBelow && groundY >= surfaceY - (standHeight * 0.5f + SwimEnterDepth + 0.18f);

        public static float ComputeSurfaceVerticalVelocity(
            float bodyY,
            float targetSurfaceBodyY,
            float currentVelY,
            float surfaceBuoyancy,
            bool wantsDive,
            float desiredDiveVelY)
        {
            if (wantsDive) return Mathf.Min(desiredDiveVelY, -0.5f);
            var restoring = Mathf.Clamp((targetSurfaceBodyY - bodyY) * surfaceBuoyancy, -3.5f, 2.2f);
            if (bodyY >= targetSurfaceBodyY + 0.01f)
                return Mathf.Min(0f, restoring, currentVelY * 0.35f);
            return restoring;
        }

        public static bool ComputeDivingState(bool isSwimming, bool wasDiving, float bodyY, float surfaceY, float enterDepth, float exitDepth) =>
            isSwimming && bodyY < surfaceY - (wasDiving ? exitDepth : enterDepth);

        public static bool ComputeCrouchState(bool isSwimming, bool wantsCrouch, bool wasCrouching, bool hasStandHeadroom) =>
            !isSwimming && (wantsCrouch || (wasCrouching && !hasStandHeadroom));

        public static bool ShouldFireWaterSplash(float cooldownRemaining) => cooldownRemaining <= 0f;

        void RaiseWaterSplash(bool enteredWater)
        {
            if (!ShouldFireWaterSplash(splashEventCooldown)) return;
            splashEventCooldown = 0.75f;
            WaterSplashed?.Invoke(enteredWater);
        }

        void Look(Vector2 delta)
        {
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
        }

        Vector3 WalkVelocity(Vector2 input, bool jumpTriggered, float bodyY, float dt)
        {
            var grounded = body && body.isGrounded;
            if (grounded)
            {
                if (!wasGrounded && fallSpeed < -4f)
                {
                    LandImpactImpulse = Mathf.Clamp01((-fallSpeed - 4f) / 10f);
                    Landed?.Invoke();
                }
                coyoteTimer = coyoteSeconds;
            }
            else
            {
                coyoteTimer = Mathf.Max(0f, coyoteTimer - dt);
            }
            wasGrounded = grounded;

            if (jumpTriggered) jumpBufferTimer = jumpBufferSeconds;
            else jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);

            var jumped = false;
            var nextFall = StepFallSpeed(grounded, fallSpeed, gravity, fallGravityMultiplier, dt);
            var resolvedJump = ComputeJumpSpeed(grounded, coyoteTimer, jumpBufferTimer > 0f, nextFall, jumpSpeed);
            if (resolvedJump > nextFall)
            {
                jumped = true;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                Jumped?.Invoke();
            }
            fallSpeed = jumped ? resolvedJump : nextFall;

            var wadingFactor = bodyY < waterSurfaceY + 0.45f ? 0.78f : 1f;
            var crouchFactor = IsCrouching ? crouchSpeedMultiplier : 1f;
            var speed = walkSpeed * SpeedMultiplier * wadingFactor * crouchFactor * (IsSprinting ? stats.sprintMultiplier : 1f);
            return PlanarVelocity(transform.rotation, input, speed) + Vector3.up * fallSpeed;
        }

        Vector3 SwimVelocity(Vector2 input, float vertical, bool jumpTriggered, bool downPressed, bool canExitToGround, float dt)
        {
            fallSpeed = 0f;
            wasGrounded = false;
            var bodyY = transform.position.y + (body ? body.center.y : 0.9f);
            var atSurfaceZone = bodyY >= waterSurfaceY - 0.42f;
            var wantsDive = WantsDiveFromSurface(downPressed, pitch, input.y);

            var boost = IsSprinting ? stats.swimBoostMultiplier : 1f;
            var horizontalSpeed = swimSpeed * SpeedMultiplier * boost;

            Vector3 desired;
            var targetSurfaceBodyY = waterSurfaceY - 0.18f + 0.03f * Mathf.Sin(Time.time * 1.15f + transform.position.x * 0.16f);

            if (atSurfaceZone && !wantsDive)
            {
                // Swim horizontally on the surface even when looking straight up at the sky.
                desired = PlanarVelocity(transform.rotation, input, horizontalSpeed);
                desired.y = ComputeSurfaceVerticalVelocity(bodyY, targetSurfaceBodyY, swimVelocity.y, surfaceBuoyancy, false, 0f);
                if (jumpTriggered && canExitToGround && input.sqrMagnitude > 0.05f)
                    desired.y = Mathf.Max(desired.y, 2.8f);
            }
            else
            {
                var lookRot = cameraPivot ? Quaternion.Euler(pitch, transform.eulerAngles.y, 0f) : transform.rotation;
                var forward3D = lookRot * Vector3.forward;
                var right3D = transform.rotation * Vector3.right;
                var inputLen = Mathf.Clamp01(input.magnitude);
                var dir = inputLen > 1e-4f
                    ? (right3D * input.x + forward3D * input.y).normalized * inputLen
                    : Vector3.zero;

                desired = dir * horizontalSpeed;
                desired.y += vertical * verticalSwimSpeed * SpeedMultiplier * boost;

                if (atSurfaceZone && wantsDive)
                {
                    desired.y = ComputeSurfaceVerticalVelocity(
                        bodyY,
                        targetSurfaceBodyY,
                        swimVelocity.y,
                        surfaceBuoyancy,
                        true,
                        desired.y - (downPressed ? 0.6f : 0f));
                }
                else if (Mathf.Abs(desired.y) < 0.05f && input.sqrMagnitude < 0.02f)
                {
                    desired.y += Mathf.Sin(Time.time * hoverBobFrequency) * hoverBobAmplitude;
                }
            }

            swimVelocity = StepSwimVelocity(swimVelocity, desired, swimAcceleration, waterDrag, dt);
            if (atSurfaceZone && !wantsDive && !(jumpTriggered && canExitToGround) && bodyY >= targetSurfaceBodyY - 0.02f && swimVelocity.y > 0f)
                swimVelocity.y = 0f;
            return swimVelocity;
        }

        void ApplyCameraMotion(Vector2 input, float dt)
        {
            if (!cameraPivot) return;
            var standCamY = hasBaseCameraPos ? baseCameraLocalPos.y : 1.6f;
            var targetCamY = IsCrouching ? crouchCameraY : IsDiving ? diveCameraY : standCamY;
            currentCameraHeight = Mathf.Lerp(currentCameraHeight, targetCamY, 1f - Mathf.Exp(-12f * dt));
            var localPos = hasBaseCameraPos ? new Vector3(baseCameraLocalPos.x, currentCameraHeight, baseCameraLocalPos.z) : new Vector3(0f, currentCameraHeight, 0f);
            var targetRoll = 0f;

            if (IsSwimming)
            {
                var swimBob = Mathf.Sin(Time.time * (IsSprinting ? 5.8f : 3.8f)) * (0.02f + 0.02f * input.magnitude);
                localPos.y += swimBob;
                targetRoll = -input.x * 2.4f;
            }
            else if (IsGrounded && input.sqrMagnitude > 0.01f)
            {
                walkBobPhase += dt * (IsSprinting ? 13.5f : 9.5f) * Mathf.Clamp01(input.magnitude);
                localPos.y += Mathf.Sin(walkBobPhase) * (IsSprinting ? 0.055f : 0.032f);
                localPos.x += Mathf.Cos(walkBobPhase * 0.5f) * 0.022f;
                targetRoll = -input.x * 1.2f;
            }
            else
            {
                walkBobPhase = Mathf.MoveTowards(walkBobPhase, 0f, dt * 4f);
            }

            if (breachTimer > 0f)
            {
                breachTimer = Mathf.Max(0f, breachTimer - dt);
                var p = 1f - breachTimer / 0.65f;
                var env = Mathf.Sin(p * Mathf.PI) * (1f - p);
                localPos.y += env * 0.14f;
                targetRoll += Mathf.Sin(p * Mathf.PI * 3f) * (1f - p) * 3.8f;
            }

            WaterExitImpulse = Mathf.MoveTowards(WaterExitImpulse, 0f, dt * 1.6f);
            LandImpactImpulse = Mathf.MoveTowards(LandImpactImpulse, 0f, dt * 3.5f);
            localPos.y -= LandImpactImpulse * 0.10f;

            var shakePitch = 0f;
            var shakeYaw = 0f;
            var shakeRoll = 0f;
            if (cameraTrauma > 0f)
            {
                var shake = cameraTrauma * cameraTrauma;
                var t = Time.unscaledTime * 34f;
                shakePitch = (Mathf.PerlinNoise(t, 1.3f) - 0.5f) * 8f * shake;
                shakeYaw = (Mathf.PerlinNoise(t, 7.9f) - 0.5f) * 7f * shake;
                shakeRoll = (Mathf.PerlinNoise(t, 13.1f) - 0.5f) * 9f * shake;
                localPos += new Vector3(
                    (Mathf.PerlinNoise(t, 21f) - 0.5f) * 0.09f * shake,
                    (Mathf.PerlinNoise(t, 31f) - 0.5f) * 0.09f * shake,
                    0f);
                cameraTrauma = Mathf.Max(0f, cameraTrauma - dt * 1.9f);
            }

            currentRoll = Mathf.Lerp(currentRoll, targetRoll, 1f - Mathf.Exp(-10f * dt));
            cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, localPos, 1f - Mathf.Exp(-16f * dt));
            cameraPivot.localRotation = Quaternion.Euler(pitch + shakePitch, shakeYaw, currentRoll + shakeRoll);
        }

        void UpdateUnderwater(bool underwater)
        {
            if (underwater == IsUnderwater) return;
            var wasUnderwater = IsUnderwater;
            IsUnderwater = underwater;
            if (wasUnderwater && !underwater)
            {
                WaterExitImpulse = 1f;
                breachTimer = 0.65f;
                RaiseWaterSplash(false);
            }
            UnderwaterChanged?.Invoke(underwater);
        }

        public static Vector2 LookDelta(Vector2 raw, bool fromPointer, float pointerSensitivity, float stickDegreesPerSecond, float dt) =>
            fromPointer ? raw * pointerSensitivity : raw * stickDegreesPerSecond * dt;

        public static bool IsBelowSurface(float y, float surfaceY) => y < surfaceY;

        public static Vector3 PlanarVelocity(Quaternion facing, Vector2 input, float speed)
        {
            var direction = facing * new Vector3(input.x, 0f, input.y);
            direction.y = 0f;
            return Vector3.ClampMagnitude(direction, 1f) * speed;
        }

        public static Vector3 StepSwimVelocity(Vector3 currentVel, Vector3 targetVel, float accel, float drag, float dt)
        {
            if (dt <= 0f) return currentVel;
            var hasThrust = targetVel.sqrMagnitude > 0.002f;
            var rate = hasThrust ? Mathf.Max(0.01f, accel) : Mathf.Max(0.01f, drag);
            return Vector3.Lerp(currentVel, targetVel, 1f - Mathf.Exp(-rate * dt));
        }

        public static float ComputeJumpSpeed(bool grounded, float coyoteRemaining, bool jumpBuffered, float currentFallSpeed, float jumpSpeed)
        {
            if (!jumpBuffered || (!grounded && coyoteRemaining <= 0f)) return currentFallSpeed;
            return Mathf.Max(currentFallSpeed, jumpSpeed);
        }

        public static float StepFallSpeed(bool grounded, float currentFallSpeed, float gravity, float fallGravityMultiplier, float dt)
        {
            if (grounded && currentFallSpeed < 0f) return -1.5f;
            var mult = currentFallSpeed < 0f ? Mathf.Max(1f, fallGravityMultiplier) : 1f;
            return currentFallSpeed + gravity * mult * dt;
        }

        public static bool StepStamina(
            ref float current,
            float max,
            bool wantsSprint,
            bool isMoving,
            bool isSwimming,
            float dt,
            ref float regenDelayTimer,
            ref bool exhausted,
            float landDrain,
            float swimDrain,
            float regen,
            float regenDelay,
            float recoverFraction)
        {
            if (max <= 0f || dt <= 0f) return false;
            var canSprint = wantsSprint && isMoving && !exhausted && current > 0.01f;
            if (canSprint)
            {
                var drain = isSwimming ? swimDrain : landDrain;
                current = Mathf.Max(0f, current - Mathf.Max(0f, drain) * dt);
                regenDelayTimer = Mathf.Max(0f, regenDelay);
                if (current <= 0.001f)
                {
                    current = 0f;
                    exhausted = true;
                    return false;
                }
                return true;
            }

            if (regenDelayTimer > 0f)
            {
                regenDelayTimer = Mathf.Max(0f, regenDelayTimer - dt);
                return false;
            }

            current = Mathf.Min(max, current + Mathf.Max(0f, regen) * dt);
            if (exhausted && current >= max * Mathf.Clamp01(recoverFraction))
                exhausted = false;
            return false;
        }
    }
}
