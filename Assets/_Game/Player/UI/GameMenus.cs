using System;
using System.Collections.Generic;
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
        [SerializeField] long closeAnimationMs = 450;
        [SerializeField] float hoverVolume = 0.35f;
        [SerializeField] float gameUiFadeSeconds = 0.3f;

        public bool IsFrozen { get; private set; }
        public bool IsMenuOpen => openMenu != null;
        public bool HasStarted { get; private set; }

        public event Action Started;

        VisualElement mainMenu;
        VisualElement pauseMenu;
        VisualElement openMenu;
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
            root.Q<Button>("play").clicked += Play;
            root.Q<Button>("resume").clicked += Resume;
            root.Q<Button>("main-quit").clicked += Quit;
            root.Q<Button>("pause-quit").clicked += Quit;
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
            if (showMainMenuOnStart) Open(mainMenu);
            else HasStarted = true;
        }

        void OnPausePressed(InputAction.CallbackContext context)
        {
            if (openMenu == null) Open(pauseMenu);
            else if (openMenu == pauseMenu) Resume();
        }

        void Open(VisualElement menu)
        {
            openMenu = menu;
            menu.RemoveFromClassList("hidden");
            menu.schedule.Execute(() =>
            {
                menu.EnableInClassList("open", openMenu == menu);
                if (openMenu == menu) menu.Q<Button>(className: "menu-item").Focus();
            }).StartingIn(16);
            SetGameUiVisible(false);
            sfx.PlayOneShot(UiSounds.Open);
            if (!IsFrozen) Freeze();
        }

        void WireHover(Button button)
        {
            button.RegisterCallback<PointerEnterEvent>(_ => button.Focus());
            button.RegisterCallback<FocusInEvent>(_ =>
            {
                if (openMenu != null) sfx.PlayOneShot(UiSounds.Click, hoverVolume);
            });
        }

        void Play()
        {
            Close(mainMenu);
            if (HasStarted) return;
            HasStarted = true;
            Started?.Invoke();
        }

        void Resume() => Close(pauseMenu);

        void Close(VisualElement menu)
        {
            if (openMenu != menu) return;
            openMenu = null;
            menu.focusController?.focusedElement?.Blur();
            menu.RemoveFromClassList("open");
            menu.schedule.Execute(() => FinishClosing(menu)).StartingIn(closeAnimationMs);
            sfx.PlayOneShot(UiSounds.Click);
            Unfreeze();
        }

        void FinishClosing(VisualElement menu)
        {
            if (openMenu == menu) return;
            menu.AddToClassList("hidden");
            if (openMenu == null) SetGameUiVisible(true);
        }

        void SetGameUiVisible(bool visible)
        {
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

        void Quit()
        {
            sfx.PlayOneShot(UiSounds.Click);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
