using System.Collections.Generic;
using UnityEngine;

namespace TuanziArena
{
    // One reusable, purely visual mesh pair. The bubble stretches toward the pointer while the
    // actual launch/trajectory stays in the opposite direction, as in the existing slingshot input.
    [DisallowMultipleComponent]
    public sealed class DragAimBubble : MonoBehaviour
    {
        [SerializeField] private DragBubbleSettings settings;
        private DragBubbleSettings fallback;
        private UnitActor target;
        private Transform root;
        private Mesh rangeMesh, bubbleMesh;
        private MeshRenderer rangeView, bubbleView;
        private Material material;
        private const int Segments = 160;
        private readonly Vector2[] contour = new Vector2[Segments];
        private readonly List<Vector3> vertices = new List<Vector3>(1000);
        private readonly List<Color> colors = new List<Color>(1000);
        private readonly List<int> triangles = new List<int>(1600);
        public bool IsVisible => root != null && root.gameObject.activeSelf;
        public float PowerRatio { get; private set; }

        public void Show(UnitActor unit, Vector2 mouseWorld, float maxDragDistance)
        {
            EnsureObjects();
            if (!isActiveAndEnabled || !settings.enableEffect || unit == null || !unit.CanLaunch) { Hide(); return; }
            target = unit;
            CircleCollider2D circle = unit.GetComponent<CircleCollider2D>();
            Vector3 scale = unit.transform.lossyScale;
            float radius = circle.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)) * settings.bubbleRadiusScale;
            Vector2 centre = unit.Body.position;
            Vector2 pull = Vector2.ClampMagnitude(mouseWorld - centre, Mathf.Max(0.01f, maxDragDistance));
            float distance = pull.magnitude;
            PowerRatio = Mathf.Clamp01(distance / Mathf.Max(0.01f, maxDragDistance));
            Vector2 direction = distance > 0.0001f ? pull / distance : Vector2.left;
            Vector2 side = new Vector2(-direction.y, direction.x);
            root.gameObject.SetActive(true);
            root.position = new Vector3(centre.x, centre.y, unit.transform.position.z);
            // World-size geometry must not inherit arbitrary scale/rotation of the input controller.
            root.rotation = Quaternion.identity;
            Vector3 parentScale = transform.lossyScale;
            root.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)), 1f);
            SpriteRenderer body = unit.BodyVisual;
            rangeView.sortingLayerID = bubbleView.sortingLayerID = body != null ? body.sortingLayerID : 0;
            rangeView.sortingOrder = body != null ? body.sortingOrder - 5 : 0;
            bubbleView.sortingOrder = body != null ? body.sortingOrder - 1 : 4;

            float rangeRadius = Mathf.Max(maxDragDistance * settings.rangeRadiusScale, radius * 1.5f);
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                contour[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rangeRadius;
            }
            Build(rangeMesh, settings.rangeFill, settings.rangeRim, settings.rimWidth * 0.8f, false);

            // Rounded end caps keep their curvature as the middle stretches. A quintic blend
            // has continuous first/second derivatives, avoiding a pointed ellipse tip or a kink
            // between the cap and the stretched body. The far end still reaches the pointer.
            float extension = Mathf.Max(0f, distance - radius);
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                float cosine = Mathf.Cos(a);
                float blend = Mathf.Clamp01((cosine + 0.45f) / 0.9f);
                blend = blend * blend * blend * (blend * (blend * 6f - 15f) + 10f);
                float x = radius * cosine + extension * blend;
                float taper = Mathf.SmoothStep(0f, 1f, (cosine + 1f) * 0.5f);
                float y = radius * Mathf.Sin(a) * (1f - settings.tipNarrowing * PowerRatio * taper);
                contour[i] = direction * x + side * y;
            }
            Color fill = settings.bubbleFill;
            fill.a *= Mathf.Lerp(0.7f, 1f, PowerRatio);
            Build(bubbleMesh, fill, settings.bubbleRim, settings.rimWidth, true);
        }

        private void EnsureObjects()
        {
            if (settings == null) settings = Resources.Load<DragBubbleSettings>("DragBubbleSettings");
            if (settings == null)
            {
                fallback = ScriptableObject.CreateInstance<DragBubbleSettings>();
                fallback.hideFlags = HideFlags.HideAndDontSave; settings = fallback;
            }
            if (root != null) return;
            root = new GameObject("DragBubbleEffect").transform; root.SetParent(transform, false);
            material = new Material(Shader.Find("Sprites/Default")) { name = "DragBubbleMaterial" };
            material.mainTexture = Texture2D.whiteTexture;
            rangeMesh = CreateLayer("TransparentRange", out rangeView);
            bubbleMesh = CreateLayer("ElasticBubble", out bubbleView);
            root.gameObject.SetActive(false);
        }

        private Mesh CreateLayer(string name, out MeshRenderer view)
        {
            GameObject child = new GameObject(name); child.transform.SetParent(root, false);
            Mesh mesh = new Mesh { name = name }; mesh.MarkDynamic();
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = child.AddComponent<MeshRenderer>(); view.sharedMaterial = material;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; view.receiveShadows = false;
            return mesh;
        }

        private void Build(Mesh mesh, Color fill, Color rim, float width, bool gloss)
        {
            vertices.Clear(); colors.Clear(); triangles.Clear();
            Add(Vector2.zero, Alpha(fill, 0.35f));
            for (int i = 0; i < Segments; i++) Add(contour[i], fill);
            for (int i = 0; i < Segments; i++)
            {
                triangles.Add(0); triangles.Add(i + 1); triangles.Add((i + 1) % Segments + 1);
            }
            for (int i = 0; i < Segments; i++)
            {
                int next = (i + 1) % Segments;
                Vector2 normalA = Normal(i), normalB = Normal(next);
                Quad(contour[i] - normalA * width, contour[i] + normalA * width,
                    contour[next] + normalB * width, contour[next] - normalB * width, rim, rim, rim, rim);
                Quad(contour[i] + normalA * width, contour[i] + normalA * width * 4f,
                    contour[next] + normalB * width * 4f, contour[next] + normalB * width,
                    Alpha(rim, 0.18f), Alpha(rim, 0f), Alpha(rim, 0f), Alpha(rim, 0.18f));
                if (!gloss) continue;
                // The upper-facing edge catches a soft white highlight as the bubble turns.
                float shineA = Mathf.Pow(Mathf.Max(0f, Vector2.Dot(normalA, new Vector2(-0.4f, 0.9165f))), 5f);
                float shineB = Mathf.Pow(Mathf.Max(0f, Vector2.Dot(normalB, new Vector2(-0.4f, 0.9165f))), 5f);
                Color a = new Color(1f, 1f, 1f, shineA * 0.65f), b = new Color(1f, 1f, 1f, shineB * 0.65f);
                Quad(contour[i] - normalA * width * 3.8f, contour[i] - normalA * width * 2.3f,
                    contour[next] - normalB * width * 2.3f, contour[next] - normalB * width * 3.8f, a, a, b, b);
            }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
        }

        private Vector2 Normal(int i)
        {
            Vector2 tangent = contour[(i + 1) % Segments] - contour[(i + Segments - 1) % Segments];
            return new Vector2(tangent.y, -tangent.x).normalized;
        }
        private static Color Alpha(Color color, float ratio) { color.a *= ratio; return color; }
        private void Add(Vector2 point, Color color) { vertices.Add(point); colors.Add(color); }
        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int index = vertices.Count; Add(a, ca); Add(b, cb); Add(c, cc); Add(d, cd);
            triangles.Add(index); triangles.Add(index + 1); triangles.Add(index + 2);
            triangles.Add(index); triangles.Add(index + 2); triangles.Add(index + 3);
        }
        public void Hide() { if (root != null) root.gameObject.SetActive(false); target = null; PowerRatio = 0f; }
        private void LateUpdate() { if (target != null && !target.CanLaunch) Hide(); }
        private void OnDisable() => Hide();
        private void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
            if (rangeMesh != null) Destroy(rangeMesh);
            if (bubbleMesh != null) Destroy(bubbleMesh);
            if (material != null) Destroy(material);
            if (fallback != null) Destroy(fallback);
        }
    }
}
