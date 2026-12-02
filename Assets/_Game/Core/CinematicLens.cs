using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ReefRescue.Core
{
    public class CinematicLens : MonoBehaviour
    {
        const float HoldSeconds = 0.15f;
        const float FadeSeconds = 0.6f;

        static CinematicLens instance;

        Volume volume;
        VolumeProfile profile;
        DepthOfField depthOfField;
        float lastRequest = -10f;
        float targetDistance = 8f;
        float shownDistance = 8f;

        public static float Weight => instance && instance.volume ? instance.volume.weight : 0f;

        public static void Focus(Camera cam, Vector3 point)
        {
            if (!Application.isPlaying || !cam) return;
            if (!instance) instance = new GameObject("CinematicLens").AddComponent<CinematicLens>();
            instance.Request(cam, point);
        }

        void Awake()
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            depthOfField = profile.Add<DepthOfField>(true);
            depthOfField.mode.Override(DepthOfFieldMode.Bokeh);
            depthOfField.focalLength.Override(42f);
            depthOfField.aperture.Override(4.5f);
            depthOfField.focusDistance.Override(shownDistance);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.55f);
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
        }

        void Request(Camera cam, Vector3 point)
        {
            lastRequest = Time.unscaledTime;
            targetDistance = Mathf.Max(0.6f, Vector3.Distance(cam.transform.position, point));
            if (volume.weight <= 0.001f) shownDistance = targetDistance;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data && !data.renderPostProcessing) data.renderPostProcessing = true;
        }

        void LateUpdate()
        {
            var wanted = Time.unscaledTime - lastRequest < HoldSeconds ? 1f : 0f;
            volume.weight = Mathf.MoveTowards(volume.weight, wanted, Time.unscaledDeltaTime / FadeSeconds);
            shownDistance = Mathf.Lerp(shownDistance, targetDistance, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 5f));
            depthOfField.focusDistance.value = shownDistance;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (profile) Destroy(profile);
        }
    }
}
