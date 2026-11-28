using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Townsfolk
{
    public class Townsperson : MonoBehaviour
    {
        public const string TalkingParameter = "Talking";

        static readonly int TalkingId = Animator.StringToHash(TalkingParameter);
        static readonly List<Townsperson> present = new List<Townsperson>();

        [SerializeField] private string speakerName = "Bu Sari";
        [SerializeField] private Animator animator;

        public static IReadOnlyList<Townsperson> Present => present;

        public string SpeakerName => speakerName;

        public bool IsTalking { get; private set; }

        public event Action<bool> TalkingChanged;

        void Awake()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }
        }

        void OnEnable()
        {
            Register();
            ApplyToAnimator();
        }

        public void Init(string speaker)
        {
            speakerName = speaker;
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }
            Register();
        }

        void Register()
        {
            if (!present.Contains(this))
            {
                present.Add(this);
            }
        }

        void OnDisable()
        {
            IsTalking = false;
            present.Remove(this);
        }

        public void Talk(bool talking)
        {
            if (IsTalking == talking)
            {
                return;
            }
            IsTalking = talking;
            ApplyToAnimator();
            TalkingChanged?.Invoke(talking);
        }

        [ContextMenu("Start talking")]
        void StartTalking() => Talk(true);

        [ContextMenu("Stop talking")]
        void StopTalking() => Talk(false);

        void ApplyToAnimator()
        {
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(TalkingId, IsTalking);
            }
        }

        public static Townsperson Find(string speaker)
        {
            if (string.IsNullOrWhiteSpace(speaker))
            {
                return null;
            }
            string wanted = speaker.Trim();
            foreach (var person in present)
            {
                if (person != null && string.Equals(person.speakerName, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return person;
                }
            }
            return null;
        }

        public static void TalkOnly(string speaker)
        {
            foreach (var person in present)
            {
                if (person != null)
                {
                    person.Talk(string.Equals(person.speakerName, speaker?.Trim(), StringComparison.OrdinalIgnoreCase));
                }
            }
        }

        public static void StopAll()
        {
            foreach (var person in present)
            {
                if (person != null)
                {
                    person.Talk(false);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearPresent() => present.Clear();
    }
}
