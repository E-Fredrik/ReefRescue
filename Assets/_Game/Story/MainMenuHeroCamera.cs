using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Story
{
    [RequireComponent(typeof(Camera))]
    public class MainMenuHeroCamera : MonoBehaviour
    {
        [SerializeField] GameMenus menus;
        [SerializeField] SwimController playerSwim;
        [SerializeField] DiverArms diverArms;
        [SerializeField] Vector3 heroOrbitCenter = new Vector3(2f, 2.2f, 2f);
        [SerializeField] Vector3 heroBaseOffset = new Vector3(-24f, 6.2f, 34f);
        [SerializeField] Vector3 heroLookTarget = new Vector3(-1f, 1.4f, -8f);
        [SerializeField] float blendDuration = 0.75f;

        Camera heroCam;
        Camera playerCam;
        bool blendingToPlayer;
        float blendElapsed;
        Vector3 blendStartPos;
        Quaternion blendStartRot;

        void Awake()
        {
            heroCam = GetComponent<Camera>();
            if (heroCam) heroCam.depth = 5f;
        }

        void Start()
        {
            if (playerSwim) playerCam = playerSwim.GetComponentInChildren<Camera>(true);
            SyncImmediate();
        }

        public void SnapToHero()
        {
            blendingToPlayer = false;
            SyncImmediate();
        }

        public void TransitionToPlayer()
        {
            if (!heroCam || !playerCam) return;
            blendingToPlayer = true;
            blendElapsed = 0f;
            blendStartPos = transform.position;
            blendStartRot = transform.rotation;
        }

        void SyncImmediate()
        {
            if (!heroCam) return;
            var showHero = menus && menus.IsMainMenuOpen;
            heroCam.enabled = showHero;
            if (diverArms) diverArms.SetArmsVisible(!showHero && !blendingToPlayer);
        }

        void LateUpdate()
        {
            if (!heroCam) return;

            if (menus && menus.IsMainMenuOpen && !blendingToPlayer)
            {
                if (!heroCam.enabled) heroCam.enabled = true;
                if (diverArms) diverArms.SetArmsVisible(false);

                var t = Time.unscaledTime;
                var pos = heroOrbitCenter + heroBaseOffset + new Vector3(
                    Mathf.Sin(t * 0.18f) * 7.5f,
                    Mathf.Sin(t * 0.42f) * 0.45f,
                    Mathf.Cos(t * 0.14f) * 4.5f);
                var lookAt = heroLookTarget + new Vector3(Mathf.Sin(t * 0.15f) * 2.5f, Mathf.Sin(t * 0.25f) * 0.25f, 0f);
                transform.position = pos;
                transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
                return;
            }

            if (blendingToPlayer && playerCam)
            {
                blendElapsed += Time.unscaledDeltaTime;
                var p = Mathf.Clamp01(blendElapsed / Mathf.Max(0.1f, blendDuration));
                var s = Mathf.SmoothStep(0f, 1f, p);
                transform.position = Vector3.Lerp(blendStartPos, playerCam.transform.position, s);
                transform.rotation = Quaternion.Slerp(blendStartRot, playerCam.transform.rotation, s);
                if (p >= 1f)
                {
                    blendingToPlayer = false;
                    heroCam.enabled = false;
                    if (diverArms) diverArms.SetArmsVisible(true);
                }
                return;
            }

            if (heroCam.enabled)
            {
                heroCam.enabled = false;
                if (diverArms) diverArms.SetArmsVisible(true);
            }
        }
    }
}
