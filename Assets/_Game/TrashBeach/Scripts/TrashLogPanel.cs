using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(UIDocument))]
    public class TrashLogPanel : MonoBehaviour
    {
        static readonly HashSet<TrashLogPanel> showingToasts = new HashSet<TrashLogPanel>();

        const int Columns = 5;
        const string Diamond = "◆ ";

        [SerializeField] private TrashLog log;
        [SerializeField] private SwimController swim;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private UIDocument[] hiddenWhileOpen;
        [SerializeField] private long closeAnimationMs = 400;
        [SerializeField] private float ringDegreesPerSecond = 12f;

        VisualElement screen;
        VisualElement grid;
        VisualElement detail;
        VisualElement ring;
        VisualElement detailImage;
        VisualElement source;
        VisualElement toast;
        VisualElement toastIcon;
        VisualElement toastShine;
        Label found;
        Label detailName;
        Label detailRarity;
        Label detailHint;
        Label sourceName;
        Label sourceNote;
        Label toastName;
        Label toastRarity;
        Label toastCoins;
        readonly List<VisualElement> cells = new List<VisualElement>();
        readonly Queue<(TrashType type, int bonus)> toasts = new Queue<(TrashType, int)>();
        InputAction toggleKey;
        InputAction closeKey;
        InputAction upKey;
        InputAction downKey;
        InputAction leftKey;
        InputAction rightKey;
        IVisualElementScheduledItem spin;
        IVisualElementScheduledItem bob;
        int selected;
        float ringAngle;
        bool toastShowing;

        public bool IsOpen { get; private set; }
        public bool IsToastShowing => toastShowing;
        public static bool AnyToastShowing => showingToasts.Count > 0;

        void Awake()
        {
            toggleKey = Key("Log", "<Keyboard>/tab", "<Gamepad>/select");
            closeKey = Key("Close", "<Keyboard>/backspace", "<Gamepad>/buttonEast");
            upKey = Key("Up", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/dpad/up");
            downKey = Key("Down", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/dpad/down");
            leftKey = Key("Left", "<Keyboard>/a", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
            rightKey = Key("Right", "<Keyboard>/d", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
            toggleKey.performed += _ => Toggle();
            closeKey.performed += _ => Close();
            upKey.performed += _ => Move(-Columns);
            downKey.performed += _ => Move(Columns);
            leftKey.performed += _ => Move(-1);
            rightKey.performed += _ => Move(1);
        }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            screen = root.Q("log-screen");
            grid = root.Q("grid");
            detail = root.Q("detail");
            ring = root.Q("ring");
            detailImage = root.Q("detail-image");
            source = root.Q("source");
            toast = root.Q("toast");
            toastIcon = root.Q("toast-icon");
            toastShine = root.Q("toast-shine");
            found = root.Q<Label>("found");
            detailName = root.Q<Label>("detail-name");
            detailRarity = root.Q<Label>("detail-rarity");
            detailHint = root.Q<Label>("detail-hint");
            sourceName = root.Q<Label>("source-name");
            sourceNote = root.Q<Label>("source-note");
            toastName = root.Q<Label>("toast-name");
            toastRarity = root.Q<Label>("toast-rarity");
            toastCoins = root.Q<Label>("toast-coins");
            root.Q<Button>("close").clicked += Close;

            var settings = log.Settings;
            root.Q<Label>("eyebrow").text = settings.Eyebrow;
            root.Q<Label>("title").text = settings.Title;
            root.Q<Label>("source-eyebrow").text = settings.SourceEyebrow;
            root.Q<Label>("toast-eyebrow").text = settings.ToastEyebrow;
            root.Q<Label>("toast-footer").text = settings.ToastFooter;
            ring.generateVisualContent += DashedRing.Draw;
            BuildGrid();

            log.Discovered += QueueToast;
            toggleKey.Enable();
        }

        void OnDisable()
        {
            toastShowing = false;
            showingToasts.Remove(this);
            SpillToast.SetDiscoveryVisible(AnyToastShowing);
            if (log) log.Discovered -= QueueToast;
            toggleKey.Disable();
            if (IsOpen) Close();
        }

        void OnDestroy()
        {
            toastShowing = false;
            showingToasts.Remove(this);
            SpillToast.SetDiscoveryVisible(AnyToastShowing);
            foreach (var key in new[] { toggleKey, closeKey, upKey, downKey, leftKey, rightKey }) key.Dispose();
        }

        bool OtherPanelOpen => swim && swim.IsLocked;

        void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (IsOpen || OtherPanelOpen) return;
            IsOpen = true;
            ModalUiCoordinator.Register(this, Close);
            Refresh();
            Select(selected, false);
            screen.RemoveFromClassList("hidden");
            screen.schedule.Execute(() => screen.EnableInClassList("open", IsOpen)).StartingIn(16);
            spin = ring.schedule.Execute(Spin).Every(16);
            bob = detailImage.schedule.Execute(() => detailImage.ToggleInClassList("float")).Every(1600);
            SetOthersVisible(false);
            toast.AddToClassList("hidden");
            if (swim) swim.SetLocked(this, true);
            foreach (var key in new[] { closeKey, upKey, downKey, leftKey, rightKey }) key.Enable();
            Play(UiSounds.Open);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ModalUiCoordinator.Unregister(this);
            screen.RemoveFromClassList("open");
            screen.schedule.Execute(() =>
            {
                if (IsOpen) return;
                screen.AddToClassList("hidden");
                spin?.Pause();
                bob?.Pause();
            }).StartingIn(closeAnimationMs);
            foreach (var key in new[] { closeKey, upKey, downKey, leftKey, rightKey }) key.Disable();
            SetOthersVisible(true);
            toast.RemoveFromClassList("hidden");
            if (swim) swim.SetLocked(this, false);
            Play(UiSounds.Click);
        }

        void BuildGrid()
        {
            grid.Clear();
            cells.Clear();
            var types = log.Settings.Types;
            for (var i = 0; i < types.Count; i++)
            {
                var index = i;
                var cell = new VisualElement();
                cell.AddToClassList("log-cell");
                var delay = new TimeValue(0.04f * i + 0.08f);
                cell.style.transitionDelay = new List<TimeValue> { delay, delay, new TimeValue(0f), new TimeValue(0f) };
                var image = new VisualElement { name = "image", pickingMode = PickingMode.Ignore };
                image.AddToClassList("log-cell-image");
                var name = new Label { name = "name", pickingMode = PickingMode.Ignore };
                name.AddToClassList("display");
                name.AddToClassList("log-cell-name");
                var rarity = new Label { name = "rarity", pickingMode = PickingMode.Ignore };
                rarity.AddToClassList("log-rarity");
                cell.Add(image);
                cell.Add(name);
                cell.Add(rarity);
                cell.RegisterCallback<ClickEvent>(_ => { if (IsOpen) Select(index); });
                grid.Add(cell);
                cells.Add(cell);
            }
        }

        void Refresh()
        {
            var settings = log.Settings;
            var types = settings.Types;
            for (var i = 0; i < cells.Count; i++)
            {
                var type = types[i];
                var known = log.IsFound(type);
                var cell = cells[i];
                cell.EnableInClassList("found", known);
                cell.EnableInClassList("locked", !known);
                SetRarityClass(cell, known ? type.Rarity : Rarity.Common);
                cell.Q("image").style.backgroundImage = Picture(type, known);
                cell.Q<Label>("name").text = known ? type.DisplayName : settings.Undiscovered;
                var rarity = cell.Q<Label>("rarity");
                rarity.text = known ? Diamond + settings.RarityName(type.Rarity) : string.Empty;
                SetRarityClass(rarity, type.Rarity);
            }
            found.text = settings.FoundCount(log.FoundCount, types.Count);
        }

        void Move(int step)
        {
            if (!IsOpen || cells.Count == 0) return;
            var next = selected + step;
            if (next < 0 || next >= cells.Count) return;
            Select(next);
        }

        void Select(int index, bool animate = true)
        {
            if (cells.Count == 0) return;
            index = Mathf.Clamp(index, 0, cells.Count - 1);
            var changed = index != selected;
            selected = index;
            for (var i = 0; i < cells.Count; i++) cells[i].EnableInClassList("selected", i == selected);
            if (!animate || !changed)
            {
                ShowDetail();
                return;
            }
            Play(UiSounds.Click);
            detail.AddToClassList("swap");
            detail.schedule.Execute(() =>
            {
                ShowDetail();
                detail.RemoveFromClassList("swap");
            }).StartingIn(120);
        }

        void ShowDetail()
        {
            var settings = log.Settings;
            var type = settings.Types[selected];
            var known = log.IsFound(type);
            detailImage.style.backgroundImage = Picture(type, known);
            detailImage.EnableInClassList("locked", !known);
            detailName.text = known ? type.DisplayName : settings.Undiscovered;
            detailRarity.text = known ? Diamond + settings.RarityName(type.Rarity) : string.Empty;
            SetRarityClass(detailRarity, type.Rarity);
            detailHint.text = known ? string.Empty : settings.UndiscoveredHint;
            detailHint.EnableInClassList("hidden", known);
            source.EnableInClassList("hidden", !known);
            sourceName.text = settings.SourceName(type.Source);
            sourceNote.text = type.SourceNote;
        }

        void QueueToast(TrashType type, int bonus)
        {
            toasts.Enqueue((type, bonus));
            if (IsOpen) Refresh();
            if (!toastShowing) ShowNextToast();
        }

        void ShowNextToast()
        {
            if (toasts.Count == 0)
            {
                toastShowing = false;
                showingToasts.Remove(this);
                SpillToast.SetDiscoveryVisible(AnyToastShowing);
                return;
            }
            toastShowing = true;
            showingToasts.Add(this);
            SpillToast.HideActive();
            SpillToast.SetDiscoveryVisible(true);
            var (type, bonus) = toasts.Dequeue();
            var settings = log.Settings;
            toastName.text = type.DisplayName;
            toastRarity.text = Diamond + settings.RarityName(type.Rarity);
            SetRarityClass(toastRarity, type.Rarity);
            toastCoins.text = settings.ToastCoins(bonus);
            toastCoins.EnableInClassList("hidden", bonus <= 0);
            toastIcon.style.backgroundImage = Picture(type, true);
            toastShine.RemoveFromClassList("sweep");
            toast.schedule.Execute(() => { if (this && isActiveAndEnabled) toast.AddToClassList("show"); }).StartingIn(16);
            toast.schedule.Execute(() => { if (this && isActiveAndEnabled) toastShine.AddToClassList("sweep"); }).StartingIn(450);
            Play(TrashSounds.Discovery(type.Rarity));
            if (bonus > 0) toast.schedule.Execute(() => { if (this && isActiveAndEnabled) Play(SortingSounds.Coin); }).StartingIn(380);
            var shownMs = (long)(settings.ToastSeconds * 1000f);
            toast.schedule.Execute(() => { if (this && isActiveAndEnabled) toast.RemoveFromClassList("show"); }).StartingIn(shownMs);
            toast.schedule.Execute(() => { if (this && isActiveAndEnabled) ShowNextToast(); }).StartingIn(shownMs + 450);
        }

        static StyleBackground Picture(TrashType type, bool known)
        {
            var texture = known && type.Icon ? type.Icon : type.Silhouette ? type.Silhouette : type.Icon;
            return texture ? new StyleBackground(texture) : new StyleBackground(StyleKeyword.Null);
        }

        static void SetRarityClass(VisualElement element, Rarity rarity)
        {
            element.EnableInClassList("rarity-uncommon", rarity == Rarity.Uncommon);
            element.EnableInClassList("rarity-rare", rarity == Rarity.Rare);
            element.EnableInClassList("rarity-legendary", rarity == Rarity.Legendary);
        }

        void Spin()
        {
            ringAngle = Mathf.Repeat(ringAngle + ringDegreesPerSecond * 0.016f, 360f);
            ring.style.rotate = new Rotate(ringAngle);
        }

        void SetOthersVisible(bool visible)
        {
            foreach (var document in hiddenWhileOpen)
                if (document) document.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Play(AudioClip clip)
        {
            if (sfx && clip) sfx.PlayOneShot(clip);
        }

        static InputAction Key(string name, params string[] paths)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in paths) action.AddBinding(path);
            return action;
        }
    }
}
