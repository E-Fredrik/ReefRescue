using ReefRescue.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(UIDocument))]
    public class GameHud : MonoBehaviour
    {
        [SerializeField] OxygenTank oxygen;
        [SerializeField] PlayerHealth health;

        VisualElement oxygenFill;
        VisualElement healthFill;
        VisualElement ratingFill;
        Label money;
        Label bag;
        Label prompt;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            oxygenFill = root.Q("oxygen-fill");
            healthFill = root.Q("health-fill");
            ratingFill = root.Q("rating-fill");
            money = root.Q<Label>("money");
            bag = root.Q<Label>("bag");
            prompt = root.Q<Label>("prompt");
            SetFill(ratingFill, 0f);

            GameEvents.MoneyChanged += ShowMoney;
            GameEvents.BagChanged += ShowBag;
            GameEvents.PromptChanged += ShowPrompt;
            GameEvents.BeachRatingChanged += ShowBeachRating;
        }

        void OnDisable()
        {
            GameEvents.MoneyChanged -= ShowMoney;
            GameEvents.BagChanged -= ShowBag;
            GameEvents.PromptChanged -= ShowPrompt;
            GameEvents.BeachRatingChanged -= ShowBeachRating;
        }

        void Update()
        {
            SetFill(oxygenFill, oxygen.Normalized);
            SetFill(healthFill, health.Normalized);
        }

        void ShowMoney(int amount) => money.text = MoneyText(amount);

        void ShowBag(int count, int capacity) => bag.text = BagText(count, capacity);

        void ShowBeachRating(float rating) => SetFill(ratingFill, rating / GameEvents.MaxBeachRating);

        void ShowPrompt(string text)
        {
            prompt.text = text;
            prompt.EnableInClassList("hidden", string.IsNullOrEmpty(text));
        }

        static void SetFill(VisualElement fill, float normalized) =>
            fill.style.width = Length.Percent(FillPercent(normalized));

        public static float FillPercent(float normalized) => Mathf.Clamp01(normalized) * 100f;

        public static string MoneyText(int amount) => Mathf.Max(0, amount).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public static string BagText(int count, int capacity) => $"Bag {count}/{capacity}";
    }
}
