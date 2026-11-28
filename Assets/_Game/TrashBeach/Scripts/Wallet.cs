using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class Wallet : MonoBehaviour
    {
        [SerializeField, Min(0)] private int balance;

        public int Balance => balance;

        void Start() => GameEvents.RaiseMoneyChanged(balance);

        public bool CanAfford(int amount) => amount <= balance;

        public void Add(int amount)
        {
            if (amount <= 0) return;
            balance += amount;
            GameEvents.RaiseMoneyChanged(balance);
        }

        public void SetBalance(int amount)
        {
            balance = Mathf.Max(0, amount);
            GameEvents.RaiseMoneyChanged(balance);
        }

        public int Charge(int amount)
        {
            var charged = Mathf.Clamp(amount, 0, balance);
            if (charged == 0) return 0;
            balance -= charged;
            GameEvents.RaiseMoneyChanged(balance);
            return charged;
        }
    }
}
