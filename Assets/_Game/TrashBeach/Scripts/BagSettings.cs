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

        public int StartCapacity => startCapacity;
        public float PickupReach => pickupReach;
        public float PickupAimDegrees => pickupAimDegrees;
        public string PickupPrompt(string trashName) => string.Format(pickupPrompt, trashName);
        public string BagFullPrompt => bagFullPrompt;
    }
}
