using UnityEngine;

namespace ReefRescue.Player
{
    public class RescuePovController : MonoBehaviour
    {
        Transform rig;
        Transform towCamera;
        Transform ivan;
        Transform rescueFloat;
        AudioSource audioSource;
        Vector3 startPos;
        Vector3 endPos;
        float duration;
        float elapsed;
        float strokeTimer;
        bool active;

        public bool IsPlaying => active;

        void Awake()
        {
            rig = transform.Find("Rig");
            if (rig)
            {
                towCamera = rig.Find("TowCamera");
                ivan = rig.Find("Ivan");
                rescueFloat = rig.Find("RescueFloat");
            }
            audioSource = GetComponent<AudioSource>();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        public void BeginTow(Vector3 fromWorld, Vector3 shoreWorld, float towSeconds)
        {
            active = true;
            elapsed = 0f;
            strokeTimer = 0.25f;
            duration = Mathf.Max(1.5f, towSeconds);
            startPos = new Vector3(fromWorld.x, -0.05f, fromWorld.z);
            var shallowShoreZ = Mathf.Min(fromWorld.z - 2f, shoreWorld.z + 10.5f);
            endPos = new Vector3(shoreWorld.x * 0.65f + fromWorld.x * 0.35f, 0.12f, Mathf.Max(shallowShoreZ, 0.5f));
            transform.position = startPos;
            var dir = endPos - startPos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            if (rig) rig.localPosition = Vector3.zero;
            if (ivan)
            {
                // Place Ivan swimming ahead and slightly right, looking back over his shoulder as he pulls the rescue float
                ivan.localPosition = new Vector3(0.38f, -0.18f, 1.55f);
                ivan.localRotation = Quaternion.Euler(14f, -155f, 0f);
            }
            if (rescueFloat)
            {
                // Rescue float tucked right under the player's chest in bottom POV view
                rescueFloat.localPosition = new Vector3(0f, -0.26f, 0.52f);
                rescueFloat.localRotation = Quaternion.Euler(12f, 90f, 88f);
            }
        }

        public void EndTow() => active = false;

        void LateUpdate()
        {
            if (!active) return;
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / duration);
            var smooth = Mathf.SmoothStep(0f, 1f, t);

            // Surge forward in periodic swim pulls like Ivan kicking toward shore
            var stroke = Mathf.Sin(elapsed * 3.8f);
            var pos = Vector3.Lerp(startPos, endPos, smooth);
            pos.y += Mathf.Sin(elapsed * 2.4f) * 0.08f + Mathf.Max(0f, stroke) * 0.04f;
            transform.position = pos;

            if (rig) rig.localPosition = Vector3.zero;

            if (towCamera)
            {
                // Drowned-body low waterline POV: head rolling heavily on the rescue float looking up at Ivan towing to shore
                var swayRoll = Mathf.Sin(elapsed * 1.45f) * 14f * (1f - t * 0.45f);
                var headPitch = -17f + Mathf.Sin(elapsed * 2.4f) * 5.5f;
                var headYaw = 8f + Mathf.Sin(elapsed * 0.9f) * 6f;
                towCamera.localPosition = new Vector3(
                    Mathf.Sin(elapsed * 1.45f) * 0.04f,
                    0.06f + Mathf.Sin(elapsed * 2.4f) * 0.06f,
                    -0.12f);
                towCamera.localRotation = Quaternion.Euler(headPitch, headYaw, swayRoll);
            }

            if (ivan)
            {
                ivan.localPosition = new Vector3(
                    0.38f + Mathf.Sin(elapsed * 3.8f) * 0.05f,
                    -0.20f + Mathf.Sin(elapsed * 3.8f) * 0.07f,
                    1.52f + stroke * 0.08f);
                ivan.localRotation = Quaternion.Euler(16f + Mathf.Sin(elapsed * 3.8f) * 6f, -155f + Mathf.Cos(elapsed * 1.9f) * 7f, Mathf.Sin(elapsed * 3.8f) * 8f);
            }

            if (rescueFloat)
            {
                rescueFloat.localPosition = new Vector3(0f, -0.25f + Mathf.Sin(elapsed * 2.4f) * 0.03f, 0.52f);
                rescueFloat.localRotation = Quaternion.Euler(10f + Mathf.Sin(elapsed * 2.4f) * 4f, 90f, 88f + Mathf.Sin(elapsed * 1.45f) * 6f);
            }

            strokeTimer -= Time.deltaTime;
            if (strokeTimer <= 0f)
            {
                strokeTimer = 0.82f;
                if (audioSource) audioSource.PlayOneShot(PlayerSounds.SwimStroke, 0.55f);
            }
        }
    }
}
