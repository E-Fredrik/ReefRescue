using UnityEngine;
using UnityEngine.UIElements;

namespace ReefRescue.Player
{
    public enum HudIconShape
    {
        Bubbles,
        Heart,
        Warning,
        Flag,
        Bag,
        Coin
    }

    [UxmlElement]
    public partial class HudIcon : VisualElement
    {
        const float Box = 24f;

        HudIconShape shape;

        [UxmlAttribute]
        public HudIconShape Shape
        {
            get => shape;
            set
            {
                shape = value;
                MarkDirtyRepaint();
            }
        }

        public HudIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            var scale = Mathf.Min(contentRect.width, contentRect.height) / Box;
            if (scale <= 0f) return;
            var paint = context.painter2D;
            paint.strokeColor = resolvedStyle.color;
            paint.fillColor = resolvedStyle.color;
            paint.lineWidth = 2f * scale;
            paint.lineJoin = LineJoin.Round;
            paint.lineCap = LineCap.Round;
            Vector2 P(float x, float y) => new Vector2(x, y) * scale;

            switch (shape)
            {
                case HudIconShape.Bubbles:
                    Circle(paint, P(7f, 7f), 3f * scale);
                    Circle(paint, P(16f, 4.5f), 2f * scale);
                    Circle(paint, P(12f, 16f), 5f * scale);
                    break;
                case HudIconShape.Heart:
                    paint.BeginPath();
                    paint.MoveTo(P(12f, 20.5f));
                    paint.BezierCurveTo(P(4f, 14f), P(1.5f, 9f), P(5.5f, 5.5f));
                    paint.BezierCurveTo(P(8.5f, 3f), P(12f, 4.5f), P(12f, 7.5f));
                    paint.BezierCurveTo(P(12f, 4.5f), P(15.5f, 3f), P(18.5f, 5.5f));
                    paint.BezierCurveTo(P(22.5f, 9f), P(20f, 14f), P(12f, 20.5f));
                    paint.ClosePath();
                    paint.Stroke();
                    break;
                case HudIconShape.Warning:
                    paint.BeginPath();
                    paint.MoveTo(P(12f, 3f));
                    paint.LineTo(P(22f, 20.5f));
                    paint.LineTo(P(2f, 20.5f));
                    paint.ClosePath();
                    paint.Stroke();
                    paint.BeginPath();
                    paint.MoveTo(P(12f, 9.5f));
                    paint.LineTo(P(12f, 14f));
                    paint.Stroke();
                    paint.BeginPath();
                    paint.Arc(P(12f, 17.2f), 1.2f * scale, 0f, 360f);
                    paint.Fill();
                    break;
                case HudIconShape.Flag:
                    paint.BeginPath();
                    paint.MoveTo(P(5f, 21f));
                    paint.LineTo(P(5f, 3.5f));
                    paint.Stroke();
                    paint.BeginPath();
                    paint.MoveTo(P(5f, 4f));
                    paint.BezierCurveTo(P(10f, 1.5f), P(13f, 7f), P(19f, 4.5f));
                    paint.LineTo(P(19f, 13f));
                    paint.BezierCurveTo(P(13f, 15.5f), P(10f, 10f), P(5f, 12.5f));
                    paint.Stroke();
                    break;
                case HudIconShape.Bag:
                    paint.BeginPath();
                    paint.MoveTo(P(4.5f, 8f));
                    paint.LineTo(P(19.5f, 8f));
                    paint.LineTo(P(20.5f, 21f));
                    paint.LineTo(P(3.5f, 21f));
                    paint.ClosePath();
                    paint.Stroke();
                    paint.BeginPath();
                    paint.MoveTo(P(8.5f, 8f));
                    paint.BezierCurveTo(P(8.5f, 2f), P(15.5f, 2f), P(15.5f, 8f));
                    paint.Stroke();
                    break;
                case HudIconShape.Coin:
                    Circle(paint, P(12f, 12f), 9f * scale);
                    paint.BeginPath();
                    paint.MoveTo(P(12f, 7.5f));
                    paint.LineTo(P(12f, 16.5f));
                    paint.Stroke();
                    break;
            }
        }

        static void Circle(Painter2D paint, Vector2 center, float radius)
        {
            paint.BeginPath();
            paint.Arc(center, radius, 0f, 360f);
            paint.Stroke();
        }
    }
}
