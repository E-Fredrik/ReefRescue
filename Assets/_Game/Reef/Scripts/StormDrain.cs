using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Reef
{
    public class StormDrain : MonoBehaviour
    {
        [SerializeField] private ParticleSystem outflow;
        [SerializeField] private float particlesPerSecond = 14f;
        [SerializeField, Range(0f, 3f)] private float flow = 1f;
        [SerializeField] private float waterSurfaceY = 0f;

        ParticleSystemRenderer outflowRenderer;

        public float Flow => flow;

        public static bool ShouldRenderOutflow(float cameraY, float surfaceY, float currentFlow) =>
            cameraY < surfaceY - 0.05f && currentFlow > 0.001f;

        void Awake()
        {
            if (outflow) outflowRenderer = outflow.GetComponent<ParticleSystemRenderer>();
        }

        void OnEnable()
        {
            if (!outflowRenderer && outflow) outflowRenderer = outflow.GetComponent<ParticleSystemRenderer>();
            SetFlow(flow);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !outflowRenderer) return;
            var cam = ActiveCameraResolver.Current;
            outflowRenderer.enabled = ShouldRenderOutflow(cam ? cam.transform.position.y : -1f, waterSurfaceY, flow);
        }

        public void SetFlow(float amount)
        {
            flow = Mathf.Clamp(amount, 0f, 3f);
            if (!outflow) return;
            var emission = outflow.emission;
            emission.rateOverTime = particlesPerSecond * flow;
            if (flow <= 0.001f)
                outflow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (!outflow.isPlaying)
                outflow.Play();
        }
    }
}
