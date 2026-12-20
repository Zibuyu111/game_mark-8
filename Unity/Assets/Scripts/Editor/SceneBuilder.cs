using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mark8Comic.Editor
{
    /// <summary>
    /// 生成 Assets/Scenes/Main.unity：场景里只有一个挂了 ComicApp 的物体，
    /// 其余界面全部由 ComicApp 在 Awake 里用代码创建。批处理里调 Build()。
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("ComicApp", typeof(Mark8Comic.Runtime.ComicApp));

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
            };
            Debug.Log("MARK8_SCENE_BUILT " + ScenePath);
        }
    }
}
