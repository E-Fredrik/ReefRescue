using System;
using System.Collections;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Story
{
    public class TrappedIvan : MonoBehaviour
    {
        static readonly int TangledParam = Animator.StringToHash("Tangled");
        static readonly int SwimState = Animator.StringToHash("Base Layer.Swim");

        [SerializeField] private GhostNet ghostNet;
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject beachIvan;
        [SerializeField] private GameObject beaconRing;
        [SerializeField] private float airDurationSeconds = 120f;
        [SerializeField, Min(0.5f)] private float ascentSpeed = 3f;

        Quaternion baseRot;
        Vector3 netPosition;
        Coroutine ascent;

        public bool IsActive { get; private set; }
        public bool IsFreed { get; private set; }
        public bool IsAvailableForRescue => !IsActive && ascent == null;
        public float AirRemaining { get; private set; }
        public float AirNormalized => airDurationSeconds > 0f ? Mathf.Clamp01(AirRemaining / airDurationSeconds) : 0f;

        public event Action Freed;
        public event Action AirDepleted;

        void Awake()
        {
            baseRot = transform.rotation;
            netPosition = transform.position;
            if (!animator) animator = GetComponentInChildren<Animator>(true);
            AirRemaining = airDurationSeconds;
        }

        void OnEnable()
        {
            if (ghostNet) ghostNet.Freed += OnNetCut;
        }

        void OnDisable()
        {
            if (ghostNet) ghostNet.Freed -= OnNetCut;
        }

        public void Configure(GhostNet net, GameObject beachIvanObj, GameObject ring)
        {
            ghostNet = net;
            beachIvan = beachIvanObj;
            beaconRing = ring;
        }

        public void Activate(float airSeconds = 120f)
        {
            StopAscent();
            airDurationSeconds = Mathf.Max(20f, airSeconds);
            AirRemaining = airDurationSeconds;
            IsActive = true;
            IsFreed = false;
            gameObject.SetActive(true);
            if (baseRot != default) transform.SetPositionAndRotation(netPosition, baseRot);
            if (ghostNet) ghostNet.gameObject.SetActive(true);
            if (beaconRing) beaconRing.SetActive(true);
            if (beachIvan) beachIvan.SetActive(false);
            if (animator && animator.runtimeAnimatorController)
                animator.SetBool(TangledParam, true);
        }

        public void TickAir(float deltaTime, bool playerUnderwater)
        {
            if (!IsActive || IsFreed || !playerUnderwater || deltaTime <= 0f) return;
            var prev = AirRemaining;
            AirRemaining = Mathf.Max(0f, AirRemaining - deltaTime);
            if (prev > 0f && AirRemaining <= 0f)
                AirDepleted?.Invoke();
        }

        public void ResetAir()
        {
            AirRemaining = airDurationSeconds;
        }

        public void RestoreAir(float seconds)
        {
            AirRemaining = Mathf.Clamp(seconds, 1f, Mathf.Max(1f, airDurationSeconds));
        }

        public void AbortAscent()
        {
            if (ascent == null) return;
            StopAscent();
            ShowBeachIvan();
            gameObject.SetActive(false);
        }

        public void RestoreState(bool active, bool freed)
        {
            StopAscent();
            IsActive = active && !freed;
            IsFreed = freed;
            if (freed)
            {
                if (ghostNet) ghostNet.gameObject.SetActive(false);
                if (beaconRing) beaconRing.SetActive(false);
                ShowBeachIvan();
                gameObject.SetActive(false);
            }
            else if (active)
            {
                Activate(airDurationSeconds);
            }
            else
            {
                if (beachIvan) beachIvan.SetActive(true);
                gameObject.SetActive(false);
            }
        }

        void OnNetCut()
        {
            if (IsFreed) return;
            IsFreed = true;
            IsActive = false;
            if (ghostNet) ghostNet.transform.SetParent(null, true);
            if (beaconRing) beaconRing.SetActive(false);
            if (animator && animator.runtimeAnimatorController)
                animator.SetBool(TangledParam, false);
            ascent = StartCoroutine(ReturnToShore());
        }

        IEnumerator ReturnToShore()
        {
            var from = transform.position;
            var swim = FindFirstObjectByType<SwimController>();
            var waterY = swim ? swim.WaterSurfaceY : 0f;
            var rise = Mathf.Max(0.5f, waterY - from.y - 1.1f);
            var shoreDirection = beachIvan
                ? Vector3.ProjectOnPlane(beachIvan.transform.position - from, Vector3.up).normalized
                : baseRot * Vector3.forward;
            if (shoreDirection.sqrMagnitude < 0.001f) shoreDirection = baseRot * Vector3.forward;
            var to = from + Vector3.up * rise + shoreDirection * (rise * 0.55f);
            var startRotation = transform.rotation;
            var leavingRotation = Quaternion.LookRotation(shoreDirection, Vector3.up) * Quaternion.Euler(-23f, 0f, 0f);
            if (animator && animator.runtimeAnimatorController && animator.HasState(0, SwimState))
                animator.CrossFade(SwimState, 0.2f);

            var duration = Vector3.Distance(from, to) / ascentSpeed;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                var progress = Mathf.Clamp01(elapsed / duration);
                var movement = progress * progress * (2f - progress);
                transform.SetPositionAndRotation(
                    Vector3.Lerp(from, to, movement),
                    Quaternion.Slerp(startRotation, leavingRotation, Mathf.Clamp01(elapsed / 0.4f)));
                yield return null;
            }

            ascent = null;
            ShowBeachIvan();
            Freed?.Invoke();
            gameObject.SetActive(false);
        }

        void StopAscent()
        {
            if (ascent == null) return;
            StopCoroutine(ascent);
            ascent = null;
        }

        void ShowBeachIvan()
        {
            if (!beachIvan) return;
            var beachTransform = beachIvan.transform;
            var position = beachTransform.position;
            var hits = Physics.RaycastAll(position + Vector3.up * 0.65f, Vector3.down, 1.3f,
                ~0, QueryTriggerInteraction.Ignore);
            var groundY = float.NegativeInfinity;
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(beachTransform) || hit.collider is CharacterController || hit.normal.y < 0.65f)
                    continue;
                groundY = Mathf.Max(groundY, hit.point.y);
            }
            if (!float.IsNegativeInfinity(groundY))
                beachTransform.position = new Vector3(position.x, groundY, position.z);
            beachIvan.SetActive(true);
        }

        void Update()
        {
            if (!IsActive || IsFreed) return;
            var struggle = Mathf.Sin(Time.time * 5.2f) * 5f;
            transform.rotation = baseRot * Quaternion.Euler(struggle * 0.4f, struggle, 0f);
        }
    }
}
