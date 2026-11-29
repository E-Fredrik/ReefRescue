using ReefRescue.Core;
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
        [SerializeField] private GameObject[] hideWhenUnderwater = new GameObject[0];
        [SerializeField] private GameObject[] hideModelsWhenUnderwater = new GameObject[0];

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
        Camera activeCamera;
        ParticleSystem marineSnow;
        Material particleMaterial;

        void Start()
        {
            if (!sun) sun = RenderSettings.sun;
            var cam = ActiveCameraResolver.Current ?? viewer;
            if (enableSuspendedParticles && cam) CreateMarineSnow(cam);
        }

        void OnDisable() => LeaveWater();

        void OnDestroy()
        {
            if (particleMaterial) Destroy(particleMaterial);
        }

        void LateUpdate()
        {
            var cam = ActiveCameraResolver.Current ?? viewer;
            if (!cam) return;

            if (cam != activeCamera)
                SwitchCamera(cam);

            var depth = waterSurfaceY - cam.transform.position.y;
            if (depth <= 0f)
            {
                LeaveWater();
                return;
            }
            EnterWater(cam);
            Apply(cam, depth);
        }

        void SwitchCamera(Camera nextCam)
        {
            if (underwater && activeCamera)
            {
                activeCamera.clearFlags = surfaceClearFlags;
                activeCamera.backgroundColor = surfaceBackground;
            }
            activeCamera = nextCam;
            if (underwater && activeCamera)
            {
                surfaceClearFlags = activeCamera.clearFlags;
                surfaceBackground = activeCamera.backgroundColor;
                activeCamera.clearFlags = CameraClearFlags.SolidColor;
            }
            if (enableSuspendedParticles && activeCamera)
            {
                if (!marineSnow) CreateMarineSnow(activeCamera);
                else
                {
                    marineSnow.transform.SetParent(activeCamera.transform, false);
                    marineSnow.transform.localPosition = new Vector3(0f, 0f, 4f);
                }
            }
        }

        void CreateMarineSnow(Camera targetCam)
        {
            var go = new GameObject("UnderwaterMarineSnow");
            go.transform.SetParent(targetCam.transform, false);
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
                MakeTransparent(particleMaterial);
                SoftParticles.Soften(particleMaterial);
                renderer.sharedMaterial = particleMaterial;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            marineSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        static void MakeTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        void EnterWater(Camera cam)
        {
            if (underwater) return;
            underwater = true;
            SetAboveWaterVisible(false);
            activeCamera = cam;
            surfaceFog = RenderSettings.fog;
            surfaceFogMode = RenderSettings.fogMode;
            surfaceFogColor = RenderSettings.fogColor;
            surfaceFogDensity = RenderSettings.fogDensity;
            surfaceAmbientMode = RenderSettings.ambientMode;
            surfaceAmbientColor = RenderSettings.ambientLight;
            surfaceClearFlags = cam.clearFlags;
            surfaceBackground = cam.backgroundColor;
            if (sun) surfaceSunIntensity = sun.intensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Flat;
            cam.clearFlags = CameraClearFlags.SolidColor;
            if (marineSnow) marineSnow.Play();
        }

        void Apply(Camera cam, float depth)
        {
            var color = settings.FogColor(depth);
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = settings.FogDensity(depth);
            RenderSettings.ambientLight = settings.AmbientColor(depth);
            cam.backgroundColor = color;
            if (sun) sun.intensity = surfaceSunIntensity * settings.SunBrightness(depth);
        }

        void LeaveWater()
        {
            if (!underwater) return;
            underwater = false;
            SetAboveWaterVisible(true);
            RenderSettings.fog = surfaceFog;
            RenderSettings.fogMode = surfaceFogMode;
            RenderSettings.fogColor = surfaceFogColor;
            RenderSettings.fogDensity = surfaceFogDensity;
            RenderSettings.ambientMode = surfaceAmbientMode;
            RenderSettings.ambientLight = surfaceAmbientColor;
            if (sun) sun.intensity = surfaceSunIntensity;
            if (marineSnow) marineSnow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!activeCamera) return;
            activeCamera.clearFlags = surfaceClearFlags;
            activeCamera.backgroundColor = surfaceBackground;
        }

        void SetAboveWaterVisible(bool visible)
        {
            foreach (var go in hideWhenUnderwater)
                if (go) go.SetActive(visible);
            foreach (var go in hideModelsWhenUnderwater)
            {
                if (!go) continue;
                foreach (var model in go.GetComponentsInChildren<Renderer>(true))
                    model.forceRenderingOff = !visible;
            }
        }
    }
}
