using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>在构建资源前检查 ARM64 播放器，避免混用国内版和国际版 Unity。</summary>
public sealed class AndroidPlayerVersionCheck : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.Android)
            Check(report.summary.options);
    }

    [MenuItem("Tools/Android/检查打包模块版本")]
    private static void CheckFromMenu()
    {
        Check(EditorUserBuildSettings.development ? BuildOptions.Development : BuildOptions.None);
    }

    private static void Check(BuildOptions options)
    {
        if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0) return;

        string root = BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, options);
        if (string.IsNullOrEmpty(root))
            throw new BuildFailedException("没有找到 Android Build Support，请为当前编辑器安装安卓模块。");

        string backend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) == ScriptingImplementation.IL2CPP
            ? "il2cpp" : "mono";
        string mode = (options & BuildOptions.Development) != 0 ? "Development" : "Release";
        string library = Path.Combine(root, "Variations", backend, mode, "Libs", "arm64-v8a", "libmain.so");
        VerifyLibrary(library);
        Debug.Log($"[Android] {mode} ARM64 播放器与 Unity 编辑器版本一致。");
    }

    internal static void VerifyLibrary(string library)
    {
        if (!File.Exists(library))
            throw new BuildFailedException($"没有找到安卓启动库，请检查 Android Build Support。\n{library}");

        // Unity 2022 的小型启动库内含完整构建标识，例如 2022.3.62f3c1_1623fc0bbb97。
        string data = Encoding.ASCII.GetString(File.ReadAllBytes(library));
        var match = Regex.Match(data, @"(\d+\.\d+\.\d+[abfp]\d+(?:c\d+)?)_([0-9a-f]{12})");
        if (!match.Success)
            throw new BuildFailedException($"无法识别安卓启动库的构建版本。\n{library}");

        string player = $"{match.Groups[1].Value} ({match.Groups[2].Value})";
        string editor = UnityEditorInternal.InternalEditorUtility.GetFullUnityVersion();
        if (player != editor)
            throw new BuildFailedException($"安卓模块 {player} 与编辑器 {editor} 不匹配，已停止打包。" +
                $"请安装与编辑器完整版本一致的 Android Build Support。\n{library}");
    }
}
