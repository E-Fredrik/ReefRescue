using UnityEngine;

namespace ReefRescue.Creatures
{
    public class DangerGoggles : MonoBehaviour
    {
        [SerializeField] private bool equipOnStart;

        public bool IsEquipped { get; private set; }

        void Start()
        {
            if (equipOnStart)
            {
                Equip();
            }
        }

        void OnDisable()
        {
            if (IsEquipped)
            {
                DangerVision.Set(false);
            }
        }

        void OnEnable()
        {
            if (IsEquipped)
            {
                DangerVision.Set(true);
            }
        }

        [ContextMenu("Equip")]
        public void Equip()
        {
            IsEquipped = true;
            DangerVision.Set(true);
        }

        [ContextMenu("Unequip")]
        public void Unequip()
        {
            IsEquipped = false;
            DangerVision.Set(false);
        }
    }
}
