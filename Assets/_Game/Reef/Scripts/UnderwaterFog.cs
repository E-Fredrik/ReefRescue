using UnityEngine;
using UnityEngine.Rendering;

namespace ReefRescue.Reef
{
    public class UnderwaterFog : MonoBehaviour
    {
        [SerializeField] private UnderwaterSettings settings;
        [SerializeField] private float waterSurfaceY;
        [SerializeField] private Camera viewer;
        [SerializeField] private Light sun;

        bool underwater;
        bool surfaceFog;
        FogMode surfaceFogMode;
        Color surfaceFogColor;
        float surfaceFogDensity;
        AmbientMode surfaceAmbientMode;
        Color surfaceAmbientColor;
        float surfaceSunIntensity;
        CameraClearFlags surfaceClearFlags;
        Color surfaceBackground;

        void Start()
        {
            if (!viewer) viewer = Camera.main;
            if (!sun) sun = RenderSettings.sun;
        }

        void OnDisable() => LeaveWater();

        void LateUpdate()
        {
            if (!viewer) return;
            var depth = waterSurfaceY - viewer.transform.position.y;
            if (depth <= 0f)
            {
                LeaveWater();
                return;
            }
            EnterWater();
            Apply(depth);
        }

        void EnterWater()
        {
            if (underwater) return;
            underwater = true;
            surfaceFog = RenderSettings.fog;
            surfaceFogMode = RenderSettings.fogMode;
            surfaceFogColor = RenderSettings.fogColor;
            surfaceFogDensity = RenderSettings.fogDensity;
            surfaceAmbientMode = RenderSettings.ambientMode;
            surfaceAmbientColor = RenderSettings.ambientLight;
            surfaceClearFlags = viewer.clearFlags;
            surfaceBackground = viewer.backgroundColor;
            if (sun) surfaceSunIntensity = sun.intensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Flat;
            viewer.clearFlags = CameraClearFlags.SolidColor;
        }

        void Apply(float depth)
        {
            var color = settings.FogColor(depth);
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = settings.FogDensity(depth);
            RenderSettings.ambientLight = settings.AmbientColor(depth);
            viewer.backgroundColor = color;
            if (sun) sun.intensity = surfaceSunIntensity * settings.SunBrightness(depth);
        }

        void LeaveWater()
        {
            if (!underwater) return;
            underwater = false;
            RenderSettings.fog = surfaceFog;
            RenderSettings.fogMode = surfaceFogMode;
            RenderSettings.fogColor = surfaceFogColor;
            RenderSettings.fogDensity = surfaceFogDensity;
            RenderSettings.ambientMode = surfaceAmbientMode;
            RenderSettings.ambientLight = surfaceAmbientColor;
            if (sun) sun.intensity = surfaceSunIntensity;
            if (!viewer) return;
            viewer.clearFlags = surfaceClearFlags;
            viewer.backgroundColor = surfaceBackground;
        }
    }
}
