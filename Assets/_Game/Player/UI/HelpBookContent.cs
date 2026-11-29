using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.Player
{
    [CreateAssetMenu(menuName = "Reef Rescue/Help Book Content")]
    public class HelpBookContent : ScriptableObject
    {
        [SerializeField] private HelpBookCategory[] categories = Array.Empty<HelpBookCategory>();

        public IReadOnlyList<HelpBookCategory> Categories => categories;

        public void SetCategories(HelpBookCategory[] value) => categories = value ?? Array.Empty<HelpBookCategory>();

        public static int Wrap(int index, int count) => count <= 0 ? 0 : ((index % count) + count) % count;
    }
}
