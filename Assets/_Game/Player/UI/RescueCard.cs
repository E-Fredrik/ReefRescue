using System.Collections;
using ReefRescue.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(UIDocument))]
    public class RescueCard : MonoBehaviour
    {
        [SerializeField] long closeAnimationMs = 350;

        VisualElement card;
        VisualElement fade;
        VisualElement heart;
        Label title;
        Label fee;
        Label bag;
        Label spill;
        int bagCapacity;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            card = root.Q("rescue-card");
            fade = root.Q("rescue-fade");
            heart = root.Q(className: "rescue-heart");
            title = root.Q<Label>("rescue-title");
            fee = root.Q<Label>("rescue-fee");
            bag = root.Q<Label>("rescue-bag");
            spill = root.Q<Label>("rescue-spill");
            GameEvents.BagChanged += RememberCapacity;
        }

        void OnDisable() => GameEvents.BagChanged -= RememberCapacity;

        void RememberCapacity(int count, int capacity) => bagCapacity = capacity;

        public IEnumerator Fade(float target, float seconds)
        {
            var from = fade.style.opacity.value;
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                fade.style.opacity = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            fade.style.opacity = target;
        }

        public void Show(BlackoutCause cause, int charged, int spilled, bool harborCrew = false)
        {
            if (title != null) title.text = harborCrew ? "The harbor crew brought you ashore" : "Back on shore";
            fee.text = FeeText(charged);
            bag.text = $"0/{bagCapacity}";
            spill.text = SpillText(spilled);
            spill.EnableInClassList("hidden", spilled <= 0);
            card.RemoveFromClassList("hidden");
            card.schedule.Execute(() => card.AddToClassList("open")).StartingIn(16);
            fee.schedule.Execute(() => fee.AddToClassList("bump")).StartingIn(450);
            fee.schedule.Execute(() => fee.RemoveFromClassList("bump")).StartingIn(650);
            heart.schedule.Execute(() => heart.AddToClassList("beat")).StartingIn(300);
            heart.schedule.Execute(() => heart.RemoveFromClassList("beat")).StartingIn(450);
        }

        public void Hide()
        {
            card.RemoveFromClassList("open");
            card.schedule.Execute(() =>
            {
                if (!card.ClassListContains("open")) card.AddToClassList("hidden");
            }).StartingIn(closeAnimationMs);
        }

        public static string FeeText(int charged) => charged > 0 ? $"−{charged}" : "Free";

        public static string SpillText(int spilled) => spilled switch
        {
            <= 0 => string.Empty,
            1 => "You can collect the spilled item on the seabed.",
            _ => $"You can collect the {spilled} spilled items on the seabed."
        };
    }
}
