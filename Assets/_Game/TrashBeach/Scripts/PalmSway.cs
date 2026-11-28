using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class PalmSway : MonoBehaviour
    {
        [SerializeField] private float swayAngle = 2.4f;
        [SerializeField] private float swaySpeed = 0.85f;

        Quaternion baseRot;
        float phase;

        void Awake()
        {
            baseRot = transform.localRotation;
            phase = (Mathf.Abs(transform.position.x * 0.37f + transform.position.z * 0.53f) % (Mathf.PI * 2f));
        }

        void Update()
        {
            var t = Time.time * swaySpeed + phase;
            var tiltX = Mathf.Sin(t) * swayAngle;
            var tiltZ = Mathf.Cos(t * 0.77f) * (swayAngle * 0.7f);
            transform.localRotation = baseRot * Quaternion.Euler(tiltX, 0f, tiltZ);
        }
    }
}
