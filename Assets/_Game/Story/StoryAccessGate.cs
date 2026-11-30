using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using UnityEngine;

namespace ReefRescue.Story
{
    public class StoryAccessGate : MonoBehaviour
    {
        public enum Gate { None, Shop, Lagoon, Talk, Storm, Garden }

        [SerializeField] private SwimController swim;
        [SerializeField] private TutorialGuide tutorial;
        [SerializeField] private StoryManager storyManager;
        [SerializeField] private ZoneHealth lagoonZone;
        [SerializeField] private ZoneHealth gardenZone;
        [SerializeField] private float shoreLimitZ = 1.6f;
        [SerializeField] private float lagoonLimitZ = 86f;
        [SerializeField] private float gardenLimitZ = 176f;
        [SerializeField] private float softMargin = 3f;
        [SerializeField] private float pushStrength = 8f;
        [SerializeField] private string shopFirstPrompt = "Visit the shop before your next dive";
        [SerializeField] private string lagoonFirstPrompt = "The water ahead is too murky. Heal the lagoon first";
        [SerializeField] private string gardenFirstPrompt = "The drop-off is too dangerous for now. Heal the coral garden first";
        [SerializeField] private string talkFirstPrompt = "Talk to Bu Sari and Pak Darto in town before you swim further out";
        [SerializeField] private string stormFirstPrompt = "Clear the storm trash from the lagoon before you swim further out";

        CharacterController body;
        bool prompting;

        void Awake()
        {
            if (swim) body = swim.GetComponent<CharacterController>();
        }

        void OnDisable() => ClearPrompt();

        public static Gate ActiveGate(TutorialStage stage, bool gardenOpen, bool dropOffOpen, bool talksPending, bool stormPending = false)
        {
            if (stage == TutorialStage.CheckShop) return Gate.Shop;
            if (!gardenOpen) return talksPending ? Gate.Talk : stormPending ? Gate.Storm : Gate.Lagoon;
            return dropOffOpen ? Gate.None : Gate.Garden;
        }

        public static float PushBack(float z, float limit, float margin)
        {
            if (z <= limit - margin) return 0f;
            return -Mathf.Clamp01((z - (limit - margin)) / Mathf.Max(0.01f, margin));
        }

        float LimitFor(Gate gate) => gate switch
        {
            Gate.Shop => shoreLimitZ,
            Gate.Lagoon => lagoonLimitZ,
            Gate.Talk => lagoonLimitZ,
            Gate.Storm => lagoonLimitZ,
            Gate.Garden => gardenLimitZ,
            _ => float.PositiveInfinity
        };

        string PromptFor(Gate gate) => gate switch
        {
            Gate.Shop => shopFirstPrompt,
            Gate.Lagoon => lagoonFirstPrompt,
            Gate.Talk => talkFirstPrompt,
            Gate.Storm => stormFirstPrompt,
            _ => gardenFirstPrompt
        };

        bool GardenOpen => storyManager ? storyManager.IsZoneOpen(ZoneId.CoralGarden) : lagoonZone && lagoonZone.Value >= 0.999f;

        bool DropOffOpen => storyManager ? storyManager.IsZoneOpen(ZoneId.DropOff) : gardenZone && gardenZone.Value >= 0.999f;

        void LateUpdate()
        {
            if (!body || !body.enabled || swim.IsLocked || CutsceneState.IsActive)
            {
                ClearPrompt();
                return;
            }
            var gate = ActiveGate(tutorial ? tutorial.Stage : TutorialStage.Completed, GardenOpen, DropOffOpen, storyManager && storyManager.TownTalksPending, storyManager && storyManager.StormCleanupPending);
            var limit = LimitFor(gate);
            var push = PushBack(swim.transform.position.z, limit, softMargin);
            if (push >= 0f)
            {
                ClearPrompt();
                return;
            }
            body.Move(new Vector3(0f, 0f, push * pushStrength * Time.deltaTime));
            var over = swim.transform.position.z - limit;
            if (over > 0f) body.Move(new Vector3(0f, 0f, -over));
            PromptCoordinator.Set(this, PromptCoordinator.PriorityBoundary, PromptFor(gate));
            prompting = true;
        }

        void ClearPrompt()
        {
            if (!prompting) return;
            prompting = false;
            PromptCoordinator.Clear(this);
        }
    }
}
