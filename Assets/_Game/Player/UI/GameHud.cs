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
        [SerializeField] float lowOxygenPulseSeconds = 0.9f;

        VisualElement vitals;
        VisualElement oxygenFill;
        VisualElement healthFill;
        VisualElement ratingFill;
        VisualElement lowOxygen;
        VisualElement crosshair;
        VisualElement prompt;
        Label oxygenValue;
        Label healthValue;
        Label money;
        Label bag;
        Label promptKey;
        Label promptText;
        int shownOxygen = -1;
        int shownHealth = -1;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            vitals = root.Q("vitals");
            oxygenFill = root.Q("oxygen-fill");
            healthFill = root.Q("health-fill");
            ratingFill = root.Q("rating-fill");
            lowOxygen = root.Q("low-oxygen");
            crosshair = root.Q("crosshair");
            prompt = root.Q("prompt");
            oxygenValue = root.Q<Label>("oxygen-value");
            healthValue = root.Q<Label>("health-value");
            money = root.Q<Label>("money");
            bag = root.Q<Label>("bag");
            promptKey = root.Q<Label>("prompt-key");
            promptText = root.Q<Label>("prompt-text");
            SetFill(ratingFill, 0f);

            GameEvents.MoneyChanged += ShowMoney;
            GameEvents.BagChanged += ShowBag;
            GameEvents.PromptChanged += ShowPrompt;
            GameEvents.BeachRatingChanged += ShowBeachRating;
            health.Damaged += ShowDamage;
        }

        void OnDisable()
        {
            GameEvents.MoneyChanged -= ShowMoney;
            GameEvents.BagChanged -= ShowBag;
            GameEvents.PromptChanged -= ShowPrompt;
            GameEvents.BeachRatingChanged -= ShowBeachRating;
            if (health) health.Damaged -= ShowDamage;
        }

        void Update()
        {
            SetFill(oxygenFill, oxygen.Normalized);
            SetFill(healthFill, health.Normalized);
            ShowPercent(oxygenValue, oxygen.Normalized, ref shownOxygen);
            ShowPercent(healthValue, health.Normalized, ref shownHealth);

            var low = oxygen.LowAmount > 0f;
            var pulse = low && Mathf.Repeat(Time.unscaledTime, lowOxygenPulseSeconds) < lowOxygenPulseSeconds * 0.5f;
            lowOxygen.EnableInClassList("show", low);
            lowOxygen.EnableInClassList("pulse", pulse);
            oxygenFill.EnableInClassList("pulse", pulse);
        }

        void ShowMoney(int amount)
        {
            money.text = MoneyText(amount);
            Bump(money);
        }

        void ShowBag(int count, int capacity)
        {
            bag.text = BagText(count, capacity);
            Bump(bag);
        }

        void ShowBeachRating(float rating) => SetFill(ratingFill, rating / GameEvents.MaxBeachRating);

        void ShowPrompt(string text)
        {
            var (key, label) = SplitPrompt(text);
            var visible = !string.IsNullOrEmpty(label);
            if (visible)
            {
                promptKey.text = key;
                promptKey.EnableInClassList("hidden", string.IsNullOrEmpty(key));
                promptText.text = label;
            }
            prompt.EnableInClassList("show", visible);
            crosshair.EnableInClassList("aim", visible);
        }

        void ShowDamage(float amount)
        {
            vitals.AddToClassList("hurt");
            vitals.AddToClassList("shake");
            healthFill.AddToClassList("flash");
            vitals.schedule.Execute(() => vitals.RemoveFromClassList("shake")).StartingIn(90);
            healthFill.schedule.Execute(() => healthFill.RemoveFromClassList("flash")).StartingIn(160);
            vitals.schedule.Execute(() => vitals.RemoveFromClassList("hurt")).StartingIn(400);
        }

        static void Bump(VisualElement element)
        {
            element.AddToClassList("bump");
            element.schedule.Execute(() => element.RemoveFromClassList("bump")).StartingIn(150);
        }

        static void ShowPercent(Label label, float normalized, ref int shown)
        {
            var percent = Mathf.RoundToInt(FillPercent(normalized));
            if (percent == shown) return;
            shown = percent;
            label.text = $"{percent}%";
        }

        static void SetFill(VisualElement fill, float normalized) =>
            fill.style.width = Length.Percent(FillPercent(normalized));

        public static float FillPercent(float normalized) => Mathf.Clamp01(normalized) * 100f;

        public static string MoneyText(int amount) => Mathf.Max(0, amount).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        public static string BagText(int count, int capacity) => $"Bag {count}/{capacity}";

        public static (string key, string text) SplitPrompt(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt)) return (string.Empty, string.Empty);
            var trimmed = prompt.Trim();
            var close = trimmed.IndexOf(']');
            if (trimmed[0] != '[' || close < 2) return (string.Empty, trimmed);
            return (trimmed.Substring(1, close - 1).Trim(), trimmed.Substring(close + 1).Trim());
        }
    }
}
