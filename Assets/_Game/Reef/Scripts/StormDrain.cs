using UnityEngine;

namespace ReefRescue.Reef
{
    public class StormDrain : MonoBehaviour
    {
        [SerializeField] private ParticleSystem outflow;
        [SerializeField] private float particlesPerSecond = 14f;
        [SerializeField, Range(0f, 3f)] private float flow = 1f;

        public float Flow => flow;

        void OnEnable() => SetFlow(flow);

        public void SetFlow(float amount)
        {
            flow = Mathf.Clamp(amount, 0f, 3f);
            if (!outflow) return;
            var emission = outflow.emission;
            emission.rateOverTime = particlesPerSecond * flow;
        }
    }
}
