using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class FaceCamera : MonoBehaviour
    {
        Transform view;

        void Start()
        {
            if (Camera.main) view = Camera.main.transform;
        }

        void LateUpdate()
        {
            if (!view) return;
            var away = transform.position - view.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(away);
        }
    }
}
