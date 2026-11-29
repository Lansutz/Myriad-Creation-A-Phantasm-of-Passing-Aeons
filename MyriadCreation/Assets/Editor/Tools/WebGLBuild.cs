using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MyriadCreation.EditorTools
{
    /// <summary>现有 Main 场景的 Unity WebGL 构建入口；不创建替代网页或独立游戏模式。</summary>
    public static class WebGLBuild
    {
        private const string OutputArgument = "-myriadOutput";

        [MenuItem("Myriad Creation/Build WebGL Preview")]
        public static void Build()
        {
            int exitCode = 0;
            try
            {
                BuildReport report = BuildPreview();
                exitCode = report.summary.result == BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private static BuildReport BuildPreview()
        {
            // -executeMethod 中切换目标可能触发域重载并中断后续 BuildPlayer；由命令行/编辑器预先选好目标。
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                throw new InvalidOperationException(
                    "当前构建目标不是 WebGL。批处理必须传 -buildTarget WebGL；编辑器菜单请先手动切换目标。");
            }

            List<EditorBuildSettingsScene> enabledScenes = new List<EditorBuildSettingsScene>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene != null && scene.enabled && !string.IsNullOrEmpty(scene.path))
                {
                    enabledScenes.Add(scene);
                }
            }
            if (enabledScenes.Count == 0)
            {
                throw new InvalidOperationException("EditorBuildSettings 中没有启用的场景。");
            }

            string outputPath = GetOutputPath();
            Directory.CreateDirectory(outputPath);

            // 静态预览服务器通常没有 Content-Encoding 配置；未压缩构建可直接运行。
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();

            Debug.Log("[WebGLBuild] Building existing enabled scenes to " + outputPath);
            BuildReport report = BuildPipeline.BuildPlayer(
                enabledScenes.ToArray(), outputPath, BuildTarget.WebGL, BuildOptions.None);
            BuildSummary summary = report.summary;
            Debug.Log($"[WebGLBuild] result={summary.result}; errors={summary.totalErrors}; " +
                $"warnings={summary.totalWarnings}; bytes={summary.totalSize}; output={outputPath}");
            return report;
        }

        private static string GetOutputPath()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (arguments[i] == OutputArgument && !string.IsNullOrWhiteSpace(arguments[i + 1]))
                {
                    return Path.GetFullPath(arguments[i + 1]);
                }
            }
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, "Build", "WebGL");
        }
    }
}
