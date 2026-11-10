using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TuanziArena.Editor
{
    public static class TotalDamageArtAssets
    {
        public const string ArtFolder = "Assets/_Game/Resources/UI/TotalDamageArt";
        private const string PrefabPath = "Assets/_Game/Resources/UI/PF_DamageFeedbackUI.prefab";
        public static bool HasArtwork => File.Exists(ArtFolder + "/TotalDamagePlayer.png") && File.Exists(ArtFolder + "/TotalDamageEnemy.png");

        [MenuItem("Tools/Tuanzi/Apply Total Damage Artwork")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Stop Play before applying artwork.");
            Sprite player = Import("TotalDamagePlayer"), enemy = Import("TotalDamageEnemy");
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var total = (RectTransform)root.transform.Find("SafeArea/TotalDamage");
                var punch = (RectTransform)total.Find("Punch");
                Vector2 size = new Vector2(300f, 103f);
                total.sizeDelta = punch.sizeDelta = size;
                punch.Find("Shadow").gameObject.SetActive(false);
                // Retain the old panel as a fallback for a missing sprite, with its existing tint.
                punch.Find("Panel").gameObject.SetActive(false);
                Transform node = punch.Find("PanelArtwork");
                if (node == null)
                {
                    node = new GameObject("PanelArtwork", typeof(RectTransform)).transform;
                    node.SetParent(punch, false);
                }
                node.SetSiblingIndex(punch.Find("Panel").GetSiblingIndex() + 1);
                var image = node.GetComponent<Image>();
                if (image == null) image = node.gameObject.AddComponent<Image>();
                var rect = (RectTransform)node;
                rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
                rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size;
                image.sprite = player; image.color = Color.white;
                image.preserveAspect = true; image.raycastTarget = false;
                punch.Find("Title").gameObject.SetActive(false);
                var number = punch.Find("Total").GetComponent<Text>();
                number.rectTransform.anchoredPosition = new Vector2(0f, -17f);
                number.rectTransform.sizeDelta = new Vector2(170f, 53f);
                number.resizeTextForBestFit = true; number.resizeTextMinSize = 18;
                number.resizeTextMaxSize = Resources.Load<DamageFeedbackSettings>("DamageFeedbackSettings").totalFontSize;
                // Keep the original hit flash, but confined to the inside of the new artwork.
                ((RectTransform)punch.Find("ShineClip")).sizeDelta = new Vector2(240f, 64f);
                ((RectTransform)punch.Find("Burst")).sizeDelta = new Vector2(360f, 150f);
                Vector2[] stars = { new Vector2(-149f, 10f), new Vector2(149f, -10f), new Vector2(100f, 40f), new Vector2(-100f, -40f) };
                for (int i = 0; i < stars.Length; i++) ((RectTransform)punch.Find("Sparkle_" + i)).anchoredPosition = stars[i];
                total.GetComponent<TotalDamageView>().ConfigureArtwork(image, player, enemy);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("TOTAL_DAMAGE_ARTWORK_READY: " + PrefabPath);
        }

        private static Sprite Import(string name)
        {
            string path = ArtFolder + "/" + name + ".png";
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
