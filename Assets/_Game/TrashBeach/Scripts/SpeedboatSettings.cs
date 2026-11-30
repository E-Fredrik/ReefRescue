using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [CreateAssetMenu(menuName = "Reef Rescue/Speedboat Settings")]
    public class SpeedboatSettings : ScriptableObject
    {
        [SerializeField] private float rideSeconds = 4.2f;
        [SerializeField] private float minRideSeconds = 0.5f;
        [SerializeField] private float skipAfterSeconds = 0.5f;
        [SerializeField] private float fadeSeconds = 0.22f;
        [SerializeField] private Vector3 routeControl = new Vector3(19f, 0f, 76f);
        [SerializeField] private Vector3 mainlandDock = new Vector3(16f, 0f, 16.5f);
        [SerializeField] private Vector3 zone2Anchor = new Vector3(8f, 0f, 136f);
        [SerializeField] private Vector3 mainlandDisembark = new Vector3(12.8f, 1.08f, 16.5f);
        [SerializeField] private Vector3 zone2Disembark = new Vector3(5.2f, -1.05f, 136f);
        [SerializeField] private float mainlandArrivalYaw = -155f;
        [SerializeField] private float zone2ArrivalYaw = -22f;
        [SerializeField] private float zone3ArrivalYaw = 0f;
        [SerializeField] private float routeBend = 14f;
        [SerializeField] private float bobFrequency = 4.5f;
        [SerializeField] private float bobHeight = 0.06f;
        [SerializeField] private float rollFrequency = 3.1f;
        [SerializeField] private float rollDegrees = 3.4f;
        [SerializeField] private float pitchFrequency = 4.2f;
        [SerializeField] private float pitchDegrees = 1.4f;
        [SerializeField] private float noseUpDegrees = -2f;
        [SerializeField] private float lockedBuzzVolume = 0.75f;
        [SerializeField] private float lockedToastSeconds = 2.8f;
        [SerializeField] private string lockedPrompt = "[E] Speedboat locked: heal Zone 1 Lagoon first";
        [SerializeField] private string toMainlandPrompt = "[E] Ride speedboat to Mainland Dock";
        [SerializeField] private string toGardenPrompt = "[E] Ride speedboat to Coral Garden";
        [SerializeField] private string lockedTitle = "Speedboat Locked";
        [SerializeField] private string lockedDetail = "Heal Zone 1 Lagoon to 100% first. Picking up trash and planting coral both help.";
        [SerializeField] private string toMainlandCaption = "SPEEDBOAT · RETURNING TO MAINLAND";
        [SerializeField] private string toGardenCaption = "SPEEDBOAT · HEADING TO CORAL GARDEN";
        [SerializeField] private string toDropOffCaption = "SPEEDBOAT · HEADING TO THE DEEP DROP-OFF";
        [SerializeField] private string openPrompt = "[E] Take the speedboat";
        [SerializeField] private string lagoonTitle = "Zone 1 · Lagoon";
        [SerializeField] private string gardenTitle = "Zone 2 · Coral Garden";
        [SerializeField] private string dropOffTitle = "Zone 3 · Deep Drop-Off";
        [SerializeField] private string lagoonDetail = "Back to the mainland dock and the beach";
        [SerializeField] private string gardenDetail = "The coral garden past the lagoon";
        [SerializeField] private string dropOffDetail = "The dark water beyond the garden";
        [SerializeField] private string gardenLockedDetail = "Heal Zone 1 Lagoon first";
        [SerializeField] private string gardenTalkDetail = "Talk to Bu Sari and Pak Darto in town first";
        [SerializeField] private string gardenStormDetail = "Clear the storm trash from the lagoon first";
        [SerializeField] private string dropOffLockedDetail = "Heal Zone 2 Coral Garden first";
        [SerializeField] private string skipHint = "Press [Space] or Click to Skip";

        public float RideSeconds => Mathf.Max(minRideSeconds, rideSeconds);
        public float SkipAfterSeconds => skipAfterSeconds;
        public float FadeSeconds => fadeSeconds;
        public float LockedBuzzVolume => lockedBuzzVolume;
        public float LockedToastSeconds => lockedToastSeconds;
        public string LockedTitle => lockedTitle;
        public string LockedDetail => lockedDetail;
        public string GardenTalkDetail => gardenTalkDetail;
        public string GardenStormDetail => gardenStormDetail;
        public string SkipHint => skipHint;

        public string PromptFor(bool unlocked, bool fromZone2)
        {
            if (!unlocked) return lockedPrompt;
            return fromZone2 ? toMainlandPrompt : toGardenPrompt;
        }

        public string CaptionFor(bool toMainland) => toMainland ? toMainlandCaption : toGardenCaption;

        public string OpenPrompt => openPrompt;

        public string CaptionFor(ZoneId zone) => zone switch
        {
            ZoneId.Lagoon => toMainlandCaption,
            ZoneId.CoralGarden => toGardenCaption,
            _ => toDropOffCaption,
        };

        public string TitleFor(ZoneId zone) => zone switch
        {
            ZoneId.Lagoon => lagoonTitle,
            ZoneId.CoralGarden => gardenTitle,
            _ => dropOffTitle,
        };

        public string DetailFor(ZoneId zone, bool unlocked) => zone switch
        {
            ZoneId.Lagoon => lagoonDetail,
            ZoneId.CoralGarden => unlocked ? gardenDetail : gardenLockedDetail,
            _ => unlocked ? dropOffDetail : dropOffLockedDetail,
        };

        public static bool IsDestinationUnlocked(ZoneId zone, bool lagoonHealed, bool gardenHealed) => zone switch
        {
            ZoneId.Lagoon => true,
            ZoneId.CoralGarden => lagoonHealed,
            _ => gardenHealed,
        };

        public Vector3 RouteControl(ZoneId from, ZoneId to, Vector3 start, Vector3 end)
        {
            var legacy = (from == ZoneId.Lagoon && to == ZoneId.CoralGarden) || (from == ZoneId.CoralGarden && to == ZoneId.Lagoon);
            if (legacy) return routeControl;
            var mid = (start + end) * 0.5f;
            var flat = Vector3.ProjectOnPlane(end - start, Vector3.up);
            var side = flat.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.right;
            return mid + side * routeBend;
        }

        public Quaternion ArrivalRotation(ZoneId zone) => zone switch
        {
            ZoneId.Lagoon => ArrivalRotation(true),
            ZoneId.CoralGarden => ArrivalRotation(false),
            _ => Quaternion.Euler(0f, zone3ArrivalYaw, 0f),
        };

        public void Route(bool toMainland, Transform mainland, Transform zone2, out Vector3 start, out Vector3 control, out Vector3 end)
        {
            var mainlandPos = mainland ? mainland.position : mainlandDock;
            var zone2Pos = zone2 ? zone2.position : zone2Anchor;
            start = toMainland ? zone2Pos : mainlandPos;
            end = toMainland ? mainlandPos : zone2Pos;
            control = routeControl;
        }

        public Vector3 ArrivalPosition(bool toMainland, Transform disembark)
        {
            if (disembark) return disembark.position;
            return toMainland ? mainlandDisembark : zone2Disembark;
        }

        public Quaternion ArrivalRotation(bool toMainland) =>
            Quaternion.Euler(0f, toMainland ? mainlandArrivalYaw : zone2ArrivalYaw, 0f);

        public float BobOffset(float elapsed) => Mathf.Sin(elapsed * bobFrequency) * bobHeight;

        public Quaternion Tilt(float elapsed)
        {
            var roll = Mathf.Sin(elapsed * rollFrequency) * rollDegrees;
            var pitch = noseUpDegrees + Mathf.Cos(elapsed * pitchFrequency) * pitchDegrees;
            return Quaternion.Euler(pitch, 0f, roll);
        }
    }
}
