using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(UIDocument))]
    public class StationPanel : MonoBehaviour
    {
        static readonly BinType[] BinOrder = { BinType.Plastic, BinType.Metal, BinType.Glass, BinType.Hazardous };

        [SerializeField] private SortingSettings settings;
        [SerializeField] private SwimController swim;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private UIDocument[] hiddenWhileOpen;
        [SerializeField] private long closeAnimationMs = 300;
        [SerializeField] private float inputDelaySeconds = 0.15f;

        VisualElement screen;
        VisualElement binsSection;
        VisualElement bargeSection;
        VisualElement itemIcon;
        VisualElement result;
        Label eyebrow;
        Label title;
        Label bagCount;
        Label itemEyebrow;
        Label itemName;
        Label itemHint;
        Label resultTitle;
        Label resultCoins;
        Label resultDetail;
        Label resultFact;
        Label payout;
        Label dumpTitle;
        Label dumpSub;
        Button dump;
        readonly Button[] binButtons = new Button[4];
        readonly InputAction[] binKeys = new InputAction[4];
        InputAction closeKey;
        InputAction dumpKey;
        TrashCollector user;
        StationKind kind;
        float openedAt;
        int closedFrame = -10;

        public bool IsOpen { get; private set; }
        public bool JustClosed => Time.frameCount - closedFrame <= 1;

        void Awake()
        {
            closeKey = Key("Close", "<Keyboard>/e", "<Keyboard>/backspace", "<Gamepad>/buttonEast");
            dumpKey = Key("Dump", "<Keyboard>/enter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            closeKey.performed += _ => { if (Ready) Close(); };
            dumpKey.performed += _ => { if (Ready) Dump(); };
            for (var i = 0; i < binKeys.Length; i++)
            {
                var bin = BinOrder[i];
                binKeys[i] = Key("Bin" + (i + 1), "<Keyboard>/" + (i + 1), "<Keyboard>/numpad" + (i + 1));
                binKeys[i].performed += _ => { if (Ready) SortInto(bin); };
            }
        }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            screen = root.Q("station-screen");
            binsSection = root.Q("bins-section");
            bargeSection = root.Q("barge-section");
            itemIcon = root.Q("item-icon");
            result = root.Q("result");
            eyebrow = root.Q<Label>("eyebrow");
            title = root.Q<Label>("title");
            bagCount = root.Q<Label>("bag-count");
            itemEyebrow = root.Q<Label>("item-eyebrow");
            itemName = root.Q<Label>("item-name");
            itemHint = root.Q<Label>("item-hint");
            resultTitle = root.Q<Label>("result-title");
            resultCoins = root.Q<Label>("result-coins");
            resultDetail = root.Q<Label>("result-detail");
            resultFact = root.Q<Label>("result-fact");
            payout = root.Q<Label>("payout");
            dumpTitle = root.Q<Label>("dump-title");
            dumpSub = root.Q<Label>("dump-sub");
            dump = root.Q<Button>("dump");
            dump.focusable = false;
            dump.clicked += Dump;
            var closeBtn = root.Q<Button>("close");
            closeBtn.focusable = false;
            closeBtn.clicked += Close;

            for (var i = 0; i < BinOrder.Length; i++)
            {
                var bin = BinOrder[i];
                var info = settings.Bin(bin);
                var button = binButtons[i] = root.Q<Button>("bin-" + bin.ToString().ToLowerInvariant());
                button.focusable = false;
                button.Q<Label>(className: "bin-label").text = info.Label;
                if (info.Icon) button.Q(className: "bin-icon").style.backgroundImage = new StyleBackground(info.Icon);
                button.clicked += () => SortInto(bin);
            }
        }

        void OnDisable()
        {
            if (IsOpen) Close();
        }

        void OnDestroy()
        {
            closeKey.Dispose();
            dumpKey.Dispose();
            foreach (var key in binKeys) key.Dispose();
        }

        bool Ready => IsOpen && Time.unscaledTime - openedAt >= inputDelaySeconds;

        public void Open(StationKind stationKind, TrashCollector collector)
        {
            if (IsOpen || !collector) return;
            IsOpen = true;
            ModalUiCoordinator.Register(this, Close);
            openedAt = Time.unscaledTime;
            kind = stationKind;
            user = collector;

            var barge = kind == StationKind.Barge;
            eyebrow.text = barge ? settings.BargeEyebrow : settings.RecycleEyebrow;
            title.text = barge ? settings.BargeTitle : settings.RecycleTitle;
            binsSection.EnableInClassList("hidden", barge);
            bargeSection.EnableInClassList("hidden", !barge);
            itemEyebrow.EnableInClassList("hidden", barge);
            result.AddToClassList("hidden");
            result.RemoveFromClassList("show");
            Refresh();

            screen.RemoveFromClassList("hidden");
            screen.schedule.Execute(() => screen.EnableInClassList("open", IsOpen)).StartingIn(16);
            SetOthersVisible(false);
            if (swim) swim.SetLocked(this, true);
            SetKeysEnabled(true);
            Play(UiSounds.StationOpen);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            ModalUiCoordinator.Unregister(this);
            closedFrame = Time.frameCount;
            screen.RemoveFromClassList("open");
            screen.schedule.Execute(() => { if (!IsOpen) screen.AddToClassList("hidden"); }).StartingIn(closeAnimationMs);
            SetKeysEnabled(false);
            SetOthersVisible(true);
            if (swim) swim.SetLocked(this, false);
            Play(UiSounds.Close);
        }

        void SortInto(BinType bin)
        {
            if (!IsOpen || kind != StationKind.Recycling || user.Bag.Count == 0 || itemIcon.ClassListContains("drop")) return;
            var outcome = settings.Sort(user.Bag, bin);
            user.Wallet.Add(outcome.Pay);
            GameEvents.RaiseTrashSorted(bin, outcome.Correct);
            user.RaiseBagChanged();

            var name = outcome.Item.DisplayName;
            if (outcome.Correct)
                ShowResult(settings.CorrectTitle, outcome.Pay, settings.CorrectDetail(name, outcome.Bonus), settings.Bin(bin).Fact, true);
            else
                ShowResult(settings.WrongTitle, outcome.Pay, settings.WrongDetail(name, settings.Bin(outcome.Item.Bin).Label), settings.Bin(outcome.Item.Bin).Fact, false);
            Play(outcome.Correct ? SortingSounds.Chime : SortingSounds.Buzz);
            if (outcome.Pay > 0) Play(SortingSounds.Coin);
            HitBin(binButtons[System.Array.IndexOf(BinOrder, bin)], outcome.Correct);
            DropItem();
        }

        void HitBin(VisualElement button, bool good)
        {
            if (good)
            {
                button.AddToClassList("hit-good");
                button.schedule.Execute(() => button.RemoveFromClassList("hit-good")).StartingIn(350);
                return;
            }
            button.AddToClassList("hit-bad");
            button.schedule.Execute(() => button.RemoveFromClassList("hit-bad")).StartingIn(80);
            button.schedule.Execute(() => button.AddToClassList("hit-bad-back")).StartingIn(80);
            button.schedule.Execute(() => button.RemoveFromClassList("hit-bad-back")).StartingIn(160);
        }

        void DropItem()
        {
            bagCount.text = settings.BagCount(user.Bag.Count, user.Bag.Capacity);
            itemIcon.AddToClassList("drop");
            itemIcon.schedule.Execute(() =>
            {
                if (user) Refresh();
                itemIcon.RemoveFromClassList("drop");
            }).StartingIn(250);
        }

        void Dump()
        {
            if (!IsOpen || kind != StationKind.Barge || user.Bag.Count == 0) return;
            var count = user.Bag.Count;
            var pay = settings.Dump(user.Bag);
            user.Wallet.Add(pay);
            GameEvents.RaiseTrashDumped(count);
            user.RaiseBagChanged();
            ShowResult(settings.DumpedTitle, pay, settings.DumpedDetail(count), string.Empty, false);
            if (pay > 0) Play(BeachSounds.QuickDump);
            Refresh();
        }

        void Refresh()
        {
            var bag = user.Bag;
            var next = bag.Count > 0 ? bag.Items[0] : null;
            bagCount.text = settings.BagCount(bag.Count, bag.Capacity);

            if (kind == StationKind.Barge)
            {
                var pay = settings.DumpPay(bag.Items);
                itemName.text = settings.BargeItems(bag.Count);
                itemHint.text = bag.Count > 0 ? settings.DumpHint : settings.NothingToDump;
                itemIcon.style.backgroundImage = StyleKeyword.Null;
                itemIcon.EnableInClassList("barge-icon", true);
                payout.text = settings.Payout(pay);
                dumpTitle.text = settings.DumpButton(bag.Count);
                dumpSub.text = settings.DumpButtonSub(pay);
                dump.SetEnabled(bag.Count > 0);
                return;
            }

            itemIcon.EnableInClassList("barge-icon", false);
            itemEyebrow.text = settings.NextItem;
            itemName.text = next ? next.DisplayName : settings.AllSortedTitle;
            itemHint.text = next ? settings.ChooseBin : settings.AllSortedHint;
            itemIcon.style.backgroundImage = next && next.Icon ? new StyleBackground(next.Icon) : StyleKeyword.Null;
            foreach (var button in binButtons) button.SetEnabled(next);
        }

        void ShowResult(string heading, int pay, string detail, string fact, bool good)
        {
            resultTitle.text = heading;
            resultCoins.text = settings.Coins(pay);
            resultDetail.text = detail;
            resultFact.text = fact;
            resultFact.EnableInClassList("hidden", string.IsNullOrEmpty(fact));
            result.EnableInClassList("good", good);
            result.RemoveFromClassList("hidden");
            result.RemoveFromClassList("show");
            result.schedule.Execute(() => result.AddToClassList("show")).StartingIn(16);
        }

        void SetKeysEnabled(bool enabled)
        {
            if (enabled)
            {
                closeKey.Enable();
                dumpKey.Enable();
                foreach (var key in binKeys) key.Enable();
                return;
            }
            closeKey.Disable();
            dumpKey.Disable();
            foreach (var key in binKeys) key.Disable();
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
