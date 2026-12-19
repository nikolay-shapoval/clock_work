using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        Material WinterFinish(string name)
        {
            string path = Root+"/Art/Materials/"+name+".mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (saved) return saved;
            var shader = Shader.Find("The Last Minute/"+name);
            if (!shader) throw new System.InvalidOperationException("Missing winter shader "+name);
            var result = new Material(shader) {name=name};
            AssetDatabase.CreateAsset(result,path);
            return result;
        }

        WinterWindow MakeWinter(Transform parent)
        {
            var set = Group(parent,"December wind");
            var winter = set.gameObject.AddComponent<WinterWindow>();
            var snow = WinterFinish("Squall");
            winter.shadow = WinterFinish("Visitor shadow");
            winter.wind = AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Opening/Blizzard.wav");
            MeshRenderer Layer(string name, Vector3 pos, Vector3 scale)
            {
                var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(plane.GetComponent<Collider>());
                plane.name = name;
                plane.transform.SetParent(set,false);
                plane.transform.localPosition = pos;
                plane.transform.localScale = scale;
                var r = plane.GetComponent<MeshRenderer>();
                r.sharedMaterial = snow;
                r.receiveShadows = false;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.enabled = false;
                return r;
            }
            winter.street = Layer("Blowing snow",P(0,5.4f,8.65f),P(12,9,1));
            winter.swirls = Layer("Snow at the sill",P(0,5.4f,5.931f),P(7.5f,5,1));
            winter.reflection = Layer("Frost",Vector3.zero,P(5.265f,3.456f,1));
            return winter;
        }
    }
}
