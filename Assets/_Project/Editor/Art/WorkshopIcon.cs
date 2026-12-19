using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    /// <summary>Draw the enamel timepiece at icon scale, including a separate
    /// silhouette for the crown and bow. Four samples soften the brass edge.</summary>
    internal static class WorkshopIcon
    {
        const int Size = 256;
        const string Path = WorkshopProject.Root + "/Art/Textures/Atelier Icon.png";
        static readonly Color Gold = new Color(.95f,.73f,.36f);
        static readonly Color Shade = new Color(.37f,.17f,.055f);
        static readonly Color Highlight = new Color(1,.93f,.71f);
        static readonly Color Enamel = new Color(.065f,.187f,.164f);

        static float ToSegment(Vector2 p, Vector2 end)
        {
            var q = end * Mathf.Clamp01(Vector2.Dot(p,end)/end.sqrMagnitude);
            return (p - q).magnitude;
        }

        static Color Sample(Vector2 p)
        {
            p.y += .125f;
            float radius = p.magnitude;
            float edge = .57f - .38f*p.x + .31f*p.y;
            float light = .5f+.5f*Mathf.Sin(Mathf.Atan2(p.x,p.y)*3+.81f);
            var brass = Color.Lerp(Shade,Highlight,edge*.68f+light*.32f);
            float bow = Vector2.Distance(p,new Vector2(0,.961f));
            if (Mathf.Abs(bow-.122f) < .032f) return p.x > 0 ? Gold : Highlight;
            if (Mathf.Abs(p.x)<.096f && p.y>.784f && p.y<.933f)
                return Color.Lerp(Shade, Gold, .5f + .5f*Mathf.Sin(p.x*146));
            if (radius > .848f) return Color.clear;
            if (radius > .815f) return Color.Lerp(Shade,Gold,edge);
            if (radius > .741f) return brass;
            if (radius > .691f) return Color.Lerp(Shade,Gold,light);
            if (radius > .667f) return Highlight;
            if (radius > .548f)
            {
                float tick = Mathf.Repeat(Mathf.Atan2(p.x,p.y)*Mathf.Rad2Deg + 15,30) - 15;
                if (radius<.636f && Mathf.Abs(tick)<2.38f) return Gold;
            }
            if (radius < .052f) return new Color(.7f,.145f,.108f);
            if (radius < .087f) return Gold;
            if (ToSegment(p,new Vector2(-.382f,.21f))<.042f ||
                ToSegment(p,new Vector2(-.048f,.523f))<.031f) return Highlight;
            if (ToSegment(p,new Vector2(.38f,-.346f))<.012f) return new Color(.92f,.3f,.151f);
            return Enamel * new Color(.69f+edge,.66f+edge,.67f+edge,1);
        }

        public static void Generate()
        {
            var image = new Texture2D(Size,Size,TextureFormat.RGBA32,false);
            var pixels = new Color32[Size*Size];
            for (int y=0;y<Size;y++)
            for (int x=0;x<Size;x++)
            {
                var value = Color.clear;
                for (int i=0;i<4;i++)
                {
                    Vector2 point = new Vector2(x+.25f+(i&1)*.5f,y+.25f+(i>>1)*.5f);
                    value += Sample(point*(2f/Size)-Vector2.one)*.25f;
                }
                pixels[x+y*Size]=value;
            }
            image.SetPixels32(pixels);
            image.Apply();
            byte[] data = image.EncodeToPNG();
            Object.DestroyImmediate(image);
            if (File.Exists(Path) && data.SequenceEqual(File.ReadAllBytes(Path))) return;
            File.WriteAllBytes(Path,data);
            AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
            var import = (TextureImporter)AssetImporter.GetAtPath(Path);
            import.alphaIsTransparency = true;
            import.mipmapEnabled = false;
            import.textureCompression = TextureImporterCompression.Uncompressed;
            import.SaveAndReimport();
        }

        public static void Apply()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            if (!icon) return;
            var platform = NamedBuildTarget.Unknown;
            var sizes = PlayerSettings.GetIconSizes(platform, IconKind.Application);
            if (sizes.Length > 0)
                PlayerSettings.SetIcons(platform, Enumerable.Repeat(icon, sizes.Length).ToArray(), IconKind.Application);
        }
    }
}
