using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Core
{
    public static class PromptCoordinator
    {
        public const int PriorityBoundary = 10;
        public const int PriorityChair = 20;
        public const int PrioritySpeedboat = 25;
        public const int PriorityStation = 30;
        public const int PriorityTrash = 40;
        public const int PriorityCoral = 45;
        public const int PriorityNet = 50;
        public const int PriorityNpc = 55;
        public const int PriorityOccupied = 80;

        struct Entry
        {
            public object owner;
            public int priority;
            public string text;
        }

        static readonly List<Entry> Entries = new List<Entry>();
        static string currentPublished = string.Empty;
        static int lastInteractFrame = -1;

        public static string CurrentPrompt => currentPublished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearAll()
        {
            Entries.Clear();
            currentPublished = string.Empty;
            lastInteractFrame = -1;
        }

        public static void Set(object owner, int priority, string text)
        {
            if (owner == null) return;
            if (string.IsNullOrEmpty(text))
            {
                Clear(owner);
                return;
            }

            PruneDeadOwners();
            var updated = false;
            for (var i = 0; i < Entries.Count; i++)
            {
                if (!ReferenceEquals(Entries[i].owner, owner)) continue;
                Entries[i] = new Entry { owner = owner, priority = priority, text = text };
                updated = true;
                break;
            }
            if (!updated)
                Entries.Add(new Entry { owner = owner, priority = priority, text = text });

            PublishBest();
        }

        public static void Clear(object owner)
        {
            if (owner == null) return;
            var changed = false;
            for (var i = Entries.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(Entries[i].owner, owner))
                {
                    Entries.RemoveAt(i);
                    changed = true;
                }
            }
            changed |= PruneDeadOwners();
            if (changed) PublishBest();
        }

        public static bool TryConsumeInteract(int frame)
        {
            if (lastInteractFrame == frame) return false;
            lastInteractFrame = frame;
            return true;
        }

        public static bool IsInteractConsumed(int frame) => lastInteractFrame == frame;

        static bool PruneDeadOwners()
        {
            var removed = false;
            for (var i = Entries.Count - 1; i >= 0; i--)
            {
                if (Entries[i].owner is Object uo && !uo)
                {
                    Entries.RemoveAt(i);
                    removed = true;
                }
            }
            return removed;
        }

        static void PublishBest()
        {
            var bestPriority = int.MinValue;
            var bestText = string.Empty;
            for (var i = 0; i < Entries.Count; i++)
            {
                var e = Entries[i];
                if (string.IsNullOrEmpty(e.text)) continue;
                if (e.priority >= bestPriority)
                {
                    bestPriority = e.priority;
                    bestText = e.text;
                }
            }

            if (bestText == currentPublished) return;
            currentPublished = bestText;
            GameEvents.RaisePromptChanged(currentPublished);
        }
    }
}
