using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TuanziArena.Editor
{
    public static class UnitStatsTMPAssets
    {
        private const string Folder = "Assets/_Game/Resources/Fonts";
        private const string FontPath = Folder + "/Fredoka-Numbers SDF.asset";
        [MenuItem("Tools/Tuanzi/Apply Unit TMP Number Style")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Stop Play first.");
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Art/Fonts/Fredoka-SemiBold.ttf");
                font = TMP_FontAsset.CreateFontAsset(source, 90, 12, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, false);
                if (font == null || !font.TryAddCharacters("0123456789+-? "))
                    throw new System.InvalidOperationException("Could not create rounded number font.");
                font.name = "Fredoka-Numbers SDF";
                font.atlasPopulationMode = AtlasPopulationMode.Static;
                font.atlasTextures[0].name = "Fredoka-Numbers Atlas";
                font.material.name = "Fredoka-Numbers Base";
                AssetDatabase.CreateAsset(font, FontPath);
                AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
                AssetDatabase.AddObjectToAsset(font.material, font);
                EditorUtility.SetDirty(font);
            }
            Material player = Preset(font, "Fredoka-Player", new Color(.06f, .24f, .65f));
            Material enemy = Preset(font, "Fredoka-Enemy", new Color(.68f, .06f, .17f));
            AssetDatabase.SaveAssets();
            const string path = "Assets/_Game/Prefabs/Units/PF_DangoUnit.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var ui = root.GetComponent<UnitStatsUI>();
                ui.BuildView();
                ui.ConfigureNumberStyle(font, player, enemy);
                foreach (var label in new[] { ui.AttackText, ui.HealthText })
                {
                    if (label == null) throw new System.InvalidOperationException("Missing TMP value in unit prefab.");
                    label.fontStyle = FontStyles.Normal;
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Overflow;
                    label.enableAutoSizing = true;
                    label.fontSizeMax = Mathf.Max(label.fontSizeMax, label.fontSize);
                    label.fontSizeMin = 12f;
                    label.extraPadding = true;
                    label.raycastTarget = false;
                    label.UpdateMeshPadding();
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("UNIT_TMP_ART_READY: rounded digits, blue/red outline materials and prefab references.");
        }

        private static Material Preset(TMP_FontAsset font, string name, Color outline)
        {
            string path = Folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(font.material) { name = name };
            material.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, .22f);
            material.EnableKeyword("OUTLINE_ON");
            // Retain any outline tuning made for the previous number font.
            var previous = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/" + name.Replace("Fredoka-", "LilitaOne-") + ".mat");
            if (previous != null)
            {
                material.SetColor(ShaderUtilities.ID_OutlineColor, previous.GetColor(ShaderUtilities.ID_OutlineColor));
                material.SetFloat(ShaderUtilities.ID_OutlineWidth, previous.GetFloat(ShaderUtilities.ID_OutlineWidth));
                material.SetColor(ShaderUtilities.ID_FaceColor, previous.GetColor(ShaderUtilities.ID_FaceColor));
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
