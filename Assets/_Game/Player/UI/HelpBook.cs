using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(UIDocument))]
    public class HelpBook : MonoBehaviour
    {
        [SerializeField] private HelpBookContent content;
        [SerializeField] private UIDocument hudDocument;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private long closeAnimationMs = 350;

        VisualElement screen;
        VisualElement tabs;
        ScrollView list;
        ScrollView pageScroll;
        VisualElement page;
        Label pageEyebrow;
        Label pageTitle;
        Label pageText;
        Label pageKeys;
        Label pageCount;
        Button hudButton;
        readonly List<Button> tabButtons = new List<Button>();
        readonly List<Button> entryButtons = new List<Button>();
        InputAction toggleKey;
        InputAction closeKey;
        InputAction upKey;
        InputAction downKey;
        InputAction leftKey;
        InputAction rightKey;
        SwimController swim;
        int category;
        int entry;

        public bool IsOpen { get; private set; }

        void Awake()
        {
            toggleKey = Key("Help", "<Keyboard>/i", "<Keyboard>/f1", "<Gamepad>/select");
            closeKey = Key("Close", "<Keyboard>/backspace", "<Gamepad>/buttonEast");
            upKey = Key("Up", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/dpad/up");
            downKey = Key("Down", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/dpad/down");
            leftKey = Key("Left", "<Keyboard>/a", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
            rightKey = Key("Right", "<Keyboard>/d", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
            toggleKey.performed += _ => Toggle();
            closeKey.performed += _ => Close();
            upKey.performed += _ => SelectEntry(entry - 1);
            downKey.performed += _ => SelectEntry(entry + 1);
            leftKey.performed += _ => SelectCategory(category - 1);
            rightKey.performed += _ => SelectCategory(category + 1);
        }

        void Start() => swim = FindFirstObjectByType<SwimController>(FindObjectsInactive.Include);

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            screen = root.Q("help-screen");
            tabs = root.Q("help-tabs");
            list = root.Q<ScrollView>("help-list");
            pageScroll = root.Q<ScrollView>("help-page-scroll");
            page = root.Q("help-page");
            pageEyebrow = root.Q<Label>("help-page-eyebrow");
            pageTitle = root.Q<Label>("help-page-title");
            pageText = root.Q<Label>("help-page-text");
            pageKeys = root.Q<Label>("help-page-keys");
            pageCount = root.Q<Label>("help-page-count");
            var close = root.Q<Button>("help-close");
            if (close != null) close.clicked += Close;
            hudButton = hudDocument ? hudDocument.rootVisualElement.Q<Button>("help-btn") : null;
            if (hudButton != null) hudButton.clicked += Toggle;
            BuildTabs();
            toggleKey.Enable();
        }

        void OnDisable()
        {
            if (hudButton != null) hudButton.clicked -= Toggle;
            toggleKey.Disable();
            if (IsOpen) Close();
        }

        void OnDestroy()
        {
            foreach (var key in new[] { toggleKey, closeKey, upKey, downKey, leftKey, rightKey }) key.Dispose();
        }

        static InputAction Key(string name, params string[] paths)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in paths) action.AddBinding(path);
            return action;
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (IsOpen || screen == null || !content || content.Categories.Count == 0) return;
            if (CutsceneState.IsActive || ModalUiCoordinator.HasOpenModal || (swim && swim.IsLocked)) return;
            IsOpen = true;
            CutsceneState.Enter(this);
            ModalUiCoordinator.Register(this, Close);
            if (swim) swim.SetLocked(this, true);
            SelectCategory(category, false);
            screen.RemoveFromClassList("hidden");
            screen.schedule.Execute(() => screen.EnableInClassList("open", IsOpen)).StartingIn(16);
            foreach (var key in new[] { closeKey, upKey, downKey, leftKey, rightKey }) key.Enable();
            Play(UiSounds.HelpOpen);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            CutsceneState.Exit(this);
            ModalUiCoordinator.Unregister(this);
            if (swim) swim.SetLocked(this, false);
            screen.RemoveFromClassList("open");
            screen.schedule.Execute(() =>
            {
                if (!IsOpen) screen.AddToClassList("hidden");
            }).StartingIn(closeAnimationMs);
            foreach (var key in new[] { closeKey, upKey, downKey, leftKey, rightKey }) key.Disable();
            Play(UiSounds.Close);
        }

        void BuildTabs()
        {
            if (tabs == null || !content) return;
            tabs.Clear();
            tabButtons.Clear();
            for (var i = 0; i < content.Categories.Count; i++)
            {
                var index = i;
                var tab = new Button(() => SelectCategory(index)) { text = content.Categories[i].name };
                tab.AddToClassList("help-tab");
                tabs.Add(tab);
                tabButtons.Add(tab);
            }
        }

        void SelectCategory(int index, bool sound = true)
        {
            if (!content || content.Categories.Count == 0) return;
            var next = HelpBookContent.Wrap(index, content.Categories.Count);
            var changed = next != category;
            category = next;
            for (var i = 0; i < tabButtons.Count; i++) tabButtons[i].EnableInClassList("active", i == category);
            BuildEntries();
            SelectEntry(changed ? 0 : entry, false);
            if (sound && changed) Play(UiSounds.Select);
        }

        void BuildEntries()
        {
            if (list == null) return;
            list.Clear();
            entryButtons.Clear();
            var entries = content.Categories[category].entries;
            for (var i = 0; i < entries.Length; i++)
            {
                var index = i;
                var button = new Button(() => SelectEntry(index)) { text = entries[i].title };
                button.AddToClassList("help-entry");
                list.Add(button);
                entryButtons.Add(button);
            }
        }

        void SelectEntry(int index, bool sound = true)
        {
            var current = content.Categories[category];
            var entries = current.entries;
            if (entries.Length == 0) return;
            var next = HelpBookContent.Wrap(index, entries.Length);
            var changed = next != entry;
            entry = next;
            for (var i = 0; i < entryButtons.Count; i++) entryButtons[i].EnableInClassList("active", i == entry);
            if (entry < entryButtons.Count) list?.ScrollTo(entryButtons[entry]);
            var shown = entries[entry];
            if (pageEyebrow != null) pageEyebrow.text = current.name.ToUpperInvariant();
            if (pageTitle != null) pageTitle.text = shown.title;
            if (pageText != null) pageText.text = shown.body;
            if (pageKeys != null)
            {
                pageKeys.text = shown.keys;
                pageKeys.EnableInClassList("hidden", string.IsNullOrEmpty(shown.keys));
            }
            if (pageCount != null) pageCount.text = $"{entry + 1} / {entries.Length}";
            if (pageScroll != null) pageScroll.scrollOffset = Vector2.zero;
            if (page != null)
            {
                page.RemoveFromClassList("page-in");
                page.schedule.Execute(() => page.AddToClassList("page-in")).StartingIn(20);
            }
            if (sound && changed) Play(UiSounds.Select);
        }

        void Play(AudioClip clip)
        {
            if (sfx && clip) sfx.PlayOneShot(clip, GameAudioSettings.ScaleSfx(1f));
        }
    }
}
