using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        const string ShiftPath = Root + "/Prefabs/Environment/Watch orders.prefab";

        [MenuItem("Tools/The Last Minute/Update visitor shift only",false,3)]
        public static void InstallShift()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating visitors.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var prior = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                MountShift(true);
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Unable to save Workshop.");
                AssetDatabase.SaveAssets();
                if (Application.isBatchMode) EditorSceneManager.OpenScene(ScenePath);
                Validate();
            }
            finally { CultureInfo.CurrentCulture=prior; }
        }

        static void MountShift(bool update)
        {
            var owner = Object.FindAnyObjectByType<GameManager>();
            var world = owner.repair.scene;
            var opening = owner.opening;
            var existing = owner.shift;
            int orders = existing ? existing.orders : 5;
            int seed = existing ? existing.seed : 0;
            if (existing) Object.DestroyImmediate(existing.gameObject);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShiftPath);
            var maker = new WorkshopBuilder();
            if (update || !prefab)
            {
                owner.shift = maker.BuildShift();
                maker.FinishAssets();
            }
            else owner.shift = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<ShiftController>();
            owner.shift.orders = orders;
            owner.shift.seed = seed;
            PrefabUtility.RecordPrefabInstancePropertyModifications(owner.shift);

            // Migrate only the advance and the sound bank on a pre-shift installation.
            if (opening.payment.notes == null || opening.payment.notes.Length != 4 ||
                opening.sound.clips.Length != Enum.GetValues(typeof(VisitSound)).Length)
            {
                using var contents = new PrefabUtility.EditPrefabContentsScope(OpeningPath);
                new WorkshopBuilder().UpgradeCounter(contents.prefabContentsRoot.GetComponent<OpeningSequenceController>());
            }
            var desk = Object.FindAnyObjectByType<DeskScratchController>();
            foreach (Transform child in desk.transform)
            {
                if (child.name != "Hardware drawers" && child.name != "Order book" && child.name != "Claim check") continue;
                child.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            }
            // The kit targets are bound on activation. No duplicate Part keys in the scene index.
            world.objects = world.objects.Where(x=>x && x.id < Part.MatEdge && x.id != Part.Banknotes)
                .Append(opening.payment.money.GetComponent<Interactable>())
                .Concat(owner.shift.GetComponentsInChildren<Interactable>(true).Where(x=>x.id < Part.Workpiece))
                .OrderBy(x=>x.id).ToArray();
            EditorUtility.SetDirty(owner);
            EditorUtility.SetDirty(world);
            EditorSceneManager.MarkSceneDirty(owner.gameObject.scene);
        }
    }

    internal sealed partial class WorkshopBuilder
    {
        const string ShiftGeometry = Root + "/Art/Models/Shift Geometry.asset";
        ShiftController shift;
        internal void UpgradeCounter(OpeningSequenceController old)
        {
            ReadDeviceArt(CounterPath);
            opening = old;
            foyer = old.transform;
            Object.DestroyImmediate(old.payment.gameObject);
            old.payment = BuildBanknotes();
            old.sound.clips = Enum.GetNames(typeof(VisitSound)).Select(name =>
                AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Opening/"+name+".wav")).ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        internal ShiftController BuildShift()
        {
            if (!AssetDatabase.LoadMainAssetAtPath(ShiftGeometry))
            {
                var key = WatchMeshes.FlatDisc(12);
                key.name = "Shift Geometry";
                AssetDatabase.CreateAsset(key,ShiftGeometry);
            }
            ReadDeviceArt(ShiftGeometry);
            roman = Font("EBGaramond-Medium");
            Surface("Oxblood","642335",.043f,.295f);
            Transform root = Group(null,"Watch orders");
            shift = root.gameObject.AddComponent<ShiftController>();
            shift.winter = MakeWinter(root);
            shift.ledger = OrderBook(root);
            shift.cabinet = DrawerUnit(root);
            Hit(Group(root,"Ruler edge",P(0,.084f,-1.827f)),Part.MatEdge,"",Vector3.zero,P(6.39f,.04f,.244f),-5,0);
            Hit(Group(root,"Visitor at the hatch",P(0,5.48f,6.132f)),Part.Customer,"",Vector3.zero,P(3.21f,3.54f,1),-4,38);
            Hit(Group(root,"Offered timepiece"),Part.Offer,"",Vector3.zero,P(1.63f,.78f,1.94f),5,62);
            shift.profiles = Profiles();
            foreach (var profile in shift.profiles)
            {
                if (profile.client == Client.Gagik) continue;
                items.Clear();
                foyer = Group(root,profile.client.ToString());
                profile.portrait = BuildCustomer(profile.client);
                profile.portrait.gameObject.SetActive(false);
                profile.kit = MakeKit(foyer,profile.client);
                if (profile.kit)
                {
                    profile.kit.targets = items.Values.OrderBy(x=>x.id).ToArray();
                    profile.kit.gameObject.SetActive(false);
                }
            }
            SavePrefab(root,"Environment/Watch orders");
            return shift;
        }
    }
}
