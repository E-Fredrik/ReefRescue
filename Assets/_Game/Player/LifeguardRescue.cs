using System.Collections;
using ReefRescue.Core;
using ReefRescue.Story;
using ReefRescue.TrashBeach;
using UnityEngine;
using UnityEngine.Playables;

namespace ReefRescue.Player
{
    public class LifeguardRescue : MonoBehaviour
    {
        [SerializeField] RescueSettings settings;
        [SerializeField] SwimController swim;
        [SerializeField] Wallet wallet;
        [SerializeField] TrashSpill spill;
        [SerializeField] DialogueBox dialogue;
        [SerializeField] RescueCard card;
        [SerializeField] PlayableDirector towCutscene;
        [SerializeField] Transform shore;
        [SerializeField] AudioSource sfx;
        [SerializeField] TrappedIvan trappedIvan;

        public bool IsRescuing { get; private set; }
        public int RescueCount { get; private set; }

        RescuePovController pov;
        bool gaveRescueLesson;

        void Awake()
        {
            if (!trappedIvan) trappedIvan = FindFirstObjectByType<TrappedIvan>(FindObjectsInactive.Include);
            if (towCutscene)
            {
                pov = towCutscene.GetComponent<RescuePovController>();
                if (!pov) pov = towCutscene.gameObject.AddComponent<RescuePovController>();
            }
        }

        void OnEnable() => GameEvents.PlayerBlackedOut += OnBlackedOut;

        void OnDisable()
        {
            CutsceneState.Exit(this);
            if (swim) swim.SetLocked(this, false);
            IsRescuing = false;
            if (pov) pov.EndTow();
            if (towCutscene)
            {
                towCutscene.Stop();
                towCutscene.gameObject.SetActive(false);
            }
            GameEvents.PlayerBlackedOut -= OnBlackedOut;
        }

        void OnBlackedOut(Vector3 where, BlackoutCause cause)
        {
            if (IsRescuing) return;
            StartCoroutine(Rescue(where, cause));
        }

        IEnumerator Rescue(Vector3 where, BlackoutCause cause)
        {
            IsRescuing = true;
            ModalUiCoordinator.CloseAllModals();
            LifeguardChair.StandUpAny();
            CutsceneState.Enter(this);
            if (swim) swim.SetLocked(this, true);
            var ivanAvailable = !trappedIvan || trappedIvan.IsAvailableForRescue;
            var mentorTrapped = IsMentorTrapped(trappedIvan);
            if (ivanAvailable && sfx) sfx.PlayOneShot(RescueSounds.Whistle, GameAudioSettings.ScaleSfx(1f));
            if (card) yield return card.Fade(1f, settings.fadeSeconds);

            if (ivanAvailable && PlaceTow(where))
            {
                var reveal = Mathf.Min(settings.fadeSeconds, settings.towSeconds * 0.25f);
                if (card) yield return card.Fade(0.12f, reveal);
                yield return new WaitForSeconds(Mathf.Max(0f, settings.towSeconds - 2f * reveal));
                if (card) yield return card.Fade(1f, reveal);

                pov.EndTow();
                towCutscene.Stop();
                towCutscene.gameObject.SetActive(false);
            }

            if (shore && swim) swim.Teleport(shore.position, shore.rotation);
            var charged = wallet ? wallet.Charge(settings.FeeFor(cause, wallet.Balance)) : 0;
            var spilled = spill ? spill.LastSpillCount : 0;
            GameEvents.RaisePlayerRescued();
            if (card) yield return card.Fade(0f, settings.fadeSeconds);
            if (sfx) sfx.PlayOneShot(PlayerSounds.Gasp, GameAudioSettings.ScaleSfx(0.7f));

            if (card) card.Show(cause, charged, spilled, !ivanAvailable);
            if (sfx && charged > 0) sfx.PlayOneShot(RescueSounds.Register, GameAudioSettings.ScaleSfx(1f));
            if (ivanAvailable && dialogue)
            {
                yield return dialogue.PlayRoutine(settings.LinesFor(cause, !gaveRescueLesson));
                gaveRescueLesson = true;
            }
            else if (mentorTrapped && dialogue && settings.climaxLines != null && settings.climaxLines.Length > 0)
            {
                yield return dialogue.PlayRoutine(settings.LinesFor(cause, false, mentorTrapped));
            }
            else if (card)
            {
                yield return new WaitForSeconds(2.5f);
            }

            if (card) card.Hide();
            RescueCount++;
            CutsceneState.Exit(this);
            if (swim) swim.SetLocked(this, false);
            IsRescuing = false;
        }

        public static bool IsMentorTrapped(TrappedIvan ivan) => ivan && ivan.IsActive && !ivan.IsFreed;

        bool PlaceTow(Vector3 where)
        {
            if (!pov || !shore || !swim || where.y > swim.WaterSurfaceY || settings.towSeconds <= 0f) return false;
            var start = new Vector3(where.x, swim.WaterSurfaceY, where.z);
            var facing = TowFacing(start, shore.position);
            var towardShore = facing * Vector3.forward;
            var distance = Vector3.ProjectOnPlane(shore.position - start, Vector3.up).magnitude;
            var maxTravel = Mathf.Min(distance, 3f * settings.towSeconds);
            var travel = 0f;
            while (travel <= maxTravel)
            {
                var bow = start + towardShore * (travel + 5f);
                if (Physics.Raycast(bow + Vector3.up * 6f, Vector3.down, 6.4f, ~0, QueryTriggerInteraction.Ignore))
                    break;
                travel += 0.5f;
            }
            travel = Mathf.Min(maxTravel, Mathf.Max(0f, travel - 0.5f));
            if (travel < 1f) return false;

            towCutscene.transform.SetPositionAndRotation(start, facing);
            towCutscene.gameObject.SetActive(true);
            towCutscene.time = 0;
            towCutscene.Play();
            pov.BeginTow(start, start + towardShore * travel, settings.towSeconds);
            return true;
        }

        public static Quaternion TowFacing(Vector3 from, Vector3 shorePoint)
        {
            var flat = shorePoint - from;
            flat.y = 0f;
            return flat.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(flat.normalized, Vector3.up);
        }
    }
}
