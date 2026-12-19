using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;
using GUID = UnityEngine.GUID;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        const string WebPath = Root + "/Settings/The Last Minute - Web.asset";
        const string WebPlatform = "84a3bb9e7420477f885e98145999eb20";

        static void EnsureWebProfile()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL)) return;
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(WebPath);
            if (!profile)
            {
                profile = BuildProfile.CreateBuildProfile(new GUID(WebPlatform), "The Last Minute - Web", null);
                if (profile && AssetDatabase.GetAssetPath(profile) != WebPath)
                {
                    string error = AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(profile), WebPath);
                    if (!string.IsNullOrEmpty(error)) throw new IOException(error);
                }
            }
            if (!profile) throw new InvalidOperationException("Could not create the Web build profile.");
            profile.overrideGlobalScenes = true;
            profile.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorUtility.SetDirty(profile);
        }

        [MenuItem("Tools/The Last Minute/Build WebGL", false, 31)]
        public static void BuildWebGL() => Build(BuildTarget.WebGL,"Builds/WebGL");

        [MenuItem("Tools/The Last Minute/Build Windows", false, 32)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/The Last Minute.exe");

        static void Build(BuildTarget target, string destination)
        {
            if (!File.Exists(ScenePath)) Generate();
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group,target))
                throw new InvalidOperationException("Install " + target + " build support for this Unity editor.");
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = target,
                targetGroup = group,
                locationPathName = destination,
                options = BuildOptions.StrictMode
            };
            var report = BuildPipeline.BuildPlayer(options);
            var result = report.summary;
            Debug.Log($"[TLM] {target} build {result.result}. {result.totalErrors} errors, {result.totalWarnings} warnings, {result.totalSize:N0} bytes.");
            if (result.result != BuildResult.Succeeded) throw new InvalidOperationException("Player build failed");
        }
    }
}
