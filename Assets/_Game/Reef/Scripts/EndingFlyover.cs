using System;
using System.Collections;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.TrashBeach;
using UnityEngine;

namespace ReefRescue.Reef
{
    public class EndingFlyover : MonoBehaviour
    {
        [Serializable]
        struct Waypoint
        {
            public Vector3 position;
            public Vector3 lookTarget;
        }

        [SerializeField] private Camera flyoverCamera;
        [SerializeField] private SwimController swim;
        [SerializeField] private DiverArms diverArms;
        [SerializeField] private PelangiPlanProps pelangiProps;
        [SerializeField] private StormDrain stormDrain;
        [SerializeField] private GameObject endingBTrashRoot;
        [SerializeField] private GameObject awardBadgeObject;
        [SerializeField] private Transform badgeHoldAnchor;
        [SerializeField] private ZoneAtmosphere[] zoneAtmospheres;
        [SerializeField] private ZoneHealth[] zoneHealths;
        [SerializeField] private float flyoverSeconds = 11f;
        [SerializeField, Range(0f, 1f)] private float endingBLagoonHealth = 0.55f;
        [SerializeField, Range(0f, 1f)] private float endingBLagoonLook = 0.42f;
        [SerializeField] private float healedShaftBrightness = 1.3f;
        [SerializeField] private float endingBShaftBrightness = 0.55f;
        [SerializeField] private float endingBDrainFlow = 2.5f;

        [SerializeField] private Waypoint[] waypoints =
        {
            new Waypoint { position = new Vector3(-22f, 8.5f, -6f), lookTarget = new Vector3(4f, 0.5f, 18f) },
            new Waypoint { position = new Vector3(14f, -3.5f, 34f), lookTarget = new Vector3(0f, -6.5f, 54f) },
            new Waypoint { position = new Vector3(-16f, -6.5f, 118f), lookTarget = new Vector3(0f, -12f, 148f) },
            new Waypoint { position = new Vector3(15f, -12.5f, 206f), lookTarget = new Vector3(0f, -19.5f, 236f) },
            new Waypoint { position = new Vector3(-10f, 16f, 92f), lookTarget = new Vector3(0f, -2f, 18f) },
        };

        public bool IsPlaying { get; private set; }
        public event Action Completed;

        void Awake()
        {
            if (flyoverCamera) flyoverCamera.enabled = false;
            if (awardBadgeObject) awardBadgeObject.SetActive(false);
            if (endingBTrashRoot) endingBTrashRoot.SetActive(false);
        }

        public void ConfigureReferences(
            Camera cam,
            SwimController playerSwim,
            DiverArms arms,
            PelangiPlanProps planProps,
            StormDrain drain,
            GameObject driftTrashRoot,
            GameObject badge,
            ZoneAtmosphere[] atmospheres,
            ZoneHealth[] zones)
        {
            flyoverCamera = cam;
            swim = playerSwim;
            diverArms = arms;
            pelangiProps = planProps;
            stormDrain = drain;
            endingBTrashRoot = driftTrashRoot;
            awardBadgeObject = badge;
            zoneAtmospheres = atmospheres;
            zoneHealths = zones;
        }

        public void PlayFlyover(bool fixedSource)
        {
            StartCoroutine(PlayFlyoverRoutine(fixedSource));
        }

        public IEnumerator PlayFlyoverRoutine(bool fixedSource)
        {
            IsPlaying = true;
            CutsceneState.Enter(this);
            CutsceneState.SetHudHidden(this, true);
            ApplyEndingWorldState(fixedSource, true);

            if (swim) swim.SetLocked(this, true);
            if (diverArms) diverArms.SetArmsVisible(false);
            if (flyoverCamera)
            {
                flyoverCamera.enabled = true;
                ActiveCameraResolver.Push(flyoverCamera);
            }

            var segments = waypoints.Length - 1;
            var total = Mathf.Max(4f, flyoverSeconds);
            var elapsed = 0f;
            while (elapsed < total)
            {
                elapsed += Time.deltaTime;
                var u = Mathf.Clamp01(elapsed / total);
                var scaled = u * segments;
                var segIdx = Mathf.Min(segments - 1, Mathf.FloorToInt(scaled));
                var localT = Mathf.SmoothStep(0f, 1f, scaled - segIdx);

                var from = waypoints[segIdx];
                var to = waypoints[segIdx + 1];
                if (flyoverCamera)
                {
                    flyoverCamera.transform.position = Vector3.Lerp(from.position, to.position, localT);
                    var lookAt = Vector3.Lerp(from.lookTarget, to.lookTarget, localT);
                    flyoverCamera.transform.rotation = Quaternion.LookRotation((lookAt - flyoverCamera.transform.position).normalized, Vector3.up);
                }
                yield return null;
            }

            IsPlaying = false;
            Completed?.Invoke();
        }

