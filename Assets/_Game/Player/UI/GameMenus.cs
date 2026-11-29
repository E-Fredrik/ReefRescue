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
        [SerializeField] string saveIdleText = "Save current dive progress";
        [SerializeField] string savedText = "Saved to current dive file!";
        [SerializeField] string saveBusyText = "You can save once this moment ends.";
        [SerializeField] string saveFailedText = "Could not save. Free some disk space and try again.";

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
        VisualElement settingsDrawer;
        ScrollView saveList;
        Label saveEmpty;
        Label saveNote;
        Label playSub;
        Button newFileBtn;
        string pendingDeleteId;
        Label continueSub;
        Label saveStatus;
        Label pauseIndexSub;
        Button continueBtn;
        Button skipTutorialBtn;
        Slider masterSlider;
        Slider musicSlider;
        Slider sfxSlider;
        Label masterValLabel;
        Label musicValLabel;
        Label sfxValLabel;
        float lastSfxPreviewTime = float.NegativeInfinity;
        InputAction pause;
        InputAction back;

        void Awake()
        {
            GameAudioSettings.Initialize();
            pause = new InputAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");
            back = new InputAction("Back", InputActionType.Button);
            back.AddBinding("<Gamepad>/buttonEast");
        }

        void OnEnable()
        {
            GameAudioSettings.Initialize();
            var root = GetComponent<UIDocument>().rootVisualElement;
            mainMenu = root.Q("main-menu");
            pauseMenu = root.Q("pause-menu");
            saveDrawer = root.Q("save-drawer");
            settingsDrawer = root.Q("settings-drawer");
            saveList = root.Q<ScrollView>("save-list");
            saveEmpty = root.Q<Label>("save-empty");
            saveNote = root.Q<Label>("save-note");
            playSub = root.Q<Label>("play-sub");
            continueBtn = root.Q<Button>("continue");
            continueSub = root.Q<Label>("continue-sub");
            saveStatus = root.Q<Label>("save-status");
            pauseIndexSub = root.Q<Label>("pause-index-sub");

            masterSlider = root.Q<Slider>("slider-master");
            musicSlider = root.Q<Slider>("slider-music");
            sfxSlider = root.Q<Slider>("slider-sfx");
            masterValLabel = root.Q<Label>("val-master");
            musicValLabel = root.Q<Label>("val-music");
            sfxValLabel = root.Q<Label>("val-sfx");

            if (continueBtn != null) continueBtn.clicked += ContinueGame;
            var playBtn = root.Q<Button>("play");
            if (playBtn != null) playBtn.clicked += PlayNewGame;
            var filesBtn = root.Q<Button>("save-files");
            if (filesBtn != null) filesBtn.clicked += ToggleSaveDrawer;
            var mainSettingsBtn = root.Q<Button>("main-settings");
            if (mainSettingsBtn != null) mainSettingsBtn.clicked += ToggleSettingsDrawer;
            newFileBtn = root.Q<Button>("new-file-btn");
            if (newFileBtn != null) newFileBtn.clicked += PlayNewGame;
            var closeDrawerBtn = root.Q<Button>("close-drawer-btn");
            if (closeDrawerBtn != null) closeDrawerBtn.clicked += CloseSaveDrawer;
            var closeSettingsBtn = root.Q<Button>("close-settings-btn");
            if (closeSettingsBtn != null) closeSettingsBtn.clicked += CloseSettingsDrawer;
            var settingsDoneBtn = root.Q<Button>("settings-done-btn");
            if (settingsDoneBtn != null) settingsDoneBtn.clicked += CloseSettingsDrawer;
            var settingsResetBtn = root.Q<Button>("settings-reset-btn");
            if (settingsResetBtn != null) settingsResetBtn.clicked += ResetAudioSettings;
            var resumeBtn = root.Q<Button>("resume");
            if (resumeBtn != null) resumeBtn.clicked += Resume;
            var pauseIndexBtn = root.Q<Button>("pause-trash-index");
            if (pauseIndexBtn != null) pauseIndexBtn.clicked += OpenTrashIndexFromPause;
            var saveGameBtn = root.Q<Button>("save-game");
            if (saveGameBtn != null) saveGameBtn.clicked += SaveFromPause;
            skipTutorialBtn = root.Q<Button>("skip-tutorial");
            if (skipTutorialBtn != null) skipTutorialBtn.clicked += SkipTutorialFromPause;
            var pauseSettingsBtn = root.Q<Button>("pause-settings");
            if (pauseSettingsBtn != null) pauseSettingsBtn.clicked += ToggleSettingsDrawer;
            var backMenuBtn = root.Q<Button>("back-to-menu");
            if (backMenuBtn != null) backMenuBtn.clicked += ReturnToMainMenu;
            var mainQuit = root.Q<Button>("main-quit");
            if (mainQuit != null) mainQuit.clicked += Quit;
            var pauseQuit = root.Q<Button>("pause-quit");
            if (pauseQuit != null) pauseQuit.clicked += Quit;

            if (masterSlider != null)
            {
                masterSlider.RegisterValueChangedCallback(evt =>
                {
                    GameAudioSettings.SetMaster(evt.newValue / 100f);
                    UpdateSliderLabel(masterValLabel, evt.newValue);
                });
            }
            if (musicSlider != null)
            {
                musicSlider.RegisterValueChangedCallback(evt =>
                {
                    GameAudioSettings.SetMusic(evt.newValue / 100f);
                    UpdateSliderLabel(musicValLabel, evt.newValue);
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.RegisterValueChangedCallback(evt =>
                {
                    GameAudioSettings.SetSfx(evt.newValue / 100f);
                    UpdateSliderLabel(sfxValLabel, evt.newValue);
                    if (Time.unscaledTime - lastSfxPreviewTime >= 0.14f)
                    {
                        lastSfxPreviewTime = Time.unscaledTime;
                        PlaySfx(UiSounds.Click);
                    }
                });
            }

            SyncAudioSliders();
            GameAudioSettings.Changed += SyncAudioSliders;

            root.Query<Button>(className: "menu-item").ForEach(WireHover);
            pause.performed += OnPausePressed;
            pause.Enable();
            back.performed += OnBackPressed;
            back.Enable();
        }

        void OnDisable()
        {
            GameAudioSettings.Changed -= SyncAudioSliders;
            pause.performed -= OnPausePressed;
            pause.Disable();
            back.performed -= OnBackPressed;
            back.Disable();
            if (IsFrozen) Unfreeze();
        }

        void OnDestroy()
        {
            pause.Dispose();
            back.Dispose();
        }

        void Start()
        {
            if (showMainMenuOnStart && !HasStarted && !GameSessionController.HasPendingSession)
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
            CloseSettingsDrawer();
            Close(mainMenu);
            if (HasStarted) return;
            HasStarted = true;
            Started?.Invoke();
        }

        public void CloseMainMenuWithoutNewIntro()
        {
            CloseSaveDrawer();
            CloseSettingsDrawer();
            HasStarted = true;
            Close(mainMenu);
        }

        void OnPausePressed(InputAction.CallbackContext context)
        {
            if (IsSettingsDrawerOpen)
            {
                CloseSettingsDrawer();
                PlaySfx(UiSounds.Click);
                return;
            }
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

        void OnBackPressed(InputAction.CallbackContext context)
        {
            if (IsSettingsDrawerOpen)
            {
                CloseSettingsDrawer();
                PlaySfx(UiSounds.Click);
            }
            else if (openMenu == pauseMenu)
            {
                Resume();
            }
            else if (openMenu == mainMenu && saveDrawer != null && !saveDrawer.ClassListContains("hidden"))
            {
                CloseSaveDrawer();
                PlaySfx(UiSounds.Click);
            }
        }

        bool IsSettingsDrawerOpen => settingsDrawer != null && !settingsDrawer.ClassListContains("hidden");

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
                if (saveStatus != null) saveStatus.text = saveIdleText;
                if (skipTutorialBtn != null) skipTutorialBtn.EnableInClassList("hidden", !CanSkipTutorial);
                if (pauseIndexSub != null)
                {
                    if (!trashLog) trashLog = FindAnyObjectByType<ReefRescue.TrashBeach.TrashLog>();
                    pauseIndexSub.text = trashLog
                        ? $"{trashLog.FoundCount}/{trashLog.TotalCount} found · browse your Trash Log"
                        : "Browse your Trash Log";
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
                continueSub.text = SaveSlotRules.ContinueSummary(latest);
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
            CloseSettingsDrawer();
            RefreshSaveList();
            saveDrawer.RemoveFromClassList("hidden");
        }

        void CloseSaveDrawer()
        {
            pendingDeleteId = null;
            if (saveDrawer != null) saveDrawer.AddToClassList("hidden");
        }

        void ToggleSettingsDrawer()
        {
            if (settingsDrawer == null) return;
            if (settingsDrawer.ClassListContains("hidden")) OpenSettingsDrawer();
            else CloseSettingsDrawer();
            PlaySfx(UiSounds.Click);
        }

        void OpenSettingsDrawer()
        {
            if (settingsDrawer == null) return;
            CloseSaveDrawer();
            SyncAudioSliders();
            settingsDrawer.RemoveFromClassList("hidden");
        }

        void CloseSettingsDrawer()
        {
            if (settingsDrawer == null) return;
            if (!settingsDrawer.ClassListContains("hidden"))
            {
                settingsDrawer.AddToClassList("hidden");
                GameAudioSettings.Save();
            }
        }

        void ResetAudioSettings()
        {
            GameAudioSettings.ResetDefaults(true);
            SyncAudioSliders();
            PlaySfx(UiSounds.Click);
        }

        void SyncAudioSliders()
        {
            SyncSlider(masterSlider, masterValLabel, GameAudioSettings.MasterVolume);
            SyncSlider(musicSlider, musicValLabel, GameAudioSettings.MusicVolume);
            SyncSlider(sfxSlider, sfxValLabel, GameAudioSettings.SfxVolume);
        }

        static void SyncSlider(Slider slider, Label valueLabel, float normalized)
        {
            var percent = Mathf.RoundToInt(Mathf.Clamp01(normalized) * 100f);
            if (slider != null) slider.SetValueWithoutNotify(percent);
            UpdateSliderLabel(valueLabel, percent);
        }

        static void UpdateSliderLabel(Label valueLabel, float percent)
        {
            if (valueLabel != null)
                valueLabel.text = $"{Mathf.RoundToInt(Mathf.Clamp(percent, 0f, 100f))}%";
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

        bool MainMenuAcceptsInput => openMenu != null && openMenu == mainMenu;

        void ContinueGame()
        {
            if (!MainMenuAcceptsInput) return;
            PlaySfx(UiSounds.Click);
            if (GameSessionController.Instance) GameSessionController.Instance.ContinueLatest();
            else PlayNewGame();
        }

        void PlayNewGame()
        {
            if (!MainMenuAcceptsInput) return;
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
            if (!MainMenuAcceptsInput) return;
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
            var session = GameSessionController.Instance;
            if (!session || saveStatus == null) return;
            if (!session.CanSaveNow) saveStatus.text = saveBusyText;
            else saveStatus.text = session.SaveCurrent() ? savedText : saveFailedText;
        }

        void SkipTutorialFromPause()
        {
            SkipTutorialRequested?.Invoke();
            CanSkipTutorial = false;
            if (GameSessionController.Instance) GameSessionController.Instance.SaveCurrent();
            Resume();
        }

        public void ReturnToMainMenu()
        {
            ReefRescue.TrashBeach.LifeguardChair.StandUpAny();
            FindAnyObjectByType<ReefRescue.Story.StoryManager>()?.AbortActiveSequencesForMenu();
            FindAnyObjectByType<ReefRescue.Story.DialogueBox>()?.ForceClose();
            FindAnyObjectByType<ReefRescue.TrashBeach.SpeedboatFerry>()?.AbortImmediate();
            CloseSettingsDrawer();
            CloseSaveDrawer();
            if (GameSessionController.Instance && !string.IsNullOrEmpty(GameSessionController.Instance.ActiveSlotId))
                GameSessionController.Instance.SaveCurrent();
            Close(pauseMenu);
            RefreshMainMenuState();
            Open(mainMenu);
            FindAnyObjectByType<ReefRescue.Story.MainMenuHeroCamera>()?.SnapToHero();
        }

        void Resume() => Close(pauseMenu);

        void OpenTrashIndexFromPause()
        {
            CloseSettingsDrawer();
            CloseSaveDrawer();
            ReefRescue.TrashBeach.LifeguardChair.StandUpAny();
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
            CloseSettingsDrawer();
            CloseSaveDrawer();
            GameAudioSettings.Save();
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
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        void Unfreeze()
        {
            IsFrozen = false;
            Time.timeScale = 1f;
            if (swim) swim.SetLocked(this, false);
            if (ReefRescue.TrashBeach.LifeguardChair.AnyOccupied)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
        }

        void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (sfx && clip) sfx.PlayOneShot(clip, GameAudioSettings.ScaleSfx(volume));
        }

        void Quit()
        {
            GameAudioSettings.Save();
            PlaySfx(UiSounds.Click);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
