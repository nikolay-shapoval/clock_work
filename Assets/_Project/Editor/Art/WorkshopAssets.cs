using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        const string Root = WorkshopProject.Root;
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly HashSet<string> built = new HashSet<string>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        TMP_FontAsset roman, pen, sans;
        Mesh catalog;
        const string ModelPath = Root + "/Art/Models/Workshop Geometry.asset";
        static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);
        static Vector3 At(float degrees, float radius, float y = 0) =>
            WatchMeshes.Radial(degrees * Mathf.Deg2Rad,radius,y);
        static Color Colour(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex, out var result)) throw new ArgumentException(hex);
            return result;
        }

        internal void Prepare()
        {
            EnsureFolders();
            WorkshopIcon.Generate();
            roman = Font("EBGaramond-Medium");
            pen = Font("MarckScript-Regular");
            sans = Font("AlegreyaSans-Medium");

            catalog = AssetDatabase.LoadMainAssetAtPath(ModelPath) as Mesh;
            if (!catalog)
            {
                catalog = WatchMeshes.Ring(.88f, 1f, .14f, .02f, 64);
                catalog.name = "Workshop Geometry";
                AssetDatabase.CreateAsset(catalog, ModelPath);
            }
            foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
                if (item is Mesh shape && shape != catalog) meshes[shape.name] = shape;

            Palette();
            ApplyMaps();
            WornControlPalette();
        }

        internal static void EnsureFolders()
        {
            foreach (string folder in new []
            {
                "Scenes", "Settings", "Fonts", "Audio/Ambience", "Audio/Music", "Audio/SFX",
                "Art/Models", "Art/Materials", "Art/Textures", "Art/Shaders", "Prefabs/Watch",
                "Prefabs/Tools", "Prefabs/Environment", "Prefabs/UI", "Scripts/Gameplay",
                "Scripts/Camera", "Scripts/Interaction", "Scripts/Watch", "Scripts/Core",
                "Scripts/UI", "Scripts/Audio", "Editor/Build", "Editor/Tests", "Editor/Art"
            }) Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        // TMP can include pairs for every glyph in the original typeface.
        // Keep kerning only for characters in this static bilingual atlas.
        static TMP_FontAsset TrimPairs(TMP_FontAsset font)
        {
            var included = new HashSet<uint>();
            foreach (var glyph in font.glyphTable) included.Add(glyph.index);
            int removed = font.fontFeatureTable.glyphPairAdjustmentRecords.RemoveAll(pair =>
                !included.Contains(pair.firstAdjustmentRecord.glyphIndex) ||
                !included.Contains(pair.secondAdjustmentRecord.glyphIndex));
            if (removed > 0) EditorUtility.SetDirty(font);
            return font;
        }

        TMP_FontAsset Font(string fontName)
        {
            string path = Root + "/Fonts/" + fontName;
            var saved = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path + " SDF.asset");
            if (saved && saved.atlasTexture && saved.material && saved.HasCharacter('Ё') &&
                saved.HasCharacter('я') && saved.HasCharacter('é')) return TrimPairs(saved);
            // Upgrade stale, English-only generated atlases. Source TTFs are never modified.
            if (saved) AssetDatabase.DeleteAsset(path + " SDF.asset");
            var source = AssetDatabase.LoadAssetAtPath<Font>(path + ".ttf");
            if (!source) throw new FileNotFoundException(path + ".ttf");
            var asset = TMP_FontAsset.CreateFontAsset(source, 108, 10, GlyphRenderMode.SDFAA,
                2048, 1024, AtlasPopulationMode.Dynamic, false);
            asset.name = fontName + " SDF";
            asset.material.name = asset.name + " Material";
            asset.atlasTexture.name = asset.name + " Atlas";
            const string glyphs = " éÉÎÈABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,!?-—•·…’'()/:+&°%";
            const string cyrillic = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя«»№–";
            asset.TryAddCharacters(glyphs + cyrillic, out string missing, true);
            if (!string.IsNullOrEmpty(missing)) throw new InvalidDataException(fontName + " missing " + missing);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(asset, path + " SDF.asset");
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            EditorUtility.SetDirty(asset);
            return TrimPairs(asset);
        }

        void Palette()
        {
            Surface("Drawing","B5A17E",0,.14f);
            Surface("Tin","698887",.16f,.31f);
            Surface("Scuff","8B6950",0,.1f);
            Surface("Grid","4B7177",0,.13f);
            Surface("Ruler","8CA69F",0,.09f);
            Surface("Ballpoint","244877",.08f,.44f);
            Surface("Coffee","301910",.03f,.52f);
            Surface("Grid paper","8FA7B5",0,.08f);
            Surface("Work log","DFDABA",0,.09f);
            Surface("Porcelain","E8E6D6",.04f,.61f);
            Surface("Lacquer","A02F21",.075f,.51f);
            Surface("Stem","6F7347",.02f,.12f);
            Surface("Petal","7B8AAC",.01f,.18f);
            Surface("Silk","171918",.09f,.33f);
            Surface("Bottle", "182B30", .17f, .92f);
            Surface("Amber", "61311C", .32f, .89f);
            Surface("Linen", "B79C68", .08f, .23f);
            Surface("Piping","9A8450",.42f,.44f);
            Surface("Panel","4F6564",.04f,.26f);
            Surface("Card","BD996B",.08f,.15f);
            Surface("Lamp enamel","3D7374",.18f,.52f);
            Surface("Bone", "EDDEBB", .06f,.38f);
            Surface("Sepia", "936D3B", .07f,.32f);
            Surface("Patina","80623A",.62f,.402f);
            Surface("Walnut", "B28B66", .02f, .21f);
            Surface("Rosewood", "644633", .02f, .43f);
            Surface("Oak", "976044", .03f, .36f);
            Surface("Felt", "3C646E", 0, .14f);
            Surface("Velvet", "4D4B47", 0, .22f);
            Surface("Leather", "233F46", 0, .4f);
            Surface("Enamel", "F4E5C8", .08f, .46f);
            Surface("Paper", "E2D6B9", 0, .09f);
            Surface("Receipt paper", "B7B6A7", 0, .035f);
            Surface("Ink", "241E1B", .04f, .19f);
            Surface("Ebony", "241F1E", .15f, .48f);
            Surface("Brass", "CC8F46", .69f, .62f);
            Surface("Bronze", "815024", .65f, .48f);
            Surface("Gold", "E7B965", .73f, .71f);
            Surface("Steel", "9FABB9", .78f, .7f);
            Surface("Blued", "28394D", .68f, .65f);
            Surface("Iron", "4D4942", .65f, .52f);
            Surface("Copper", "D58052", .66f, .6f);
            Surface("Ruby", "B01135", .51f, .78f);
            Surface("Green", "27785D", .3f, .58f);
            Surface("Guide", "81E3BD", .21f, .54f, .72f);
            Surface("Warn", "DE4F35", .22f, .43f, 1);
            Surface("Glow", "FFF1C7", .22f, .43f, 1.35f);
            Surface("Yellow index", "F7C329", .12f, .36f, .55f);
        }

        Material Surface(string name, string colour, float metal, float smooth, float glow = 0)
        {
            string path = Root + "/Art/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("The Last Minute/Atelier");
            if (!mat)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", Colour(colour));
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_Smoothness", smooth);
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Colour(colour).linear * glow);
            materials[name] = mat;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        Mesh Shape(string key, Func<Mesh> generate)
        {
            if (built.Add(key))
            {
                Mesh mesh = generate();
                mesh.name = key;
                if (meshes.TryGetValue(key, out var old))
                {
                    EditorUtility.CopySerialized(mesh, old);
                    Object.DestroyImmediate(mesh);
                    EditorUtility.SetDirty(old);
                }
                else
                {
                    meshes.Add(key, mesh);
                    AssetDatabase.AddObjectToAsset(mesh, catalog);
                }
            }
            return meshes[key];
        }

        internal void FinishAssets()
        {
            foreach (var pair in meshes)
                if (!built.Contains(pair.Key)) Object.DestroyImmediate(pair.Value, true);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        static Transform Group(Transform parent, string name, Vector3 point = default, Vector3 rotation = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = point;
            t.localEulerAngles = rotation;
            return t;
        }

        Transform Draw(Transform where, string name, Mesh shape, string material,
            Vector3 at = default, Vector3 rotation = default)
        {
            Transform t = Group(where, name, at, rotation);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = shape;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = materials[material];
            return t;
        }

        Transform Box(Transform p, string name, string mat, Vector3 at, Vector3 size,
            float corner = .02f, float bevel = .006f, Vector3 rot = default)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "Box {0} {1} {2} {3} {4}",
                size.x, size.y, size.z, corner, bevel);
            return Draw(p,name,Shape(key, () => WatchMeshes.RoundedBox(size,corner,bevel)),mat,at,rot);
        }

        Transform Disk(Transform p, string name, string mat, Vector3 at, float radius, float depth,
            float bevel = .005f, int n = 48, Vector3 rot = default) =>
            Ring(p, name, mat, at, 0, radius, depth, bevel, n, rot);

        Transform Ring(Transform p, string name, string mat, Vector3 at, float inner, float radius, float depth,
            float bevel = .004f, int n = 64, Vector3 rot = default)
        {
            string key = FormattableString.Invariant($"Ring {inner} {radius} {depth} {bevel} {n}");
            return Draw(p, name, Shape(key, () => WatchMeshes.Ring(inner,radius,depth,bevel,n)),mat,at,rot);
        }

        Transform Wire(Transform p, string name, string mat, Vector3 at, float radius, float gauge,
            int n = 64, Vector3 rot = default)
        {
            string key = FormattableString.Invariant($"Toroid {radius} {gauge} {n}");
            return Draw(p,name,Shape(key, () => WatchMeshes.Torus(radius,gauge,n,8)),mat,at,rot);
        }

        TextMeshPro Letter(Transform parent, string name, string content, TMP_FontAsset font, float height,
            Vector3 location, string colour, float width = 2.2f, float angle = 0)
        {
            var t = new GameObject(name,typeof(RectTransform),typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            t.transform.SetParent(parent,false);
            t.rectTransform.sizeDelta = new Vector2(width, height * 1.55f);
            t.transform.localPosition = location;
            t.transform.localEulerAngles = P(90,angle,0);
            t.font = font;
            t.fontSize = height * 10f;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.color = Colour(colour);
            t.text = content;
            if (name != "Reading")
            {
                float limit = name is "Pencil" or "Pins" or "Contents" or "Winding" or "Service" or "Open" or
                    "Drawer name" or "Job" or "Customer" or "Yesterday's orders" ? width :
                    name == "Inscription" || name == "Gilt lip" ? .98f :
                    name == "Request" || name == "Dedication" ? 2.06f :
                    name == "Limit" ? .92f : .34f;
                Translate(t,limit);
            }
            t.ForceMeshUpdate();
            return t;
        }
    }
}
