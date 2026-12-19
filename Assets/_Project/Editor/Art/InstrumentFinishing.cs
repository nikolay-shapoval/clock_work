using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void FinishTool(Part id, Transform handle)
        {
            var ornament = Group(handle,"Fittings");
            void Band(float z, float radius, float gauge, string metal = "Steel")
            {
                Wire(ornament,"Band",metal,P(0,0,z),radius,gauge,32,P(90,0,0));
            }
            if (id == Part.Loupe)
            {
                Wire(ornament,"Bezel","Iron",P(0,.059f,0),.352f,.009f,80);
                Wire(ornament,"Milled rim","Steel",P(0,-.041f,0),.395f,.009f,80);
                Wire(ornament,"Fillet","Iron",P(0,.023f,0),.396f,.006f,80);
                Spun(ornament,"Loupe knop","Ebony",P(0,0,.791f),new[]
                {
                    0,-.301f,.101f,-.292f,.113f,-.239f,.104f,-.148f,.09f,.055f,
                    .098f,.15f,.113f,.221f,.108f,.262f,.066f,.282f,0,.287f
                },P(90,0,0),40);
                Band(.497f,.106f,.012f,"Steel");
                Band(.553f,.111f,.01f);
                Band(.591f,.106f,.005f,"Iron");
                Band(.997f,.114f,.008f);
                Band(1.027f,.114f,.013f,"Steel");
                Disk(ornament,"End cap","Iron",P(0,0,1.061f),.091f,.05f,.014f,32,P(90,0,0));
            }
            if (id == Part.Driver || id == Part.Regulator)
            {
                bool big = id == Part.Driver;
                float r = big ? .108f:.07f;
                float from = big ? .68f:.66f;
                float to = big ? 1.402f:.971f;
                float z = big ? 1.493f:1.036f;
                for (int i=0; i<12; ++i)
                {
                    float angle = 30*i;
                    Vector3 p = Quaternion.Euler(0,0,angle)*P(0,r,0);
                    Box(ornament,"Flute",big?"Iron":"Steel",p+P(0,0,(from+to)*.5f),
                        P(.013f,.005f,to-from-.106f),.003f,.001f,P(0,0,angle));
                }
                for (int i=0; i<5; ++i) Band(.48f+i*.023f,r*.8f,.005f,"Iron");
                Band(from-.034f,r,.009f,"Steel");
                Band(from,r,.006f,"Iron");
                Band(to,r,.007f,"Steel");
                Band(to-.038f,r,.006f,"Iron");
                Band(z,big?.133f:.086f,.012f,"Blued");
                Band(z+.033f,big?.127f:.08f,.009f,"Steel");
                if (big)
                {
                    for (int i=0; i<18; ++i)
                    {
                        Vector3 p = Quaternion.Euler(0,0,20*i)*P(0,.133f,z-.027f);
                        Box(ornament,"Knurl","Steel",p,P(.008f,.008f,.031f),.003f,.002f,P(0,0,20*i));
                    }
                }
                else
                {
                    Band(.535f,.068f,.015f,"Ruby");
                    Band(.564f,.068f,.01f,"Ruby");
                }
            }
            if (id == Part.Tweezers)
            {
                for (int i=-1; i<=1; i+=2)
                {
                    var grip = Group(ornament,"Grip cut",P(i*.051f,0,.973f),P(0,-4f*i,0));
                    for (int k=-5; k<=5; ++k)
                        Box(grip,"Cut","Iron",P(0,.044f,k*.028f),P(.037f,.003f,.012f),.002f,.001f);
                }
                for (int i = 0; i<2; ++i)
                    Disk(ornament,"Rivet","Iron",P(0,.056f,1.363f+i*.094f),.019f,.005f,.002f,20);
            }
            if (id == Part.Key)
            {
                Wire(ornament,"Bevel","Gold",P(0,.028f,.723f),.201f,.017f,64);
                Band(.043f,.078f,.009f,"Bronze");
                Band(.096f,.079f,.005f,"Gold");
                Band(.411f,.083f,.009f,"Gold");
                Band(.465f,.108f,.009f,"Bronze");
                Band(.518f,.11f,.007f,"Gold");
                var brooch = Group(ornament,"Bow",P(0,0,.717f));
                Box(brooch,"Crossbar","Brass",Vector3.zero,P(.375f,.041f,.047f),.018f,.006f);
                Ring(brooch,"Escutcheon","Gold",Vector3.zero,.039f,.074f,.073f,.009f,32);
                Disk(brooch,"Centre","Blued",Vector3.zero,.043f,.066f,.01f,24);
            }
            Fuse(ornament,"Tool " + id);
        }

        void TrayInlays(Transform box)
        {
            Transform mount = Group(box,"Corner guards");
            for(int i = 0; i<2; ++i)
            {
                var p=P(i==0?.307f:.586f,.157f,-.351f);
                Disk(mount,"Screw rest","Iron",p,.107f,.023f,.003f,32);
                Wire(mount,"Lip","Steel",p+P(0,.01f,0),.106f,.007f,24);
            }
            Fuse(mount,"Tray inlays");
            Engrave(box,"Tray seats","Ruler",P(0,.157f,0),g =>
            {
                for (int i=-1;i<=1;i+=2)
                {
                    g.Arc(.274f,.0045f,0,360,P(i*.37f,0,.341f),68);
                    g.Arc(.288f,.0023f,0,360,P(i*.37f,0,.341f),68);
                }
            });
            var socket = Group(box,"Slot",P(-.229f,.157f,-.352f));
            Engrave(socket,"Bridge outline","Ruler",Vector3.zero,g =>
            {
                g.Frame(1.022f,.272f,.132f,.005f);
                g.Arc(.087f,.0032f,0,360,P(.377f,0,0),36);
                g.Arc(.087f,.0032f,0,360,P(-.377f,0,0),36);
            });
            ShadeBelow(box,P(0,.011f,0),1.11f,1.055f,0,true);
        }
    }
}
