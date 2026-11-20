using System;
using UnityEngine;

namespace ReefRescue.Core
{
    public static class GameEvents
    {
        public static event Action<ZoneId> TrashRemoved;
        public static event Action<ZoneId, float> ZoneHealthChanged;
        public static event Action<ZoneId> ZoneHealed;
        public static event Action AllZonesHealed;
        public static event Action<Vector3, BlackoutCause> PlayerBlackedOut;
        public static event Action PlayerRescued;

        public static void RaiseTrashRemoved(ZoneId zone) => TrashRemoved?.Invoke(zone);

        public static void RaiseZoneHealthChanged(ZoneId zone, float health) => ZoneHealthChanged?.Invoke(zone, Mathf.Clamp01(health));

        public static void RaiseZoneHealed(ZoneId zone) => ZoneHealed?.Invoke(zone);

        public static void RaiseAllZonesHealed() => AllZonesHealed?.Invoke();

        public static void RaisePlayerBlackedOut(Vector3 position, BlackoutCause cause) => PlayerBlackedOut?.Invoke(position, cause);

        public static void RaisePlayerRescued() => PlayerRescued?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearListeners()
        {
            TrashRemoved = null;
            ZoneHealthChanged = null;
            ZoneHealed = null;
            AllZonesHealed = null;
            PlayerBlackedOut = null;
            PlayerRescued = null;
        }
    }
}
