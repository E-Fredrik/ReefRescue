using System.Collections.Generic;

namespace ReefRescue.Core
{
    public static class CutsceneState
    {
        static readonly HashSet<object> active = new HashSet<object>();

        public static bool IsActive => active.Count > 0;

        static readonly HashSet<object> hudHiders = new HashSet<object>();

        public static bool IsHudHidden => hudHiders.Count > 0;

        public static void SetHudHidden(object source, bool hidden)
        {
            if (source == null) return;
            if (hidden) hudHiders.Add(source);
            else hudHiders.Remove(source);
        }

        public static void Enter(object source)
        {
            if (source != null) active.Add(source);
        }

        public static void Exit(object source)
        {
            if (source != null) active.Remove(source);
        }

        public static void Clear()
        {
            active.Clear();
            hudHiders.Clear();
        }
    }
}
