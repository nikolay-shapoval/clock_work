using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        public const string Root = "Assets/_Project";
        public const string ScenePath = Root + "/Scenes/Workshop.unity";

        [InitializeOnLoadMethod]
        static void StartScene()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
                if (!scene) return;
                EditorSceneManager.playModeStartScene = scene;
                var current = EditorSceneManager.GetActiveScene();
                if (!Application.isBatchMode && EditorSceneManager.sceneCount == 1 && !current.isDirty &&
                    current.path == "Assets/Scenes/SampleScene.unity")
                    EditorSceneManager.OpenScene(ScenePath);
            };
        }

    }
}
