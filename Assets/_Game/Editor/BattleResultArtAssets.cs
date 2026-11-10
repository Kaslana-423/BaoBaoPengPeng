using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TuanziArena.Editor
{
    public static class BattleResultArtAssets
    {
        public const string ArtFolder = "Assets/_Game/Resources/UI/ResultArt";
        private const string PrefabPath = "Assets/_Game/Resources/UI/PF_BattleResultUI.prefab";
        private static readonly string[] Names = { "ResultPanel", "ResultHeaderBlue", "ResultHeaderRed", "ResultVictory", "ResultDefeat", "ResultRestart" };
        public static bool HasArtwork => File.Exists(ArtFolder + "/ResultPanel.png");

        [MenuItem("Tools/Tuanzi/Apply Result Artwork")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Stop Play before applying result artwork.");
            foreach (string name in Names)
            {
                string path = ArtFolder + "/" + name + ".png";
                AssetDatabase.ImportAsset(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new System.IO.FileNotFoundException(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var ui = root.GetComponent<BattleResultUI>();
                var card = (RectTransform)root.transform.Find("ResultOverlay/ResultCard");
                card.sizeDelta = new Vector2(760, 660);
                foreach (string name in new[] { "Shadow", "EmblemBack", "Star", "MatchComplete", "ScoreInset" })
                    card.Find(name).gameObject.SetActive(false);
                var panel = ReplaceGraphic(card.Find("Card"), "ResultPanel", Vector2.zero, new Vector2(760, 660));
                var header = ReplaceGraphic(card.Find("Accent"), "ResultHeaderBlue", new Vector2(0, 225), new Vector2(680, 226));
                Transform outcomeNode = card.Find("OutcomeArtwork");
                if (outcomeNode == null)
                {
                    outcomeNode = new GameObject("OutcomeArtwork", typeof(RectTransform)).transform;
                    outcomeNode.SetParent(card, false);
                }
                var outcome = ReplaceGraphic(outcomeNode, "ResultVictory", new Vector2(0, 83), new Vector2(420, 140));
                card.Find("Title").gameObject.SetActive(false);
                FormatText(card, "Subtitle", new Vector2(0, 19), new Vector2(650, 36), 22, new Color(.36f, .23f, .34f), false);
                FormatText(card, "PlayerLabel", new Vector2(-180, -24), new Vector2(150, 40), 29, new Color(.20f, .53f, .94f), false);
                FormatText(card, "EnemyLabel", new Vector2(180, -24), new Vector2(150, 40), 29, new Color(.96f, .29f, .44f), false);
                FormatText(card, "PlayerScore", new Vector2(-180, -89), new Vector2(150, 105), 88, new Color(.22f, .52f, .94f), true);
                FormatText(card, "EnemyScore", new Vector2(180, -89), new Vector2(150, 105), 88, new Color(.96f, .28f, .43f), true);
                FormatText(card, "Dash", new Vector2(0, -86), new Vector2(100, 90), 60, new Color(.36f, .23f, .34f), true);
                Transform buttonNode = card.Find("RestartButton");
                var buttonImage = ReplaceGraphic(buttonNode, "ResultRestart", new Vector2(0, -215), new Vector2(390, 130));
                buttonImage.raycastTarget = true;
                buttonNode.Find("Label").gameObject.SetActive(false);
                var button = buttonNode.GetComponent<Button>(); button.targetGraphic = buttonImage;
                var colors = button.colors;
                colors.normalColor = Color.white; colors.highlightedColor = new Color(1f, .96f, .9f);
                colors.pressedColor = new Color(.8f, .86f, 1f); colors.disabledColor = Color.white; button.colors = colors;
                if (buttonNode.GetComponent<MenuButtonFeedback>() == null) buttonNode.gameObject.AddComponent<MenuButtonFeedback>();
                ui.ConfigureArtwork(header, outcome, Sprite("ResultHeaderBlue"), Sprite("ResultHeaderRed"), Sprite("ResultVictory"), Sprite("ResultDefeat"));
                var refs = new SerializedObject(ui);
                refs.FindProperty("accent").objectReferenceValue = null;
                refs.FindProperty("emblem").objectReferenceValue = null;
                refs.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("RESULT_ARTWORK_READY: " + PrefabPath);
        }

        private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/" + name + ".png");
        private static Image ReplaceGraphic(Transform node, string name, Vector2 position, Vector2 size)
        {
            var old = node.GetComponent<BattleUIGraphic>();
            if (old != null) Object.DestroyImmediate(old);
            var image = node.GetComponent<Image>();
            if (image == null) image = node.gameObject.AddComponent<Image>();
            var rect = (RectTransform)node; rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            image.sprite = Sprite(name); image.color = Color.white;
            image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }
        private static void FormatText(Transform card, string name, Vector2 position, Vector2 size, int fontSize, Color color, bool digits)
        {
            var text = card.Find(name).GetComponent<Text>();
            text.rectTransform.anchoredPosition = position; text.rectTransform.sizeDelta = size;
            text.font = AssetDatabase.LoadAssetAtPath<Font>(digits ? "Assets/_Game/Art/Fonts/LilitaOne-Regular.ttf" : "Assets/_Game/Art/Fonts/ZCOOLKuaiLe-Regular.ttf");
            text.fontStyle = FontStyle.Normal; text.fontSize = fontSize;
            text.color = color; text.raycastTarget = false;
            var outline = text.GetComponent<Outline>();
            if (outline == null) outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, .95f); outline.effectDistance = Vector2.one * (digits ? 3f : 1.5f);
        }
    }
}
