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
        [SerializeField] private float unhealedFogMultiplier = 1.52f;
        [SerializeField] private float healedFogMultiplier = 0.44f;
        [SerializeField] private Color unhealedFogTint = new Color(0.76f, 0.84f, 0.78f, 1f);
        [SerializeField] private Color healedFogTint = new Color(0.92f, 1.12f, 1.16f, 1f);
        [SerializeField] private float claritySmoothSpeed = 2.5f;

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
        ZoneAtmosphere[] zoneAtmospheres = System.Array.Empty<ZoneAtmosphere>();
        ZoneHealth[] zoneHealths = System.Array.Empty<ZoneHealth>();
        float currentHealedClarity;

        public static float EffectiveDensity(float baseDensity, float healedAmount, float unhealedMultiplier, float healedMultiplier) =>
            baseDensity * Mathf.Lerp(unhealedMultiplier, healedMultiplier, Mathf.Clamp01(healedAmount));

        public static ZoneId ResolveZoneAtZ(float worldZ) =>
            worldZ < 100f ? ZoneId.Lagoon : (worldZ < 188f ? ZoneId.CoralGarden : ZoneId.DropOff);

        void Start()
        {
            if (!sun) sun = RenderSettings.sun;
            CacheZones();
            var cam = ActiveCameraResolver.Current ?? viewer;
            if (enableSuspendedParticles && cam) CreateMarineSnow(cam);
        }

        void CacheZones()
        {
            zoneAtmospheres = FindObjectsByType<ZoneAtmosphere>(FindObjectsInactive.Include);
            zoneHealths = FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include);
        }

        float ResolveHealedClarityAt(float worldZ)
        {
            var zone = ResolveZoneAtZ(worldZ);
            if ((zoneAtmospheres == null || zoneAtmospheres.Length == 0) && (zoneHealths == null || zoneHealths.Length == 0))
                CacheZones();

            if (zoneAtmospheres != null)
            {
                foreach (var atm in zoneAtmospheres)
                {
                    if (atm && atm.Zone == zone)
                        return atm.HealedAmount;
                }
            }
            if (zoneHealths != null)
            {
                foreach (var zh in zoneHealths)
                {
                    if (zh && zh.Zone == zone)
                        return zh.HealedOnce ? zh.Value : 0f;
                }
            }
            return 0f;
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
            currentHealedClarity = ResolveHealedClarityAt(cam.transform.position.z);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Flat;
            cam.clearFlags = CameraClearFlags.SolidColor;
            if (marineSnow) marineSnow.Play();
        }

        void Apply(Camera cam, float depth)
        {
            var targetClarity = ResolveHealedClarityAt(cam.transform.position.z);
            currentHealedClarity = Mathf.MoveTowards(currentHealedClarity, targetClarity, Time.deltaTime * claritySmoothSpeed);

            var baseColor = settings.FogColor(depth);
            var tint = Color.Lerp(unhealedFogTint, healedFogTint, currentHealedClarity);
            var color = new Color(
                Mathf.Clamp01(baseColor.r * tint.r),
                Mathf.Clamp01(baseColor.g * tint.g),
                Mathf.Clamp01(baseColor.b * tint.b),
                1f);

            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = EffectiveDensity(settings.FogDensity(depth), currentHealedClarity, unhealedFogMultiplier, healedFogMultiplier);
            RenderSettings.ambientLight = settings.AmbientColor(depth) * Mathf.Lerp(0.84f, 1.14f, currentHealedClarity);
            cam.backgroundColor = color;
            if (sun) sun.intensity = surfaceSunIntensity * settings.SunBrightness(depth) * Mathf.Lerp(0.82f, 1.15f, currentHealedClarity);
            if (marineSnow)
            {
                var emission = marineSnow.emission;
                emission.rateOverTime = Mathf.Lerp(72f, 22f, currentHealedClarity);
            }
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
