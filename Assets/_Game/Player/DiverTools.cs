using System;
using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ReefRescue.Player
{
    public class DiverTools : MonoBehaviour
    {
        static readonly int Use = Animator.StringToHash("Use");

        [SerializeField] InputActionAsset actions;
        [SerializeField] Transform eye;
        [SerializeField] OxygenTank oxygen;
        [SerializeField] DiverArms arms;
        [SerializeField] GameObject torchModel;
        [SerializeField] Animator torchAnimator;
        [SerializeField] Light torchLight;
        [SerializeField] GameObject cutterModel;
        [SerializeField] Animator cutterAnimator;
        [SerializeField] AudioSource sfx;
        [SerializeField] ToolKind[] startOwned;
        [SerializeField] float cutReach = 2.5f;
        [SerializeField] float cutAimDegrees = 30f;
        [SerializeField] float snipEverySeconds = 0.45f;
        [SerializeField] string needCutterPrompt = "You need a net cutter from the shop";
        [SerializeField] string cuttingPrompt = "Cutting the net";

        readonly HashSet<ToolKind> owned = new HashSet<ToolKind>();
        InputAction interact;
        InputAction toggleTorch;
        GhostNet target;
        float cutProgress;
        float nextSnip;
        string prompt = string.Empty;

        public event Action Changed;
        public bool TorchOn { get; private set; }
        public float CutProgress => cutProgress;

        void Awake()
        {
            interact = actions.FindActionMap("Player", true).FindAction("Interact", true);
            toggleTorch = new InputAction("ToggleTorch", InputActionType.Button);
            toggleTorch.AddBinding("<Keyboard>/f");
            toggleTorch.AddBinding("<Gamepad>/dpad/up");
            foreach (var tool in startOwned) owned.Add(tool);
            Refresh();
        }

        void OnEnable()
        {
            toggleTorch.performed += OnToggleTorch;
            toggleTorch.Enable();
        }

        void OnDisable()
        {
            toggleTorch.performed -= OnToggleTorch;
            toggleTorch.Disable();
            target = null;
            cutProgress = 0f;
            SetPrompt(string.Empty);
        }

        void OnDestroy() => toggleTorch.Dispose();

        public bool Has(ToolKind tool) => owned.Contains(tool);

        public void Give(ToolKind tool)
        {
            if (!owned.Add(tool)) return;
            Refresh();
            Changed?.Invoke();
        }

        public void SetTorch(bool on)
        {
            TorchOn = on && Has(ToolKind.Torch);
            if (torchLight) torchLight.enabled = TorchOn;
        }

        void OnToggleTorch(InputAction.CallbackContext context)
        {
            if (!Has(ToolKind.Torch) || Time.timeScale <= 0f || !interact.enabled) return;
            SetTorch(!TorchOn);
            if (torchAnimator) torchAnimator.SetTrigger(Use);
            if (arms) arms.PulseToolUse(0.8f);
            if (sfx) sfx.PlayOneShot(ToolSounds.Click);
        }

        void Update()
        {
            target = interact.enabled ? FindNet() : null;
            if (!target)
            {
                cutProgress = 0f;
                SetPrompt(string.Empty);
                return;
            }
            if (!Has(ToolKind.NetCutter))
            {
                SetPrompt(needCutterPrompt);
                return;
            }
            if (!interact.IsPressed())
            {
                cutProgress = 0f;
                SetPrompt(target.CutPrompt);
                return;
            }
            Cut(target, Time.deltaTime);
        }

        void Cut(GhostNet net, float deltaTime)
        {
            if (cutProgress <= 0f) nextSnip = 0f;
            cutProgress = StepCut(cutProgress, deltaTime, net.CutSeconds);
            SetPrompt(CuttingText(cuttingPrompt, cutProgress));
            nextSnip -= deltaTime;
            if (nextSnip <= 0f)
            {
                nextSnip = snipEverySeconds;
                if (cutterAnimator) cutterAnimator.SetTrigger(Use);
                if (arms) arms.PlayGrab();
                if (sfx) sfx.PlayOneShot(ToolSounds.Snip);
            }
            if (cutProgress < 1f) return;
            cutProgress = 0f;
            target = null;
            net.Cut();
            if (oxygen) oxygen.Spend(net.AirCost);
            if (sfx) sfx.PlayOneShot(ToolSounds.Freed);
            SetPrompt(string.Empty);
        }

        GhostNet FindNet()
        {
            if (!eye) return null;
            GhostNet best = null;
            var bestDistance = float.MaxValue;
            foreach (var net in GhostNet.Active)
            {
                var point = net.ClosestPoint(eye.position);
                var distance = Vector3.Distance(eye.position, point);
                if (distance >= bestDistance || !InReach(eye.position, eye.forward, point, cutReach, cutAimDegrees)) continue;
                best = net;
                bestDistance = distance;
            }
            return best;
        }

        void Refresh()
        {
            if (torchModel) torchModel.SetActive(Has(ToolKind.Torch));
            if (cutterModel) cutterModel.SetActive(Has(ToolKind.NetCutter));
            SetTorch(TorchOn);
        }

        void SetPrompt(string text)
        {
            if (text == prompt) return;
            prompt = text;
            GameEvents.RaisePromptChanged(text);
        }

        public static float StepCut(float progress, float deltaTime, float seconds) =>
            seconds <= 0f ? 1f : Mathf.Clamp01(progress + deltaTime / seconds);

        public static string CuttingText(string label, float progress) => $"{label} {Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f)}%";

        public static bool InReach(Vector3 eye, Vector3 forward, Vector3 point, float reach, float aimDegrees)
        {
            var toPoint = point - eye;
            if (toPoint.sqrMagnitude < 1e-6f) return true;
            return toPoint.magnitude <= reach && Vector3.Angle(forward, toPoint) <= aimDegrees;
        }
    }
}
