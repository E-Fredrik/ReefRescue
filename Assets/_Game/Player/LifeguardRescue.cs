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
            CutsceneState.Enter(this);
            swim.SetLocked(this, true);
            if (sfx) sfx.PlayOneShot(RescueSounds.Whistle);
            yield return card.Fade(1f, settings.fadeSeconds);

            PlaceTow(where);
            // Eyelid blink modulation over drowned-body POV tow back to shore
            yield return card.Fade(0.18f, settings.fadeSeconds * 0.9f);
            var towRemaining = Mathf.Max(0.5f, settings.towSeconds);
            var half = towRemaining * 0.48f;
            yield return new WaitForSeconds(half * 0.5f);
            yield return card.Fade(0.55f, half * 0.35f);
            yield return card.Fade(0.15f, half * 0.35f);
            yield return new WaitForSeconds(Mathf.Max(0f, towRemaining - half * 1.2f));
            yield return card.Fade(1f, settings.fadeSeconds);

            if (pov) pov.EndTow();
            if (towCutscene)
            {
                towCutscene.Stop();
                towCutscene.gameObject.SetActive(false);
            }

            if (shore) swim.Teleport(shore.position, shore.rotation);
            var charged = wallet ? wallet.Charge(settings.FeeFor(cause)) : 0;
            var spilled = spill ? spill.SpilledCount : 0;
            GameEvents.RaisePlayerRescued();
            yield return card.Fade(0f, settings.fadeSeconds);
            if (sfx) sfx.PlayOneShot(PlayerSounds.Gasp, 0.7f);

            card.Show(cause, charged, spilled);
            if (sfx && charged > 0) sfx.PlayOneShot(RescueSounds.Register);
            var talking = true;
            dialogue.Play(settings.LinesFor(cause, RescueCount == 0), () => talking = false);
            while (talking) yield return null;

            card.Hide();
            RescueCount++;
            CutsceneState.Exit(this);
            swim.SetLocked(this, false);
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