        public void ShowBadgeCloseUp(Transform ivanTransform)
        {
            CutsceneState.SetHudHidden(this, true);
            if (!flyoverCamera) return;
            flyoverCamera.enabled = true;
            ActiveCameraResolver.Push(flyoverCamera);
            if (diverArms) diverArms.SetArmsVisible(false);

            var ivanPos = ivanTransform ? ivanTransform.position : new Vector3(-5.5f, 0.5f, -8f);
            var ivanFwd = ivanTransform ? ivanTransform.forward : Vector3.forward;
            var badgePos = badgeHoldAnchor ? badgeHoldAnchor.position : ivanPos + Vector3.up * 1.32f + ivanFwd * 0.42f;
            if (awardBadgeObject)
            {
                awardBadgeObject.transform.position = badgePos;
                awardBadgeObject.SetActive(true);
            }

            flyoverCamera.transform.position = badgePos + ivanFwd * 1.15f + Vector3.up * 0.22f + (ivanTransform ? ivanTransform.right : Vector3.right) * 0.35f;
            flyoverCamera.transform.LookAt(badgePos + Vector3.up * 0.05f);
        }

        public void EndCinematic()
        {
            IsPlaying = false;
            if (awardBadgeObject) awardBadgeObject.SetActive(false);
            if (flyoverCamera)
            {
                ActiveCameraResolver.Pop(flyoverCamera);
                flyoverCamera.enabled = false;
            }
            if (diverArms) diverArms.SetArmsVisible(true);
            CutsceneState.SetHudHidden(this, false);
            CutsceneState.Exit(this);
            if (swim) swim.SetLocked(this, false);
        }

        void OnDisable() => EndCinematic();

        void Update()
        {
            if (awardBadgeObject && awardBadgeObject.activeSelf)
                awardBadgeObject.transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
        }

        public static float RecoverableHealth(float lowest, int driftItems, float trashGain) =>
            Mathf.Max(lowest, Mathf.Clamp01(1f - driftItems * trashGain));

        public void ApplyEndingWorldState(bool fixedSource, bool changeHealth)
        {
            if (pelangiProps) pelangiProps.Show(fixedSource);
            if (endingBTrashRoot) endingBTrashRoot.SetActive(!fixedSource);
            if (stormDrain) stormDrain.SetFlow(fixedSource ? 0f : endingBDrainFlow);

            if (zoneAtmospheres != null)
            {
                foreach (var atmo in zoneAtmospheres)
                {
                    if (!atmo) continue;
                    atmo.SetHealed(fixedSource || atmo.Zone != ZoneId.Lagoon ? 1f : endingBLagoonLook);
                }
            }

            foreach (var shaft in FindObjectsByType<LightShafts>(FindObjectsInactive.Include))
                shaft.SetBrightness(fixedSource ? healedShaftBrightness : endingBShaftBrightness);

            if (zoneHealths != null)
            {
                foreach (var zh in zoneHealths)
                {
                    if (!zh) continue;
                    var dirty = !fixedSource && zh.Zone == ZoneId.Lagoon;
                    var health = 1f;
                    if (dirty) health = changeHealth ? RecoverableHealth(endingBLagoonHealth, DriftItemCount(), zh.Settings.TrashGain) : zh.Value;
                    if (changeHealth && zh.Zone == ZoneId.Lagoon) zh.ShowEndingHealth(health);
                    foreach (var c in zh.GetComponentsInChildren<CoralHealth>(true))
                        c.SetHealth(health);
                }
            }
        }

        int DriftItemCount() =>
            endingBTrashRoot ? endingBTrashRoot.GetComponentsInChildren<TrashItem>(true).Length : 0;
    }
}
