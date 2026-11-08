using System.Collections.Generic;
using UnityEngine;

namespace TuanziArena
{
    // World-space decoration, independent of UI hiding and the rotating unused-action arrows.
    // A separate visual child keeps all geometry away from the character's physics collider.
    [DisallowMultipleComponent]
    public sealed class UnitTeamRing : MonoBehaviour
    {
        private UnitActor owner;
        private Transform ring;
        private MeshRenderer view;
        private Mesh mesh;
        private Material material;
        private Color tint;
        private bool visible;
        private float sizeRatio;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        public void Configure(UnitActor actor, bool show, float ratio, Color color)
        {
            owner = actor; visible = show; sizeRatio = Mathf.Max(1.05f, ratio);
            if (ring == null)
            {
                ring = new GameObject("TeamColorRing").transform;
                ring.SetParent(transform, false);
                mesh = new Mesh { name = "SoftBubbleTeamRing" };
                ring.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                view = ring.gameObject.AddComponent<MeshRenderer>();
                material = new Material(Shader.Find("Sprites/Default")) { name = "TeamRingMaterial" };
                material.mainTexture = Texture2D.whiteTexture;
                view.sharedMaterial = material;
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows = false;
                tint = color; Build();
            }
            if (tint != color) { tint = color; Build(); }
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (view == null || owner == null) return;
            SpriteRenderer body = owner.BodyVisual;
            view.enabled = visible && isActiveAndEnabled && owner.isActiveAndEnabled && owner.IsAlive &&
                body != null && body.enabled && body.gameObject.activeInHierarchy;
            if (!view.enabled) return;
            Vector3 size = body.bounds.size;
            float diameter = Mathf.Max(size.x, size.y) * sizeRatio;
            Vector3 scale = transform.lossyScale;
            ring.localScale = new Vector3(diameter / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                diameter / Mathf.Max(0.0001f, Mathf.Abs(scale.y)), 1f);
            ring.position = body.bounds.center;
            // Keep the bubble's highlight at the upper left rather than spinning with an action UI.
            ring.rotation = Quaternion.identity;
            view.sortingLayerID = body.sortingLayerID;
            view.sortingOrder = body.sortingOrder - 2;
        }

        private Color Shade(float alpha, float white = 0f)
        {
            Color color = Color.Lerp(tint, Color.white, white);
            color.a = tint.a * alpha; return color;
        }

        private void Build()
        {
            vertices.Clear(); colors.Clear(); triangles.Clear();
            // A very faint bubble interior, a soft inner rim, a round coloured band and a feathered
            // outer edge. The middle stays clear enough to retain the artwork's original colours.
            Band(0f, 0.416f, 0f, 360f, Shade(0.055f), Shade(0.055f));
            Band(0.416f, 0.434f, 0f, 360f, Shade(0.10f), Shade(0.65f));
            Band(0.434f, 0.464f, 0f, 360f, Shade(0.9f, 0.1f), Shade(1f));
            Band(0.464f, 0.5f, 0f, 360f, Shade(0.45f), Shade(0f));
            // Rounded glossy accent, like a little jelly bubble rather than a hard targeting reticle.
            Band(0.441f, 0.451f, 65f, 132f, Shade(0.85f, 0.85f), Shade(0.85f, 0.85f));
            Disc(Point(0.446f, 65f), 0.005f, Shade(0.85f, 0.85f));
            Disc(Point(0.446f, 132f), 0.005f, Shade(0.85f, 0.85f));
            Disc(Point(0.446f, 148f), 0.014f, Shade(0.8f, 0.8f));
            Disc(Point(0.446f, 315f), 0.008f, Shade(0.55f, 0.65f));
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private static Vector3 Point(float radius, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }

        private void Band(float inner, float outer, float from, float to, Color inside, Color outside)
        {
            int segments = Mathf.Max(4, Mathf.CeilToInt((to - from) / 3f));
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)segments), b = Mathf.Lerp(from, to, (i + 1f) / segments);
                int index = vertices.Count;
                vertices.Add(Point(inner, a)); vertices.Add(Point(outer, a));
                vertices.Add(Point(outer, b)); vertices.Add(Point(inner, b));
                colors.Add(inside); colors.Add(outside); colors.Add(outside); colors.Add(inside);
                triangles.Add(index); triangles.Add(index + 1); triangles.Add(index + 2);
                triangles.Add(index); triangles.Add(index + 2); triangles.Add(index + 3);
            }
        }

        private void Disc(Vector3 center, float radius, Color color)
        {
            int index = vertices.Count;
            vertices.Add(center); colors.Add(color);
            const int segments = 16;
            for (int i = 0; i <= segments; i++) { vertices.Add(center + Point(radius, i * 360f / segments)); colors.Add(color); }
            for (int i = 0; i < segments; i++) { triangles.Add(index); triangles.Add(index + i + 1); triangles.Add(index + i + 2); }
        }

        private void OnDisable() { if (view != null) view.enabled = false; }
        private void OnDestroy()
        {
            if (ring != null) Destroy(ring.gameObject);
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
