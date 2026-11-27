using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class Bag
    {
        readonly List<TrashType> items = new List<TrashType>();

        public Bag(int capacity) => SetCapacity(capacity);

        public int Capacity { get; private set; }
        public int Count => items.Count;
        public bool IsFull => items.Count >= Capacity;
        public IReadOnlyList<TrashType> Items => items;

        public void SetCapacity(int capacity) => Capacity = Mathf.Max(1, capacity);

        public bool TryAdd(TrashType type)
        {
            if (type == null || IsFull) return false;
            items.Add(type);
            return true;
        }

        public bool Remove(TrashType type) => items.Remove(type);

        public List<TrashType> TakeAll()
        {
            var taken = new List<TrashType>(items);
            items.Clear();
            return taken;
        }
    }
}
