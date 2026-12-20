using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Mark8Comic.Editor
{
    /// <summary>批处理打包：先重导入贴图、重建场景，再出 Windows 64 位包。</summary>
    public static class BuildScript
    {
        public const string OutputFolder = "Build/Mark8Comic";
        public const string Marker = "MARK8_BUILD_OK";

        public static void BuildWindows64()
        {
            try
            {
                // 打包前先调用：贴图导入设置强制生效，场景保持最新。
                PageSpriteImport.ForceReimportPagesAndUi();
                SceneBuilder.Build();
                AssetDatabase.SaveAssets();

                Directory.CreateDirectory(OutputFolder);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { SceneBuilder.ScenePath },
                    locationPathName = OutputFolder + "/Mark8Comic.exe",
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                };
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log(
                    "MARK8_BUILD_RESULT " + report.summary.result +
                    " errors=" + report.summary.totalErrors +
                    " bytes=" + report.summary.totalSize);
                if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors > 0)
                {
                    EditorApplication.Exit(2);
                    return;
                }
                Debug.Log(Marker + " " + Path.GetFullPath(OutputFolder));
            }
            catch (System.Exception ex)
            {
                Debug.LogError("打包失败：" + ex);
                EditorApplication.Exit(2);
            }
        }
    }
}
