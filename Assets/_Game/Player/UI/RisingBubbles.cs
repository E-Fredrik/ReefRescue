using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    [UxmlElement]
    public partial class RisingBubbles : VisualElement
    {
        const int Count = 14;

        readonly VisualElement[] bubbles = new VisualElement[Count];
        readonly float[] x = new float[Count];
        readonly float[] y = new float[Count];
        readonly float[] speed = new float[Count];
        readonly float[] size = new float[Count];
        readonly float[] wobble = new float[Count];
        float time;

        public RisingBubbles()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("bubbles");
            var random = new System.Random(14);
            for (var i = 0; i < Count; i++)
            {
                size[i] = 6f + (float)random.NextDouble() * 18f;
                x[i] = (float)random.NextDouble();
                y[i] = (float)random.NextDouble();
                speed[i] = 0.04f + (float)random.NextDouble() * 0.08f;
                wobble[i] = (float)random.NextDouble() * 6.28f;
                var bubble = new VisualElement { pickingMode = PickingMode.Ignore };
                bubble.AddToClassList("bubble");
                bubble.style.width = size[i];
                bubble.style.height = size[i];
                bubble.style.left = Length.Percent(x[i] * 100f);
                bubbles[i] = bubble;
                Add(bubble);
            }
            schedule.Execute(Step).Every(16);
        }

        void Step(TimerState timer)
        {
            var height = layout.height;
            if (float.IsNaN(height) || height <= 0f) return;
            var seconds = Mathf.Min(timer.deltaTime / 1000f, 0.1f);
            time += seconds;
            for (var i = 0; i < Count; i++)
            {
                y[i] = Mathf.Repeat(y[i] - speed[i] * seconds, 1f);
                var sway = Mathf.Sin(time * 1.3f + wobble[i]) * 10f;
                bubbles[i].style.translate = new Translate(sway, y[i] * (height + size[i]) - size[i]);
            }
        }
    }
}
