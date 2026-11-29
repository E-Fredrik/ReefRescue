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
        [SerializeField] private float bodyRadius = 0.6f;
        [SerializeField] private float lookAhead = 3f;
        [SerializeField] private float escapeClimb = 0.35f;
        [SerializeField] private int escapeHeadings = 8;
        [SerializeField] private LayerMask obstacles = Physics.DefaultRaycastLayers;

        Vector3 basePos;
        Quaternion baseRot;
        float swimTimer;
        Vector3 escapeHeading;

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
            escapeHeading = PickEscapeHeading();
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

        Vector3 PickEscapeHeading()
        {
            var forward = Vector3.ProjectOnPlane(baseRot * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            var best = forward;
            var bestClear = -1f;
            var count = Mathf.Max(1, escapeHeadings);
            for (var i = 0; i < count; i++)
            {
                var heading = Quaternion.Euler(0f, i * 360f / count, 0f) * forward;
                var clear = ClearDistance((heading + Vector3.up * escapeClimb).normalized);
                if (clear <= bestClear + 0.01f) continue;
                best = heading;
                bestClear = clear;
            }
            return best;
        }

        float ClearDistance(Vector3 direction)
        {
            var reach = Mathf.Max(lookAhead, swimSpeed * swimDuration);
            return Physics.SphereCast(transform.position, bodyRadius, direction, out var hit, reach, obstacles, QueryTriggerInteraction.Ignore)
                ? hit.distance
                : reach;
        }

        public static Vector3 SteerClear(Vector3 direction, float clearDistance, float lookAhead)
        {
            if (clearDistance >= lookAhead || lookAhead <= 0f) return direction;
            var blocked = 1f - Mathf.Clamp01(clearDistance / lookAhead);
            return Vector3.Slerp(direction, Vector3.up, blocked).normalized;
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
            var climb = Mathf.Sin(Mathf.Clamp01(swimTimer / 3f) * Mathf.PI * 0.5f) * escapeClimb;
            var dir = (escapeHeading + Vector3.up * climb).normalized;
            dir = SteerClear(dir, ClearDistance(dir), lookAhead);
            transform.position += dir * (swimSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 2.5f);
            if (swimTimer >= swimDuration)
                gameObject.SetActive(false);
        }
    }
}
