using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TuanziArena.Editor
{
    public static class BattleExitUIAssets
    {
        public const string PrefabPath = "Assets/_Game/Resources/UI/PF_BattleExitUI.prefab";
        private const string ArtPath = "Assets/_Game/Resources/UI/ExitArt/ExitDialog.png";

        [MenuItem("Tools/Tuanzi/Create Battle Exit UI")]
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.ImportAsset(ArtPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048; importer.filterMode = FilterMode.Bilinear;
            // Sprite slicing keeps the original lettering/pixels intact. Buttons are independent
            // images over their exact original positions; tint feedback never shifts the artwork.
            importer.spritesheet = new[]
            {
                Slice("Dialog", new Rect(0, 0, 1478, 1064)),
                Slice("Cancel", new Rect(214, 230, 510, 188)),
                Slice("Exit", new Rect(753, 230, 514, 188))
            };
            importer.SaveAndReimport();
            AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(ArtPath).OfType<Sprite>().ToArray();
            if (sprites.Length != 3) throw new System.InvalidOperationException("Exit sprite import incomplete: " +
                string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(ArtPath).Select(a => a.name + " (" + a.GetType().Name + ")")));
            var root = new GameObject("PF_BattleExitUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                RectTransform overlay = Node("ExitOverlay", root.transform, Vector2.zero, Vector2.zero);
                overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
                var fade = overlay.gameObject.AddComponent<CanvasGroup>();
                var shade = overlay.gameObject.AddComponent<Image>();
                shade.color = new Color(.09f, .04f, .10f, .65f); shade.raycastTarget = true;
                const float scale = 800f / 1478f;
                var card = Node("Dialog", overlay, Vector2.zero, new Vector2(1478, 1064) * scale);
                var artwork = card.gameObject.AddComponent<Image>();
                artwork.sprite = sprites.Single(s => s.name == "Dialog"); artwork.raycastTarget = false;
                var cancel = MakeButton("CancelButton", card, sprites.Single(s => s.name == "Cancel"), scale);
                var exit = MakeButton("ExitButton", card, sprites.Single(s => s.name == "Exit"), scale);
                var leftNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = exit };
                var rightNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cancel };
                cancel.navigation = leftNav; exit.navigation = rightNav;
                var ui = root.AddComponent<BattleExitUI>(); ui.Configure(overlay.gameObject, card, fade, cancel, exit);
                overlay.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
            Debug.Log("BATTLE_EXIT_UI_READY: " + PrefabPath);
        }

        private static SpriteMetaData Slice(string name, Rect rect) => new SpriteMetaData
            { name = name, rect = rect, alignment = (int)SpriteAlignment.Center, pivot = Vector2.one * .5f };

        private static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }

        private static Button MakeButton(string name, Transform parent, Sprite sprite, float scale)
        {
            var rect = Node(name, parent, (sprite.rect.center - new Vector2(739, 532)) * scale, sprite.rect.size * scale);
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1f, .96f, .94f);
            colors.selectedColor = Color.white; colors.pressedColor = new Color(.8f, .84f, .94f);
            colors.disabledColor = new Color(.75f, .75f, .75f); colors.fadeDuration = .08f;
            button.colors = colors; return button;
        }
    }
}
