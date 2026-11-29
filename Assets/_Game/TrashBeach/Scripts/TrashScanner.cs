using System;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public static class TrashScanner
    {
        public static bool Owned { get; private set; }

        public static event Action Changed;

        public static void SetOwned(bool owned)
        {
            if (Owned == owned) return;
            Owned = owned;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Owned = false;
            Changed = null;
        }
    }
}
