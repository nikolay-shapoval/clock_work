using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        // A series of elliptical cross-sections. Each row gives the height,
        // horizontal radius, depth radius and forward offset of the centre.
        static Mesh Loft(float[] rows, int n)
        {
            int rings = rows.Length/4;
            var vertices = new Vector3[rings*n];
            var triangles = new int[(rings-1)*n*6];
            for(int j=0;j<rings;j++)
            for(int k=0;k<n;k++)
            {
                float a = 2*Mathf.PI*k/n;
                int v=j*n+k, right=j*n+(k+1)%n;
                vertices[v] = P(Mathf.Sin(a)*rows[j*4+1],rows[j*4],Mathf.Cos(a)*rows[j*4+2]+rows[j*4+3]);
                if (j==rings-1) continue;
                int at=v*6;
                triangles[at]=v; triangles[at+1]=right; triangles[at+2]=right+n;
                triangles[at+3]=v; triangles[at+4]=right+n; triangles[at+5]=v+n;
            }
            var mesh = new Mesh {vertices=vertices, triangles=triangles};
            mesh.RecalculateNormals();
            return mesh;
        }

        Transform Profile(Transform parent,string name,string mat,float[] rows,Vector3 centre=default) =>
            Draw(parent,name,Shape("Profile "+name,()=>Loft(rows,36)),mat,centre);

        Transform Oval(Transform parent,string name,string mat,Vector3 centre,Vector3 radii,Vector3 tilt=default)
        {
            var oval=Draw(parent,name,Shape("Portrait oval",()=>{
                const int sections=12;
                float[] rows=new float[4*(sections+1)];
                for(int i=0;i<=sections;i++)
                {
                    float a=Mathf.PI*(i/(float)sections-.5f);
                    rows[i*4]=Mathf.Sin(a);
                    rows[i*4+1]=rows[i*4+2]=Mathf.Max(0,Mathf.Cos(a));
                }
                return Loft(rows,20);
            }),mat,centre,tilt);
            oval.localScale=radii;
            return oval;
        }

        VisitorController BuildCustomer(Client client = Client.Gagik)
        {
            var man=Group(foyer,"Customer");
            var visitor=man.gameObject.AddComponent<VisitorController>();
            var chest=visitor.chest=Group(man,"Spine",P(0,3.59f,6.918f));
            var clothes=Group(chest,"Wool overcoat");
            Profile(clothes,"Overcoat","Coat",new[]{
                -2.52f,.01f,.01f,0, -2.49f,1.209f,.718f,0, -.781f,1.196f,.693f,0,
                .364f,1.264f,.732f,0, .799f,1.455f,.659f,0, .976f,1.524f,.535f,0,
                1.07f,1.341f,.497f,0, 1.241f,.526f,.442f,0, 1.224f,.04f,.04f,0});
            Oval(clothes,"Knit vest","Jersey",P(0,.726f,-.497f),P(.76f,.725f,.284f));
            Oval(clothes,"Neck","Cheek",P(0,1.418f,-.049f),P(.446f,.624f,.462f));
            Disk(clothes,"Rolled collar","Jersey",P(0,1.273f,-.142f),.569f,.353f,.086f,36);
            for (int j=0;j<5;j++)
                Wire(clothes,"Welt","Lacquer",P(0,1.166f+.052f*j,-.142f),.564f,.012f,36);
            for(int i=-1;i<=1;i+=2)
            {
                Oval(clothes,"Collar","Lapel",P(i*.638f,1.181f,-.287f),P(.266f,.437f,.446f),P(0,i*-23,i*19));
                Oval(clothes,"Revers","Lapel",P(i*.488f,.618f,-.628f),P(.214f,.848f,.117f),P(0,i*21,i*-21));
                Rod(clothes,"Piping "+i,"Coat",.018f,P(i*.196f,.088f,-.779f),P(i*.624f,.977f,-.749f),
                    P(i*.861f,1.113f,-.627f));
            }
            for(int j=0;j<3;j++)
                Disk(clothes,"Horn button","Ebony",P(.034f,.151f-j*.52f,-.751f),.077f,.056f,.008f,20,P(90,0,0));
            Fuse(clothes,"Overcoat");
            visitor.head=Group(chest,"Head",P(0,2.271f,-.184f));
            Face(visitor,client);
            visitor.pay=ArmRig(man,chest,-1);
            visitor.toss=ArmRig(man,chest,1);
            DressCustomer(visitor,client);
            return visitor;
        }

        void Face(VisitorController v,Client client)
        {
            var head = v.head;
            var face=Group(head,"Portrait");
            Profile(face,"Face","Complexion",new[]{
                -.962f,.02f,.011f,-.295f, -.918f,.303f,.344f,-.279f, -.804f,.519f,.466f,-.218f,
                -.599f,.643f,.607f,-.114f, -.377f,.709f,.681f,-.046f, -.165f,.771f,.711f,-.007f,
                .073f,.822f,.742f,.028f, .236f,.815f,.763f,.024f, .501f,.822f,.813f,.054f,
                .799f,.741f,.756f,.107f, 1.011f,.543f,.558f,.091f, 1.132f,.231f,.229f,.055f,
                1.151f,.001f,.001f,.09f});
            Oval(face,"Hairline","Hair",P(0,.365f,.291f),P(.872f,.865f,.687f));
            for(int side=-1;side<=1;side+=2)
            {
                Oval(face,"Ear","Complexion",P(side*.794f,-.086f,-.007f),P(.161f,.29f,.138f),P(0,0,-12*side));
                Oval(face,"Ear fold","Cheek",P(side*.821f,-.073f,-.113f),P(.078f,.143f,.026f));
                Oval(face,"Sideburn","Hair",P(side*.755f,.25f,-.218f),P(.115f,.435f,.228f),P(0,0,side*-3));
                Oval(face,"Grey","Silver hair",P(side*.767f,.087f,-.334f),P(.053f,.236f,.082f),P(-9,0,side*-4));
                Oval(face,"Brow ridge","Complexion",P(side*.326f,.25f,-.65f),P(.318f,.131f,.118f),P(0,-side*21,0));
                Oval(face,"Eye socket","Cheek",P(side*.315f,.079f,-.658f),P(.257f,.141f,.077f),P(0,-side*16,0));
                Oval(face,"Lower lid","Complexion",P(side*.315f,-.029f,-.653f),P(.232f,.089f,.068f),P(0,-side*16,0));
                if (client == Client.Gagik || client == Client.Astafiy) Oval(face,"Moustache","Hair",P(side*.159f,-.388f,-.756f),P(.239f,.085f,.073f),P(0,-side*13,-side*13));
                Oval(face,"Nostril wing","Cheek",P(side*.134f,-.249f,-.839f),P(.093f,.076f,.084f));
                Oval(face,"Nostril","Stubble",P(side*.101f,-.284f,-.918f),P(.057f,.029f,.046f));
            }
            Profile(face,"Bridge of nose","Complexion",new[]{
                -.327f,.013f,.04f,-.838f, -.303f,.112f,.118f,-.854f,
                -.23f,.173f,.189f,-.842f, -.146f,.158f,.182f,-.814f, .089f,.119f,.15f,-.71f,
                .275f,.103f,.072f,-.69f, .329f,.014f,.021f,-.65f});
            var cap=Group(face,"Flat cap",P(.023f,.705f,.01f),P(-4,0,-4));
            Oval(cap,"Tweed","Wool",P(0,.192f,0),P(.975f,.489f,1.011f),P(-9,0,0));
            Oval(cap,"Band","Hair",P(0,-.013f,0),P(.881f,.172f,.896f),P(-2,0,0));
            Oval(cap,"Peak","Wool",P(0,.013f,-.554f),P(.941f,.113f,.624f),P(-9,0,0));
            Rod(cap,"Brim","Dark rail",.024f,P(-.82f,.02f,-.771f),P(-.607f,-.042f,-1.014f),
                P(-.316f,-.082f,-1.14f),P(0,-.089f,-1.17f),P(.362f,-.076f,-1.13f),
                P(.612f,-.046f,-1.007f),P(.832f,.014f,-.762f));
            Oval(cap,"Stud","Iron",P(0,.681f,.077f),P(.082f,.043f,.088f));
            if (client != Client.Gagik) Object.DestroyImmediate(cap.gameObject);
            Fuse(face,"Customer face "+client);

            v.jaw=Group(head,"Jaw");
            Profile(v.jaw,"Beard",client == Client.Gagik || client == Client.Gia ? "Stubble" : "Complexion",new[]{
                -1.02f,.01f,.015f,-.285f, -.981f,.336f,.396f,-.276f, -.837f,.539f,.489f,-.247f,
                -.643f,.673f,.601f,-.143f, -.559f,.681f,.647f,-.08f, -.432f,.72f,.598f,.017f,
                -.25f,.76f,.456f,.186f, -.215f,.02f,.026f,.221f});
            Oval(v.jaw,"Lower lip","Lips",P(0,-.568f,-.745f),P(.188f,.056f,.038f));
            v.mouth=Group(head,"Mouth",P(0,-.511f,-.756f));
            Oval(v.mouth,"Speech","Ink",Vector3.zero,P(.207f,.03f,.032f));
            v.pupils=new Transform[2];
            v.corners=new Transform[2];
            for(int side=-1;side<=1;side+=2)
            {
                int i=side<0?0:1;
                var eye=Group(head,"Lid "+i,P(side*.323f,.091f,-.709f),P(0,-side*15,0));
                Oval(eye,"Sclera","Bone",Vector3.zero,P(.179f,.073f,.057f));
                var pupil=v.pupils[i]=Group(eye,"Iris");
                Oval(pupil,"Iris","Hair",Vector3.zero,P(.059f,.07f,.021f));
                Oval(pupil,"Pupil","Ink",P(0,0,-.019f),P(.033f,.042f,.012f));
                Oval(pupil,"Catchlight","Glow",P(-.022f,.027f,-.032f),P(.012f,.011f,.006f));
                var brow=Group(head,"Eyebrow",P(.323f*side,.267f,-.726f));
                Oval(brow,"Eyebrow","Hair",Vector3.zero,P(.242f,.059f,.058f),P(0,-side*18,0));
                if (side<0) { v.eyeA=eye; v.leftBrow=brow; }
                else { v.eyeB=eye; v.rightBrow=brow; }
                var corner=v.corners[i]=Group(head,"Expression",P(side*.157f,-.513f,-.765f));
                Oval(corner,"Corner","Lips",P(.076f*side,0,.006f),P(.1f,.021f,.02f),P(0,side*-13,0));
            }
        }

        VisitorController.Arm ArmRig(Transform root, Transform chest, int side)
        {
            var arm=new VisitorController.Arm();
            string suffix=side<0?" left":" right";
            arm.shoulder=Group(chest,"Shoulder"+suffix,P(side*1.231f,.856f,-.123f));
            arm.upper=Group(root,"Upper sleeve"+suffix);
            Oval(arm.upper,"Shoulder","Coat",P(0,.429f,0),P(.433f,.651f,.392f));
            arm.lower=Group(root,"Forearm"+suffix);
            Profile(arm.lower,"Sleeve","Coat",new[]{
                -.21f,.01f,.01f,0,-.114f,.312f,.313f,0,.031f,.399f,.399f,0,
                .311f,.393f,.39f,0,.767f,.294f,.294f,0,.86f,.313f,.313f,0,
                .926f,.291f,.291f,0,.94f,.03f,.03f,0});
            Disk(arm.lower,"Shirt","Linen",P(0,.931f,0),.241f,.103f,.017f,24);
            arm.wrist=Group(root,"Wrist"+suffix);
            Oval(arm.wrist,"Palm","Complexion",P(0,0,-.139f),P(.253f,.155f,.373f));
            Oval(arm.wrist,"Thumb","Complexion",P(-side*.213f,.087f,-.347f),P(.114f,.11f,.272f),
                P(8,side*17,0));
            arm.fingers=Group(arm.wrist,"Knuckles",P(0,-.035f,-.347f));
            for(int j=0;j<4;j++)
            {
                float length=.254f-.024f*Mathf.Abs(1-j);
                Oval(arm.fingers,"Finger","Complexion",P((j-1.5f)*.117f,.018f,-.121f),
                    P(.07f,.082f,length),P(0,(1.5f-j)*3,0));
            }
            if (side<0) Oval(arm.fingers,"Pinch","Complexion",P(.167f,-.007f,-.372f),P(.105f,.124f,.206f),P(16,-12,0));
            arm.grip=Group(arm.wrist,"Grip",side<0?P(.691f,-.278f,-.597f):P(0,.21f,-.428f),
                side<0?P(-57,11,-7):P(-42,0,13));
            return arm;
        }
    }
}
