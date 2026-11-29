using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(UIDocument))]
    public class SpillToast : MonoBehaviour
    {
        static SpillToast active;

        VisualElement card;
        VisualElement icon;
        Label title;
        Label detail;
        IVisualElementScheduledItem show;
        IVisualElementScheduledItem hide;
        int shownFrame = -10;

        public bool IsShowing { get; private set; }
        public bool IsStacked => card != null && card.ClassListContains("stacked");

        void OnEnable()
        {
            active = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            card = root.Q("toast");
            icon = root.Q("toast-icon");
            title = root.Q<Label>("toast-title");
            detail = root.Q<Label>("toast-detail");
            if (card != null) card.EnableInClassList("stacked", TrashLogPanel.AnyToastShowing);
        }

        void OnDisable()
        {
            show?.Pause();
            hide?.Pause();
            IsShowing = false;
            if (active == this) active = null;
        }

        public void Show(string heading, string body, float seconds, Texture2D picture = null, bool warning = false)
        {
            shownFrame = Time.frameCount;
            IsShowing = true;
            if (card == null) return;
            title.text = heading;
            detail.text = body;
            icon.style.backgroundImage = picture ? new StyleBackground(picture) : new StyleBackground(StyleKeyword.Null);
            icon.EnableInClassList("hidden", !picture);
            card.EnableInClassList("warn", warning);
            card.EnableInClassList("stacked", TrashLogPanel.AnyToastShowing);
            show?.Pause();
            hide?.Pause();
            card.RemoveFromClassList("show");
            show = card.schedule.Execute(() => card.AddToClassList("show")).StartingIn(16);
            hide = card.schedule.Execute(() =>
            {
                IsShowing = false;
                card.RemoveFromClassList("show");
            }).StartingIn((long)(seconds * 1000f));
        }

        public void Hide()
        {
            show?.Pause();
            hide?.Pause();
            IsShowing = false;
            if (card != null) card.RemoveFromClassList("show");
        }

        public static bool ShowActive(string heading, string body, float seconds, bool warning)
        {
            if (!active) return false;
            active.Show(heading, body, seconds, null, warning);
            return true;
        }

        public static void SetDiscoveryVisible(bool visible)
        {
            if (active && active.card != null)
                active.card.EnableInClassList("stacked", visible);
        }

        public bool ShownThisFrame => shownFrame == Time.frameCount;
    }
}
