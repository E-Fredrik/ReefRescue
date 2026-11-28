using System;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.Story
{
    [RequireComponent(typeof(UIDocument))]
    public class DialogueBox : MonoBehaviour
    {
        public static int LastClosedFrame { get; private set; } = -10;
        public static float LastClosedUnscaledTime { get; private set; } = -10f;
        public static bool WasJustClosed =>
            Time.frameCount - LastClosedFrame <= 2 || (Time.unscaledTime - LastClosedUnscaledTime) < 0.25f;

        [SerializeField] SwimController swim;
        [SerializeField] AudioSource sfx;
        [SerializeField] float charactersPerSecond = 40f;
        [SerializeField] long closeAnimationMs = 300;
        [SerializeField] float continueBobSeconds = 0.9f;

        public bool IsOpen { get; private set; }

        VisualElement box;
        VisualElement portrait;
        VisualElement continueHint;
        Label speaker;
        Label text;
        InputAction advance;
        DialogueTyper typer;
        IReadOnlyList<DialogueLine> lines;
        Action finished;
        int index;
        int openedFrame = -10;

        void Awake()
        {
            typer = new DialogueTyper(charactersPerSecond);
            advance = new InputAction("AdvanceDialogue", InputActionType.Button);
            advance.AddBinding("<Keyboard>/e");
            advance.AddBinding("<Mouse>/leftButton");
            advance.AddBinding("<Gamepad>/buttonSouth");
        }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            box = root.Q("box");
            portrait = root.Q("portrait");
            continueHint = root.Q("continue");
            speaker = root.Q<Label>("speaker");
            text = root.Q<Label>("text");
            advance.performed += OnAdvance;
        }

        void OnDisable()
        {
            advance.performed -= OnAdvance;
            if (IsOpen) Close();
        }

        void OnDestroy() => advance.Dispose();

        public static void MarkClosedForTest()
        {
            LastClosedFrame = Time.frameCount;
            LastClosedUnscaledTime = Time.unscaledTime;
        }

        public void Play(IReadOnlyList<DialogueLine> dialogue, Action onFinished = null)
        {
            if (IsOpen) return;
            if (dialogue == null || dialogue.Count == 0)
            {
                onFinished?.Invoke();
                return;
            }
            lines = dialogue;
            finished = onFinished;
            index = 0;
            openedFrame = Time.frameCount;
            IsOpen = true;
            CutsceneState.Enter(this);
            box.RemoveFromClassList("hidden");
            box.schedule.Execute(() => box.EnableInClassList("open", IsOpen)).StartingIn(16);
            sfx.PlayOneShot(UiSounds.Open);
            if (swim) swim.SetLocked(this, true);
            advance.Enable();
            ShowLine();
        }

        void Update()
        {
            if (!IsOpen) return;
            continueHint.EnableInClassList("show", typer.IsComplete);
            continueHint.EnableInClassList("bob", Mathf.Repeat(Time.unscaledTime, continueBobSeconds) < continueBobSeconds * 0.5f);
            if (typer.IsComplete) return;
            typer.Tick(Time.deltaTime);
            text.text = typer.VisibleText;
        }

        void OnAdvance(InputAction.CallbackContext context)
        {
            if (!IsOpen || Time.timeScale <= 0f || Time.frameCount == openedFrame) return;
            if (!typer.IsComplete)
            {
                typer.Finish();
                text.text = typer.VisibleText;
                return;
            }
            index++;
            if (index < lines.Count) ShowLine();
            else Close();
        }

        void ShowLine()
        {
            var line = lines[index];
            speaker.text = line.speaker;
            portrait.style.backgroundImage = line.portrait ? new StyleBackground(line.portrait) : StyleKeyword.None;
            typer.Begin(line.text);
            text.text = string.Empty;
            continueHint.RemoveFromClassList("show");
            portrait.RemoveFromClassList("pop");
            portrait.schedule.Execute(() => portrait.AddToClassList("pop")).StartingIn(16);
            sfx.PlayOneShot(UiSounds.Blip);
        }

        void Close()
        {
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            LastClosedUnscaledTime = Time.unscaledTime;
            CutsceneState.Exit(this);
            advance.Disable();
            box.RemoveFromClassList("open");
            box.schedule.Execute(() =>
            {
                if (!IsOpen) box.AddToClassList("hidden");
            }).StartingIn(closeAnimationMs);
            if (swim) swim.SetLocked(this, false);
            var callback = finished;
            finished = null;
            lines = null;
            callback?.Invoke();
        }
    }
}
