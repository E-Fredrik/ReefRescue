using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class Clinic : MonoBehaviour
    {
        [SerializeField] PlayerHealth health;
        [SerializeField] Wallet wallet;
        [SerializeField] SpillToast toast;
        [SerializeField] AudioSource sfx;
        [SerializeField] int fullHealCost = 60;
        [SerializeField] int minHealCost = 5;
        [SerializeField] float toastSeconds = 2.6f;
        [SerializeField] string greeting = "Welcome. Take a breath. You're doing fine.";

        void Start()
        {
            if (!health) health = FindAnyObjectByType<PlayerHealth>();
            if (!wallet) wallet = FindAnyObjectByType<Wallet>();
            if (!toast) toast = FindAnyObjectByType<SpillToast>();
        }

        public void Init(PlayerHealth playerHealth, Wallet playerWallet, SpillToast spillToast = null, AudioSource audioSource = null, int fullCost = 60, int minCost = 5)
        {
            health = playerHealth;
            wallet = playerWallet;
            toast = spillToast;
            sfx = audioSource;
            fullHealCost = fullCost;
            minHealCost = minCost;
        }

        public int CurrentCost => health ? CalculateHealCost(health.Current, health.Max, fullHealCost, minHealCost) : 0;
        public int MissingHealth => health ? Mathf.CeilToInt(Mathf.Max(0f, health.Max - health.Current)) : 0;
        public bool NeedsHealing => health && !health.IsDown && health.Current < health.Max - 0.01f;

        public static int CalculateHealCost(float currentHealth, float maxHealth, int fullCost, int minCost)
        {
            if (maxHealth <= 0f || currentHealth >= maxHealth - 0.01f) return 0;
            var missingRatio = Mathf.Clamp01((maxHealth - Mathf.Max(0f, currentHealth)) / maxHealth);
            return Mathf.Max(minCost, Mathf.RoundToInt(missingRatio * fullCost));
        }

        public string Prompt()
        {
            if (!health || !NeedsHealing) return "[E] Talk to the clinic worker";
            var cost = CurrentCost;
            if (wallet && !wallet.CanAfford(cost)) return $"[E] Pelangi Clinic · Need {cost} coins";
            return $"[E] Heal at Clinic (+{MissingHealth} HP · {cost} coins)";
        }

        public bool TryHeal()
        {
            if (!health || !NeedsHealing)
            {
                if (sfx) sfx.PlayOneShot(UiSounds.Click, GameAudioSettings.ScaleSfx(1f));
                if (toast) toast.Show("Pelangi Bay Clinic", greeting, toastSeconds, null, false);
                return false;
            }

            var cost = CurrentCost;
            var missing = MissingHealth;
            if (wallet && !wallet.CanAfford(cost))
            {
                if (sfx) sfx.PlayOneShot(SortingSounds.Buzz, GameAudioSettings.ScaleSfx(1f));
                if (toast) toast.Show("Not enough coins", $"Treatment costs {cost} coins (you have {wallet.Balance}).", toastSeconds, null, true);
                return false;
            }

            var charged = wallet ? wallet.Charge(cost) : 0;
            health.RestoreFull();
            if (sfx)
            {
                sfx.PlayOneShot(SortingSounds.Coin, GameAudioSettings.ScaleSfx(1f));
                sfx.PlayOneShot(SortingSounds.Chime, GameAudioSettings.ScaleSfx(1f));
            }
            if (toast) toast.Show("Healed at Pelangi Clinic", $"+{missing} HP restored · -{charged} coins", toastSeconds, null, false);
            return true;
        }
    }
}
