using System.Collections.Generic;
using UnityEngine;

namespace TuanziArena
{
    // Reusable visual geometry, with no collider. It never participates in trajectory queries.
    internal sealed class AimBubbleMarker
    {
        private const int Segments = 96;
        private readonly GameObject host;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly List<Vector3> vertices = new List<Vector3>(1400);
        private readonly List<Color> colors = new List<Color>(1400);
        private readonly List<int> indices = new List<int>(2200);
        private float lastRadius = -1f, lastWidth;
        private Color lastFill, lastRim, lastHighlight;

        public AimBubbleMarker(Transform parent, string name)
        {
            host = new GameObject(name);
            host.transform.SetParent(parent, false);
            mesh = new Mesh { name = name + "Mesh" };
            material = new Material(Shader.Find("Sprites/Default")) { name = name + "Material" };
            material.mainTexture = Texture2D.whiteTexture;
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = host.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.sortingOrder = 19; // Let the dotted line remain readable through the fill.
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            host.SetActive(false);
        }

        public void Show(Vector2 position, float radius, float width, Color fill, Color rim, Color highlight)
        {
            width = Mathf.Clamp(width, .001f, radius * .15f);
            if (radius != lastRadius || width != lastWidth || fill != lastFill || rim != lastRim || highlight != lastHighlight)
            {
                Build(radius, width, fill, rim, highlight);
                lastRadius = radius; lastWidth = width; lastFill = fill; lastRim = rim; lastHighlight = highlight;
            }
            host.transform.position = new Vector3(position.x, position.y, -.19f);
            host.transform.rotation = Quaternion.identity;
            Vector3 parentScale = host.transform.parent.lossyScale;
            host.transform.localScale = new Vector3(1f / Mathf.Max(.0001f, Mathf.Abs(parentScale.x)),
                1f / Mathf.Max(.0001f, Mathf.Abs(parentScale.y)), 1f);
            host.SetActive(true);
        }

        private void Build(float radius, float width, Color fill, Color rim, Color highlight)
        {
            vertices.Clear(); colors.Clear(); indices.Clear();
            Add(Vector2.zero, Alpha(fill, .35f));
            for (int i = 0; i < Segments; i++) Add(OnCircle(i * 360f / Segments, radius), fill);
            for (int i = 0; i < Segments; i++)
            {
                indices.Add(0); indices.Add(i + 1); indices.Add((i + 1) % Segments + 1);
                float a = i * 360f / Segments, b = (i + 1) * 360f / Segments;
                Ring(a, b, radius - width, radius, rim, rim);
                Ring(a, b, radius, radius + width * 2.5f, Alpha(rim, .25f), Alpha(rim, 0));
                // A soft lavender lower rim gives the bubble a different silhouette from the reference.
                if (a >= 220 && b <= 310)
                    Ring(a, b, radius - width * 2.8f, radius - width * 1.8f,
                        new Color(.85f, .76f, 1f, rim.a * .45f), new Color(.85f, .76f, 1f, rim.a * .45f));
            }
            // Rounded crescent and a tiny four-point glint; all highlights stay inside the bubble.
            float glossRadius = radius * .77f, glossWidth = width * .85f;
            for (int i = 0; i < 20; i++)
                Ring(92 + i * 2.8f, 92 + (i + 1) * 2.8f, glossRadius - glossWidth, glossRadius + glossWidth, highlight, highlight);
            Disc(OnCircle(92, glossRadius), glossWidth, highlight);
            Disc(OnCircle(148, glossRadius), glossWidth, highlight);
            Vector2 sparkle = new Vector2(.45f, .43f) * radius;
            float size = radius * .13f;
            Quad(sparkle + Vector2.up * size, sparkle + Vector2.right * size * .32f,
                sparkle - Vector2.up * size, sparkle - Vector2.right * size * .32f, highlight, highlight);
            Quad(sparkle + Vector2.right * size, sparkle + Vector2.up * size * .32f,
                sparkle - Vector2.right * size, sparkle - Vector2.up * size * .32f, highlight, highlight);
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices, 0); mesh.RecalculateBounds();
        }

        private void Ring(float a, float b, float inner, float outer, Color inside, Color outside) =>
            Quad(OnCircle(a, inner), OnCircle(a, outer), OnCircle(b, outer), OnCircle(b, inner), inside, outside);
        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color inside, Color outside)
        {
            int start = vertices.Count;
            Add(a, inside); Add(b, outside); Add(c, outside); Add(d, inside);
            indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
            indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
        }
        private void Disc(Vector2 center, float radius, Color color)
        {
            int start = vertices.Count; Add(center, color);
            for (int i = 0; i < 16; i++) Add(center + OnCircle(i * 22.5f, radius), color);
            for (int i = 0; i < 16; i++) { indices.Add(start); indices.Add(start + i + 1); indices.Add(start + (i + 1) % 16 + 1); }
        }
        private void Add(Vector2 point, Color color) { vertices.Add(point); colors.Add(color); }
        private static Vector2 OnCircle(float degrees, float radius) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;
        private static Color Alpha(Color color, float factor) { color.a *= factor; return color; }
        public void Hide() => host.SetActive(false);
        public void Dispose() { Release(host); Release(mesh); Release(material); }
        private static void Release(Object resource) { if (Application.isPlaying) Object.Destroy(resource); else Object.DestroyImmediate(resource); }
    }
}
