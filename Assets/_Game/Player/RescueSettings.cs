using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Story;
using UnityEngine;

namespace ReefRescue.Player
{
    [CreateAssetMenu(fileName = "SO_Rescue", menuName = "Reef Rescue/Rescue Settings")]
    public class RescueSettings : ScriptableObject
    {
        [Min(0)] public int oxygenFee = 50;
        [Min(0)] public int healthFee = 80;
        [Range(0f, 1f)] public float maxFeeShare = 0.5f;
        [Min(0f)] public float fadeSeconds = 0.6f;
        [Min(0f)] public float towSeconds = 7.5f;
        public DialogueLine[] firstRescueLines;
        public DialogueLine[] oxygenLines;
        public DialogueLine[] healthLines;
        public DialogueLine[] climaxLines;

        public int FeeFor(BlackoutCause cause) => cause == BlackoutCause.Health ? healthFee : oxygenFee;

        public int FeeFor(BlackoutCause cause, int balance) => CappedFee(FeeFor(cause), balance, maxFeeShare);

        public static int CappedFee(int fee, int balance, float maxShare) => Mathf.Max(0, Mathf.Min(fee, Mathf.FloorToInt(Mathf.Max(0, balance) * maxShare)));

        public IReadOnlyList<DialogueLine> LinesFor(BlackoutCause cause, bool firstRescue, bool mentorTrapped = false)
        {
            if (mentorTrapped && climaxLines != null && climaxLines.Length > 0) return climaxLines;
            if (firstRescue && firstRescueLines != null && firstRescueLines.Length > 0) return firstRescueLines;
            return cause == BlackoutCause.Health ? healthLines : oxygenLines;
        }
    }
}
