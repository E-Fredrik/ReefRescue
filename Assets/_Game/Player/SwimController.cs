using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class SwimController : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] Transform cameraPivot;
        [SerializeField] float waterSurfaceY;
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float swimSpeed = 3f;
        [SerializeField] float verticalSwimSpeed = 2.5f;
        [SerializeField] float lookSensitivity = 0.1f;
        [SerializeField] float gravity = -9.81f;
        [SerializeField] float maxPitch = 85f;

        public event Action<bool> UnderwaterChanged;

        public bool IsSwimming { get; private set; }
        public bool IsUnderwater { get; private set; }
        public float SpeedMultiplier { get; private set; } = 1f;
        public Vector2 MoveInput { get; private set; }

        readonly HashSet<object> locks = new HashSet<object>();
        CharacterController body;
        InputAction move;
        InputAction look;
        InputAction up;
        InputAction down;
        float pitch;
        float fallSpeed;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            var map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            up = map.FindAction("Jump", true);
            down = map.FindAction("Crouch", true);
        }

        void OnEnable()
        {
            actions.FindActionMap("Player", true).Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnDisable()
        {
            actions.FindActionMap("Player", true).Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public bool IsLocked => locks.Count > 0;

        public void SetLocked(object source, bool locked)
        {
            if (locked) locks.Add(source);
            else locks.Remove(source);
            enabled = !IsLocked;
        }

        public void SetSpeedMultiplier(float multiplier) => SpeedMultiplier = Mathf.Max(0f, multiplier);

        public float WaterSurfaceY => waterSurfaceY;

        public void Teleport(Vector3 position, Quaternion facing)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, facing.eulerAngles.y, 0f));
            body.enabled = true;
            pitch = 0f;
            fallSpeed = 0f;
            cameraPivot.localRotation = Quaternion.identity;
            IsSwimming = IsBelowSurface(transform.position.y + body.center.y, waterSurfaceY);
            UpdateUnderwater(IsBelowSurface(cameraPivot.position.y, waterSurfaceY));
        }

        void Update()
        {
            Look(look.ReadValue<Vector2>() * lookSensitivity);
            IsSwimming = IsBelowSurface(transform.position.y + body.center.y, waterSurfaceY);
            UpdateUnderwater(IsBelowSurface(cameraPivot.position.y, waterSurfaceY));

            var input = MoveInput = move.ReadValue<Vector2>();
            var vertical = (up.IsPressed() ? 1f : 0f) - (down.IsPressed() ? 1f : 0f);
            body.Move((IsSwimming ? SwimVelocity(input, vertical) : WalkVelocity(input)) * Time.deltaTime);
        }

        void Look(Vector2 delta)
        {
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector3 WalkVelocity(Vector2 input)
        {
            fallSpeed = body.isGrounded ? -1f : fallSpeed + gravity * Time.deltaTime;
            return PlanarVelocity(transform.rotation, input, walkSpeed * SpeedMultiplier) + Vector3.up * fallSpeed;
        }

        Vector3 SwimVelocity(Vector2 input, float vertical)
        {
            fallSpeed = 0f;
            var bodyY = transform.position.y + body.center.y;
            if (vertical > 0f && bodyY >= waterSurfaceY) vertical = 0f;
            return PlanarVelocity(transform.rotation, input, swimSpeed * SpeedMultiplier)
                + Vector3.up * (vertical * verticalSwimSpeed * SpeedMultiplier);
        }

        void UpdateUnderwater(bool underwater)
        {
            if (underwater == IsUnderwater) return;
            IsUnderwater = underwater;
            UnderwaterChanged?.Invoke(underwater);
        }

        public static bool IsBelowSurface(float y, float surfaceY) => y < surfaceY;

        public static Vector3 PlanarVelocity(Quaternion facing, Vector2 input, float speed)
        {
            var direction = facing * new Vector3(input.x, 0f, input.y);
            direction.y = 0f;
            return Vector3.ClampMagnitude(direction, 1f) * speed;
        }
    }
}
