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
            var trap = transform.Find("DrainTrashTrap");
            if (!stormDrain || !trap) return;
            var outlet = stormDrain.transform;
            trap.SetPositionAndRotation(outlet.TransformPoint(new Vector3(0f, 0.53f, 1.16f)), outlet.rotation);
            trap.localScale = new Vector3(1f, 1.62f, 1f);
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
