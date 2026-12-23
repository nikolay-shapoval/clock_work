using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void DressEdges(Transform parent)
        {
            var edges = Group(parent,"Bench edges");
            var staticParts = Group(edges,"Spare stock");
            OldParts(staticParts);
            EmptyPacket(staticParts);
            ToolTin(staticParts);
            RepairEnvelopes(staticParts);
            Fuse(staticParts,"Stock");
            // Keep the soft contact shadows local to each object.
            ShadeBelow(edges,P(-7.467f,.006f,3.546f),1.85f,1.28f,8,true);
            ShadeBelow(edges,P(-7.551f,.008f,1.188f),.716f,.934f,-29,true);
            ShadeBelow(edges,P(6.011f,.006f,4.039f),.816f,.758f);
            ShadeBelow(edges,P(7.342f,.008f,2.52f),.645f,.616f);
            ShadeBelow(edges,P(6.774f,.009f,.517f),1.276f,.914f,-9,true);
        }

        void OldParts(Transform parent)
        {
            var tray = Group(parent,"Cabinet drawer",P(-7.467f,.01f,3.546f),P(0,8,0));
            Box(tray,"Floor","Oak",P(0,.068f,0),P(2.893f,.131f,1.789f),.046f,.021f);
            Box(tray,"Felt","Leather",P(0,.146f,0),P(2.781f,.027f,1.657f));
            for (int sign=-1;sign<=1;sign+=2)
            {
                Box(tray,"Rail","Oak",P(0,.281f,sign*.877f),P(2.939f,.525f,.097f),.025f,.012f);
                Box(tray,"Cheek","Oak",P(sign*1.415f,.266f,0),P(.096f,.493f,1.716f));
                Box(tray,"Divider","Card",P(sign*.473f,.319f,0),P(.052f,.316f,1.663f));
                Disk(tray,"Tack","Iron",P(sign*1.336f,.293f,-.931f),.037f,.024f,.005f,12,P(90,0,0));
            }
            Box(tray,"Cross piece","Card",P(0,.31f,-.018f),P(2.74f,.312f,.038f));
            Box(tray,"Label holder","Bronze",P(0,.281f,-.94f),P(1.37f,.331f,.049f));
            Box(tray,"Faded label","Paper",P(0,.281f,-.969f),P(1.279f,.26f,.018f));
            Letter(tray,"Drawer name","For parts",pen,.181f,P(0,.28f,-.983f),"32425B",1.24f)
                .transform.localRotation=Quaternion.identity;
            for (int i=0;i<6;i++)
            {
                var cell = Group(tray,"Old movement",P(.941f*(i%3-1),.167f,i<3?-.411f:.411f),P(0,17*i,0));
                if (i==1 || i==5)
                {
                    for (int j=0;j<4;j++)
                        Ring(cell,"Bezel",j%2==0?"Steel":"Bronze",P(.042f*j-.071f,.043f+j*.059f,.036f*(2-j)),
                            .242f,.311f,.062f,.007f,28,P(3*j,0,2*j));
                    continue;
                }
                Disk(cell,"Case","Iron",P(0,.116f,0),.34f,.228f,.023f,32);
                Ring(cell,"Lip","Bronze",P(0,.25f,0),.291f,.349f,.077f,.011f,32);
                if (i==2 || i==3)
                {
                    Disk(cell,"Porcelain","Paper",P(0,.247f,0),.29f,.033f,.006f,32);
                    Engrave(cell,"Discarded dial","Ink",P(0,.27f,0),g =>
                    {
                        g.Ticks(.261f,.042f,.014f,12);
                        g.Stroke(.021f,At(291,.172f),Vector3.zero,At(43,.221f));
                    });
                }
                else
                {
                    Gear(cell,"Wheel",P(.056f,.259f,.054f),.196f,18,4);
                    Gear(cell,"Wheel",P(-.122f,.292f,-.09f),.119f,15,4,false,"Steel");
                }
            }
        }

        void EmptyPacket(Transform parent)
        {
            // An unsealed soft pack, compressed at the closed end. The inner
            // foil, dark paper floor and torn flaps are visible from the seat.
            var pack = Group(parent,"Empty Prima soft pack",P(-7.551f,.028f,1.188f),P(0,-29,0));
            Box(pack,"Paper bottom","Lacquer",Vector3.zero,P(1.022f,.034f,1.354f),.021f,.005f);
            Box(pack,"Inside","Silk",P(0,.026f,.017f),P(.992f,.016f,1.312f));
            Box(pack,"Folded end","Lacquer",P(0,.102f,.659f),P(1.029f,.215f,.038f));
            for (int sign=-1;sign<=1;sign+=2)
            {
                Box(pack,"Crush","Lacquer",P(sign*.494f,.135f,0),P(.028f,.271f,1.329f),
                    .009f,.003f,P(3.2f,0,sign*4));
                Box(pack,"Silver lining","Steel",P(sign*.466f,.136f,-.536f),P(.017f,.192f,.287f),
                    .005f,.002f,P(3,sign*7,sign*6));
                Box(pack,"Torn fold","Paper",P(sign*.408f,.134f,-.676f),P(.133f,.25f,.014f),
                    .009f,.004f,P(2,sign*27,sign*11));
            }
            var face = Group(pack,"Crimped wrapper",P(0,.254f,0),P(5.5f,0,-1.7f));
            Box(face,"Red paper","Lacquer",Vector3.zero,P(1.01f,.031f,1.356f),.026f,.007f);
            Box(face,"White band","Paper",P(0,.018f,.493f),P(1.008f,.009f,.202f),.002f,.002f);
            Box(face,"Opened seam","Paper",P(-.037f,.001f,-.676f),P(.82f,.022f,.067f),.006f,.002f,P(-16,-1,3));
            Engrave(face,"Packet stripe","Paper",P(0,.023f,0),g =>
            {
                g.Frame(.921f,1.236f,.019f,.012f);
                g.Stroke(.013f,P(-.45f,0,.346f),P(.45f,0,.346f));
                g.Stroke(.024f,P(-.45f,0,-.214f),P(.45f,0,-.214f));
                g.Stroke(.011f,P(-.45f,0,-.251f),P(.45f,0,-.251f));
                g.Arc(.085f,.014f,0,360,P(0,0,-.411f),18);
                for (int i=-1;i<=1;i++)
                    g.Stroke(.014f,P(0,0,-.458f),P(.046f*i,0,-.361f-.013f*Mathf.Abs(i)));
            });
            Letter(face,"Brand","ПРИМА",roman,.206f,P(0,.029f,.05f),"FFF3D7",.97f).fontStyle=TMPro.FontStyles.Bold;
            Letter(face,"Description","С И Г А Р Е Т Ы",sans,.097f,P(0,.026f,.485f),"8F3024",.924f);
            Draw(pack,"Torn liner",Shape("Crumpled foil",TornLiner),"Steel");
        }

        static Mesh TornLiner()
        {
            // Fold one ragged edge of the liner back over the open end.
            const int strips=15;
            var random=new System.Random(812);
            var vertices=new Vector3[(strips+1)*3];
            var indices=new int[strips*12];
            for(int i=0;i<=strips;i++)
            {
                float x=-.394f+.039f*i;
                float dent=(float)random.NextDouble();
                int a=i*3;
                vertices[a]=P(x,.043f,-.436f);
                vertices[a+1]=P(x,.055f+.046f*dent,-.656f-.025f*dent);
                vertices[a+2]=P(x-.021f,.037f+.074f*(float)random.NextDouble(),
                    -.71f-.083f*dent-.08f*Mathf.Sin(i*.39f));
                if(i==strips) break;
                for(int j=0;j<2;j++)
                {
                    int n=12*i+6*j;
                    indices[n]=a+j; indices[n+1]=a+j+3; indices[n+2]=a+j+4;
                    indices[n+3]=a+j; indices[n+4]=a+j+4; indices[n+5]=a+j+1;
                }
            }
            var mesh=new Mesh {vertices=vertices,triangles=indices};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        void ToolTin(Transform parent)
        {
            var tin = Group(parent,"Tool tin",P(6.011f,.009f,4.039f));
            Spun(tin,"Brush cup","Olive paint",Vector3.zero,new[]{
                0,0,.44f,0,.466f,.039f,.494f,1.166f,.468f,1.166f,.419f,.063f,0,.063f},default,42);
            for(int i=0;i<2;i++)
                Wire(tin,"Rolled seam","Steel",P(0,.046f+1.116f*i,0),.46f+.033f*i,.025f,40);
            for(int i=0;i<3;i++)
                Wire(tin,"Rib","Steel sash",P(0,.263f+.075f*i,0),.473f,.011f,40);
            Disk(tin,"Dark inside","Silk",P(0,1.031f,0),.456f,.013f,.003f,32);
            for (int i=0;i<6;i++)
            {
                float a=i*60+17;
                var tool=Group(tin,"Brush or burnisher",At(a,.322f,1.09f),P(0,a,0));
                tool.localRotation *= Quaternion.Euler(9+3*i,0,0);
                float length=.767f+.181f*(i%3);
                Disk(tool,"Handle",i%2==0?"Oak":"Dark rail",P(0,length*.34f,0),.078f,length,.017f,12);
                Disk(tool,"Ferrule","Steel",P(0,length*.82f,0),.088f,.211f,.009f,12);
                if(i==2 || i==3)
                    Spun(tool,"Brush bristles","Linen",P(0,length*.87f,0),new[]{
                        0,0,.08f,0,.127f,.278f,.093f,.331f,0,.343f},default,16);
                else
                    Box(tool,"File",i%2==1?"Iron":"Steel",P(0,length+.148f,0),P(.103f,.637f,.032f));
            }
            var oil = Group(parent,"Oil bottle",P(7.342f,.009f,2.52f),P(0,32,0));
            Spun(oil,"Bottle glass","Amber",Vector3.zero,new[]{
                0,0,.338f,0,.375f,.046f,.375f,.748f,.357f,.808f,.19f,.917f,.18f,1.061f,0,1.061f},default,42);
            Disk(oil,"Cap","Silk",P(0,1.086f,0),.217f,.218f,.026f,18);
            Disk(oil,"Crimp","Iron",P(0,.98f,0),.207f,.048f,.006f,24);
            Disk(oil,"Paper label","Card",P(0,.444f,0),.38f,.423f,.001f,42);
            for (int i=-1;i<=1;i+=2)
                Disk(oil,"Label edge","Amber",P(0,.444f+.168f*i,0),.382f,.015f,.001f,42);
            Letter(oil,"Oil grade","МЦ-3",sans,.153f,P(0,.442f,-.384f),"4D291E",.47f)
                .transform.localRotation = Quaternion.identity;
        }

        void RepairEnvelopes(Transform parent)
        {
            var bundle = Group(parent,"Repair envelopes",P(6.774f,.016f,.517f),P(0,-9,0));
            for(int i=0;i<5;i++)
            {
                var packet=Group(bundle,"Job packet",P(.035f*Mathf.Cos(i*2),i*.064f,0),P(0,i*3-6,0));
                Box(packet,"Kraft paper",i%2==0?"Card":"Linen",P(0,.035f,0),P(1.903f,.062f,1.203f),.033f,.016f);
                if(i<4) continue;
                Engrave(packet,"Envelope flap","Scuff",P(0,.069f,0),g =>
                    g.Stroke(.012f,P(-.932f,0,.567f),P(-.05f,0,.191f),P(.928f,0,.567f)));
                Letter(packet,"Job","No. 047",pen,.234f,P(.259f,.077f,-.044f),"39435A",1.091f,4);
                Letter(packet,"Customer","Crystal",pen,.182f,P(.346f,.077f,-.322f),"39435A",.82f,-2);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var band = Group(bundle,"Red string",P(-.469f+i*.022f,0,0),P(0,i*3,0));
                Rod(band,"Packing string "+i,"Lacquer",.014f,P(0,.019f,-.652f),P(0,.309f,-.654f),
                    P(0,.342f,-.58f),P(0,.342f,.59f),P(0,.32f,.668f),P(0,.015f,.668f));
            }
        }
    }
}
