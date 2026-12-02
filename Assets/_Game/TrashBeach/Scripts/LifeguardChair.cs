using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ReefRescue.TrashBeach
{
    public class LifeguardChair : MonoBehaviour
    {
        const float SeatedEyeHeight = 0.78f;
        const float StandDebounceSeconds = 0.25f;
        const float SitTransitionSeconds = 0.42f;
        const float StandTransitionSeconds = 0.28f;
        const float LookSensitivity = 0.1f;
        const float MaxYawOffset = 100f;
        const float MinPitch = -55f;
        const float MaxPitch = 65f;
        const float PersonFocusHeight = 1.15f;

        static readonly List<LifeguardChair> active = new List<LifeguardChair>();
        static readonly List<Transform> people = new List<Transform>();
        static readonly Vector3[] StoolLocalPositions =
        {
            new Vector3(-1.333f, 0.805f, 2.244f),
            new Vector3(0.0f, 0.805f, 2.244f),
            new Vector3(1.333f, 0.805f, 2.244f),
        };
        static bool sceneHooked;

        enum SeatAnimState { None, SittingDown, Seated, StandingUp }

        [Header("Optional Custom Seat (Stools / Benches)")]
        [SerializeField] bool useCustomSeat;
        [SerializeField] Vector3 customSeatLocal;
        [SerializeField] Vector3 customStandLocal = new Vector3(0f, -0.78f, 0.78f);
        [SerializeField] Vector3 customForwardLocal = Vector3.back;
        [SerializeField] string customSitPrompt = "[E] Sit on stool";
        [SerializeField] float customEyeHeight = 0.76f;
        [SerializeField] float customReach = 2.35f;
        [SerializeField] float customMaxYawOffset = 125f;
        [SerializeField] bool isCounterStool;
        [SerializeField] bool needsClearView;
        [SerializeField] float clearViewHeight = 0.25f;
        [SerializeField] float yieldToPersonDistance = 6f;
        [SerializeField] float yieldToPersonDegrees = 40f;
        [SerializeField] float yieldToPersonBiasDegrees = 10f;

        Vector3 seatLocal;
        Vector3 standLocal;
        Vector3 forwardLocal;
        float stairsSign = 1f;
        bool layoutResolved;
        bool rampCreated;

        SwimController occupant;
        DiverArms occupantArms;
        Transform occupantEye;
        CharacterController occupantBody;
        InputAction lookAction;
        InputAction standAction;
        InputAction moveAction;
        SeatAnimState animState;
        float animElapsed;
        Vector3 animStartPos;
        Vector3 animEndPos;
        float animStartYaw;
        float animStartPitch;
        float animTargetPitch;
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            active.Clear();
            people.Clear();
            sceneHooked = false;
        }

        public static void StandUpAny()
        {
            for (var i = active.Count - 1; i >= 0; i--)
            {
                var chair = active[i];
                if (chair && chair.IsOccupied)
                    chair.StandUp();
            }
        }

        public string SitPrompt => useCustomSeat && !string.IsNullOrEmpty(customSitPrompt) ? customSitPrompt : "[E] Sit on lifeguard chair";
        public string StandPrompt => "[E] or [Space] Stand up";
        public float Reach => useCustomSeat ? customReach : 2.6f;
        public float AimDegrees => 50f;
        public bool IsOccupied { get; private set; }
        public bool IsCounterStool => useCustomSeat && isCounterStool;
        float EffectiveEyeHeight => useCustomSeat ? customEyeHeight : SeatedEyeHeight;
        float EffectiveMaxYaw => useCustomSeat ? customMaxYawOffset : MaxYawOffset;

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

        public bool CanSitFrom(Vector3 feet)
        {
            if (!StandsOnSeatFloor(feet.y, StandWorldPosition.y)) return false;
            if (useCustomSeat) return true;
            return Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, out var floor, 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && floor.transform.IsChildOf(transform);
        }

        public static bool StandsOnSeatFloor(float feetY, float floorY) => Mathf.Abs(feetY - floorY) < 0.6f;

        public bool HasClearView(Vector3 eye)
        {
            if ((needsClearView || !useCustomSeat) && Physics.Linecast(eye, SeatWorldPosition + Vector3.up * clearViewHeight,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            if (!IsCounterStool) return true;
            var cam = ActiveCameraResolver.Current;
            return !cam || !PersonInFocus(eye, cam.transform.forward);
        }

        bool PersonInFocus(Vector3 eye, Vector3 forward)
        {
            var seat = SeatWorldPosition;
            for (var i = 0; i < people.Count; i++)
            {
                var person = people[i];
                if (person && person.gameObject.activeInHierarchy &&
                    PersonWinsOverSeat(eye, forward, seat, person.position + Vector3.up * PersonFocusHeight,
                        yieldToPersonDistance, yieldToPersonDegrees, yieldToPersonBiasDegrees))
                    return true;
            }
            return false;
        }

        public static bool PersonWinsOverSeat(Vector3 eye, Vector3 forward, Vector3 seat, Vector3 person,
            float maxDistance, float maxDegrees, float biasDegrees)
        {
            var toPerson = person - eye;
            if (toPerson.sqrMagnitude > maxDistance * maxDistance) return false;
            var personAngle = Vector3.Angle(forward, toPerson);
            return personAngle <= maxDegrees && personAngle <= Vector3.Angle(forward, seat - eye) + biasDegrees;
        }

        static void CachePeople()
        {
            people.Clear();
            foreach (var npc in FindObjectsByType<TownsfolkNpc>(FindObjectsInactive.Include))
                if (npc) people.Add(npc.transform);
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
                SceneManager.sceneLoaded += (_, _) =>
                {
                    AttachToTowers();
                    AttachToSarisShackStools();
                    CachePeople();
                };
                sceneHooked = true;
            }
            AttachToTowers();
            AttachToSarisShackStools();
            CachePeople();
        }

        public void ConfigureCustomSeat(
            Vector3 seatLocalPos,
            Vector3 standLocalPos,
            Vector3 forwardLocalDir,
            string sitPrompt,
            float eyeHeight,
            float reach,
            float maxYawOffset,
            bool counterStool,
            bool requireClearView = false)
        {
            useCustomSeat = true;
            customSeatLocal = seatLocalPos;
            customStandLocal = standLocalPos;
            customForwardLocal = forwardLocalDir;
            customSitPrompt = sitPrompt;
            customEyeHeight = eyeHeight;
            customReach = reach;
            customMaxYawOffset = maxYawOffset;
            isCounterStool = counterStool;
            needsClearView = requireClearView;
            layoutResolved = false;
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

        public static void AttachToSarisShackStools()
        {
            foreach (var tr in FindObjectsByType<Transform>())
            {
                if (!tr) continue;
                var isShack = tr.gameObject.name == "P_SarisShack" || tr.gameObject.name.StartsWith("SM_SarisShack");
                if (!isShack) continue;
                if (tr.name.StartsWith("SM_SarisShack") && tr.parent && tr.parent.name.Contains("P_SarisShack"))
                    continue;
                if (tr.GetComponentInChildren<LifeguardChair>(true)) continue;

                string[] names = { "StoolSeat_Left", "StoolSeat_Center", "StoolSeat_Right" };
                for (var i = 0; i < StoolLocalPositions.Length; i++)
                {
                    var seatGo = new GameObject(names[i]);
                    seatGo.transform.SetParent(tr, false);
                    seatGo.transform.localPosition = StoolLocalPositions[i];
                    var chair = seatGo.AddComponent<LifeguardChair>();
                    chair.ConfigureCustomSeat(
                        Vector3.zero,
                        new Vector3(0f, -0.78f, 0.78f),
                        Vector3.back,
                        "[E] Sit on stool",
                        0.76f,
                        2.35f,
                        125f,
                        counterStool: true);
                }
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
            standLocalPos = new Vector3(-stairsDirSign * 0.35f, 2.64f, 0.35f);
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
            PromptCoordinator.Clear(this);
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

        public static Vector3 EvaluateSitTransition(float progress01, Vector3 startPos, Vector3 endPos, out float settleDip)
        {
            var u = Mathf.Clamp01(progress01);
            var s = u * u * (3f - 2f * u);
            settleDip = Mathf.Sin(u * Mathf.PI) * (u > 0.45f ? -0.055f : 0.025f);
            var pos = Vector3.Lerp(startPos, endPos, s);
            pos.y += settleDip;
            return pos;
        }

        static float NormalizeSignedAngle(float deg)
        {
            deg = Mathf.Repeat(deg + 180f, 360f) - 180f;
            return deg;
        }

        void Update()
        {
            if (!IsOccupied) return;
            if (!occupant || !occupantEye)
            {
                StandUp();
                return;
            }
            if (Time.timeScale == 0f || CutsceneState.IsActive || ModalUiCoordinator.HasOpenModal) return;

            var dt = Time.deltaTime;
            if (animState == SeatAnimState.SittingDown)
            {
                animElapsed += dt;
                var t = Mathf.Clamp01(animElapsed / SitTransitionSeconds);
                var s = t * t * (3f - 2f * t);
                occupant.transform.position = EvaluateSitTransition(t, animStartPos, animEndPos, out var dip);
                var curYaw = Mathf.LerpAngle(animStartYaw, baseYaw, s);
                var curPitch = Mathf.Lerp(animStartPitch, animTargetPitch, s) + dip * 22f;
                occupant.transform.rotation = Quaternion.Euler(0f, curYaw, 0f);
                occupantEye.localRotation = Quaternion.Euler(curPitch, 0f, 0f);
                if (t >= 1f)
                {
                    animState = SeatAnimState.Seated;
                    yawOffset = 0f;
                    pitch = animTargetPitch;
                    occupant.transform.position = animEndPos;
                    occupant.transform.rotation = Quaternion.Euler(0f, baseYaw, 0f);
                    occupantEye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
                return;
            }

            if (animState == SeatAnimState.StandingUp)
            {
                animElapsed += dt;
                var t = Mathf.Clamp01(animElapsed / StandTransitionSeconds);
                var s = t * t * (3f - 2f * t);
                var exitPos = Vector3.Lerp(animStartPos, StandWorldPosition, s);
                exitPos.y += Mathf.Sin(t * Mathf.PI) * 0.06f;
                occupant.transform.position = exitPos;
                occupantEye.localRotation = Quaternion.Euler(Mathf.Lerp(animStartPitch, 0f, s), 0f, 0f);
                if (t >= 1f)
                    FinishStandUpImmediate();
                return;
            }

            if (lookAction != null)
            {
                var delta = lookAction.ReadValue<Vector2>() * LookSensitivity;
                yawOffset = Mathf.Clamp(yawOffset + delta.x, -EffectiveMaxYaw, EffectiveMaxYaw);
                pitch = Mathf.Clamp(pitch - delta.y, MinPitch, MaxPitch);
                occupant.transform.rotation = Quaternion.Euler(0f, baseYaw + yawOffset, 0f);
                occupantEye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            if (Application.isPlaying)
            {
                var breathY = Mathf.Sin(Time.time * 1.65f) * 0.008f;
                occupant.transform.position = animEndPos + Vector3.up * breathY;
            }

            if (Time.unscaledTime - seatedAt < StandDebounceSeconds) return;
            var pressedStand = standAction != null && standAction.WasPressedThisFrame();
            var movedStick = moveAction != null && moveAction.ReadValue<Vector2>().sqrMagnitude > 0.25f;
            if (pressedStand || movedStick)
            {
                if (Application.isPlaying) BeginStandUp();
                else StandUp();
            }
        }

        public bool TrySit(SwimController swim, Transform eye)
        {
            if (IsOccupied || !swim || !eye || CutsceneState.IsActive || ModalUiCoordinator.HasOpenModal) return false;
            if (!CanSitFrom(swim.transform.position)) return false;
            EnsureLayout();

            IsOccupied = true;
            occupant = swim;
            occupantArms = swim.GetComponent<DiverArms>();
            occupantEye = eye;
            occupantBody = swim.GetComponent<CharacterController>();
            seatedAt = Time.unscaledTime;

            swim.SetLocked(this, true);
            if (occupantBody) occupantBody.enabled = false;

            baseYaw = SeatWorldRotation.eulerAngles.y;
            yawOffset = 0f;
            pitch = 0f;
            var eyeOffset = eye.position - swim.transform.position;
            var seatedRootPos = (SeatWorldPosition + Vector3.up * EffectiveEyeHeight) - eyeOffset;
            animEndPos = seatedRootPos;

            if (Application.isPlaying)
            {
                animState = SeatAnimState.SittingDown;
                animElapsed = 0f;
                animStartPos = swim.transform.position;
                animStartYaw = swim.transform.eulerAngles.y;
                animStartPitch = NormalizeSignedAngle(eye.localEulerAngles.x);
                animTargetPitch = IsCounterStool ? 4f : 2f;

                occupantArms?.SetSeated(true, IsCounterStool);

                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                EnsureActions();
                lookAction.Enable();
                standAction.Enable();
                moveAction.Enable();

                var src = swim.GetComponent<AudioSource>();
                if (src) src.PlayOneShot(BeachSounds.ChairSit, GameAudioSettings.ScaleSfx(1f));
            }
            else
            {
                animState = SeatAnimState.Seated;
                swim.transform.rotation = Quaternion.Euler(0f, baseYaw, 0f);
                eye.localRotation = Quaternion.identity;
                swim.transform.position = seatedRootPos;
                occupantArms?.SetSeated(true, IsCounterStool);
            }

            PromptCoordinator.Set(this, PromptCoordinator.PriorityOccupied, StandPrompt);
            return true;
        }

        void BeginStandUp()
        {
            if (!IsOccupied || animState == SeatAnimState.StandingUp) return;
            animState = SeatAnimState.StandingUp;
            animElapsed = 0f;
            animStartPos = occupant ? occupant.transform.position : animEndPos;
            animStartPitch = pitch;
            lookAction?.Disable();
            standAction?.Disable();
            moveAction?.Disable();
            occupantArms?.SetSeated(false, false);

            var src = occupant ? occupant.GetComponent<AudioSource>() : null;
            if (src) src.PlayOneShot(BeachSounds.ChairStand, GameAudioSettings.ScaleSfx(1f));
        }

        public void StandUp() => FinishStandUpImmediate();

        void FinishStandUpImmediate()
        {
            if (!IsOccupied) return;
            var exitYaw = baseYaw + yawOffset;
            IsOccupied = false;
            animState = SeatAnimState.None;

            lookAction?.Disable();
            standAction?.Disable();
            moveAction?.Disable();

            if (occupantArms) occupantArms.SetSeated(false, false);
            if (occupant)
            {
                Physics.SyncTransforms();
                occupant.Teleport(StandWorldPosition, Quaternion.Euler(0f, exitYaw, 0f));
                occupant.SetLocked(this, false);
            }

            occupant = null;
            occupantArms = null;
            occupantEye = null;
            occupantBody = null;
            PromptCoordinator.Clear(this);
        }

        void OnBlackedOut(Vector3 where, BlackoutCause cause) => StandUp();

        void EnsureLayout()
        {
            if (layoutResolved) return;
            if (useCustomSeat)
            {
                seatLocal = customSeatLocal;
                standLocal = customStandLocal;
                forwardLocal = customForwardLocal.sqrMagnitude > 1e-4f ? customForwardLocal.normalized : Vector3.forward;
                layoutResolved = true;
                return;
            }
            var mf = GetComponentInChildren<MeshFilter>(true);
            var bounds = mf && mf.sharedMesh
                ? mf.sharedMesh.bounds
                : new Bounds(new Vector3(1.66f, 3.14f, 0f), new Vector3(7.42f, 6.28f, 3.18f));
            ResolveLayout(bounds, out seatLocal, out standLocal, out forwardLocal, out stairsSign);
            layoutResolved = true;
        }

        void EnsureStairRamp()
        {
            if (useCustomSeat) { rampCreated = true; return; }
            if (rampCreated || transform.Find("TowerStairRamp")) { rampCreated = true; return; }
            var bottom = new Vector3(stairsSign * 5.20f, 0.0f, -0.20f);
            var top = new Vector3(stairsSign * 1.65f, 2.62f, -0.20f);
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
