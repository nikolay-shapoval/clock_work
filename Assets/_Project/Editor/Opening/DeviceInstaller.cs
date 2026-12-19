using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        [MenuItem("Tools/The Last Minute/Refresh TV badge",false,4)]
        public static void RefreshTVBadge()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var maker=new WorkshopBuilder();
            maker.ReadDeviceArt(Root+"/Art/Models/Counter Geometry.asset");
            using(var scope=new PrefabUtility.EditPrefabContentsScope(OpeningPath))
            {
                var tv=scope.prefabContentsRoot.GetComponentInChildren<TVController>();
                maker.WearBadge(tv.transform.Find("Television cabinet"));
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
            Validate();
        }

        [MenuItem("Tools/The Last Minute/Refresh workshop controls",false,3)]
        public static void RefreshDevices()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var desk = new WorkshopBuilder();
            desk.ReadDeviceArt(Root+"/Art/Models/Workshop Geometry.asset");
            using(var scope = new PrefabUtility.EditPrefabContentsScope(Root+"/Prefabs/Environment/Walnut Desk.prefab"))
                desk.RefreshDesk(scope.prefabContentsRoot.transform);
            var opening = new WorkshopBuilder();
            opening.ReadDeviceArt(Root+"/Art/Models/Counter Geometry.asset");
            using(var scope = new PrefabUtility.EditPrefabContentsScope(OpeningPath))
                opening.RefreshTelevision(scope.prefabContentsRoot.GetComponent<OpeningSequenceController>());
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var owner = Object.FindAnyObjectByType<GameManager>();
            var obsolete = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include)
                .FirstOrDefault(p=>p.id==Part.Regulator);
            if(obsolete) Object.DestroyImmediate(PrefabUtility.GetOutermostPrefabInstanceRoot(obsolete.gameObject));
            owner.repair.scene.objects=Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include)
                .Where(p=>p.id!=Part.Regulator).OrderBy(p=>p.id).ToArray();
            EditorUtility.SetDirty(owner.repair.scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Validate();
        }
    }
}
