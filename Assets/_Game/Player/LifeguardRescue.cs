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

        void OnEnable() => GameEvents.PlayerBlackedOut += OnBlackedOut;

        void OnDisable() => GameEvents.PlayerBlackedOut -= OnBlackedOut;

        void OnBlackedOut(Vector3 where, BlackoutCause cause)
        {
            if (IsRescuing) return;
            StartCoroutine(Rescue(where, cause));
        }

        IEnumerator Rescue(Vector3 where, BlackoutCause cause)
        {
            IsRescuing = true;
            swim.SetLocked(this, true);
            if (sfx) sfx.PlayOneShot(RescueSounds.Whistle);
            yield return card.Fade(1f, settings.fadeSeconds);

            PlaceTow(where);
            yield return card.Fade(0f, settings.fadeSeconds);
            yield return new WaitForSeconds(settings.towSeconds);
            yield return card.Fade(1f, settings.fadeSeconds);
            towCutscene.Stop();
            towCutscene.gameObject.SetActive(false);

            swim.Teleport(shore.position, shore.rotation);
            var charged = wallet ? wallet.Charge(settings.FeeFor(cause)) : 0;
            var spilled = spill ? spill.SpilledCount : 0;
            GameEvents.RaisePlayerRescued();
            yield return card.Fade(0f, settings.fadeSeconds);

            card.Show(cause, charged, spilled);
            if (sfx && charged > 0) sfx.PlayOneShot(RescueSounds.Register);
            var talking = true;
            dialogue.Play(settings.LinesFor(cause, RescueCount == 0), () => talking = false);
            while (talking) yield return null;

            card.Hide();
            RescueCount++;
            swim.SetLocked(this, false);
            IsRescuing = false;
        }

        void PlaceTow(Vector3 where)
        {
            var start = new Vector3(where.x, swim.WaterSurfaceY, where.z);
            towCutscene.transform.SetPositionAndRotation(start, TowFacing(start, shore.position));
            towCutscene.gameObject.SetActive(true);
            towCutscene.time = 0;
            towCutscene.Play();
        }

        public static Quaternion TowFacing(Vector3 from, Vector3 shorePoint)
        {
            var flat = shorePoint - from;
            flat.y = 0f;
            return flat.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(flat.normalized, Vector3.up);
        }
    }
}
