using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ReefRescue.TrashBeach
{
    public class LifeguardChair : MonoBehaviour
    {
        const float SeatedEyeHeight = 0.78f;
        const float StandDebounceSeconds = 0.25f;
        const float LookSensitivity = 0.1f;
        const float MaxYawOffset = 100f;
        const float MinPitch = -55f;
        const float MaxPitch = 65f;

        static readonly List<LifeguardChair> active = new List<LifeguardChair>();
        static bool sceneHooked;

        Vector3 seatLocal;
        Vector3 standLocal;
        Vector3 forwardLocal;
        float stairsSign = 1f;
        bool layoutResolved;
        bool rampCreated;

        SwimController occupant;
        Transform occupantEye;
        CharacterController occupantBody;
        InputAction lookAction;
        InputAction standAction;
        InputAction moveAction;
        float seatedAt;
        float baseYaw;
        float yawOffset;
        float pitch;

        public static IReadOnlyList<LifeguardChair> Active => active;

        public static bool AnyOccupied
        {
            get
            {
                for (var i = 0; i < active.Count; i++)
                    if (active[i] && active[i].IsOccupied) return true;
                return false;
            }
        }

        public string SitPrompt => "[E] Sit on lifeguard chair";
        public string StandPrompt => "[E] or [Space] Stand up";
        public float Reach => 2.6f;
        public float AimDegrees => 50f;
        public bool IsOccupied { get; private set; }

        public Vector3 SeatWorldPosition
        {
            get
            {
                EnsureLayout();
                return transform.TransformPoint(seatLocal);
            }
        }

        public Vector3 StandWorldPosition
        {
            get
            {
                EnsureLayout();
                return transform.TransformPoint(standLocal);
            }
        }

        public Quaternion SeatWorldRotation
        {
            get
            {
                EnsureLayout();
                var forward = transform.TransformDirection(forwardLocal);
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
                return Quaternion.LookRotation(forward.normalized, Vector3.up);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (!sceneHooked)
            {
                SceneManager.sceneLoaded += (_, _) => AttachToTowers();
                sceneHooked = true;
            }
            AttachToTowers();
        }

        public static void AttachToTowers()
        {
            foreach (var tr in FindObjectsByType<Transform>())
            {
                if (!tr) continue;
                var mf = tr.GetComponent<MeshFilter>();
                var isTower = tr.gameObject.name.Contains("LifeguardTower") ||
                    (mf && mf.sharedMesh && mf.sharedMesh.name.StartsWith("SM_LifeguardTower"));
                if (!isTower) continue;
                if (tr.GetComponentInParent<LifeguardChair>()) continue;
                tr.gameObject.AddComponent<LifeguardChair>();
            }
        }

        public static void ResolveLayout(
            Bounds meshBounds,
            out Vector3 seatLocalPos,
            out Vector3 standLocalPos,
            out Vector3 forwardLocalDir,
            out float stairsDirSign)
        {
            stairsDirSign = meshBounds.max.x >= -meshBounds.min.x ? 1f : -1f;
            seatLocalPos = new Vector3(-stairsDirSign * 0.94f, 3.07f, -0.74f);
            standLocalPos = new Vector3(-stairsDirSign * 0.94f, 2.61f, 0.25f);
            forwardLocalDir = Vector3.forward;
        }

        void Awake() => EnsureLayout();

        void Start()
        {
            EnsureLayout();
            EnsureStairRamp();
        }

        void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
            GameEvents.PlayerBlackedOut += OnBlackedOut;
        }

        void OnDisable()
        {
            StandUp();
            GameEvents.PlayerBlackedOut -= OnBlackedOut;
            active.Remove(this);
        }

        void OnDestroy()
        {
            StandUp();
            lookAction?.Dispose();
            standAction?.Dispose();
            moveAction?.Dispose();
        }

        void Update()
        {
            if (!IsOccupied) return;
            if (!occupant || !occupantEye)
            {
                StandUp();
                return;
            }
            if (Time.timeScale == 0f) return;

            if (lookAction != null)
            {
                var delta = lookAction.ReadValue<Vector2>() * LookSensitivity;
                yawOffset = Mathf.Clamp(yawOffset + delta.x, -MaxYawOffset, MaxYawOffset);
                pitch = Mathf.Clamp(pitch - delta.y, MinPitch, MaxPitch);
                occupant.transform.rotation = Quaternion.Euler(0f, baseYaw + yawOffset, 0f);
                occupantEye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            if (Time.unscaledTime - seatedAt < StandDebounceSeconds) return;
            var pressedStand = standAction != null && standAction.WasPressedThisFrame();
            var movedStick = moveAction != null && moveAction.ReadValue<Vector2>().sqrMagnitude > 0.25f;
            if (pressedStand || movedStick) StandUp();
        }

        public bool TrySit(SwimController swim, Transform eye)
        {
            if (IsOccupied || !swim || !eye) return false;
            EnsureLayout();

            IsOccupied = true;
            occupant = swim;
            occupantEye = eye;
            occupantBody = swim.GetComponent<CharacterController>();
            seatedAt = Time.unscaledTime;

            swim.SetLocked(this, true);
            if (occupantBody) occupantBody.enabled = false;

            baseYaw = SeatWorldRotation.eulerAngles.y;
            yawOffset = 0f;
            pitch = 0f;
            swim.transform.rotation = Quaternion.Euler(0f, baseYaw, 0f);
            eye.localRotation = Quaternion.identity;

            var eyeOffset = eye.position - swim.transform.position;
            swim.transform.position = (SeatWorldPosition + Vector3.up * SeatedEyeHeight) - eyeOffset;

            if (Application.isPlaying)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                EnsureActions();
                lookAction.Enable();
                standAction.Enable();
                moveAction.Enable();

                var src = swim.GetComponent<AudioSource>();
                if (src) src.PlayOneShot(UiSounds.Click);
            }

            GameEvents.RaisePromptChanged(StandPrompt);
            return true;
        }

        public void StandUp()
        {
            if (!IsOccupied) return;
            var exitYaw = baseYaw + yawOffset;
            IsOccupied = false;

            lookAction?.Disable();
            standAction?.Disable();
            moveAction?.Disable();

            if (occupant)
            {
                occupant.Teleport(StandWorldPosition, Quaternion.Euler(0f, exitYaw, 0f));
                occupant.SetLocked(this, false);
            }

            occupant = null;
            occupantEye = null;
            occupantBody = null;
            GameEvents.RaisePromptChanged(string.Empty);
        }

        void OnBlackedOut(Vector3 where, BlackoutCause cause) => StandUp();

        void EnsureLayout()
        {
            if (layoutResolved) return;
            var mf = GetComponentInChildren<MeshFilter>(true);
            var bounds = mf && mf.sharedMesh
                ? mf.sharedMesh.bounds
                : new Bounds(new Vector3(1.66f, 3.14f, 0f), new Vector3(7.42f, 6.28f, 3.18f));
            ResolveLayout(bounds, out seatLocal, out standLocal, out forwardLocal, out stairsSign);
            layoutResolved = true;
        }

        void EnsureStairRamp()
        {
            if (rampCreated || transform.Find("TowerStairRamp")) { rampCreated = true; return; }
            var bottom = new Vector3(stairsSign * 5.20f, 0.0f, -0.20f);
            var top = new Vector3(stairsSign * 1.75f, 2.58f, -0.20f);
            var delta = top - bottom;
            var len = delta.magnitude;
            var dir = delta.normalized;
            var rot = Quaternion.LookRotation(dir, Vector3.up);
            var rampUp = rot * Vector3.up;

            var ramp = new GameObject("TowerStairRamp");
            ramp.transform.SetParent(transform, false);
            ramp.transform.localPosition = (bottom + top) * 0.5f - rampUp * 0.08f;
            ramp.transform.localRotation = rot;
            var col = ramp.AddComponent<BoxCollider>();
            col.isTrigger = false;
            col.size = new Vector3(1.15f, 0.16f, len + 0.3f);
            rampCreated = true;
        }

        void EnsureActions()
        {
            if (lookAction != null) return;
            lookAction = new InputAction("ChairLook", InputActionType.Value);
            lookAction.AddBinding("<Mouse>/delta");

            standAction = new InputAction("ChairStand", InputActionType.Button);
            standAction.AddBinding("<Keyboard>/e");
            standAction.AddBinding("<Keyboard>/space");
            standAction.AddBinding("<Keyboard>/backspace");
            standAction.AddBinding("<Gamepad>/buttonEast");

            moveAction = new InputAction("ChairMove", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
        }
    }
}
