using UnityEngine;

namespace ReefRescue.Story
{
    [CreateAssetMenu(fileName = "SO_StoryTuning", menuName = "Reef Rescue/Story Tuning")]
    public class StoryTuning : ScriptableObject
    {
        [Header("Beach Rating")]
        [SerializeField] private float correctSortRating = 3f;
        [SerializeField] private float quickDumpRatingPerItem = -3f;
        [SerializeField] private float zoneHealedRating = 15f;
        [SerializeField] private float turtleFreedRating = 15f;
        [SerializeField] private float spilledRecoveredRating = 2f;
        [SerializeField] private float rainSetbackRating = -10f;

        [Header("Chapter 2 Rain Night")]
        [SerializeField] private float rainZone1HealthDrop = -0.25f;

        [Header("Chapter 3 Climax")]
        [SerializeField] private float ivanAirSeconds = 120f;

        [Header("Town Meeting & Pelangi Plan")]
        [SerializeField] private float pelangiPlanMinRating = 60f;
        [SerializeField] private int pelangiPlanCost = 150;

        [Header("Tutorial Warm-up")]
        [SerializeField] private float tutorialLookDegrees = 90f;
        [SerializeField] private float tutorialWalkMeters = 4f;
        [SerializeField] private float tutorialSprintSeconds = 1.5f;

        public float CorrectSortRating => correctSortRating;
        public float QuickDumpRatingPerItem => quickDumpRatingPerItem;
        public float ZoneHealedRating => zoneHealedRating;
        public float TurtleFreedRating => turtleFreedRating;
        public float SpilledRecoveredRating => spilledRecoveredRating;
        public float RainSetbackRating => rainSetbackRating;
        public float RainZone1HealthDrop => rainZone1HealthDrop;
        public float IvanAirSeconds => ivanAirSeconds;
        public float PelangiPlanMinRating => pelangiPlanMinRating;
        public int PelangiPlanCost => pelangiPlanCost;
        public float TutorialLookDegrees => tutorialLookDegrees;
        public float TutorialWalkMeters => tutorialWalkMeters;
        public float TutorialSprintSeconds => tutorialSprintSeconds;
    }
}
