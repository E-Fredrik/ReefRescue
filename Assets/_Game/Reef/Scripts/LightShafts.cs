using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Reef
{
    public class LightShafts : MonoBehaviour
    {
        static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        static readonly int SeedId = Shader.PropertyToID("_Seed");

        [SerializeField, Range(0f, 2f)] private float brightness = 0.35f;
        [SerializeField] private float driftDistance = 0.8f;
        [SerializeField] private float driftSeconds = 9f;
        [SerializeField] private float waterSurfaceY = 0f;
        [SerializeField] private Vector2 sunTiltDegrees = new Vector2(-26f, -14f);

        Renderer[] shafts;
        Vector3[] homes;
        MaterialPropertyBlock block;
        Vector3 axis = Vector3.up;

        public float Brightness => brightness;

        public static bool ShouldRenderShafts(float cameraY, float surfaceY) => cameraY < surfaceY - 0.05f;

        void Awake()
        {
            shafts = GetComponentsInChildren<Renderer>();
            axis = SunAxis(sunTiltDegrees);
            homes = new Vector3[shafts.Length];
            for (var i = 0; i < shafts.Length; i++)
            {
                HangFromSurface(shafts[i].transform);
                homes[i] = shafts[i].transform.localPosition;
            }
            SetBrightness(brightness);
        }

        void LateUpdate()
        {
            var cam = ActiveCameraResolver.Current;
            var eye = cam ? cam.transform : null;
            var show = eye == null || ShouldRenderShafts(eye.position.y, waterSurfaceY);
            for (var i = 0; i < shafts.Length; i++)
            {
                if (!shafts[i]) continue;
                shafts[i].enabled = show;
                if (!show) continue;
                var shaft = shafts[i].transform;
                var phase = (Time.time / driftSeconds + i * 0.37f) * Mathf.PI * 2f;
                shaft.localPosition = homes[i] + new Vector3(Mathf.Sin(phase), 0f, Mathf.Cos(phase * 0.7f)) * driftDistance;
                if (!eye) continue;
                var away = Vector3.ProjectOnPlane(shaft.position - eye.position, axis);
                if (away.sqrMagnitude > 0.0001f) shaft.rotation = Quaternion.LookRotation(away, axis);
            }
        }

        public static float SurfaceToFloorHeight(float surfaceY, float floorY, float fallbackHeight) =>
            floorY < surfaceY ? surfaceY - floorY : fallbackHeight;

        void HangFromSurface(Transform shaft)
        {
            var worldHeight = Mathf.Abs(shaft.lossyScale.y);
            if (worldHeight < 0.0001f) return;
            var floorY = float.MaxValue;
            var origin = new Vector3(shaft.position.x, waterSurfaceY - 0.05f, shaft.position.z);
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore))
                floorY = Mathf.Min(floorY, hit.point.y);
            var height = SurfaceToFloorHeight(waterSurfaceY, floorY, worldHeight) / Mathf.Max(0.2f, axis.y);
            var scale = shaft.localScale;
            scale.y *= height / worldHeight;
            shaft.localScale = scale;
            shaft.position = new Vector3(shaft.position.x, waterSurfaceY, shaft.position.z) - axis * (height * 0.5f);
            shaft.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, axis), axis);
        }

        public static Vector3 SunAxis(Vector2 tiltDegrees) => Quaternion.Euler(tiltDegrees.x, 0f, tiltDegrees.y) * Vector3.up;

        public void SetBrightness(float value)
        {
            brightness = Mathf.Clamp(value, 0f, 2f);
            if (shafts == null) return;
            block ??= new MaterialPropertyBlock();
            for (var i = 0; i < shafts.Length; i++)
            {
                var shaft = shafts[i];
                if (!shaft) continue;
                shaft.GetPropertyBlock(block);
                block.SetFloat(BrightnessId, brightness);
                block.SetFloat(SeedId, i * 0.618f % 1f);
                shaft.SetPropertyBlock(block);
            }
        }
    }
}
