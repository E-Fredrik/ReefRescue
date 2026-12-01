using System;
using System.Collections;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Townsfolk;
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
        Action<DialogueLine> lineShown;
        int index;
        int openedFrame = -10;

        void Awake()
        {
            typer = new DialogueTyper(charactersPerSecond);
            advance = new InputAction("AdvanceDialogue", InputActionType.Button);
            advance.AddBinding("<Keyboard>/e");
            advance.AddBinding("<Keyboard>/space");
            advance.AddBinding("<Keyboard>/enter");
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStatics()
        {
            LastClosedFrame = -10;
            LastClosedUnscaledTime = -10f;
        }

        public static void MarkClosedForTest()
        {
            LastClosedFrame = Time.frameCount;
            LastClosedUnscaledTime = Time.unscaledTime;
        }

        public IEnumerator PlayRoutine(IReadOnlyList<DialogueLine> dialogue, Action<DialogueLine> onLineShown = null)
        {
            while (IsOpen) yield return null;
            if (dialogue == null || dialogue.Count == 0) yield break;
            var done = false;
            Play(dialogue, () => done = true, onLineShown);
            while (!done && IsOpen) yield return null;
        }

        public void Play(IReadOnlyList<DialogueLine> dialogue, Action onFinished = null, Action<DialogueLine> onLineShown = null)
        {
            if (IsOpen)
            {
                onFinished?.Invoke();
                return;
            }
            if (dialogue == null || dialogue.Count == 0)
            {
                onFinished?.Invoke();
                return;
            }
            lines = dialogue;
            finished = onFinished;
            lineShown = onLineShown;
            index = 0;
            openedFrame = Time.frameCount;
            IsOpen = true;
            CutsceneState.Enter(this);
            box.RemoveFromClassList("hidden");
            box.schedule.Execute(() => box.EnableInClassList("open", IsOpen)).StartingIn(16);
            if (sfx) sfx.PlayOneShot(UiSounds.DialogueOpen, GameAudioSettings.ScaleSfx(1f));
            if (swim) swim.SetLocked(this, true);
            advance.Enable();
            ShowLine();
        }

        public void ForceClose()
        {
            if (IsOpen)
            {
                LastClosedFrame = Time.frameCount;
                LastClosedUnscaledTime = Time.unscaledTime;
            }
            IsOpen = false;
            CutsceneState.Exit(this);
            advance?.Disable();
            if (box != null)
            {
                box.RemoveFromClassList("open");
                box.AddToClassList("hidden");
            }
            if (swim) swim.SetLocked(this, false);
            FinishPlayback();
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
            Townsperson.TalkOnly(line.speaker);
            lineShown?.Invoke(line);
            portrait.style.backgroundImage = line.portrait ? new StyleBackground(line.portrait) : StyleKeyword.None;
            portrait.style.display = line.portrait ? DisplayStyle.Flex : DisplayStyle.None;
            typer.Begin(line.text);
            text.text = string.Empty;
            continueHint.RemoveFromClassList("show");
            portrait.RemoveFromClassList("pop");
            portrait.schedule.Execute(() => portrait.AddToClassList("pop")).StartingIn(16);
            if (sfx) sfx.PlayOneShot(UiSounds.Blip, GameAudioSettings.ScaleSfx(1f));
        }

        void Close()
        {
            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            LastClosedUnscaledTime = Time.unscaledTime;
            CutsceneState.Exit(this);
            advance?.Disable();
            if (box != null)
            {
                box.RemoveFromClassList("open");
                box.schedule.Execute(() =>
                {
                    if (!IsOpen && box != null) box.AddToClassList("hidden");
                }).StartingIn(closeAnimationMs);
            }
            if (swim) swim.SetLocked(this, false);
            FinishPlayback();
        }

        void FinishPlayback()
        {
            var callback = finished;
            finished = null;
            lineShown = null;
            lines = null;
            Townsperson.StopAll();
            callback?.Invoke();
        }
    }
}
