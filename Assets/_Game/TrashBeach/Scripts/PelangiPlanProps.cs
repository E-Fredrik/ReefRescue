using ReefRescue.Reef;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class PelangiPlanProps : MonoBehaviour
    {
        [SerializeField] private GameObject[] props;
        [SerializeField] private StormDrain stormDrain;

        public bool IsShown { get; private set; }

        void Awake() => Apply(false);

        public void SetTargets(GameObject[] planProps, StormDrain drain)
        {
            props = planProps;
            stormDrain = drain;
        }

        public void Show(bool visible) => Apply(visible);

        void Apply(bool visible)
        {
            IsShown = visible;
            if (props != null)
            {
                foreach (var prop in props)
                    if (prop) prop.SetActive(visible);
            }
            if (stormDrain && Application.isPlaying)
                stormDrain.SetFlow(visible ? 0f : 1f);
        }
    }
}
