using ReefRescue.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Reef
{
    [RequireComponent(typeof(ZoneHealth))]
    public class CoralPlanter : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        ZoneHealth zone;
        InputAction interact;
        Transform eye;
        PlantingSpot target;

        void Awake()
        {
            zone = GetComponent<ZoneHealth>();
            interact = actions.FindActionMap("Player", true).FindAction("Interact", true);
        }

        void Start()
        {
            if (Camera.main) eye = Camera.main.transform;
        }

        void OnDisable() => SetTarget(null);

        void Update()
        {
            if (!eye && Camera.main) eye = Camera.main.transform;
            var canInteract = Time.timeScale > 0f &&
                              !CutsceneState.IsActive &&
                              !ModalUiCoordinator.HasOpenModal &&
                              eye &&
                              interact != null &&
                              interact.enabled &&
                              !ReefRescue.Story.DialogueBox.WasJustClosed;
            SetTarget(canInteract ? FindSpot() : null);
            if (!canInteract || !target || !interact.WasPressedThisFrame() || !PromptCoordinator.TryConsumeInteract(Time.frameCount)) return;
            zone.Plant(target);
            SetTarget(null);
        }

        PlantingSpot FindSpot()
        {
            var spots = zone.Spots;
            if (spots == null) return null;
            PlantingSpot best = null;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                if (!spot || spot.IsPlanted) continue;
                var position = spot.transform.position;
                var distance = Vector3.Distance(eye.position, position);
                if (distance >= bestDistance || !CanReach(eye.position, eye.forward, position, zone.Settings.PlantReach, zone.Settings.PlantAimDegrees)) continue;
                best = spot;
                bestDistance = distance;
            }
            return best;
        }

        void SetTarget(PlantingSpot spot)
        {
            if (spot == target) return;
            target = spot;
            if (target)
                PromptCoordinator.Set(this, PromptCoordinator.PriorityCoral, zone.Settings.PlantPrompt);
            else
                PromptCoordinator.Clear(this);
        }

        public static bool CanReach(Vector3 eye, Vector3 forward, Vector3 spot, float reach, float aimDegrees)
        {
            var toSpot = spot - eye;
            return toSpot.magnitude <= reach && Vector3.Angle(forward, toSpot) <= aimDegrees;
        }
    }
}
