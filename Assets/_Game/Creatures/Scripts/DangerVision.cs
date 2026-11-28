using System;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public static class DangerVision
    {
        public static bool IsOn { get; private set; }

        public static event Action<bool> Changed;

        public static void Set(bool on)
        {
            if (IsOn == on)
            {
                return;
            }
            IsOn = on;
            Changed?.Invoke(on);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            IsOn = false;
            Changed = null;
        }
    }
}
