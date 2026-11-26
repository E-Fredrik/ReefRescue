using UnityEngine;

namespace ReefRescue.Reef
{
    [CreateAssetMenu(menuName = "Reef Rescue/Zone Settings")]
    public class ZoneSettings : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float trashGain = 0.03f;
        [SerializeField, Range(0f, 1f)] private float plantGain = 0.08f;
        [SerializeField, Range(0f, 1f)] private float colourBeforeHealed = 0.5f;
        [SerializeField] private float plantReach = 3f;
        [SerializeField, Range(0f, 90f)] private float plantAimDegrees = 35f;
        [SerializeField] private float growSeconds = 1.2f;
        [SerializeField] private string plantPrompt = "[E] Plant coral";

        public float TrashGain => trashGain;
        public float PlantGain => plantGain;
        public float ColourBeforeHealed => colourBeforeHealed;
        public float PlantReach => plantReach;
        public float PlantAimDegrees => plantAimDegrees;
        public float GrowSeconds => growSeconds;
        public string PlantPrompt => plantPrompt;
    }
}
