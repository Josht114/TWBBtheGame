using UnityEngine;
using UnityEngine.UIElements;

namespace Oil.Presentation
{
    /// <summary>A round pressure gauge with a needle and a safe band.</summary>
    public class Gauge : VisualElement
    {
        // The scale runs clockwise from lower left to lower right.
        private const float Sweep = 240f;

        private readonly VisualElement needle = new VisualElement { pickingMode = PickingMode.Ignore };
        private float bandStart, bandEnd;

        public Gauge()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("gauge");
            needle.AddToClassList("gauge-needle");
            var band = new VisualElement { pickingMode = PickingMode.Ignore };
            band.AddToClassList("fill");
            band.generateVisualContent += Draw;
            Add(band);
            Add(needle);
        }

        /// <summary>All from 0 to 1 along the scale.</summary>
        public void Show(float marker, float start, float end)
        {
            needle.style.rotate = new Rotate(-Sweep / 2 + Sweep * marker);
            bandStart = start;
            bandEnd = end;
            this[0].MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect area = context.visualElement.contentRect;
            Painter2D painter = context.painter2D;
            painter.strokeColor = new Color(0.36f, 0.5f, 0.2f);
            painter.lineWidth = area.width * 0.07f;
            painter.BeginPath();
            painter.Arc(area.center, area.width * 0.33f, Angle(bandStart), Angle(bandEnd));
            painter.Stroke();
        }

        private static float Angle(float along) => -90 - Sweep / 2 + Sweep * along;
    }
}
