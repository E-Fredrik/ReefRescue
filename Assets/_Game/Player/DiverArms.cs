using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Player
{
    public class DiverArms : MonoBehaviour
    {
        static readonly int Swimming = Animator.StringToHash("Swimming");
        static readonly int Grab = Animator.StringToHash("Grab");

        [SerializeField] SwimController swim;
        [SerializeField] Animator animator;
        [SerializeField] InputActionAsset actions;

        InputAction grab;

        void Awake() => grab = actions.FindActionMap("Player", true).FindAction("Attack", true);

        void OnEnable() => grab.performed += OnGrab;

        void OnDisable() => grab.performed -= OnGrab;

        void OnGrab(InputAction.CallbackContext context) => PlayGrab();

        public void PlayGrab() => animator.SetTrigger(Grab);

        void Update() => animator.SetBool(Swimming, IsStroking(swim.IsSwimming, swim.MoveInput));

        public static bool IsStroking(bool swimming, Vector2 moveInput) => swimming && moveInput.sqrMagnitude > 0.01f;
    }
}
