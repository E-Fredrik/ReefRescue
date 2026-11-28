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
        [SerializeField] private bool enableSuspendedParticles = true;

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
        ParticleSystem marineSnow;
        Material particleMaterial;

        void Start()
        {
            if (!viewer) viewer = Camera.main;
            if (!sun) sun = RenderSettings.sun;
            if (enableSuspendedParticles && viewer) CreateMarineSnow();
        }

        void OnDisable() => LeaveWater();

        void OnDestroy()
        {
            if (particleMaterial) Destroy(particleMaterial);
        }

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

        void CreateMarineSnow()
        {
            var go = new GameObject("UnderwaterMarineSnow");
            go.transform.SetParent(viewer.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 4f);

            marineSnow = go.AddComponent<ParticleSystem>();
            var main = marineSnow.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 0.96f, 0.96f, 0.35f),
                new Color(0.55f, 0.88f, 0.92f, 0.16f));

            var emission = marineSnow.emission;
            emission.rateOverTime = 48f;

            var shape = marineSnow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 7f, 11f);

            var vel = marineSnow.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.10f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader)
            {
                particleMaterial = new Material(shader);
                if (particleMaterial.HasProperty("_BaseColor"))
                    particleMaterial.SetColor("_BaseColor", new Color(0.8f, 0.96f, 0.96f, 0.45f));
                renderer.sharedMaterial = particleMaterial;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            marineSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            if (marineSnow) marineSnow.Play();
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
            if (marineSnow) marineSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!viewer) return;
            viewer.clearFlags = surfaceClearFlags;
            viewer.backgroundColor = surfaceBackground;
        }
    }
}
