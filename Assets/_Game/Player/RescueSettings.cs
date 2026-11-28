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
        [Min(0f)] public float fadeSeconds = 0.6f;
        [Min(0f)] public float towSeconds = 4.5f;
        public DialogueLine[] firstRescueLines;
        public DialogueLine[] oxygenLines;
        public DialogueLine[] healthLines;

        public int FeeFor(BlackoutCause cause) => cause == BlackoutCause.Health ? healthFee : oxygenFee;

        public IReadOnlyList<DialogueLine> LinesFor(BlackoutCause cause, bool firstRescue)
        {
            if (firstRescue && firstRescueLines != null && firstRescueLines.Length > 0) return firstRescueLines;
            return cause == BlackoutCause.Health ? healthLines : oxygenLines;
        }
    }
}
