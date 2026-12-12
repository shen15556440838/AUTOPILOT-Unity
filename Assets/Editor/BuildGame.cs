using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Autopilot.EditorTools
{
    /// <summary>
    /// 命令行构建入口（也带菜单项，方便在编辑器里点）。
    ///   Unity.exe -batchmode -quit -nographics -projectPath &lt;proj&gt;
    ///             -executeMethod Autopilot.EditorTools.BuildGame.BuildWindows
    /// </summary>
    public static class BuildGame
    {
        public const string SceneDir = "Assets/Scenes";
        public const string ScenePath = "Assets/Scenes/Main.unity";
        const string BuildDir = "Build/AUTOPILOT";

        [MenuItem("AUTOPILOT/1. 生成场景", priority = 1)]
        public static void PrepareSceneMenu() { PrepareScene(); }

        [MenuItem("AUTOPILOT/2. 构建 Windows 版本", priority = 2)]
        public static void BuildWindowsMenu() { BuildWindows(); }

        // ------------------------------------------------------------------
        public static void PrepareScene()
        {
            if (!Directory.Exists(SceneDir)) Directory.CreateDirectory(SceneDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("AUTOPILOT");
            root.AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[AUTOPILOT] 场景已生成: " + ScenePath);
        }

        // ------------------------------------------------------------------
        public static void BuildWindows()
        {
            PrepareScene();

            PlayerSettings.companyName = "DSH";
            PlayerSettings.productName = "AUTOPILOT";
            PlayerSettings.bundleVersion = "1.2.0";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Standalone, UnityEditor.ManagedStrippingLevel.Minimal);
            PlayerSettings.usePlayerLog = true;

            string outDir = Path.GetFullPath(BuildDir);
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string exe = Path.Combine(outDir, "AUTOPILOT.exe");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            // 先检查脚本能否编译通过
            if (EditorUtility.scriptCompilationFailed)
            {
                Debug.LogError("[AUTOPILOT] 脚本编译失败，已中止构建。");
                EditorApplication.Exit(2);
                return;
            }

            Debug.Log("[AUTOPILOT] 开始构建 -> " + exe);
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var sum = report.summary;

            Debug.Log($"[AUTOPILOT] 构建结果: {sum.result}, 大小 {sum.totalSize / 1024f / 1024f:F1} MB, 错误 {sum.totalErrors}, 警告 {sum.totalWarnings}");

            if (sum.result != BuildResult.Succeeded)
            {
                Debug.LogError("[AUTOPILOT] 构建失败。");
                EditorApplication.Exit(3);
                return;
            }

            Debug.Log("[AUTOPILOT] 构建成功: " + exe);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
