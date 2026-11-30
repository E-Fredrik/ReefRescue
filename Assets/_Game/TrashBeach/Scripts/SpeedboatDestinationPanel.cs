using System;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(UIDocument))]
    public class SpeedboatDestinationPanel : MonoBehaviour
    {
        public readonly struct Option
        {
            public readonly ZoneId Zone;
            public readonly string Title;
            public readonly string Detail;
            public readonly bool Unlocked;

            public Option(ZoneId zone, string title, string detail, bool unlocked)
            {
                Zone = zone;
                Title = title;
                Detail = detail;
                Unlocked = unlocked;
            }
        }

        [SerializeField] private SwimController swim;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private long closeAnimationMs = 260;
        [SerializeField] private string heading = "Where to?";
        [SerializeField] private string eyebrow = "SPEEDBOAT";
        [SerializeField] private string cancelLabel = "Stay here";

        VisualElement screen;
        VisualElement list;
        Label title;
        Label kicker;
        Button cancel;
        Action<ZoneId> chosen;

        public bool IsOpen { get; private set; }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            screen = root.Q("boat-screen");
            list = root.Q("boat-options");
            title = root.Q<Label>("boat-title");
            kicker = root.Q<Label>("boat-eyebrow");
            cancel = root.Q<Button>("boat-cancel");
            if (cancel != null) cancel.clicked += Close;
        }

        void OnDisable()
        {
            if (cancel != null) cancel.clicked -= Close;
            if (IsOpen) Close();
        }

        public void Open(IReadOnlyList<Option> options, Action<ZoneId> onChosen)
        {
            if (IsOpen || screen == null) return;
            IsOpen = true;
            chosen = onChosen;
            ModalUiCoordinator.Register(this, Close);
            if (title != null) title.text = heading;
            if (kicker != null) kicker.text = eyebrow;
            if (cancel != null) cancel.text = cancelLabel;
            list.Clear();
            foreach (var option in options) list.Add(BuildOption(option));
            screen.RemoveFromClassList("hidden");
            screen.schedule.Execute(() => screen.EnableInClassList("open", IsOpen)).StartingIn(16);
            if (swim) swim.SetLocked(this, true);
            if (sfx) sfx.PlayOneShot(UiSounds.BoatPanelOpen, GameAudioSettings.ScaleSfx(1f));
        }

        VisualElement BuildOption(Option option)
        {
            var button = new Button { focusable = true };
            button.AddToClassList("boat-option");
            button.EnableInClassList("locked", !option.Unlocked);
            var name = new Label(option.Title);
            name.AddToClassList("boat-option-title");
            var detail = new Label(option.Detail);
            detail.AddToClassList("boat-option-detail");
            button.Add(name);
            button.Add(detail);
            button.SetEnabled(option.Unlocked);
            var zone = option.Zone;
            button.clicked += () => Choose(zone);
            return button;
        }

        void Choose(ZoneId zone)
        {
            var callback = chosen;
            Close();
            callback?.Invoke(zone);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            chosen = null;
            ModalUiCoordinator.Unregister(this);
            screen.RemoveFromClassList("open");
            screen.schedule.Execute(() =>
            {
                if (!IsOpen) screen.AddToClassList("hidden");
            }).StartingIn(closeAnimationMs);
            if (swim) swim.SetLocked(this, false);
            if (sfx) sfx.PlayOneShot(UiSounds.Close, GameAudioSettings.ScaleSfx(1f));
        }
    }
}
