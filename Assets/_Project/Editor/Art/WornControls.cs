using System;
using UnityEditor;
using UnityEngine;
using System.Linq;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void WornControlPalette()
        {
            void Finish(string name,string hex,float smooth,float wear)
            {
                var material = Surface(name,hex,.04f,smooth);
                material.SetTexture("_SurfaceMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Art/Textures/Scoring.png"));
                material.SetFloat("_Scale",2.5f);
                material.SetFloat("_Wear",wear);
                material.SetFloat("_Relief",.2f);
                EditorUtility.SetDirty(material);
            }
            Finish("Worn dark plastic","353330",.29f,1.85f);
            Finish("Rubbed plastic","8A8273",.26f,1.3f);
            Finish("Worn ivory","B7AA8B",.31f,1.8f);
            Finish("Rubbed ivory","8B785A",.16f,1.5f);
            Finish("Worn receiver metal","514D43",.24f,1.6f);
            Finish("Worn red switch","943C32",.26f,1.8f);
            Finish("Worn green key","88988E",.23f,1.75f);
            Finish("Worn grey key","69645A",.23f,1.8f);
            Finish("Rubbed red switch","BE7965",.24f,1.2f);
        }

        // A missing wedge in the rim is part of the mesh, and turns with the control.
        static Mesh ChippedDial(float radius,float depth,float bevel,float chip,int index)
        {
            var mesh = WatchMeshes.Ring(0,radius,depth,bevel,64);
            var verts = mesh.vertices;
            for (int i=0;i<verts.Length;i++)
            {
                var v=verts[i];
                float r=new Vector2(v.x,v.z).magnitude;
                if (r<radius*.64f) continue;
                float angle=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
                float loss=Mathf.Max(0,1-Mathf.Abs(Mathf.DeltaAngle(angle,38+index*109))/23);
                loss+=.55f*Mathf.Max(0,1-Mathf.Abs(Mathf.DeltaAngle(angle,236+index*67))/14);
                float factor=1-chip*loss*Mathf.InverseLerp(radius*.64f,radius,r)/r;
                verts[i]=P(v.x*factor,v.y,v.z*factor);
            }
            mesh.vertices=verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal void BuildWornDial(Transform knob,bool radio,int index)
        {
            string key=(radio?"Radio":"TV")+" dial "+index;
            float radius=radio?.179f:.287f, depth=radio?.203f:.215f;
            float bevel=radio?.017f:.032f;
            var up=P(-90,0,0);
            Draw(knob,"Grip",Shape(key,()=>ChippedDial(radius,depth,bevel,radio?.055f:.018f,index)),
                "Worn dark plastic",Vector3.zero,up);
            float inset=radio?.117f:.221f;
            float insetDepth=radio?.023f:.038f;
            float front=depth*.5f+.003f;
            Disk(knob,"Inset",radio?"Worn ivory":"Worn receiver metal",P(0,0,-front),inset,insetDepth,.006f,48,up);
            float plane=-front-insetDepth*.5f-.001f;
            Plate(knob,"Indicator",radio?"Worn dark plastic":"Worn ivory",P(.01f,inset*.54f,plane-.004f),
                P(.027f,inset*.62f,.008f),.004f);
            Engrave(knob,key+" rubbed rim","Rubbed plastic",P(0,0,-depth*.5f-.001f),g=>{
                g.Arc(radius-bevel*.7f,.013f,12+index*80,88+index*80,default,20);
                g.Arc(radius-bevel*.7f,.007f,172,251,default,20);
            },up);
            Engrave(knob,key+" face scuffs",radio?"Rubbed ivory":"Rubbed plastic",P(0,0,plane),g=>{
                g.Stroke(.008f,P(-inset*.7f,0,inset*.27f),P(inset*.1f,0,inset*.73f));
                g.Stroke(.012f,P(inset*.39f,0,-inset*.56f),P(inset*.78f,0,-inset*.1f));
                g.Arc(inset*.84f,.012f,34+index*71,124+index*71,default,12);
            },up);
        }

        internal void WearRemoteCap(Transform cap,int index)
        {
            var old=cap.Find("Remote key wear "+index);
            if(old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var key=cap.Find(index==0?"Red switch":"Keycap");
            key.GetComponent<MeshRenderer>().sharedMaterial=materials[index==0?"Worn red switch":index<3?"Worn green key":"Worn grey key"];
            var label=cap.Find("Function");
            if(label) label.GetComponent<TMPro.TMP_Text>().color=Colour("D1C9AD");
            float y=index==0?.0615f:.0575f;
            Engrave(cap,"Remote key wear "+index,index==0?"Rubbed red switch":"Rubbed plastic",P(0,y,0),g=>{
                if(index==0)
                {
                    g.Arc(.151f,.017f,91,197,default,24);
                    g.Stroke(.01f,P(-.096f,0,-.041f),P(-.021f,0,-.087f));
                }
                else
                {
                    float sign=index%2==0?1:-1;
                    g.Stroke(.015f,P(-.081f,0,.12f*sign),P(.088f,0,.119f*sign));
                    g.Stroke(.012f,P(-.12f,0,-.074f),P(-.093f,0,-.115f));
                    g.Stroke(.006f,P(.018f,0,-.055f),P(.088f,0,-.069f));
                }
            });
        }

        void AgeCabinet(Transform box)
        {
            var up=P(-90,0,0);
            Engrave(box,"Console rubbed bezel","Rubbed plastic",P(0,0,-1.348f),g=>{
                g.Stroke(.018f,P(-1.93f,0,1.315f),P(-1.55f,0,1.375f),P(-1.32f,0,1.375f));
                g.Stroke(.016f,P(-2.075f,0,-.67f),P(-2.087f,0,-1.08f));
                g.Stroke(.031f,P(.918f,0,-1.345f),P(1.17f,0,-1.30f));
                g.Stroke(.012f,P(-1.9f,0,-1.34f),P(-1.55f,0,-1.355f));
            },up);
            Engrave(box,"Console fascia scratches","Rubbed ivory",P(0,0,-1.201f),g=>{
                g.Stroke(.014f,P(-2.22f,0,1.44f),P(-1.96f,0,1.58f),P(-1.64f,0,1.58f));
                g.Stroke(.027f,P(2.22f,0,-1.42f),P(2.08f,0,-1.52f),P(1.72f,0,-1.58f));
                g.Stroke(.011f,P(-1.96f,0,-1.477f),P(-1.49f,0,-1.52f));
            },up);
            // The old Electron nameplate is cracked into two misaligned pieces;
            // the central letter and the upper corner have fallen away.
            var left=Group(box,"Broken Electron badge left",P(-.89f,-1.501f,-1.225f),P(0,0,2));
            Plate(left,"Badge remnant","Worn receiver metal",Vector3.zero,P(.73f,.204f,.043f),.017f);
            var right=Group(box,"Broken Electron badge right",P(-.055f,-1.517f,-1.227f),P(0,0,-7));
            Plate(right,"Badge remnant","Worn receiver metal",Vector3.zero,P(.87f,.194f,.04f),.017f);
            Letter(left,"Brand left","Эле",pen,.178f,P(0,0,-.024f),"B9AC8C",.7f).transform.localEulerAngles=Vector3.zero;
            Letter(right,"Brand right","трон",pen,.178f,P(0,0,-.023f),"B9AC8C",.82f).transform.localEulerAngles=Vector3.zero;
            Engrave(left,"Left badge fracture","Ink",P(0,0,-.026f),g=>{
                g.Stroke(.027f,P(.28f,0,.097f),P(.19f,0,.022f),P(.32f,0,-.03f),P(.28f,0,-.1f));
            },up);
            Engrave(right,"Right badge fracture","Ink",P(0,0,-.025f),g=>{
                g.Stroke(.023f,P(-.24f,0,.096f),P(-.33f,0,.035f),P(-.24f,0,-.014f),P(-.42f,0,-.091f));
            },up);
        }

        // Abrasion has removed patches of the paint across the letters themselves.
        internal void WearBadge(Transform housing)
        {
            var left=housing.Find("Broken Electron badge left");
            var right=housing.Find("Broken Electron badge right");
            left.Find("Brand left").GetComponent<TMPro.TMP_Text>().text =
                "<color=#9B8F77>Э</color><color=#B2A387>л</color><color=#827A66>е</color>";
            right.Find("Brand right").GetComponent<TMPro.TMP_Text>().text =
                "<color=#A39780>т</color><color=#897E66>р</color><color=#B3A58A>о</color><color=#8C816C>н</color>";
            for(int i=0;i<2;++i)
            {
                var badge=i==0?left:right;
                var old=badge.Find("Badge paint loss "+i);
                if(old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                Engrave(badge,"Badge paint loss "+i,"Worn receiver metal",P(0,0,-.031f),g=>{
                    var rng=new System.Random(319+i*29);
                    for(int j=0;j<13;j++)
                    {
                        float x=(float)rng.NextDouble()*.57f-.285f;
                        float z=(float)rng.NextDouble()*.12f-.06f;
                        float length=.023f+.047f*(float)rng.NextDouble();
                        g.Stroke(.012f+.012f*(float)rng.NextDouble(),
                            P(x-length*.5f,0,z),P(x+length*.5f,0,z+.009f));
                    }
                },P(-90,0,0));
            }
        }

        internal void ReadDeviceArt(string path)
        {
            catalog=AssetDatabase.LoadMainAssetAtPath(path) as Mesh;
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if(asset is Mesh shape && shape!=catalog) meshes[shape.name]=shape;
            foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{Root+"/Art/Materials"}))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                materials[material.name]=material;
            }
            pen=Font("MarckScript-Regular");
            sans=Font("AlegreyaSans-Medium");
            WornControlPalette();
        }

        internal void RefreshRadio(RadioController radio)
        {
            Transform[] grips={radio.volumeKnob,radio.tuningKnob};
            for(int i=0;i<grips.Length;i++)
            {
                ClearChildren(grips[i]);
                BuildWornDial(grips[i],true,i);
                var item=grips[i].GetComponentInParent<Interactable>();
                item.feedback.surfaces=grips[i].GetComponentsInChildren<MeshRenderer>();
            }
        }

        internal static void ClearChildren(Transform root)
        {
            for(int i=root.childCount-1;i>=0;i--) UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);
        }

        internal void RefreshDesk(Transform bench)
        {
            var lamp=bench.Find("Enamel desk lamp");
            var coffee=bench.Find("Morning coffee");
            foreach(var root in new[]{lamp,coffee})
                for(int i=root.childCount-1;i>=0;i--)
                    if(root.GetChild(i).name!="Contact penumbra") UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);
            if(lamp.TryGetComponent<DeskLampController>(out var oldLamp)) UnityEngine.Object.DestroyImmediate(oldLamp);
            if(coffee.TryGetComponent<CoffeeController>(out var oldCoffee)) UnityEngine.Object.DestroyImmediate(oldCoffee);
            BuildLampBody(lamp);
            BuildCoffeeService(coffee);
            RefreshRadio(bench.GetComponentInChildren<RadioController>());
            var scratches=bench.GetComponent<DeskScratchController>();
            if(!scratches) scratches=bench.gameObject.AddComponent<DeskScratchController>();
            scratches.finish=materials["Scuff"];
            EditorUtility.SetDirty(catalog);
        }

        internal void RefreshTelevision(OpeningSequenceController intro)
        {
            var tv=intro.television;
            if(tv.controls)
            {
                foreach(var part in new[]{tv.controls.channelKnob,tv.controls.volumeKnob,tv.controls.powerButton})
                    if(part) UnityEngine.Object.DestroyImmediate(part.gameObject);
                UnityEngine.Object.DestroyImmediate(tv.controls);
            }
            var housing=tv.transform.Find("Television cabinet");
            foreach(var component in housing.GetComponents<Component>().Reverse())
                if(!(component is Transform)) UnityEngine.Object.DestroyImmediate(component);
            ClearChildren(housing);
            BuildConsoleHousing(tv,housing);
            for(int i=0;i<intro.remote.caps.Length;i++)
            {
                var cap=intro.remote.caps[i];
                WearRemoteCap(cap,i);
                cap.GetComponent<HoverFeedback>().surfaces=cap.GetComponentsInChildren<MeshRenderer>()
                    .Where(r=>r.GetComponent<MeshFilter>()&&!r.GetComponent<TMPro.TMP_Text>()).ToArray();
            }
            var clips=intro.sound.clips;
            Array.Resize(ref clips,Enum.GetValues(typeof(VisitSound)).Length);
            foreach(VisitSound cue in Enum.GetValues(typeof(VisitSound)))
                clips[(int)cue]=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Opening/"+cue+".wav");
            intro.sound.clips=clips;
            EditorUtility.SetDirty(catalog);
        }
    }
}
