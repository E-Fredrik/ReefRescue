using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.TrashBeach
{
    public static class DashedRing
    {
        static readonly Color Teal = new Color(79f / 255f, 195f / 255f, 201f / 255f, 0.55f);

        public static void Draw(MeshGenerationContext context)
        {
            var rect = context.visualElement.contentRect;
            var radius = Mathf.Min(rect.width, rect.height) * 0.5f - 2f;
            var paint = context.painter2D;
            paint.strokeColor = Teal;
            paint.lineWidth = 2f;
            const int dashes = 48;
            for (var i = 0; i < dashes; i++)
            {
                var from = i * 360f / dashes;
                paint.BeginPath();
                paint.Arc(rect.center, radius, from, from + 180f / dashes);
                paint.Stroke();
            }
        }
    }
}
