using ReefRescue.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.Reef
{
    public class ZoneAtmosphere : MonoBehaviour
    {
        [SerializeField] private ZoneId zone;
        [SerializeField] private Volume healedVolume;
        [SerializeField, Range(0f, 1f)] private float healedAmount;

        public ZoneId Zone => zone;
        public float HealedAmount => healedAmount;

        void OnEnable() => SetHealed(healedAmount);

        void OnValidate() => SetHealed(healedAmount);

        public void SetHealed(float amount)
        {
            healedAmount = Mathf.Clamp01(amount);
            if (healedVolume) healedVolume.weight = healedAmount;
        }
    }
}
