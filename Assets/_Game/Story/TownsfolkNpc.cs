using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Townsfolk;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Story
{
    public class TownsfolkNpc : MonoBehaviour
    {
        static TownsfolkNpc activePromptNpc;

        [SerializeField] private string speakerName = "Bu Sari";
        [SerializeField] private Texture2D portrait;
        [SerializeField] private StoryManager storyManager;
        [SerializeField] private BeachRating beachRating;
        [SerializeField] private DialogueBox dialogue;
        [SerializeField] private SwimController swim;
        [SerializeField] private float reach = 3.5f;
        [SerializeField] private float aimDegrees = 48f;

        InputAction interact;
        Transform eye;
        ShopPanel shopPanel;
        StationPanel stationPanel;
        readonly List<DialogueLine> runtimeLines = new List<DialogueLine>();

        public static bool HasActivePrompt => activePromptNpc != null;
        public static bool IsBlockingInteract => activePromptNpc != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => activePromptNpc = null;

        void Awake()
        {
            interact = new InputAction("TalkNpc", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonSouth");
        }

        void OnEnable()
        {
            interact.Enable();
        }

        void OnDisable()
        {
            interact.Disable();
            ClearIfActive();
        }

        void OnDestroy()
        {
            interact.Dispose();
            foreach (var l in runtimeLines)
                if (l) Destroy(l);
            runtimeLines.Clear();
        }

        void Start()
        {
            if (Camera.main) eye = Camera.main.transform;
            shopPanel = FindFirstObjectByType<ShopPanel>(FindObjectsInactive.Include);
            stationPanel = FindFirstObjectByType<StationPanel>(FindObjectsInactive.Include);
        }

        public void Configure(string npcName, Texture2D npcPortrait, StoryManager story, BeachRating rating, DialogueBox box, SwimController playerSwim)
        {
            speakerName = npcName;
            portrait = npcPortrait;
            storyManager = story;
            beachRating = rating;
            dialogue = box;
            swim = playerSwim;
        }

        void Update()
        {
            if (!eye && Camera.main) eye = Camera.main.transform;
            if (!eye ||
                Time.timeScale <= 0f ||
                CutsceneState.IsActive ||
                (swim && swim.IsLocked) ||
                (dialogue && dialogue.IsOpen) ||
                ModalUiCoordinator.HasOpenModal ||
                DialogueBox.WasJustClosed ||
                (shopPanel && shopPanel.JustClosed) ||
                (stationPanel && stationPanel.JustClosed))
            {
                ClearIfActive();
                return;
            }

            var targetPos = transform.position + Vector3.up * 1.15f;
            var toNpc = targetPos - eye.position;
            var dist = toNpc.magnitude;
            var inAim = dist <= reach && Vector3.Angle(eye.forward, toNpc) <= aimDegrees;

            if (!inAim)
            {
                ClearIfActive();
                return;
            }

            if (activePromptNpc == null || activePromptNpc == this ||
                Vector3.Distance(eye.position, activePromptNpc.transform.position + Vector3.up * 1.15f) > dist)
            {
                activePromptNpc = this;
                PromptCoordinator.Set(this, PromptCoordinator.PriorityNpc, BuildPrompt());
            }

            if (activePromptNpc == this && interact.WasPressedThisFrame() && PromptCoordinator.TryConsumeInteract(Time.frameCount))
                TriggerConversation();
        }

        void ClearIfActive()
        {
            if (activePromptNpc == this) activePromptNpc = null;
            PromptCoordinator.Clear(this);
        }

        string BuildPrompt()
        {
            var isMeetingTrigger = storyManager &&
                (storyManager.CurrentChapter == StoryChapter.TownMeetingReady || storyManager.EndingChoice == 2) &&
                (speakerName == "Pak Hadi" || speakerName == "Ivan");
            return isMeetingTrigger ? "[E] Start the Town Meeting" : $"[E] Talk to {speakerName}";
        }

        void TriggerConversation()
        {
            ClearIfActive();
            if (speakerName == "Ivan" && storyManager && !storyManager.RainNightDone && storyManager.IsLagoonHealed)
            {
                storyManager.TriggerChapter2IfReady();
                return;
            }
            if (storyManager &&
                (storyManager.CurrentChapter == StoryChapter.TownMeetingReady || storyManager.EndingChoice == 2) &&
                (speakerName == "Pak Hadi" || speakerName == "Ivan"))
            {
                storyManager.StartTownMeeting();
                return;
            }

            var text = PickDialogueLine();
            var line = ScriptableObject.CreateInstance<DialogueLine>();
            line.speaker = speakerName;
            line.portrait = portrait;
            line.text = text;
            runtimeLines.Add(line);

            Townsperson.TalkOnly(speakerName);
            if (dialogue)
                dialogue.Play(new[] { line }, () => Townsperson.StopAll());
            else
                Townsperson.StopAll();
        }

        string PickDialogueLine()
        {
            var rating = beachRating ? beachRating.Value : 0f;
            var chapter = storyManager ? storyManager.CurrentChapter : StoryChapter.Prologue;
            var turtleFreed = storyManager && storyManager.TurtleFreed;
            var ending = storyManager ? storyManager.EndingChoice : 0;

            if (speakerName == "Bu Sari")
            {
                if (ending == 1)
                    return "Reusable deposit cups are flying off the counter! Tourists love a clean bay and a guilt-free drink.";
                if (chapter == StoryChapter.Chapter2_WhereItComesFrom || chapter == StoryChapter.Chapter3_TheGhostNet)
                    return "Reusable cups cost more upfront than plastic... If the town's rating rises and the council helps out, maybe we can afford the switch.";
                if (rating >= 60f)
                    return "Look at the visitors coming back! Everyone sees how hard you've worked cleaning Pelangi Bay.";
                if (rating >= 30f)
                    return "Business is slowly warming up as the lagoon clears. Keep sorting instead of dumping at the barge!";
                return "Single-use cups are cheap for the shack, though I hate seeing my logo washed up on the reef.";
            }

            if (speakerName == "Pak Darto")
            {
                if (ending == 1)
                    return "Our boats now haul every torn net straight into the dock's drop-off bin. Fish are filling the lagoon again!";
                if (turtleFreed)
                    return "Ivan told me how you cut that sea turtle free at the drop-off. You have a true lifeguard's heart, trainee.";
                if (chapter >= StoryChapter.Chapter2_WhereItComesFrom)
                    return "Storms tear nets off our hulls out by the deep drop-off. Without a proper dock bin, nobody knows where to leave torn gear.";
                return "Catches have shrunk every month since the coral bleached. Heal the reefs and maybe our boats can thrive again.";
            }

            if (speakerName == "Pak Hadi")
            {
                if (ending == 1)
                    return "Pelangi Bay's comeback starts with the Pelangi Plan. The station stays open, and you've earned every citizen's trust!";
                if (rating >= 60f)
                    return $"Your Beach Rating is {Mathf.RoundToInt(rating)}/100 — the council trusts your leadership. Heal all three zones and we'll vote on the Pelangi Plan!";
                return $"The town council only funds bold plans for someone they trust (Beach Rating 60+, currently {Mathf.RoundToInt(rating)}/100). Sort trash and heal the reefs!";
            }

            if (ending == 1)
                return "The reefs are glowing, tourists are snorkeling, and the station is saved. Best trainee I ever mentored.";
            if (chapter >= StoryChapter.Chapter2_WhereItComesFrom && storyManager && storyManager.RainNightDone)
                return "After the storm drain flushed trash back in, Zone 1 needs another pass — then push out into Zone 2's Coral Garden!";
            return $"Check the Gear Shop for upgraded tanks, armor, and danger goggles. Keep your Beach Rating climbing ({Mathf.RoundToInt(rating)}/100)!";
        }
    }
}
