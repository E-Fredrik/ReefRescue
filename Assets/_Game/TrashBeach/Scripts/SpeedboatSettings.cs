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
        [SerializeField] private string lockedDetail = "Clean all trash and plant all coral in Zone 1 Lagoon first!";
        [SerializeField] private string toMainlandCaption = "SPEEDBOAT · RETURNING TO MAINLAND";
        [SerializeField] private string toGardenCaption = "SPEEDBOAT · HEADING TO CORAL GARDEN";
        [SerializeField] private string skipHint = "Press [Space] or Click to Skip";

        public float RideSeconds => Mathf.Max(minRideSeconds, rideSeconds);
        public float SkipAfterSeconds => skipAfterSeconds;
        public float FadeSeconds => fadeSeconds;
        public float LockedBuzzVolume => lockedBuzzVolume;
        public float LockedToastSeconds => lockedToastSeconds;
        public string LockedTitle => lockedTitle;
        public string LockedDetail => lockedDetail;
        public string SkipHint => skipHint;

        public string PromptFor(bool unlocked, bool fromZone2)
        {
            if (!unlocked) return lockedPrompt;
            return fromZone2 ? toMainlandPrompt : toGardenPrompt;
        }

        public string CaptionFor(bool toMainland) => toMainland ? toMainlandCaption : toGardenCaption;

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
