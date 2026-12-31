using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 129 texture and memory rules for the game's own art and sound (Assets/_Game), so a new picture, model or sound cannot quietly
    /// take more phone memory: every texture has an Android setting with ASTC compression and at most 1024 pixels and is not kept readable
    /// by scripts (that keeps a second copy in memory); character textures are at most 512 (developer choice); no model mesh is kept
    /// readable; music streams from the file, sound effects are Vorbis-compressed. (텍스처·모델·소리 메모리 규칙 검사)
    /// </summary>
    public class AssetImportRulesTests
    {
        private const string GameFolder = "Assets/_Game";

        [Test]
        public void GameTextures_UseAstcOnAndroid_AtMost1024_NotReadable()
        {
            var problems = new List<string>();
            int checkedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { GameFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    continue; // font atlases live inside their font asset and have no texture importer
                }
                checkedCount++;
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                if (!android.overridden)
                {
                    problems.Add(path + ": no Android setting");
                    continue;
                }
                if (!android.format.ToString().StartsWith("ASTC"))
                {
                    problems.Add(path + ": Android format " + android.format);
                }
                if (android.maxTextureSize > 1024)
                {
                    problems.Add(path + ": Android max size " + android.maxTextureSize);
                }
                if (importer.isReadable)
                {
                    problems.Add(path + ": readable by scripts");
                }
            }
            Assert.Greater(checkedCount, 0, "the game's textures were found");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void CharacterTextures_AreAtMost512OnAndroid()
        {
            // STEP 129 developer choice from the side-by-side pictures: people are small in the quarter view, 512 looks the same as 1024
            var problems = new List<string>();
            int checkedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { GameFolder + "/Art/Models/Characters" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    checkedCount++;
                    int size = importer.GetPlatformTextureSettings("Android").maxTextureSize;
                    if (size > 512)
                    {
                        problems.Add(path + ": " + size);
                    }
                }
            }
            Assert.AreEqual(20, checkedCount, "the 20 character textures (miners, guards, thief)");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void GameModels_AreNotReadable()
        {
            var problems = new List<string>();
            int checkedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { GameFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is ModelImporter importer)
                {
                    checkedCount++;
                    if (importer.isReadable)
                    {
                        problems.Add(path);
                    }
                }
            }
            Assert.Greater(checkedCount, 0, "the game's models were found");
            Assert.IsEmpty(problems, "readable meshes keep a second copy in memory:\n" + string.Join("\n", problems));
        }

        [Test]
        public void Music_Streams_AndSoundEffects_AreCompressed()
        {
            var problems = new List<string>();
            int music = 0;
            int effects = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { GameFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
                {
                    continue;
                }
                AudioImporterSampleSettings android = importer.GetOverrideSampleSettings("Android");
                if (android.compressionFormat != UnityEngine.AudioCompressionFormat.Vorbis)
                {
                    problems.Add(path + ": " + android.compressionFormat);
                }
                if (path.Contains("/Music/"))
                {
                    music++;
                    if (android.loadType != UnityEngine.AudioClipLoadType.Streaming)
                    {
                        problems.Add(path + ": music loads as " + android.loadType + ", not streamed");
                    }
                }
                else
                {
                    effects++;
                }
            }
            Assert.Greater(music, 0, "the music was found");
            Assert.Greater(effects, 0, "the sound effects were found");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
