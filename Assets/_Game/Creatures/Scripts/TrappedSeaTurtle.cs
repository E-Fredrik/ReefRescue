using System;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class TrappedSeaTurtle : MonoBehaviour
    {
        static readonly int FreedParam = Animator.StringToHash("Freed");

        [SerializeField] private GhostNet ghostNet;
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject beaconRing;
        [SerializeField] private float swimSpeed = 3.2f;
        [SerializeField] private float swimDuration = 10f;

        Vector3 basePos;
        Quaternion baseRot;
        float swimTimer;

        public bool IsFreed { get; private set; }

        void Awake()
        {
            basePos = transform.position;
            baseRot = transform.rotation;
            if (!animator) animator = GetComponentInChildren<Animator>(true);
        }

        void OnEnable()
        {
            if (ghostNet) ghostNet.Freed += Free;
        }

        void OnDisable()
        {
            if (ghostNet) ghostNet.Freed -= Free;
        }

        public void Init(GhostNet net, GameObject ring = null)
        {
            ghostNet = net;
            beaconRing = ring;
            if (enabled && gameObject.activeInHierarchy && ghostNet)
            {
                ghostNet.Freed -= Free;
                ghostNet.Freed += Free;
            }
        }

        public void Free()
        {
            if (IsFreed) return;
            IsFreed = true;
            swimTimer = 0f;
            if (beaconRing) beaconRing.SetActive(false);
            if (animator && animator.runtimeAnimatorController)
                animator.SetBool(FreedParam, true);
            GameEvents.RaiseTurtleFreed();
        }

        public void RestoreFreed()
        {
            IsFreed = true;
            if (beaconRing) beaconRing.SetActive(false);
            if (ghostNet) ghostNet.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (CutsceneState.IsActive) return;
            if (!IsFreed)
            {
                var wobble = Mathf.Sin(Time.time * 4.5f) * 4f;
                transform.rotation = baseRot * Quaternion.Euler(0f, wobble, wobble * 0.5f);
                return;
            }

            swimTimer += Time.deltaTime;
            var climb = Mathf.Sin(Mathf.Clamp01(swimTimer / 3f) * Mathf.PI * 0.5f) * 0.35f;
            var dir = (baseRot * Vector3.forward + Vector3.up * climb).normalized;
            transform.position += dir * (swimSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 2.5f);
            if (swimTimer >= swimDuration)
                gameObject.SetActive(false);
        }
    }
}
