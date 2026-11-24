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

        public bool IsFrozen { get; private set; }

        VisualElement mainMenu;
        VisualElement pauseMenu;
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
        }

        void OnPausePressed(InputAction.CallbackContext context)
        {
            if (!mainMenu.ClassListContains("hidden")) return;
            if (pauseMenu.ClassListContains("hidden")) Open(pauseMenu);
            else Resume();
        }

        void Open(VisualElement menu)
        {
            menu.RemoveFromClassList("hidden");
            sfx.PlayOneShot(UiSounds.Open);
            if (!IsFrozen) Freeze();
        }

        void Play() => Close(mainMenu);

        void Resume() => Close(pauseMenu);

        void Close(VisualElement menu)
        {
            menu.AddToClassList("hidden");
            sfx.PlayOneShot(UiSounds.Click);
            Unfreeze();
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
