using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [CreateAssetMenu(menuName = "Reef Rescue/Bag Settings")]
    public class BagSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int startCapacity = 6;
        [SerializeField] private float pickupReach = 2.5f;
        [SerializeField, Range(0f, 90f)] private float pickupAimDegrees = 30f;
        [SerializeField] private string pickupPrompt = "[E] Pick up {0}";
        [SerializeField] private string bagFullPrompt = "Bag full. Take it to the beach bins.";
        [SerializeField] private string collectedTitle = "{0} collected";
        [SerializeField] private string collectedDetail = "{0} · Added to your bag";
        [SerializeField] private string bagFullTitle = "Bag full";
        [SerializeField] private string bagFullDetail = "Sort your haul at the beach to make room.";
        [SerializeField] private Texture2D bagIcon;
        [SerializeField] private float cardSeconds = 2.2f;

        public int StartCapacity => startCapacity;
        public float PickupReach => pickupReach;
        public float PickupAimDegrees => pickupAimDegrees;
        public string PickupPrompt(string trashName) => string.Format(pickupPrompt, trashName);
        public string BagFullPrompt => bagFullPrompt;
        public string CollectedTitle(string trashName) => string.Format(collectedTitle, trashName);
        public string CollectedDetail(string rarityName) => string.Format(collectedDetail, rarityName);
        public string BagFullTitle => bagFullTitle;
        public string BagFullDetail => bagFullDetail;
        public Texture2D BagIcon => bagIcon;
        public float CardSeconds => cardSeconds;
    }
}
