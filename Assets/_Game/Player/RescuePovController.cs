using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Player
{
    public class RescuePovController : MonoBehaviour
    {
        Transform rig;
        Transform towCamera;
        Transform ivan;
        Transform rescueFloat;
        Transform rescueBoat;
        Transform towRope;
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
                rescueBoat = rig.Find("RescueBoat");
                towRope = rig.Find("TowRope");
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
            if (rescueBoat)
            {
                rescueBoat.localPosition = new Vector3(0f, -0.05f, 3.25f);
                rescueBoat.localRotation = Quaternion.identity;
            }
            if (ivan)
            {
                // Place Ivan at stern of rescue boat looking back toward towed player
                ivan.localPosition = new Vector3(0.08f, 0.55f, 2.25f);
                ivan.localRotation = Quaternion.Euler(8f, 180f, 0f);
            }
            if (rescueFloat)
            {
                rescueFloat.localPosition = new Vector3(0f, -0.26f, 0.52f);
                rescueFloat.localRotation = Quaternion.Euler(12f, 90f, 88f);
            }
            UpdateTowRope();
        }

        public void EndTow() => active = false;

        void LateUpdate()
        {
            if (!active) return;
            elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(elapsed / duration);
            var smooth = Mathf.SmoothStep(0f, 1f, t);

            // Surge forward smoothly as Ivan's rescue boat pulls player toward shore
            var wakeWave = Mathf.Sin(elapsed * 2.1f);
            var pos = Vector3.Lerp(startPos, endPos, smooth);
            pos.y += wakeWave * 0.07f;
            transform.position = pos;

            if (rig) rig.localPosition = Vector3.zero;

            if (towCamera)
            {
                // Drowned-body waterline POV: head rolling heavily on rescue float looking up at Ivan on rescue boat
                var swayRoll = Mathf.Sin(elapsed * 1.45f) * 14f * (1f - t * 0.45f);
                var headPitch = -14f + Mathf.Sin(elapsed * 2.1f) * 4.5f;
                var headYaw = 4f + Mathf.Sin(elapsed * 0.85f) * 5f;
                towCamera.localPosition = new Vector3(
                    Mathf.Sin(elapsed * 1.45f) * 0.04f,
                    0.08f + wakeWave * 0.05f,
                    -0.12f);
                towCamera.localRotation = Quaternion.Euler(headPitch, headYaw, swayRoll);
            }

            var boatPitch = Mathf.Sin(elapsed * 2.1f + 0.6f) * 3.8f;
            var boatRoll = Mathf.Cos(elapsed * 1.6f) * 4.2f;
            var boatY = -0.05f + Mathf.Sin(elapsed * 2.1f + 0.4f) * 0.07f;
            if (rescueBoat)
            {
                rescueBoat.localPosition = new Vector3(0f, boatY, 3.25f);
                rescueBoat.localRotation = Quaternion.Euler(boatPitch, 0f, boatRoll);
            }

            if (ivan)
            {
                var haulLean = Mathf.Sin(elapsed * 2.8f) * 5f;
                ivan.localPosition = new Vector3(
                    0.08f + Mathf.Sin(elapsed * 1.6f) * 0.03f,
                    0.55f + (boatY + 0.05f),
                    2.25f - Mathf.Sin(elapsed * 2.8f) * 0.04f);
                ivan.localRotation = Quaternion.Euler(8f + haulLean, 180f + Mathf.Sin(elapsed * 0.9f) * 6f, boatRoll * 0.6f);
            }

            if (rescueFloat)
            {
                rescueFloat.localPosition = new Vector3(0f, -0.25f + wakeWave * 0.03f, 0.52f);
                rescueFloat.localRotation = Quaternion.Euler(10f + wakeWave * 4f, 90f, 88f + Mathf.Sin(elapsed * 1.45f) * 6f);
            }

            UpdateTowRope();

            strokeTimer -= Time.deltaTime;
            if (strokeTimer <= 0f)
            {
                strokeTimer = 0.85f;
                if (audioSource) audioSource.PlayOneShot(PlayerSounds.SwimStroke, GameAudioSettings.ScaleSfx(0.35f));
            }
        }

        void UpdateTowRope()
        {
            if (!towRope) return;
            var a = rescueFloat ? rescueFloat.localPosition + new Vector3(0f, 0.08f, 0.08f) : new Vector3(0f, -0.18f, 0.58f);
            var b = rescueBoat ? rescueBoat.localPosition + new Vector3(0f, 0.40f, -1.15f) : new Vector3(0f, 0.35f, 2.10f);
            var dir = b - a;
            var dist = Mathf.Max(0.1f, dir.magnitude);
            towRope.localPosition = (a + b) * 0.5f;
            towRope.localRotation = Quaternion.FromToRotation(Vector3.up, dir / dist);
            towRope.localScale = new Vector3(0.04f, dist * 0.5f, 0.04f);
        }
    }
}
