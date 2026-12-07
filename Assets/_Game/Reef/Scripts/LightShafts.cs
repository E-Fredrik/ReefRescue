using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Reef
{
    public class LightShafts : MonoBehaviour
    {
        static readonly int BrightnessId = Shader.PropertyToID("_Brightness");

        [SerializeField, Range(0f, 2f)] private float brightness = 0.35f;
        [SerializeField] private float driftDistance = 0.8f;
        [SerializeField] private float driftSeconds = 9f;
        [SerializeField] private float waterSurfaceY = 0f;

        Renderer[] shafts;
        Vector3[] homes;
        MaterialPropertyBlock block;

        public float Brightness => brightness;

        public static bool ShouldRenderShafts(float cameraY, float surfaceY) => cameraY < surfaceY - 0.05f;

        void Awake()
        {
            shafts = GetComponentsInChildren<Renderer>();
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
                var toEye = eye.position - shaft.position;
                toEye.y = 0f;
                if (toEye.sqrMagnitude > 0.0001f) shaft.rotation = Quaternion.LookRotation(-toEye) * Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 4f);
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
            var height = SurfaceToFloorHeight(waterSurfaceY, floorY, worldHeight);
            var scale = shaft.localScale;
            scale.y *= height / worldHeight;
            shaft.localScale = scale;
            shaft.position = new Vector3(shaft.position.x, waterSurfaceY - height * 0.5f, shaft.position.z);
        }

        public void SetBrightness(float value)
        {
            brightness = Mathf.Clamp(value, 0f, 2f);
            if (shafts == null) return;
            block ??= new MaterialPropertyBlock();
            foreach (var shaft in shafts)
            {
                if (!shaft) continue;
                shaft.GetPropertyBlock(block);
                block.SetFloat(BrightnessId, brightness);
                shaft.SetPropertyBlock(block);
            }
        }
    }
}
