using System;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Story
{
    public class TrappedIvan : MonoBehaviour
    {
        static readonly int TangledParam = Animator.StringToHash("Tangled");

        [SerializeField] private GhostNet ghostNet;
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject beachIvan;
        [SerializeField] private GameObject beaconRing;
        [SerializeField] private float airDurationSeconds = 120f;

        Quaternion baseRot;

        public bool IsActive { get; private set; }
        public bool IsFreed { get; private set; }
        public float AirRemaining { get; private set; }
        public float AirNormalized => airDurationSeconds > 0f ? Mathf.Clamp01(AirRemaining / airDurationSeconds) : 0f;

        public event Action Freed;
        public event Action AirDepleted;

        void Awake()
        {
            baseRot = transform.rotation;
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
            airDurationSeconds = Mathf.Max(20f, airSeconds);
            AirRemaining = airDurationSeconds;
            IsActive = true;
            IsFreed = false;
            gameObject.SetActive(true);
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

        public void RestoreState(bool active, bool freed)
        {
            IsActive = active && !freed;
            IsFreed = freed;
            if (freed)
            {
                if (ghostNet) ghostNet.gameObject.SetActive(false);
                if (beaconRing) beaconRing.SetActive(false);
                if (beachIvan) beachIvan.SetActive(true);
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
            if (beachIvan) beachIvan.SetActive(true);
            Freed?.Invoke();
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsActive || IsFreed) return;
            var struggle = Mathf.Sin(Time.time * 5.2f) * 5f;
            transform.rotation = baseRot * Quaternion.Euler(struggle * 0.4f, struggle, 0f);
        }
    }
}
