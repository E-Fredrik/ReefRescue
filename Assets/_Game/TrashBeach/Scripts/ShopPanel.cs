using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(UIDocument))]
    public class ShopPanel : MonoBehaviour
    {
        [SerializeField] private Shop shop;
        [SerializeField] private SwimController swim;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private UIDocument[] hiddenWhileOpen;
        [SerializeField] private long closeAnimationMs = 400;
        [SerializeField] private float inputDelaySeconds = 0.15f;
        [SerializeField] private long boughtMessageMs = 1400;
        [SerializeField] private float ringDegreesPerSecond = 12f;
        [SerializeField] private int sparkCount = 14;
        [SerializeField] private float sparkDistance = 150f;

        VisualElement screen;
        VisualElement rowsRoot;
        VisualElement detail;
        VisualElement ring;
        VisualElement detailIcon;
        VisualElement sparks;
        Label coins;
        Label detailEyebrow;
        Label detailTitle;
        Label detailText;
        Label statLabel;
        Label statValue;
        Label buyTitle;
        Label buySub;
        Button buy;
        readonly List<VisualElement> rows = new List<VisualElement>();
        readonly List<Label> rowLevels = new List<Label>();
        InputAction closeKey;
        InputAction buyKey;
        InputAction upKey;
        InputAction downKey;
        IVisualElementScheduledItem spin;
        IVisualElementScheduledItem bob;
        IVisualElementScheduledItem restoreBuy;
        IVisualElementScheduledItem coinCountSchedule;
        int selected;
        int shownCoins;
        float ringAngle;
        float openedAt;
        int closedFrame = -10;
        bool showingBought;

        public bool IsOpen { get; private set; }
        public bool JustClosed => Time.frameCount - closedFrame <= 1;
        public string Prompt => shop && shop.Settings ? shop.Settings.Prompt : string.Empty;
        public event System.Action Opened;

        void Awake()
        {
            closeKey = Key("Close", "<Keyboard>/e", "<Keyboard>/backspace", "<Gamepad>/buttonEast");
            buyKey = Key("Buy", "<Keyboard>/enter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            upKey = Key("Up", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/dpad/up");
            downKey = Key("Down", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/dpad/down");
            closeKey.performed += _ => { if (Ready) Close(); };
            buyKey.performed += _ => { if (Ready) Buy(); };
            upKey.performed += _ => { if (Ready) Select(selected - 1); };
            downKey.performed += _ => { if (Ready) Select(selected + 1); };
        }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            screen = root.Q("shop-screen");
            rowsRoot = root.Q("rows");
            detail = root.Q("detail");
            ring = root.Q("ring");
            detailIcon = root.Q("detail-icon");
            sparks = root.Q("sparks");
            coins = root.Q<Label>("coins");
            detailEyebrow = root.Q<Label>("detail-eyebrow");
            detailTitle = root.Q<Label>("detail-title");
            detailText = root.Q<Label>("detail-text");
            statLabel = root.Q<Label>("stat-label");
            statValue = root.Q<Label>("stat-value");
            buyTitle = root.Q<Label>("buy-title");
            buySub = root.Q<Label>("buy-sub");
            buy = root.Q<Button>("buy");
            buy.focusable = false;
            buy.clicked += Buy;
            var closeBtn = root.Q<Button>("close");
            closeBtn.focusable = false;
            closeBtn.clicked += Close;
            root.Q<Label>("eyebrow").text = shop.Settings.Eyebrow;
            root.Q<Label>("title").text = shop.Settings.Title;
            ring.generateVisualContent += DrawRing;
            BuildRows();
        }

        void OnDisable()
        {
            spin?.Pause();
            bob?.Pause();
            coinCountSchedule?.Pause();
            restoreBuy?.Pause();
            showingBought = false;
            if (IsOpen) Close();
        }

        void OnDestroy()
        {
            closeKey.Dispose();
            buyKey.Dispose();
            upKey.Dispose();
            downKey.Dispose();
        }

        bool Ready => IsOpen && Time.unscaledTime - openedAt >= inputDelaySeconds;

        public void Open()
        {
            if (IsOpen || !shop) return;
            IsOpen = true;
            showingBought = false;
            ModalUiCoordinator.Register(this, Close);
            Opened?.Invoke();
            openedAt = Time.unscaledTime;
            shownCoins = shop.Wallet.Balance;
            coins.text = shop.Settings.Coins(shownCoins);
            for (var i = 0; i < rows.Count; i++) RefreshRow(i);
            Select(0, false);

            screen.RemoveFromClassList("hidden");
            screen.schedule.Execute(() => screen.EnableInClassList("open", IsOpen)).StartingIn(16);
            spin?.Pause();
            spin = ring.schedule.Execute(Spin).Every(16);
            bob?.Pause();
            bob = detailIcon.schedule.Execute(() => detailIcon.ToggleInClassList("float")).Every(1600);
            SetOthersVisible(false);
            if (swim) swim.SetLocked(this, true);
            SetKeysEnabled(true);
            Play(UiSounds.Open);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            showingBought = false;
            restoreBuy?.Pause();
            coinCountSchedule?.Pause();
            ModalUiCoordinator.Unregister(this);
            closedFrame = Time.frameCount;
            screen.RemoveFromClassList("open");
            screen.schedule.Execute(() =>
            {
                if (IsOpen) return;
                screen.AddToClassList("hidden");
                spin?.Pause();
                bob?.Pause();
            }).StartingIn(closeAnimationMs);
            SetKeysEnabled(false);
            SetOthersVisible(true);
            if (swim) swim.SetLocked(this, false);
            Play(UiSounds.Click);
        }

        void BuildRows()
        {
            rowsRoot.Clear();
            rows.Clear();
            rowLevels.Clear();
            var upgrades = shop.Settings.Upgrades;
            for (var i = 0; i < upgrades.Count; i++)
            {
                var upgrade = upgrades[i];
                var index = i;
                var row = new VisualElement();
                row.AddToClassList("shop-row");
                row.style.transitionDelay = new List<TimeValue> { new TimeValue(0.08f + 0.06f * i), new TimeValue(0.08f + 0.06f * i), new TimeValue(0f), new TimeValue(0f) };

                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("shop-row-icon");
                if (upgrade.Icon) icon.style.backgroundImage = new StyleBackground(upgrade.Icon);

                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.AddToClassList("shop-row-text");
                var name = new Label(upgrade.Title.ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("display");
                name.AddToClassList("shop-row-name");
                var tag = new Label(upgrade.Tagline) { pickingMode = PickingMode.Ignore };
                tag.AddToClassList("shop-row-tag");
                text.Add(name);
                text.Add(tag);

                var level = new Label { pickingMode = PickingMode.Ignore };
                level.AddToClassList("display");
                level.AddToClassList("shop-row-level");

                row.Add(icon);
                row.Add(text);
                row.Add(level);
                row.RegisterCallback<ClickEvent>(_ => { if (IsOpen) Select(index); });
                rowsRoot.Add(row);
                rows.Add(row);
                rowLevels.Add(level);
            }
        }

        void Select(int index, bool animate = true)
        {
            if (rows.Count == 0) return;
            restoreBuy?.Pause();
            showingBought = false;
            index = (index % rows.Count + rows.Count) % rows.Count;
            var changed = index != selected;
            selected = index;
            for (var i = 0; i < rows.Count; i++) rows[i].EnableInClassList("selected", i == selected);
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

        ShopUpgrade Current => shop.Settings.Upgrades[selected];

        void ShowDetail()
        {
            var upgrade = Current;
            var level = shop.Level(upgrade.Kind);
            detailEyebrow.text = shop.Settings.DetailEyebrow;
            detailTitle.text = upgrade.Title;
            detailText.text = upgrade.Description;
            statLabel.text = upgrade.StatLabel;
            if (upgrade.Kind == UpgradeKind.Armor && shop.Armor && shop.Armor.IsOwned)
            {
                var cur = Mathf.RoundToInt(shop.Armor.Durability);
                var max = Mathf.RoundToInt(shop.Armor.MaxDurability);
                statValue.text = $"{cur} / {max} HP";
            }
            else
            {
                statValue.text = upgrade.Stat(level);
            }
            detailIcon.style.backgroundImage = upgrade.Icon ? new StyleBackground(upgrade.Icon) : StyleKeyword.Null;
            if (!showingBought) ShowBuyState();
        }

        void ShowBuyState()
        {
            var upgrade = Current;
            var level = shop.Level(upgrade.Kind);
            var state = shop.Check(upgrade.Kind);
            var repairing = upgrade.Kind == UpgradeKind.Armor && shop.NeedsArmorRepair;
            var cost = shop.CurrentCost(upgrade.Kind);
            buy.RemoveFromClassList("bought");
            buy.EnableInClassList("locked", state != PurchaseState.Ready);
            switch (state)
            {
                case PurchaseState.Maxed:
                    buyTitle.text = shop.Settings.MaxedTitle;
                    buySub.text = shop.Settings.MaxedSub;
                    break;
                case PurchaseState.TooPoor:
                    var shortfall = repairing
                        ? Mathf.Max(0, cost - shop.Wallet.Balance)
                        : ShopSettings.Shortfall(upgrade, level, shop.Wallet.Balance);
                    buyTitle.text = shop.Settings.TooPoorTitle(shortfall);
                    buySub.text = shop.Settings.TooPoorSub;
                    break;
                default:
                    buyTitle.text = repairing ? shop.Settings.ArmorRepairLabel : upgrade.BuyLabel;
                    buySub.text = shop.Settings.BuySub(cost);
                    break;
            }
        }

        void RefreshRow(int index)
        {
            var upgrade = shop.Settings.Upgrades[index];
            if (upgrade.Kind == UpgradeKind.Armor && shop.Armor && shop.Armor.IsOwned)
            {
                if (shop.Armor.IsBroken)
                    rowLevels[index].text = shop.Settings.BrokenLevel;
                else if (shop.NeedsArmorRepair)
                    rowLevels[index].text = shop.Settings.RepairNeededLevel;
                else
                    rowLevels[index].text = shop.Settings.OwnedLevel;
                return;
            }
            rowLevels[index].text = shop.Settings.Level(upgrade, shop.Level(upgrade.Kind));
        }

        void Buy()
        {
            if (!IsOpen) return;
            var upgrade = Current;
            var wasRepairing = upgrade.Kind == UpgradeKind.Armor && shop.NeedsArmorRepair;
            var state = shop.TryBuy(upgrade.Kind);
            if (state != PurchaseState.Ready)
            {
                Shake(buy);
                Play(SortingSounds.Buzz);
                return;
            }

            RefreshRow(selected);
            Pop(rowLevels[selected], 350);
            Pop(statValue, 400);
            Pop(detailIcon, 300);
            CountCoins(shop.Wallet.Balance);
            Burst();
            showingBought = true;
            buyTitle.text = wasRepairing ? shop.Settings.ArmorRepairedTitle : upgrade.BoughtTitle;
            buySub.text = wasRepairing ? shop.Settings.ArmorRepairedDetail : upgrade.BoughtDetail;
            buy.RemoveFromClassList("locked");
            buy.AddToClassList("bought");
            ShowDetail();
            restoreBuy?.Pause();
            restoreBuy = buy.schedule.Execute(() =>
            {
                showingBought = false;
                ShowBuyState();
            }).StartingIn(boughtMessageMs);
            Play(SortingSounds.Coin);
            Play(SortingSounds.Chime);
        }

        void CountCoins(int target)
        {
            coins.AddToClassList("spend");
            coins.schedule.Execute(() => coins.RemoveFromClassList("spend")).StartingIn(300);
            var start = shownCoins;
            var startedAt = Time.unscaledTime;
            coinCountSchedule?.Pause();
            coinCountSchedule = coins.schedule.Execute(() =>
            {
                var t = Mathf.Clamp01((Time.unscaledTime - startedAt) / 0.5f);
                shownCoins = Mathf.RoundToInt(Mathf.Lerp(start, target, t));
                coins.text = shop.Settings.Coins(shownCoins);
                if (t >= 1f) coinCountSchedule?.Pause();
            }).Every(16);
        }

        void Burst()
        {
            for (var i = 0; i < sparkCount; i++)
            {
                var spark = new VisualElement { pickingMode = PickingMode.Ignore };
                spark.AddToClassList("shop-spark");
                var angle = (i / (float)sparkCount + Random.Range(-0.03f, 0.03f)) * Mathf.PI * 2f;
                var distance = sparkDistance * Random.Range(0.7f, 1.1f);
                sparks.Add(spark);
                spark.schedule.Execute(() =>
                {
                    spark.style.translate = new Translate(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance);
                    spark.AddToClassList("fly");
                }).StartingIn(16);
                spark.schedule.Execute(spark.RemoveFromHierarchy).StartingIn(700);
            }
        }

        void Spin()
        {
            ringAngle = Mathf.Repeat(ringAngle + ringDegreesPerSecond * 0.016f, 360f);
            ring.style.rotate = new Rotate(ringAngle);
        }

        static void DrawRing(MeshGenerationContext context)
        {
            var rect = context.visualElement.contentRect;
            var center = rect.center;
            var radius = Mathf.Min(rect.width, rect.height) * 0.5f - 2f;
            var paint = context.painter2D;
            paint.strokeColor = new Color(79f / 255f, 195f / 255f, 201f / 255f, 0.55f);
            paint.lineWidth = 2f;
            const int dashes = 48;
            for (var i = 0; i < dashes; i++)
            {
                var from = i * 360f / dashes;
                paint.BeginPath();
                paint.Arc(center, radius, from, from + 360f / dashes * 0.5f);
                paint.Stroke();
            }
        }

        static void Pop(VisualElement element, long ms)
        {
            element.AddToClassList("pop");
            element.schedule.Execute(() => element.RemoveFromClassList("pop")).StartingIn(ms);
        }

        static void Shake(VisualElement element)
        {
            element.AddToClassList("shake");
            element.schedule.Execute(() => element.RemoveFromClassList("shake")).StartingIn(70);
            element.schedule.Execute(() => element.AddToClassList("shake-back")).StartingIn(70);
            element.schedule.Execute(() => element.RemoveFromClassList("shake-back")).StartingIn(140);
        }

        void SetKeysEnabled(bool enabled)
        {
            foreach (var key in new[] { closeKey, buyKey, upKey, downKey })
                if (enabled) key.Enable();
                else key.Disable();
        }

        void SetOthersVisible(bool visible)
        {
            foreach (var document in hiddenWhileOpen)
                if (document) document.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Play(AudioClip clip)
        {
            if (sfx && clip) sfx.PlayOneShot(clip, GameAudioSettings.ScaleSfx(1f));
        }

        static InputAction Key(string name, params string[] paths)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in paths) action.AddBinding(path);
            return action;
        }
    }
}
