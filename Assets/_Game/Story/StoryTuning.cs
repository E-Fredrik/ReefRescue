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

        [Header("New Game")]
        [SerializeField] private Vector3 newGameSpawn = new Vector3(0f, 1.2f, -20f);
        [SerializeField] private float newGameSpawnPitch = -4f;

        [Header("Chapter 2 Rain Night")]
        [SerializeField] private float rainZone1HealthDrop = -0.25f;
        [SerializeField] private float rainDrainFlow = 2.8f;
        [SerializeField] private float rainCardSeconds = 2.4f;
        [SerializeField] private float morningCardSeconds = 1.8f;

        [Header("Chapter 3 Climax")]
        [SerializeField] private float ivanAirSeconds = 120f;
        [SerializeField] private float radioWakeCardSeconds = 2.4f;
        [SerializeField] private float backupAirCardSeconds = 2.4f;
        [SerializeField] private float fadeSeconds = 0.45f;

        [Header("Town Meeting & Pelangi Plan")]
        [SerializeField] private float pelangiPlanMinRating = 60f;
        [SerializeField] private int pelangiPlanCost = 150;
        [SerializeField, Range(0f, 1f)] private float pelangiPlanBalanceShare = 0.6f;
        [SerializeField] private float seasonLaterCardSeconds = 2.6f;

        [Header("Cutscene Shots")]
        [SerializeField] private CutsceneShot[] openingTourShots;
        [SerializeField] private float openingEndBlendSeconds = 0.65f;
        [SerializeField] private CutsceneShot[] zone2PreviewShots;
        [SerializeField] private float zone2PreviewEndBlendSeconds = 0.55f;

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
        public Vector3 NewGameSpawn => newGameSpawn;
        public float NewGameSpawnPitch => newGameSpawnPitch;
        public float RainZone1HealthDrop => rainZone1HealthDrop;
        public float RainDrainFlow => rainDrainFlow;
        public float RainCardSeconds => rainCardSeconds;
        public float MorningCardSeconds => morningCardSeconds;
        public float IvanAirSeconds => ivanAirSeconds;
        public float RadioWakeCardSeconds => radioWakeCardSeconds;
        public float BackupAirCardSeconds => backupAirCardSeconds;
        public float FadeSeconds => fadeSeconds;
        public float PelangiPlanMinRating => pelangiPlanMinRating;
        public float SeasonLaterCardSeconds => seasonLaterCardSeconds;
        public CutsceneShot[] OpeningTourShots => openingTourShots;
        public float OpeningEndBlendSeconds => openingEndBlendSeconds;
        public CutsceneShot[] Zone2PreviewShots => zone2PreviewShots;
        public float Zone2PreviewEndBlendSeconds => zone2PreviewEndBlendSeconds;
        public float TutorialLookDegrees => tutorialLookDegrees;
        public float TutorialWalkMeters => tutorialWalkMeters;
        public float TutorialSprintSeconds => tutorialSprintSeconds;

        public int PelangiPlanCostFor(int balance) => PlanCost(pelangiPlanCost, pelangiPlanBalanceShare, balance);

        public static int PlanCost(int minimumCost, float balanceShare, int balance) =>
            Mathf.Max(minimumCost, Mathf.RoundToInt(Mathf.Clamp01(balanceShare) * Mathf.Max(0, balance)));
    }
}
