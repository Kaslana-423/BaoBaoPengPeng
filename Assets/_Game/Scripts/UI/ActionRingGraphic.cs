using UnityEngine;
using UnityEngine.UI;

namespace TuanziArena
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ActionRingGraphic : MaskableGraphic
    {
        [SerializeField] private float rotationSpeed = 70f;
        [SerializeField, Min(1f)] private float thickness = 13f;
        [SerializeField, Min(1f)] private float arrowLength = 22f;
        [SerializeField, Min(1f)] private float arrowWidth = 28f;
        [SerializeField, Min(0f)] private float borderWidth = 2f;
        [SerializeField] private Color borderColor = new Color(0.16f, 0.30f, 0.12f, 0.95f);
        private float angle;

        private void Update()
        {
            if (!Application.isPlaying) return;
            angle = Mathf.Repeat(angle + rotationSpeed * Time.deltaTime, 360f);
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float padding = Mathf.Max(thickness, arrowWidth) * 0.5f + borderWidth + 3f;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f - padding;
            if (radius <= thickness) return;
            // Outline first, then fill both the arc and the head. This keeps the neck continuous
            // rather than drawing a dark seam where a triangle joins the thick curved body.
            Color outline = borderColor; outline.a *= color.a;
            if (borderWidth > 0f)
            {
                Arrow(mesh, rect.center, radius, 12f, 151f, borderWidth, outline);
                Arrow(mesh, rect.center, radius, 192f, 331f, borderWidth, outline);
            }
            Arrow(mesh, rect.center, radius, 12f, 151f, 0f, color);
            Arrow(mesh, rect.center, radius, 192f, 331f, 0f, color);
        }

        private void Arrow(VertexHelper mesh, Vector2 centre, float radius, float start, float end, float padding, Color tint)
        {
            float half = thickness * 0.5f + padding;
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(start, end, i / (float)segments) * Mathf.Deg2Rad;
                float b = Mathf.Lerp(start, end, (i + 1f) / segments) * Mathf.Deg2Rad;
                Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                int vertex = mesh.currentVertCount;
                mesh.AddVert(centre + da * (radius - half), tint, Vector2.zero);
                mesh.AddVert(centre + da * (radius + half), tint, Vector2.zero);
                mesh.AddVert(centre + db * (radius + half), tint, Vector2.zero);
                mesh.AddVert(centre + db * (radius - half), tint, Vector2.zero);
                mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
                mesh.AddTriangle(vertex, vertex + 2, vertex + 3);
            }
            float startRadians = start * Mathf.Deg2Rad;
            Disc(mesh, centre + new Vector2(Mathf.Cos(startRadians), Mathf.Sin(startRadians)) * radius, half, tint);
            float radians = end * Mathf.Deg2Rad;
            Vector2 radial = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            Vector2 tangent = new Vector2(-radial.y, radial.x);
            Vector2 tip = centre + radial * radius + tangent * (arrowLength + padding * 1.8f);
            Vector2 tail = centre + radial * radius - tangent * (4f + padding);
            int index = mesh.currentVertCount;
            mesh.AddVert(tip, tint, Vector2.zero);
            mesh.AddVert(tail + radial * (arrowWidth * 0.5f + padding), tint, Vector2.zero);
            mesh.AddVert(tail - radial * (arrowWidth * 0.5f + padding), tint, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
        }

        private static void Disc(VertexHelper mesh, Vector2 centre, float radius, Color tint)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(centre, tint, Vector2.zero);
            const int segments = 20;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                mesh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
            }
            for (int i = 0; i < segments; i++) mesh.AddTriangle(index, index + i + 1, index + i + 2);
        }
    }
}
