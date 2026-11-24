using UnityEngine;

namespace ReefRescue.Story
{
    public class DialogueTyper
    {
        readonly float charactersPerSecond;
        float elapsed;

        public string Text { get; private set; } = string.Empty;
        public int VisibleCount { get; private set; }
        public bool IsComplete => VisibleCount >= Text.Length;
        public string VisibleText => Text.Substring(0, VisibleCount);

        public DialogueTyper(float charactersPerSecond) => this.charactersPerSecond = Mathf.Max(1f, charactersPerSecond);

        public void Begin(string text)
        {
            Text = text ?? string.Empty;
            elapsed = 0f;
            VisibleCount = 0;
        }

        public void Tick(float deltaTime)
        {
            if (IsComplete) return;
            elapsed += Mathf.Max(0f, deltaTime);
            VisibleCount = Mathf.Min(Text.Length, Mathf.FloorToInt(elapsed * charactersPerSecond));
        }

        public void Finish() => VisibleCount = Text.Length;
    }
}
