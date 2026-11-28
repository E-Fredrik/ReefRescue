using UnityEngine;

namespace ReefRescue.Reef
{
    public class LightShafts : MonoBehaviour
    {
        static readonly int BrightnessId = Shader.PropertyToID("_Brightness");

        [SerializeField, Range(0f, 2f)] private float brightness = 0.35f;
        [SerializeField] private float driftDistance = 0.8f;
        [SerializeField] private float driftSeconds = 9f;

        Renderer[] shafts;
        Vector3[] homes;
        MaterialPropertyBlock block;
        Transform eye;

        public float Brightness => brightness;

        void Awake()
        {
            shafts = GetComponentsInChildren<Renderer>();
            homes = new Vector3[shafts.Length];
            for (var i = 0; i < shafts.Length; i++) homes[i] = shafts[i].transform.localPosition;
            SetBrightness(brightness);
        }

        void LateUpdate()
        {
            if (!eye && Camera.main) eye = Camera.main.transform;
            for (var i = 0; i < shafts.Length; i++)
            {
                var shaft = shafts[i].transform;
                var phase = (Time.time / driftSeconds + i * 0.37f) * Mathf.PI * 2f;
                shaft.localPosition = homes[i] + new Vector3(Mathf.Sin(phase), 0f, Mathf.Cos(phase * 0.7f)) * driftDistance;
                if (!eye) continue;
                var toEye = eye.position - shaft.position;
                toEye.y = 0f;
                if (toEye.sqrMagnitude > 0.0001f) shaft.rotation = Quaternion.LookRotation(-toEye) * Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 4f);
            }
        }

        public void SetBrightness(float value)
        {
            brightness = Mathf.Clamp(value, 0f, 2f);
            if (shafts == null) return;
            block ??= new MaterialPropertyBlock();
            foreach (var shaft in shafts)
            {
                shaft.GetPropertyBlock(block);
                block.SetFloat(BrightnessId, brightness);
                shaft.SetPropertyBlock(block);
            }
        }
    }
}
