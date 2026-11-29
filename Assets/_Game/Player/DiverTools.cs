using System;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Story;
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
        [SerializeField] float torchRange = 48f;
        [SerializeField] float torchSpotAngle = 64f;
        [SerializeField] float torchIntensity = 32f;
        [SerializeField] Vector3 torchEyeOffset = new Vector3(0f, -0.08f, 0.3f);
        [SerializeField] GameObject cutterModel;
        [SerializeField] Animator cutterAnimator;
        [SerializeField] AudioSource sfx;
        [SerializeField] ToolKind[] startOwned;
        [SerializeField] float cutReach = 2.5f;
        [SerializeField] float cutAimDegrees = 30f;
        [SerializeField] float snipEverySeconds = 0.45f;
        [SerializeField] string needCutterPrompt = "You need a net cutter for this";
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
            interact = actions ? actions.FindActionMap("Player", false)?.FindAction("Interact", false) : null;
            toggleTorch = new InputAction("ToggleTorch", InputActionType.Button);
            toggleTorch.AddBinding("<Keyboard>/f");
            toggleTorch.AddBinding("<Gamepad>/dpad/up");
            if (startOwned != null)
            {
                foreach (var tool in startOwned) owned.Add(tool);
            }
            Refresh();
        }

        void OnEnable()
        {
            if (toggleTorch != null)
            {
                toggleTorch.performed += OnToggleTorch;
                toggleTorch.Enable();
            }
        }

        void OnDisable()
        {
            if (toggleTorch != null)
            {
                toggleTorch.performed -= OnToggleTorch;
                toggleTorch.Disable();
            }
            target = null;
            cutProgress = 0f;
            SetPrompt(string.Empty);
        }

        void OnDestroy() => toggleTorch?.Dispose();

        public bool Has(ToolKind tool) => owned.Contains(tool);

        public void Give(ToolKind tool)
        {
            if (!owned.Add(tool)) return;
            Refresh();
            Changed?.Invoke();
        }

        void MountTorchOnEye()
        {
            if (!torchLight || !eye || torchLight.transform.parent == eye) return;
            torchLight.transform.SetParent(eye, false);
            torchLight.transform.SetLocalPositionAndRotation(torchEyeOffset, Quaternion.identity);
            torchLight.type = LightType.Spot;
            torchLight.range = torchRange;
            torchLight.spotAngle = torchSpotAngle;
            torchLight.innerSpotAngle = torchSpotAngle * 0.55f;
            torchLight.intensity = torchIntensity;
        }

        public void SetTorch(bool on)
        {
            MountTorchOnEye();
            TorchOn = on && Has(ToolKind.Torch);
            if (torchLight) torchLight.enabled = TorchOn;
        }

        void OnToggleTorch(InputAction.CallbackContext context)
        {
            if (!Has(ToolKind.Torch) || Time.timeScale <= 0f || interact == null || !interact.enabled || CutsceneState.IsActive || ModalUiCoordinator.HasOpenModal) return;
            SetTorch(!TorchOn);
            if (torchAnimator) torchAnimator.SetTrigger(Use);
            if (arms) arms.PulseToolUse(0.8f);
            if (sfx) sfx.PlayOneShot(ToolSounds.Click, GameAudioSettings.ScaleSfx(1f));
        }

        void Update()
        {
            if (Time.timeScale <= 0f || CutsceneState.IsActive || DialogueBox.WasJustClosed || ModalUiCoordinator.HasOpenModal)
            {
                target = null;
                cutProgress = 0f;
                SetPrompt(string.Empty);
                return;
            }
            target = interact != null && interact.enabled ? FindNet() : null;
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
            if (interact == null || !interact.IsPressed())
            {
                cutProgress = 0f;
                SetPrompt(target.CutPrompt);
                return;
            }
            if (cutProgress <= 0f && PromptCoordinator.IsInteractConsumed(Time.frameCount))
            {
                SetPrompt(target.CutPrompt);
                return;
            }
            if (interact.WasPressedThisFrame())
                PromptCoordinator.TryConsumeInteract(Time.frameCount);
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
                if (arms) arms.PulseToolUse(0.4f);
                if (sfx) sfx.PlayOneShot(ToolSounds.Snip, GameAudioSettings.ScaleSfx(1f));
            }
            if (cutProgress < 1f) return;
            cutProgress = 0f;
            target = null;
            net.Cut();
            if (oxygen) oxygen.Spend(net.AirCost);
            if (sfx) sfx.PlayOneShot(ToolSounds.Freed, GameAudioSettings.ScaleSfx(1f));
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
                if (distance >= bestDistance) continue;
                var aimed = net.TryGetArea(out var area) && AimsAt(area, eye.position, eye.forward, cutReach);
                if (!aimed && !InReach(eye.position, eye.forward, point, cutReach, cutAimDegrees)) continue;
                best = net;
                bestDistance = distance;
            }
            return best;
        }

        void Refresh()
        {
            if (torchModel) torchModel.SetActive(Has(ToolKind.Torch));
            if (cutterModel) cutterModel.SetActive(Has(ToolKind.NetCutter));
            if (arms)
                arms.SetToolGrip(
                    torchModel && Has(ToolKind.Torch) ? torchModel.transform : null,
                    cutterModel && Has(ToolKind.NetCutter) ? cutterModel.transform : null);
            SetTorch(TorchOn);
        }

        void SetPrompt(string text)
        {
            var next = text ?? string.Empty;
            if (next == prompt) return;
            prompt = next;
            if (string.IsNullOrEmpty(prompt))
                PromptCoordinator.Clear(this);
            else
                PromptCoordinator.Set(this, PromptCoordinator.PriorityNet, prompt);
        }

        public static float StepCut(float progress, float deltaTime, float seconds) =>
            seconds <= 0f ? 1f : Mathf.Clamp01(progress + deltaTime / seconds);

        public static string CuttingText(string label, float progress) => $"{label} {Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f)}%";

        public static bool AimsAt(Bounds area, Vector3 eye, Vector3 forward, float reach) =>
            area.Contains(eye) || area.IntersectRay(new Ray(eye, forward), out var hitDistance) && hitDistance <= reach;

        public static bool InReach(Vector3 eye, Vector3 forward, Vector3 point, float reach, float aimDegrees)
        {
            var toPoint = point - eye;
            if (toPoint.sqrMagnitude < 1e-6f) return true;
            return toPoint.magnitude <= reach && Vector3.Angle(forward, toPoint) <= aimDegrees;
        }
    }
}
