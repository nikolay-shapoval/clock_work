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
        const string OpeningPath = Root + "/Prefabs/Opening/At the counter.prefab";

        // Edit the installed scene in place. The desk, movement, tools, lighting,
        // UI, collider bindings and their mesh catalogue are never regenerated.
        [MenuItem("Tools/The Last Minute/Update opening only",false,2)]
        public static void InstallOpening()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before updating the opening.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var prior = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                MountOpening(true);
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Unable to save Workshop.");
                AssetDatabase.SaveAssets();
                if (Application.isBatchMode) EditorSceneManager.OpenScene(ScenePath);
                Validate();
            }
            finally { CultureInfo.CurrentCulture=prior; }
        }

        static void MountOpening(bool update)
        {
            var owner = Object.FindAnyObjectByType<GameManager>();
            if (!owner || !owner.repair) throw new InvalidOperationException("No workshop in the active scene.");
            var world = owner.repair.scene;
            var original = world.objects.Where(p=>p && (p.id < Part.Remote || RadioController.IsControl(p.id) || p.id == Part.Coffee || p.id == Part.LampSwitch)).ToArray();
            // Keep the receiver's Inspector settings and slot order if only
            // the generated scenery is being refreshed.
            var installed = owner.opening;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OpeningPath);
            if (update || !prefab)
            {
                var maker = new WorkshopBuilder();
                owner.opening = maker.BuildOpening(installed);
                maker.FinishAssets();
            }
            else
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                owner.opening = instance.GetComponent<OpeningSequenceController>();
            }
            if (installed) Object.DestroyImmediate(installed.gameObject);
            var stop = owner.opening.stop;
            stop.dust = Object.FindAnyObjectByType<ParticleSystem>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(stop);
            world.objects = original.Concat(owner.opening.GetComponentsInChildren<Interactable>(true))
                .OrderBy(x=>x.id).ToArray();
            MountShift(false);
            EditorUtility.SetDirty(owner);
            EditorUtility.SetDirty(world);
            EditorSceneManager.MarkSceneDirty(owner.gameObject.scene);
        }
    }

    internal sealed partial class WorkshopBuilder
    {
        const string CounterPath = Root+"/Art/Models/Counter Geometry.asset";
        OpeningSequenceController opening;
        Transform foyer;

        internal OpeningSequenceController BuildOpening(OpeningSequenceController installed)
        {
            Directory.CreateDirectory(Root+"/Prefabs/Opening");
            Directory.CreateDirectory(Root+"/Settings/Television");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            roman = Font("EBGaramond-Medium");
            pen = Font("MarckScript-Regular");
            sans = Font("AlegreyaSans-Medium");
            catalog = AssetDatabase.LoadMainAssetAtPath(CounterPath) as Mesh;
            if (!catalog)
            {
                catalog = WatchMeshes.FlatDisc(12);
                catalog.name = "Counter Geometry";
                AssetDatabase.CreateAsset(catalog,CounterPath);
            }
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(CounterPath))
                if (asset is Mesh shape && shape != catalog) meshes[shape.name] = shape;
            foreach (var guid in AssetDatabase.FindAssets("t:Material",new[]{Root+"/Art/Materials"}))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                materials[material.name] = material;
            }
            OpeningPalette();
            WornControlPalette();
            foyer = Group(null,"At the counter");
            opening = foyer.gameObject.AddComponent<OpeningSequenceController>();
            opening.stop = foyer.gameObject.AddComponent<TimeStopController>();
            opening.sound = MakeVisitSound();
            opening.television = BuildReceiver();
            if (installed && installed.television)
            {
                var oldTV = installed.television;
                var tv = opening.television;
                tv.channels = oldTV.channels;
                tv.startChannel = oldTV.startChannel;
                tv.startVolume = oldTV.startVolume;
                tv.connectionTimeout = oldTV.connectionTimeout;
                tv.picture = oldTV.picture;
                opening.firstKnock = installed.firstKnock;
            }
            opening.stop.receiver = opening.television;
            opening.remote = BuildRemote();
            opening.hatch = BuildHatch();
            DressEdges(foyer);
            opening.ashtray = BuildAshtray(foyer);
            opening.visitor = BuildCustomer();
            opening.payment = BuildBanknotes();
            opening.delivery = BuildThrow();
            SavePrefab(foyer,"Opening/At the counter");
            return opening;
        }

        void OpeningPalette()
        {
            void ColourWash(string name,string hex,string map="Vellum",float wear=.81f,
                float polish=.24f,float emission=.065f,float scale=.68f)
            {
                var finish = Surface(name,hex,.035f,polish,emission);
                finish.SetTexture("_SurfaceMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Art/Textures/"+map+".png"));
                finish.SetFloat("_Scale",scale);
                finish.SetFloat("_Wear",wear);
                finish.SetFloat("_Relief",.144f);
            }
            ColourWash("Limewash","BEA779","Vellum",1.94f,.08f,.082f,.33f);
            ColourWash("Olive paint","546461","Scoring",1.46f,.34f,.06f,.61f);
            ColourWash("Steel sash","81918A","Scoring",1.21f,.31f);
            ColourWash("Dark rail","39342F","Walnut",1.44f,.24f,.043f,.35f);
            ColourWash("Obscure glass","8EA6A0","Hide",1.29f,.308f,.44f,.21f);
            ColourWash("Pavement","B39C86","Vellum",1.9f,.19f,.42f);
            ColourWash("Apricot tuff","DF9D7A","Vellum",1.61f,.14f,.54f);
            ColourWash("Distant hills","927F89","Vellum",1.04f,.17f,.55f);
            ColourWash("Winter sky","C6E5EB","Vellum",.382f,.14f,.971f);
            ColourWash("Outdoor glazing","556978","Hide",.95f,.48f,.33f);
            ColourWash("TV bakelite","483932","Hide",.97f,.29f);
            ColourWash("TV trim","AE997D","Scoring",.92f,.42f);
            ColourWash("Charcoal ABS","27272A","Hide",1.33f,.34f);
            ColourWash("Rubber keys","67665F","Hide",.54f,.18f);
            ColourWash("Bill green","9AB8D2","Vellum",1.4f,.12f,.18f);
            ColourWash("Bill lilac","AABFD6","Vellum",1.35f,.12f,.18f);
            ColourWash("Intaglio","365B85");
            ColourWash("Shard","ADC6CD","Scoring",1.12f,.86f,.092f);
            ColourWash("Coat","364351","Baize",1.23f,.23f,.088f);
            ColourWash("Lapel","48576A","Baize",1.31f,.22f,.093f);
            ColourWash("Jersey","913E2C","Baize",1.61f,.22f,.062f);
            ColourWash("Complexion","D59165","Vellum",.5f,.28f,.213f);
            ColourWash("Cheek","C27755","Vellum",.45f,.211f,.214f);
            ColourWash("Stubble","704C3F","Baize",.96f,.23f,.121f);
            ColourWash("Hair","372821","Baize",1.12f,.18f,.064f);
            ColourWash("Silver hair","817066","Baize",.937f,.174f);
            ColourWash("Lips","9E4A36","Vellum",.457f,.22f,.127f);
            ColourWash("Wool","504A44","Baize",1.06f,.23f,.072f);
            ColourWash("Work shirt","506A68","Baize",1.31f,.281f,.078f);
            Special("Picture tube","Receiver");
            Special("Tobacco smoke","Smoke");
        }

        AudioManager MakeVisitSound()
        {
            var bank = Group(foyer,"Shop acoustics").gameObject.AddComponent<AudioManager>();
            var names = Enum.GetNames(typeof(VisitSound));
            bank.clips = new AudioClip[names.Length];
            for(int i=0;i<names.Length;i++)
            {
                string file = Root+"/Audio/Opening/"+names[i]+".wav";
                if (AssetImporter.GetAtPath(file) is AudioImporter importer)
                {
                    var setting = importer.defaultSampleSettings;
                    if (!setting.preloadAudioData || setting.compressionFormat != AudioCompressionFormat.PCM ||
                        setting.loadType != AudioClipLoadType.DecompressOnLoad)
                    {
                        setting.compressionFormat = AudioCompressionFormat.PCM;
                        setting.loadType = AudioClipLoadType.DecompressOnLoad;
                        setting.preloadAudioData = true;
                        importer.defaultSampleSettings = setting;
                        importer.SaveAndReimport();
                    }
                }
                bank.clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(file);
                if (!bank.clips[i]) throw new FileNotFoundException(file);
            }

            AudioSource Source(string name,Vector3 position)
            {
                var channel = Group(bank.transform,name,position).gameObject.AddComponent<AudioSource>();
                channel.spatialBlend = .89f;
                channel.minDistance = 11.6f;
                channel.maxDistance = 26;
                channel.rolloffMode = AudioRolloffMode.Linear;
                channel.dopplerLevel = 0;
                channel.playOnAwake = false;
                return channel;
            }
            var corner = P(5.77f,5.1f,4.07f);
            bank.window = Source("Window",P(.68f,4.78f,5.07f));
            bank.counter = Source("Counter",P(0,1.66f,-.41f));
            bank.receiver = Source("Tuner",corner);
            bank.speaker = Source("Mono speaker",corner);
            bank.hiss = Source("Antenna",corner);
            return bank;
        }
    }
}
