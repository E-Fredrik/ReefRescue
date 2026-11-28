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

        public bool IsRescuing { get; private set; }
        public int RescueCount { get; private set; }

        RescuePovController pov;

        void Awake()
        {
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
            if (sfx) sfx.PlayOneShot(RescueSounds.Whistle, GameAudioSettings.ScaleSfx(1f));
            if (card) yield return card.Fade(1f, settings.fadeSeconds);

            PlaceTow(where);
            // Eyelid blink modulation over drowned-body POV tow back to shore
            if (card) yield return card.Fade(0.18f, settings.fadeSeconds * 0.9f);
            var towRemaining = Mathf.Max(0.5f, settings.towSeconds);
            var half = towRemaining * 0.48f;
            yield return new WaitForSeconds(half * 0.5f);
            if (card) yield return card.Fade(0.55f, half * 0.35f);
            if (card) yield return card.Fade(0.15f, half * 0.35f);
            yield return new WaitForSeconds(Mathf.Max(0f, towRemaining - half * 1.2f));
            if (card) yield return card.Fade(1f, settings.fadeSeconds);

            if (pov) pov.EndTow();
            if (towCutscene)
            {
                towCutscene.Stop();
                towCutscene.gameObject.SetActive(false);
            }

            if (shore && swim) swim.Teleport(shore.position, shore.rotation);
            var charged = wallet ? wallet.Charge(settings.FeeFor(cause)) : 0;
            var spilled = spill ? spill.LastSpillCount : 0;
            GameEvents.RaisePlayerRescued();
            if (card) yield return card.Fade(0f, settings.fadeSeconds);
            if (sfx) sfx.PlayOneShot(PlayerSounds.Gasp, GameAudioSettings.ScaleSfx(0.7f));

            if (card) card.Show(cause, charged, spilled);
            if (sfx && charged > 0) sfx.PlayOneShot(RescueSounds.Register, GameAudioSettings.ScaleSfx(1f));
            if (dialogue) yield return dialogue.PlayRoutine(settings.LinesFor(cause, RescueCount == 0));

            if (card) card.Hide();
            RescueCount++;
            CutsceneState.Exit(this);
            if (swim) swim.SetLocked(this, false);
            IsRescuing = false;
        }

        void PlaceTow(Vector3 where)
        {
            if (!towCutscene) return;
            var start = new Vector3(where.x, swim ? swim.WaterSurfaceY : 0f, where.z);
            var shorePos = shore ? shore.position : new Vector3(0f, 1f, -10f);
            towCutscene.transform.SetPositionAndRotation(start, TowFacing(start, shorePos));
            towCutscene.gameObject.SetActive(true);
            towCutscene.time = 0;
            towCutscene.Play();
            if (pov) pov.BeginTow(start, shorePos, settings.towSeconds);
        }

        public static Quaternion TowFacing(Vector3 from, Vector3 shorePoint)
        {
            var flat = shorePoint - from;
            flat.y = 0f;
            return flat.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(flat.normalized, Vector3.up);
        }
    }
}
