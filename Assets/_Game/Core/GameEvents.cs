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
        public static event Action<BinType, bool> TrashSorted;
        public static event Action<int> TrashDumped;
        public static event Action TurtleFreed;
        public static event Action<int> ChapterStarted;
        public static event Action<float> BeachRatingChanged;
        public static event Action<int> MoneyChanged;
        public static event Action<int, int> BagChanged;
        public static event Action<string> PromptChanged;
        public static event Action<string> ObjectiveChanged;

        public const float MaxBeachRating = 100f;

        public static void RaiseTrashRemoved(ZoneId zone) => TrashRemoved?.Invoke(zone);

        public static void RaiseZoneHealthChanged(ZoneId zone, float health) => ZoneHealthChanged?.Invoke(zone, Mathf.Clamp01(health));

        public static void RaiseZoneHealed(ZoneId zone) => ZoneHealed?.Invoke(zone);

        public static void RaiseAllZonesHealed() => AllZonesHealed?.Invoke();

        public static void RaisePlayerBlackedOut(Vector3 position, BlackoutCause cause) => PlayerBlackedOut?.Invoke(position, cause);

        public static void RaisePlayerRescued() => PlayerRescued?.Invoke();

        public static void RaiseTrashSorted(BinType bin, bool correct) => TrashSorted?.Invoke(bin, correct);

        public static void RaiseTrashDumped(int count) => TrashDumped?.Invoke(Mathf.Max(0, count));

        public static void RaiseTurtleFreed() => TurtleFreed?.Invoke();

        public static void RaiseChapterStarted(int chapter) => ChapterStarted?.Invoke(chapter);

        public static void RaiseBeachRatingChanged(float rating) => BeachRatingChanged?.Invoke(Mathf.Clamp(rating, 0f, MaxBeachRating));

        public static void RaiseMoneyChanged(int money) => MoneyChanged?.Invoke(Mathf.Max(0, money));

        public static void RaiseBagChanged(int count, int capacity) => BagChanged?.Invoke(Mathf.Max(0, count), Mathf.Max(0, capacity));

        public static void RaisePromptChanged(string prompt) => PromptChanged?.Invoke(prompt ?? string.Empty);

        public static void RaiseObjectiveChanged(string objective) => ObjectiveChanged?.Invoke(objective ?? string.Empty);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearListeners()
        {
            TrashRemoved = null;
            ZoneHealthChanged = null;
            ZoneHealed = null;
            AllZonesHealed = null;
            PlayerBlackedOut = null;
            PlayerRescued = null;
            TrashSorted = null;
            TrashDumped = null;
            TurtleFreed = null;
            ChapterStarted = null;
            BeachRatingChanged = null;
            MoneyChanged = null;
            BagChanged = null;
            PromptChanged = null;
            ObjectiveChanged = null;
            CutsceneState.Clear();
        }
    }
}
