using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(UIDocument))]
    public class SpillToast : MonoBehaviour
    {
        VisualElement card;
        VisualElement icon;
        Label title;
        Label detail;
        IVisualElementScheduledItem hide;
        int shownFrame = -10;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            card = root.Q("toast");
            icon = root.Q("toast-icon");
            title = root.Q<Label>("toast-title");
            detail = root.Q<Label>("toast-detail");
        }

        public void Show(string heading, string body, float seconds, Texture2D picture = null, bool warning = false)
        {
            shownFrame = Time.frameCount;
            title.text = heading;
            detail.text = body;
            icon.style.backgroundImage = picture ? new StyleBackground(picture) : new StyleBackground(StyleKeyword.Null);
            icon.EnableInClassList("hidden", !picture);
            card.EnableInClassList("warn", warning);
            card.RemoveFromClassList("show");
            card.schedule.Execute(() => card.AddToClassList("show")).StartingIn(16);
            hide?.Pause();
            hide = card.schedule.Execute(() => card.RemoveFromClassList("show")).StartingIn((long)(seconds * 1000f));
        }

        public bool ShownThisFrame => shownFrame == Time.frameCount;
    }
}
