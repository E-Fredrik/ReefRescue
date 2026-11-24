using System;
using System.Collections.Generic;
using ReefRescue.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ReefRescue.Story
{
    [RequireComponent(typeof(UIDocument))]
    public class DialogueBox : MonoBehaviour
    {
        [SerializeField] SwimController swim;
        [SerializeField] AudioSource sfx;
        [SerializeField] float charactersPerSecond = 40f;

        public bool IsOpen { get; private set; }

        VisualElement box;
        VisualElement portrait;
        Label speaker;
        Label text;
        InputAction advance;
        DialogueTyper typer;
        IReadOnlyList<DialogueLine> lines;
        Action finished;
        int index;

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

        public void Play(IReadOnlyList<DialogueLine> dialogue, Action onFinished = null)
        {
            if (dialogue == null || dialogue.Count == 0)
            {
                onFinished?.Invoke();
                return;
            }
            lines = dialogue;
            finished = onFinished;
            index = 0;
            IsOpen = true;
            box.RemoveFromClassList("hidden");
            sfx.PlayOneShot(UiSounds.Open);
            if (swim) swim.SetLocked(this, true);
            advance.Enable();
            ShowLine();
        }

        void Update()
        {
            if (!IsOpen || typer.IsComplete) return;
            typer.Tick(Time.deltaTime);
            text.text = typer.VisibleText;
        }

        void OnAdvance(InputAction.CallbackContext context)
        {
            if (Time.timeScale <= 0f) return;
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
            sfx.PlayOneShot(UiSounds.Blip);
        }

        void Close()
        {
            IsOpen = false;
            advance.Disable();
            box.AddToClassList("hidden");
            if (swim) swim.SetLocked(this, false);
            var callback = finished;
            finished = null;
            lines = null;
            callback?.Invoke();
        }
    }
}
