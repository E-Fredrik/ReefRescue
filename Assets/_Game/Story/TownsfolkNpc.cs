using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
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
            interact.AddBinding("<Gamepad>/buttonNorth");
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

        string BuildPrompt() => IsMeetingHost ? "[E] Start the Town Meeting" : $"[E] Talk to {speakerName}";

        void TriggerConversation()
        {
            ClearIfActive();
            if (!storyManager || !dialogue) return;
            if (speakerName == "Ivan" && !storyManager.RainNightDone && storyManager.IsLagoonHealed)
            {
                storyManager.TriggerChapter2IfReady();
                return;
            }
            if (IsMeetingHost)
            {
                storyManager.StartTownMeeting();
                return;
            }
            if (storyManager.TryPlayChapterScene(speakerName)) return;

            var text = PickDialogueLine();
            if (string.IsNullOrEmpty(text)) return;
            text = text.Replace("{zone}", storyManager.ZoneToHealName);
            var line = ScriptableObject.CreateInstance<DialogueLine>();
            line.speaker = speakerName;
            line.portrait = portrait;
            line.text = text;
            runtimeLines.Add(line);
            dialogue.Play(new[] { line });
        }

        bool IsMeetingHost =>
            storyManager &&
            (storyManager.CurrentChapter == StoryChapter.TownMeetingReady || storyManager.EndingChoice == 2) &&
            (speakerName == "Pak Hadi" || speakerName == "Ivan");

        string PickDialogueLine() => TownsfolkLine.Pick(
            storyManager.Script ? storyManager.Script.TownsfolkLines : null,
            speakerName,
            storyManager.CurrentChapter,
            beachRating ? beachRating.Value : 0f,
            storyManager.EndingChoice,
            storyManager.TurtleFreed,
            storyManager.IvanTrapped);
    }
}
