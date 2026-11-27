using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [CreateAssetMenu(menuName = "Reef Rescue/Spill Settings")]
    public class SpillSettings : ScriptableObject
    {
        [SerializeField] private float scatterRadius = 1.2f;
        [SerializeField] private float maxDropDistance = 40f;
        [SerializeField] private float groundOffset = 0.05f;
        [SerializeField] private float toastSeconds = 2.5f;
        [SerializeField] private string recoveredTitle = "Spilled trash recovered";
        [SerializeField] private string recoveredDetail = "One item returned to your bag.";
        [SerializeField] private string allRecoveredDetail = "You found everything you dropped.";
        [SerializeField] private TrashItem[] prefabs;

        public float ScatterRadius => scatterRadius;
        public float MaxDropDistance => maxDropDistance;
        public float GroundOffset => groundOffset;
        public float ToastSeconds => toastSeconds;
        public string RecoveredTitle => recoveredTitle;
        public string RecoveredDetail => recoveredDetail;
        public string AllRecoveredDetail => allRecoveredDetail;

        public TrashItem PrefabFor(TrashType type)
        {
            if (!type) return null;
            foreach (var prefab in prefabs)
                if (prefab && prefab.Type == type) return prefab;
            return null;
        }

        public static Vector3 ScatterOffset(int index, int count, float radius)
        {
            if (count <= 1) return Vector3.zero;
            var angle = index * Mathf.PI * 2f / count;
            var ring = radius * (0.5f + 0.5f * (index % 2));
            return new Vector3(Mathf.Cos(angle) * ring, 0f, Mathf.Sin(angle) * ring);
        }
    }
}
