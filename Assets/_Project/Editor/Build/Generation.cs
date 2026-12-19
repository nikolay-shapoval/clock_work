using System;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastMinute.EditorBuild
{
    public static partial class WorkshopProject
    {
        [MenuItem("Tools/The Last Minute/Generate Project",false,1)]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before regenerating the workshop.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var oldCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var builder = new WorkshopBuilder();
                builder.Prepare();
                builder.Assemble();
                builder.FinishAssets();
                MountOpening(false);
                if (!EditorSceneManager.SaveScene(scene,ScenePath))
                    throw new InvalidOperationException("Could not save " + ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) };
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
                ConfigurePlayer();
                AssetDatabase.SaveAssets();
                EditorSceneManager.OpenScene(ScenePath);
                Validate();
                CheckLogic();
                Debug.Log("[TLM] Generated " + ScenePath);
            }
            finally { CultureInfo.CurrentCulture = oldCulture; }
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Bellerive";
            PlayerSettings.productName = "The Last Minute";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.bellerive.thelastminute");
            WorkshopIcon.Apply();
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.WebGL.template = "PROJECT:Atelier";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.WebGL.maximumMemorySize = 1024;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.SplashScreen.show = false;
            EnsureWebProfile();
        }

        [MenuItem("Tools/The Last Minute/Tests/Validate scene")]
        public static void Validate()
        {
            var scene = SceneManager.GetActiveScene();
            Check(scene.path == ScenePath,"Open the Workshop scene before validation.");
            var manager = Object.FindAnyObjectByType<GameManager>();
            Check(manager && manager.repair && manager.ui, "Missing game or interface controller.");
            Check(manager.ui.GetComponentsInChildren<AtelierGraphic>(true).All(x => x.GetComponent<CanvasRenderer>()),
                "Interface canvas renderer.");
            Check(manager.ui.volume && manager.ui.sensitivity, "Pause settings.");
            var intro = manager.opening;
            Check(intro && intro.television && intro.hatch && intro.remote && intro.visitor &&
                intro.stop && intro.stop.dust && intro.payment && intro.delivery && intro.sound,
                "Opening references. Use Update opening only.");
            var wall = intro.GetComponentInChildren<WallTimeDisplay>(true);
            Check(wall && wall.hour && wall.minute && wall.second && wall.heading && wall.weekdays &&
                wall.weeks.Length == 6 && wall.weeks.All(row => row) && wall.today && wall.stop == intro.stop,
                "Wall clock and calendar.");
            Check(intro.ashtray && intro.ashtray.target && intro.ashtray.ember && intro.ashtray.smoke &&
                intro.ashtray.ashes && intro.ashtray.stub && intro.hatch.glass && intro.hatch.handle,
                "Counter details and window.");
            var cues = Enum.GetNames(typeof(VisitSound));
            Check(intro.sound.clips.Length == cues.Length, "Incomplete workshop sound bank.");
            for (int i=0;i<cues.Length;i++)
            {
                var clip = intro.sound.clips[i];
                Check(clip && clip.name == cues[i] && clip.samples > 0, "Missing or misplaced audio clip " + cues[i]);
            }
            Check(manager.shift && manager.shift.winter && manager.shift.winter.wind &&
                manager.shift.winter.wind.samples > 0, "Missing exterior wind loop.");
            Check(intro.television.screen && intro.television.sound.speaker && intro.television.channels.Length > 0,
                "Opening media.");
            var controls = manager.repair;
            Check(controls.hand && controls.watch && controls.scene && controls.cameraRig &&
                controls.gauge && controls.hints && controls.hints.turnPlate, "Repair references.");
            Check(controls.cameraRig.lens && controls.watch.lid.dustShield,
                "Camera or inner cover.");
            var world = controls.scene;
            Check(world.objects.All(x => x && x.contact && x.focus && x.feedback), "Interaction reference.");
            var radio = world.objects.FirstOrDefault(x => x.id == Part.Radio)?.GetComponent<RadioController>();
            Check(radio && radio.speaker && radio.volumeKnob && radio.tuningKnob && radio.needle &&
                radio.scale && radio.lamp && !radio.speaker.playOnAwake &&
                world.objects.Any(x => x.id == Part.RadioTuner && x.GetComponentInParent<RadioController>() == radio),
                "Transistor controls and speaker.");
            Check(manager.ui.language && manager.ui.language.english && manager.ui.language.russian,
                "Language selector.");
            Check(manager.shift && manager.shift.ledger && manager.shift.cabinet && manager.shift.profiles.Length == 5,
                "Visitor shift references.");
            ValidateShift(manager.shift);
            foreach (var item in world.objects.Where(item=>item.id < Part.MatEdge))
                Check(WorkshopLanguage.HasTranslation(item.label),"Untranslated object " + item.label);
            var allCharacters = WorkshopLanguage.Entries.SelectMany(line => line.Key + line.Value).Distinct().ToArray();
            foreach (var font in new[] {manager.ui.duration.font, controls.hints.hint.font,
                         manager.shift.ledger.rows[0].owner.font})
                foreach (char c in allCharacters)
                    if (!char.IsWhiteSpace(c)) Check(font.HasCharacter(c),font.name + " missing " + c);
            Check(world.objects.Select(x => x.id).Distinct().Count() == world.objects.Length,
                "Duplicate interaction.");
            foreach (Part id in Enum.GetValues(typeof(Part)))
            {
                if (id >= Part.Workpiece || id == Part.None || id == Part.Note || id == Part.Landing || id == Part.LeftHole || id == Part.RightHole || id == Part.Regulator) continue;
                Check(world.objects.Any(x => x.id == id), "Missing " + id);
            }
            foreach (var item in world.objects)
                if (item.movable) Check(item.movable.body && item.movable.home && item.movable.stop,
                    "Movable part " + item.name);
            Check(world.sockets.Length == 8 && world.sockets.All(x => x && x.preview && x.Anchor), "Snap references.");
            Check(controls.watch.screws.Length == 2 && controls.watch.wheels.All(x => x.wheel), "Movement.");
            int total = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    ++total;
                    Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                        "Missing script on " + child.name);
                }
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                    if (!mf.GetComponentInParent<TMPro.TMP_Text>()) Check(mf.sharedMesh, "Missing mesh on " + mf.name);
            }
            Check(EditorBuildSettings.scenes.Length == 1 && EditorBuildSettings.scenes[0].enabled &&
                EditorBuildSettings.scenes[0].path == ScenePath, "Workshop build settings.");
            Debug.Log($"[TLM] Workshop validated. {total} transforms, {world.objects.Length} interaction targets, {world.sockets.Length} seats.");
        }
    }
}
