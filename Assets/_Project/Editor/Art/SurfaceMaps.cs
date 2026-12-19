using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute.EditorBuild
{
    // Periodic four-channel maps. R is colour, G is polish and BA encode
    // a height gradient. Expensive noise and all scoring are baked in the editor.
    internal static class SurfaceMaps
    {
        static float Hash(int x, int y)
        {
            uint a = unchecked((uint)x * 0x236c15bu + (uint)y * 0x9e3779b9u + 0x99a80625u);
            a ^= a >> 16;
            a *= 0x7feb352du;
            a ^= a >> 15;
            a *= 0x846ca68bu;
            a ^= a >> 16;
            return (a & 0xffff) / 65535f - .5f;
        }

        static float Grain(float u, float v, int x, int y)
        {
            float px = u*x, py = v*y;
            int i = Mathf.FloorToInt(px), j = Mathf.FloorToInt(py);
            float a = px-i, b = py-j;
            a *= a*(3-2*a);
            b *= b*(3-2*b);
            int x0 = (i+x*64)%x, x1 = (x0+1)%x;
            int y0 = (j+y*64)%y, y1 = (y0+1)%y;
            return Mathf.LerpUnclamped(Mathf.LerpUnclamped(Hash(x0,y0),Hash(x1,y0),a),
                Mathf.LerpUnclamped(Hash(x0,y1),Hash(x1,y1),a),b);
        }

        public static Texture2D Bake(string type, int size)
        {
            string file = WorkshopProject.Root + "/Art/Textures/" + type + ".png";
            var stored = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            if (stored != null) return stored;
            int count = size*size;
            float[] grain = new float[count];
            float[] gloss = new float[count];
            float[] relief = new float[count];
            bool timber = type=="Walnut";
            bool metal = type=="Scoring";
            bool leather = type=="Hide";
            bool cloth = type=="Baize";
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float u = (float)i / size;
                float v = (float)j / size;
                float a = Grain(u,v,6,6);
                float b = Grain(u,v,22,22);
                float c = Grain(u,v,75,75);
                float fibre = Hash(i,j);
                int k = i + j*size;
                if (timber)
                {
                    float warp = a*.08f + b*.0046f + c*.0016f;
                    float knot = Mathf.Sin(6.283185f * (u-.2f)) * Mathf.Sin(6.283185f * (v-.15f));
                    float vv = v + warp + knot*.022f;
                    float ring = Mathf.Sin((vv*31 + Grain(u,vv,3,9)*2)*6.283185f);
                    float vessel = Grain(u,vv,15,414);
                    float rays = Grain(u,vv,58,164);
                    float stria = Grain(u,vv,6,97);
                    grain[k] = .52f + .17f*a + .16f*b + .31f*stria + .3f*vessel + .22f*rays +
                        .072f*ring - Mathf.Pow(Mathf.Abs(ring),12)*.097f + .076f*fibre;
                    gloss[k] = .53f + stria*.4f - .17f*ring;
                    relief[k] = .4f*vessel + .08f*rays + .11f*ring + .08f*fibre;
                }
                else if (metal)
                {
                    float brush = Grain(u,v,13,386);
                    float spot = Mathf.SmoothStep(0,1,Mathf.Clamp01((a+b*.9f+c*.4f-.34f)*4));
                    grain[k] = .55f-.32f*spot+.14f*b+.13f*c+.17f*brush+.098f*fibre;
                    gloss[k] = .6f-.39f*spot+.15f*c+.09f*brush+.13f*fibre;
                    relief[k] = .14f*brush+.112f*fibre+.12f*c;
                }
                else if (cloth || leather)
                {
                    float weave = Mathf.Sin(u*6.283185f*163)*Mathf.Cos(v*6.283185f*169);
                    float pores = Grain(u,v,186,186);
                    grain[k] = .47f+.18f*a+.15f*b+.15f*c+.37f*pores+
                        (cloth ? .09f*weave+.285f*fibre : .13f*fibre);
                    relief[k] = .23f*pores+.23f*c+.154f*fibre+(cloth?.085f*weave:0);
                    gloss[k] = .42f+.22f*a+.4f*pores;
                }
                else
                {
                    float lines = Grain(u,v,18,281);
                    float stain = Mathf.SmoothStep(0,1,(a+.56f*b-.22f)*5);
                    grain[k] = .55f-.18f*stain+.095f*a+.125f*c+.19f*fibre+.12f*lines;
                    relief[k] = .18f*lines+.21f*fibre+.22f*c;
                    gloss[k] = .42f+c*.22f;
                }
            }

            if (timber || metal || leather)
            {
                var rng = new System.Random(28946);
                float Random() => (float)rng.NextDouble();
                int cuts = timber ? 685 : metal ? 471 : 95;
                for (int i = 0; i < cuts; ++i)
                {
                    float x = Random()*size, y = Random()*size;
                    float angle = Random() * Mathf.PI;
                    float bend = (Random()-.5f)*.003f;
                    float length = 3 + Mathf.Pow(Random(),4)*size*(timber?.24f:.16f);
                    float intensity = Random() * .39f;
                    for (int s = 0; s < length; s++)
                    {
                        x += Mathf.Cos(angle);
                        y += Mathf.Sin(angle);
                        angle += bend;
                        int k = ((int)x + size) % size + size * (((int)y + size)%size);
                        float bevel = Mathf.Sin(Mathf.PI*s/length)*intensity;
                        grain[k] -= bevel;
                        gloss[k] -= bevel;
                        relief[k] -= bevel;
                        grain[(k+size)%count] += bevel*.62f;
                    }
                }
            }
            var pixels = new Color32[count];
            for (int k = 0; k < count; ++k)
            {
                int u0 = (k/size)*size;
                float dx = relief[u0+(k+size-1)%size]-relief[u0+(k+1)%size];
                float dy = relief[(k+count-size)%count]-relief[(k+size)%count];
                pixels[k] = new Color(grain[k],gloss[k],.5f+dx,.5f+dy);
            }
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(file,texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.isReadable = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }
    }

    internal sealed partial class WorkshopBuilder
    {
        Material Special(string name, string shader)
        {
            string path = Root + "/Art/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var source = Shader.Find("The Last Minute/" + shader);
            if (!source) throw new InvalidOperationException("Missing shader " + shader);
            if (!mat)
            {
                mat = new Material(source) {name = name};
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.shader = source;
            materials[name] = mat;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        void ApplyMaps()
        {
            var walnut = SurfaceMaps.Bake("Walnut",1024);
            var metal = SurfaceMaps.Bake("Scoring",512);
            var hide = SurfaceMaps.Bake("Hide",512);
            var felt = SurfaceMaps.Bake("Baize",512);
            var paper = SurfaceMaps.Bake("Vellum",512);
            void Map(string name, Texture2D map, float scale, float wear, float relief)
            {
                Material m = materials[name];
                m.SetTexture("_SurfaceMap",map);
                m.SetFloat("_Scale",scale);
                m.SetFloat("_Wear",wear);
                m.SetFloat("_Relief",relief);
            }
            foreach (var pair in materials)
            {
                if (pair.Value.GetFloat("_Metallic") > .4f)
                    Map(pair.Key,metal,1.87f,1.01f,.22f);
                else Map(pair.Key,paper,.91f,.42f,.1f);
            }
            Map("Walnut",walnut,.181f,1.04f,.14f);
            Map("Oak",walnut,.53f,2.15f,.26f);
            Map("Rosewood",walnut,.52f,2.37f,.19f);
            Map("Felt",felt,1.04f,1.02f,.312f);
            Map("Velvet",felt,1.31f,1.18f,.42f);
            Map("Leather",hide,.9f,1.31f,.5f);
            Map("Paper",paper,.39f,.96f,.15f);
            Map("Receipt paper",paper,1.18f,2.1f,.19f);
            Map("Enamel",paper,.5f,.43f,.06f);
            Map("Tin",metal,.96f,1.99f,.35f);
            Map("Lamp enamel",metal,.68f,1.3f,.19f);

            Special("Crystal","Optical Glass").SetFloat("_Power",1);
            Special("Loupe","Optical Glass").SetFloat("_Power",1.64f);
            Special("Shadow","Contact").SetFloat("_Width",.42f);
            var edge = Special("Occlusion","Contact");
            edge.SetFloat("_Width",.764f);
            edge.SetColor("_Ink",new Color(.048f,.03f,.018f,.81f));
        }

        Transform Glaze(Transform p, string name, string mat, Vector3 position, float radius)
        {
            var surface = Draw(p,name,Shape("Optical plane",() => WatchMeshes.FlatDisc(96)),mat,position);
            surface.localScale = P(radius,1,radius);
            surface.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return surface;
        }

        Transform ShadeBelow(Transform p, Vector3 position, float width, float length, float yaw = 0, bool tight = false)
        {
            var surface = Draw(p,"Contact penumbra",Shape("Soft spot",() => WatchMeshes.FlatDisc(24)),
                tight ? "Occlusion" : "Shadow",position,P(0,yaw,0));
            surface.localScale = P(width,1,length);
            surface.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return surface;
        }
    }
}
