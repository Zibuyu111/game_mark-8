using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mark8Comic.Editor
{
    /// <summary>
    /// Assets/Resources/Pages 和 Assets/Resources/UI 下的贴图导入成
    /// Sprite（Single）、Point 过滤、不压缩、不开 mipmap、不改尺寸。
    /// </summary>
    public sealed class PageSpriteImport : AssetPostprocessor
    {
        // 九宫格的边框（像素，贴图已按 exportScale 放大）：面板、卡片、按钮拉伸时四角不变形
        private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "ui_card", new Vector4(36f, 36f, 36f, 36f) },
            { "ui_panel", new Vector4(20f, 20f, 20f, 20f) },
            { "btn_normal", new Vector4(14f, 14f, 14f, 14f) },
            { "btn_hover", new Vector4(14f, 14f, 14f, 14f) },
            { "btn_pressed", new Vector4(14f, 14f, 14f, 14f) },
        };

        private static bool IsManaged(string assetPath)
        {
            var path = assetPath.Replace('\\', '/').ToLowerInvariant();
            return path.StartsWith("assets/resources/pages/") || path.StartsWith("assets/resources/ui/")
                || path.StartsWith("assets/resources/workshop/") || path.StartsWith("assets/resources/storyactors/")
                || path.StartsWith("assets/resources/storysets/") || path.StartsWith("assets/resources/storyprops/")
                || path.StartsWith("assets/resources/storytiles/");
        }

        private void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            if (path.StartsWith("Assets/Resources/StoryMaps/") || path.StartsWith("Assets/Resources/MapActors/"))
            {
                var atlas = (TextureImporter)assetImporter;
                atlas.textureType = TextureImporterType.Default;
                atlas.filterMode = FilterMode.Point;
                atlas.wrapMode = TextureWrapMode.Clamp;
                atlas.mipmapEnabled = false;
                atlas.textureCompression = TextureImporterCompression.Uncompressed;
                atlas.npotScale = TextureImporterNPOTScale.None;
                return;
            }
            if (!IsManaged(assetPath)) return;
            var importer = (TextureImporter)assetImporter;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None; // 不改尺寸的关键：720×960 不是 2 的幂。
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = true;
            Vector4 border;
            var fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (Borders.TryGetValue(fileName, out border)) importer.spriteBorder = border;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        /// <summary>批处理里调用：强制重导入这两个目录的贴图。打包前先调用。</summary>
        public static void ForceReimportPagesAndUi()
        {
            AssetDatabase.Refresh();
            foreach (var dir in new[] { "Assets/Resources/Pages", "Assets/Resources/UI", "Assets/Resources/Workshop",
                         "Assets/Resources/StoryActors", "Assets/Resources/StorySets", "Assets/Resources/StoryProps",
                         "Assets/Resources/StoryTiles", "Assets/Resources/StoryMaps", "Assets/Resources/MapActors" })
            {
                if (!AssetDatabase.IsValidFolder(dir)) continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            AssetDatabase.SaveAssets();
        }
    }
}
