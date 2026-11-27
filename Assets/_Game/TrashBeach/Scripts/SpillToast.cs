using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(UIDocument))]
    public class SpillToast : MonoBehaviour
    {
        VisualElement card;
        Label title;
        Label detail;
        IVisualElementScheduledItem hide;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            card = root.Q("toast");
            title = root.Q<Label>("toast-title");
            detail = root.Q<Label>("toast-detail");
        }

        public void Show(string heading, string body, float seconds)
        {
            title.text = heading;
            detail.text = body;
            card.RemoveFromClassList("show");
            card.schedule.Execute(() => card.AddToClassList("show")).StartingIn(16);
            hide?.Pause();
            hide = card.schedule.Execute(() => card.RemoveFromClassList("show")).StartingIn((long)(seconds * 1000f));
        }
    }
}
