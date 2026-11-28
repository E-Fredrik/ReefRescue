using System;
using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(UIDocument))]
    public class GameMenus : MonoBehaviour
    {
        [SerializeField] SwimController swim;
        [SerializeField] AudioSource sfx;
        [SerializeField] bool showMainMenuOnStart = true;
        [SerializeField] UIDocument[] hiddenWhileMenuOpen;
        [SerializeField] ReefRescue.TrashBeach.TrashLog trashLog;
        [SerializeField] ReefRescue.TrashBeach.TrashLogPanel trashLogPanel;
        [SerializeField] long closeAnimationMs = 450;
        [SerializeField] float hoverVolume = 0.35f;
        [SerializeField] float gameUiFadeSeconds = 0.3f;

        public bool IsFrozen { get; private set; }
        public bool IsMenuOpen => openMenu != null;
        public bool IsMainMenuOpen => openMenu != null && openMenu == mainMenu;
        public bool IsTransitioning { get; private set; }
        public bool HasStarted { get; private set; }
        public bool CanSkipTutorial { get; set; }

        public event Action Started;
        public event Action SkipTutorialRequested;

        VisualElement mainMenu;
        VisualElement pauseMenu;
        VisualElement openMenu;
        VisualElement saveDrawer;
        ScrollView saveList;
        Label saveEmpty;
        Label saveNote;
        Label playSub;
        Button newFileBtn;
        string pendingDeleteId;
        Label continueSub;
        Label saveStatus;
        Label audioLabel;
        Label pauseIndexSub;
        Button continueBtn;
        Button skipTutorialBtn;
        InputAction pause;

        void Awake()
        {
            pause = new InputAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");
        }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            mainMenu = root.Q("main-menu");
            pauseMenu = root.Q("pause-menu");
            saveDrawer = root.Q("save-drawer");
            saveList = root.Q<ScrollView>("save-list");
            saveEmpty = root.Q<Label>("save-empty");
            saveNote = root.Q<Label>("save-note");
            playSub = root.Q<Label>("play-sub");
            continueBtn = root.Q<Button>("continue");
            continueSub = root.Q<Label>("continue-sub");
            saveStatus = root.Q<Label>("save-status");
            audioLabel = root.Q<Label>("audio-label");
            pauseIndexSub = root.Q<Label>("pause-index-sub");

            if (continueBtn != null) continueBtn.clicked += ContinueGame;
            var playBtn = root.Q<Button>("play");
            if (playBtn != null) playBtn.clicked += PlayNewGame;
            var filesBtn = root.Q<Button>("save-files");
            if (filesBtn != null) filesBtn.clicked += ToggleSaveDrawer;
            newFileBtn = root.Q<Button>("new-file-btn");
            if (newFileBtn != null) newFileBtn.clicked += PlayNewGame;
            var closeDrawerBtn = root.Q<Button>("close-drawer-btn");
            if (closeDrawerBtn != null) closeDrawerBtn.clicked += CloseSaveDrawer;
            var resumeBtn = root.Q<Button>("resume");
            if (resumeBtn != null) resumeBtn.clicked += Resume;
            var pauseIndexBtn = root.Q<Button>("pause-trash-index");
            if (pauseIndexBtn != null) pauseIndexBtn.clicked += OpenTrashIndexFromPause;
            var saveGameBtn = root.Q<Button>("save-game");
            if (saveGameBtn != null) saveGameBtn.clicked += SaveFromPause;
            skipTutorialBtn = root.Q<Button>("skip-tutorial");
            if (skipTutorialBtn != null) skipTutorialBtn.clicked += SkipTutorialFromPause;
            var toggleAudioBtn = root.Q<Button>("toggle-audio");
            if (toggleAudioBtn != null) toggleAudioBtn.clicked += ToggleAudio;
            var backMenuBtn = root.Q<Button>("back-to-menu");
            if (backMenuBtn != null) backMenuBtn.clicked += ReturnToMainMenu;
            var mainQuit = root.Q<Button>("main-quit");
            if (mainQuit != null) mainQuit.clicked += Quit;
            var pauseQuit = root.Q<Button>("pause-quit");
            if (pauseQuit != null) pauseQuit.clicked += Quit;

            root.Query<Button>(className: "menu-item").ForEach(WireHover);
            pause.performed += OnPausePressed;
            pause.Enable();
        }

        void OnDisable()
        {
            pause.performed -= OnPausePressed;
            pause.Disable();
            if (IsFrozen) Unfreeze();
        }

        void OnDestroy() => pause.Dispose();

        void Start()
        {
            if (showMainMenuOnStart && string.IsNullOrEmpty(GameSessionController.PendingSlotId) && !GameSessionController.PendingStartNewGame)
            {
                RefreshMainMenuState();
                Open(mainMenu);
            }
            else
            {
                HasStarted = true;
            }
        }

        public void StartNewGameFromMainMenu()
        {
            CloseSaveDrawer();
            Close(mainMenu);
            if (HasStarted) return;
            HasStarted = true;
            Started?.Invoke();
        }

        public void CloseMainMenuWithoutNewIntro()
        {
            CloseSaveDrawer();
            HasStarted = true;
            Close(mainMenu);
        }

        void OnPausePressed(InputAction.CallbackContext context)
        {
            if (openMenu == pauseMenu)
            {
                Resume();
                return;
            }
            if (openMenu == mainMenu)
            {
                if (saveDrawer != null && !saveDrawer.ClassListContains("hidden")) CloseSaveDrawer();
                return;
            }
            if (ModalUiCoordinator.TryCloseTopModal())
            {
                PlaySfx(UiSounds.Click);
                return;
            }
            Open(pauseMenu);
        }

        void Open(VisualElement menu)
        {
            if (menu == null) return;
            ModalUiCoordinator.CloseAllModals();
            openMenu = menu;
            IsTransitioning = false;
            menu.RemoveFromClassList("hidden");
            menu.schedule.Execute(() =>
            {
                menu.EnableInClassList("open", openMenu == menu);
                if (openMenu == menu) FocusFirstVisibleButton(menu);
            }).StartingIn(16);
            SetGameUiVisible(false);
            if (menu == pauseMenu)
            {
                if (saveStatus != null) saveStatus.text = "Save current dive progress";
                if (skipTutorialBtn != null) skipTutorialBtn.EnableInClassList("hidden", !CanSkipTutorial);
                if (pauseIndexSub != null)
                {
                    if (!trashLog) trashLog = FindAnyObjectByType<ReefRescue.TrashBeach.TrashLog>();
                    pauseIndexSub.text = trashLog
                        ? $"{trashLog.FoundCount}/{trashLog.TotalCount} unlocked · browse seen & locked trash"
                        : "Browse seen & locked trash";
                }
            }
            PlaySfx(UiSounds.Open);
            if (!IsFrozen) Freeze();
        }

        void FocusFirstVisibleButton(VisualElement menu)
        {
            var buttons = menu.Query<Button>(className: "menu-item").ToList();
            foreach (var b in buttons)
            {
                if (!b.ClassListContains("hidden"))
                {
                    b.Focus();
                    return;
                }
            }
        }

        void RefreshMainMenuState()
        {
            var latest = GameSaveSystem.GetLatest();
            if (continueBtn != null)
                continueBtn.EnableInClassList("hidden", latest == null);
            if (continueSub != null && latest != null)
                continueSub.text = $"{latest.slotName} · {SaveSlotRules.Summary(latest)}";
            RefreshSaveList();
        }

        void ToggleSaveDrawer()
        {
            if (saveDrawer == null) return;
            if (saveDrawer.ClassListContains("hidden")) OpenSaveDrawer();
            else CloseSaveDrawer();
            PlaySfx(UiSounds.Click);
        }

        void OpenSaveDrawer()
        {
            if (saveDrawer == null) return;
            RefreshSaveList();
            saveDrawer.RemoveFromClassList("hidden");
        }

        void CloseSaveDrawer()
        {
            pendingDeleteId = null;
            if (saveDrawer != null) saveDrawer.AddToClassList("hidden");
        }

        void RefreshSaveList()
        {
            if (saveList == null) return;
            saveList.Clear();
            var slots = GameSaveSystem.ListSlots();
            var canCreate = SaveSlotRules.CanCreateSlot(slots.Count);
            if (saveEmpty != null) saveEmpty.EnableInClassList("hidden", slots.Count > 0);
            if (newFileBtn != null) newFileBtn.EnableInClassList("hidden", !canCreate);
            if (saveNote != null)
            {
                saveNote.text = SaveSlotRules.SlotsFullMessage;
                saveNote.EnableInClassList("hidden", canCreate);
            }
            if (playSub != null)
                playSub.text = canCreate ? "Start a fresh Reef Rescue file" : SaveSlotRules.SlotsFullMessage;
            Button focusAfterRefresh = null;
            foreach (var slot in slots)
            {
                var row = new VisualElement();
                row.AddToClassList("save-slot-row");

                var info = new VisualElement();
                info.AddToClassList("save-slot-info");
                var nameLbl = new Label(slot.slotName);
                nameLbl.AddToClassList("display");
                nameLbl.AddToClassList("save-slot-name");
                var id = slot.slotId;
                var confirming = id == pendingDeleteId;
                var meta = new Label(confirming ? "Delete this dive file for good?" : SaveSlotRules.Summary(slot));
                meta.AddToClassList("save-slot-meta");
                info.Add(nameLbl);
                info.Add(meta);
                row.Add(info);

                if (confirming)
                {
                    row.Add(SaveActionButton("YES", "danger", () => ConfirmDeleteFile(id)));
                    focusAfterRefresh = SaveActionButton("NO", "primary", CancelDeleteFile);
                    row.Add(focusAfterRefresh);
                }
                else
                {
                    row.Add(SaveActionButton("LOAD", "primary", () => LoadFile(id)));
                    row.Add(SaveActionButton("DELETE", "danger", () => AskDeleteFile(id)));
                }
                saveList.Add(row);
            }
            if (focusAfterRefresh != null) focusAfterRefresh.schedule.Execute(focusAfterRefresh.Focus);
        }

        static Button SaveActionButton(string text, string style, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("save-action-btn");
            button.AddToClassList(style);
            return button;
        }

        void WireHover(Button button)
        {
            button.RegisterCallback<PointerEnterEvent>(_ => button.Focus());
            button.RegisterCallback<FocusInEvent>(_ =>
            {
                if (openMenu != null) PlaySfx(UiSounds.Click, hoverVolume);
            });
        }

        void ContinueGame()
        {
            PlaySfx(UiSounds.Click);
            if (GameSessionController.Instance) GameSessionController.Instance.ContinueLatest();
            else PlayNewGame();
        }

        void PlayNewGame()
        {
            PlaySfx(UiSounds.Click);
            if (!GameSessionController.CanStartNewGame)
            {
                OpenSaveDrawer();
                return;
            }
            if (GameSessionController.Instance) GameSessionController.Instance.StartNewGame();
            else StartNewGameFromMainMenu();
        }

        void LoadFile(string slotId)
        {
            PlaySfx(UiSounds.Click);
            if (GameSessionController.Instance) GameSessionController.Instance.LoadSlot(slotId);
        }

        void AskDeleteFile(string slotId)
        {
            PlaySfx(UiSounds.Click);
            pendingDeleteId = slotId;
            RefreshSaveList();
        }

        void CancelDeleteFile()
        {
            PlaySfx(UiSounds.Click);
            pendingDeleteId = null;
            RefreshSaveList();
        }

        void ConfirmDeleteFile(string slotId)
        {
            PlaySfx(UiSounds.Click);
            pendingDeleteId = null;
            if (GameSessionController.Instance) GameSessionController.Instance.DeleteSlot(slotId);
            else GameSaveSystem.Delete(slotId);
            RefreshMainMenuState();
        }

        void SaveFromPause()
        {
            PlaySfx(UiSounds.Click);
            if (GameSessionController.Instance && GameSessionController.Instance.SaveCurrent() && saveStatus != null)
                saveStatus.text = "Saved to current dive file!";
        }

        void SkipTutorialFromPause()
        {
            SkipTutorialRequested?.Invoke();
            CanSkipTutorial = false;
            if (GameSessionController.Instance) GameSessionController.Instance.SaveCurrent();
            Resume();
        }

        void ToggleAudio()
        {
            AudioListener.volume = AudioListener.volume > 0.1f ? 0f : 1f;
            if (audioLabel != null)
                audioLabel.text = AudioListener.volume > 0.1f ? "SOUND: ON" : "SOUND: MUTE";
            PlaySfx(UiSounds.Click);
        }

        public void ReturnToMainMenu()
        {
            if (GameSessionController.Instance) GameSessionController.Instance.SaveCurrent();
            Close(pauseMenu);
            RefreshMainMenuState();
            Open(mainMenu);
            FindAnyObjectByType<ReefRescue.Story.MainMenuHeroCamera>()?.SnapToHero();
        }

        void Resume() => Close(pauseMenu);

        void OpenTrashIndexFromPause()
        {
            if (openMenu == pauseMenu)
            {
                openMenu = null;
                IsTransitioning = false;
                pauseMenu.focusController?.focusedElement?.Blur();
                pauseMenu.RemoveFromClassList("open");
                pauseMenu.AddToClassList("hidden");
                Unfreeze();
                SetGameUiVisible(true);
            }
            if (!trashLogPanel) trashLogPanel = FindAnyObjectByType<ReefRescue.TrashBeach.TrashLogPanel>();
            trashLogPanel?.Open();
        }

        void Close(VisualElement menu)
        {
            if (menu == null || openMenu != menu) return;
            openMenu = null;
            IsTransitioning = true;
            menu.focusController?.focusedElement?.Blur();
            menu.RemoveFromClassList("open");
            menu.schedule.Execute(() => FinishClosing(menu)).StartingIn(closeAnimationMs);
            PlaySfx(UiSounds.Click);
            Unfreeze();
        }

        void FinishClosing(VisualElement menu)
        {
            if (openMenu == menu) return;
            menu.AddToClassList("hidden");
            IsTransitioning = false;
            if (openMenu == null) SetGameUiVisible(true);
        }

        void SetGameUiVisible(bool visible)
        {
            if (hiddenWhileMenuOpen == null) return;
            foreach (var document in hiddenWhileMenuOpen)
            {
                if (!document) continue;
                var root = document.rootVisualElement;
                root.style.transitionProperty = new List<StylePropertyName> { "opacity" };
                root.style.transitionDuration = new List<TimeValue> { new TimeValue(gameUiFadeSeconds) };
                root.style.opacity = visible ? 1f : 0f;
                root.EnableInClassList("away", !visible);
            }
        }

        void Freeze()
        {
            IsFrozen = true;
            Time.timeScale = 0f;
            if (swim) swim.SetLocked(this, true);
        }

        void Unfreeze()
        {
            IsFrozen = false;
            Time.timeScale = 1f;
            if (swim) swim.SetLocked(this, false);
        }

        void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (sfx && clip) sfx.PlayOneShot(clip, volume);
        }

        void Quit()
        {
            PlaySfx(UiSounds.Click);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
