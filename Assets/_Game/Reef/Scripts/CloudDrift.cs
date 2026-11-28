using UnityEngine;

namespace ReefRescue.Reef
{
    public class CloudDrift : MonoBehaviour
    {
        [SerializeField] float speed = 1.1f;
        [SerializeField] float wrapHalfWidth = 340f;

        public void Configure(float driftSpeed, float halfWidth)
        {
            speed = driftSpeed;
            wrapHalfWidth = Mathf.Max(10f, halfWidth);
        }

        void Update()
        {
            if (Mathf.Approximately(speed, 0f)) return;
            var pos = transform.position;
            pos.x += speed * Time.deltaTime;
            if (pos.x > wrapHalfWidth) pos.x = -wrapHalfWidth;
            else if (pos.x < -wrapHalfWidth) pos.x = wrapHalfWidth;
            transform.position = pos;
        }
    }
}
