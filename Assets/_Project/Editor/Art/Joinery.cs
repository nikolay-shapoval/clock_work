using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void Joinery(Transform bench)
        {
            var counter = Group(bench,"Kitchen table");
            Box(counter,"Laminate","Walnut",P(0,-.062f,.4f),P(20.92f,.124f,11.8f),.044f,.017f);
            Box(counter,"Splashback","Panel",P(0,1.56f,5.51f),P(21,3.14f,.22f));
            Box(counter,"Lip","Oak",P(0,.081f,5.32f),P(21,.165f,.204f));
            Box(counter,"Edging","Rosewood",P(0,.035f,5.23f),P(21,.046f,.064f));
            Engrave(counter,"Old saw cuts","Scuff",P(0,.002f,0),g =>
            {
                var rng = new System.Random(801);
                for (int i=0;i<164;i++)
                {
                    float x = rng.Next(-550,550)*.01f, z = rng.Next(-320,480)*.01f;
                    var a = P(x,0,z);
                    var d = At(rng.Next(180),rng.Next(3,27)*.01f);
                    g.Stroke(.004f,a-d,a+d);
                    if (i%6==0) g.Stroke(.007f,a+P(.026f,0,.01f),a+d*.81f);
                }
            });
            Fuse(counter,"Counter");

            Box(bench,"Rubber backing","Leather",P(0,.03f,0),P(6.42f,.061f,3.9f),.059f,.012f);
            Box(bench,"Cutting mat","Felt",P(0,.051f,0),P(6.386f,.029f,3.87f),.048f,.009f);
            Engrave(bench,"Printed grid","Grid",P(0,.0663f,0),g =>
            {
                for (int i=-12;i<=12;++i)
                    g.Stroke(i%4==0?.006f:.003f,P(.25f*i,0,-1.75f),P(.25f*i,0,1.75f));
                for (int j=-7;j<=7;++j)
                    g.Stroke(j%4==0?.006f:.003f,P(-3,0,.25f*j),P(3,0,.25f*j));
            });
            Engrave(bench,"Worn ruler","Ruler",P(0,.067f,0),g =>
            {
                for (int i=-60;i<=60;++i)
                {
                    float l = i%10==0?.105f:i%5==0?.074f:.035f;
                    g.Stroke(.008f,P(.05f*i,0,-1.898f),P(.05f*i,0,-1.898f+l));
                }
                for(int j=-35;j<=35;++j)
                    g.Stroke(.007f,P(3.158f,0,.05f*j),P(j%5==0?3.062f:3.119f,0,.05f*j));
            });
            for(int i=0;i<6;i++)
                Letter(bench,"Centimetres",(5+i*5).ToString(),sans,.081f,P(-2.427f+i, .069f,-1.817f),"ACC1B8",.18f);
            ShopSign(bench);
        }

        void DeskLamp(Transform bench)
        {
            var lamp = Group(bench,"Enamel desk lamp",P(4.18f,.008f,2.52f));
            BuildLampBody(lamp);
            ShadeBelow(lamp,P(0,.003f,0),.91f,.92f,0,true);
        }

        internal void BuildLampBody(Transform lamp)
        {
            var body = Group(lamp,"Steel");
            // Leave a loose bend between the tool tin and the oil bottle.
            Vector3 plug = PowerPlug(-1) - lamp.localPosition;
            Rod(body,"Lamp cord","Silk",.03f,P(.17f,.024f,.36f),P(.59f,.024f,.69f),
                P(.84f,.024f,.76f),P(1.07f,.024f,.76f),P(1.32f,.024f,.68f),
                P(1.72f,.024f,.46f),P(1.94f,.024f,.405f),P(2.16f,.024f,.42f),
                P(2.38f,.024f,.49f),P(2.65f,.024f,.74f),P(2.83f,.024f,.98f),
                P(2.99f,.024f,1.2f),P(3.11f,.033f,1.44f),P(3.26f,.105f,1.72f),
                P(3.48f,.271f,2.01f),P(3.68f,.54f,2.29f),plug-Vector3.up*.51f,plug);
            Disk(body,"Foot","Silk",P(0,.045f,0),.656f,.09f,.02f);
            Spun(body,"Enamel foot","Lamp enamel",Vector3.zero,new[]{
                0,.079f,.665f,.079f,.654f,.146f,.613f,.186f,.509f,.209f,.351f,.216f,0,.217f});
            Box(body,"Switch housing","Silk",P(-.039f,.209f,-.391f),P(.257f,.069f,.169f));

            Disk(body,"Collar","Silk",P(0,.284f,.095f),.126f,.188f,.019f);
            var neck = new Vector3[27];
            for(int i=0;i<neck.Length;i++)
            {
                float t = i/26f;
                neck[i] = P(.29f*Mathf.Sin(t*3.59f)-.765f*t*t,.31f+1.97f*Mathf.Sin(t*1.745f),.095f-.28f*t*t);
            }
            Rod(body,"Flexible stem","Iron",.076f,neck);
            for (int i=1;i<26;i++)
                Wire(body,"Segment","Steel",neck[i],.076f,.011f,20,
                    Quaternion.FromToRotation(Vector3.up,neck[i+1]-neck[i-1]).eulerAngles);
            var shade = Group(body,"Shade",P(-1.134f,1.6f,-.444f),P(25,0,-24));
            Disk(shade,"Socket","Silk",P(0,.704f,0),.194f,.375f,.047f);
            Spun(shade,"Spun aluminium","Lamp enamel",Vector3.zero,new[]{
                0,0,.712f,0,.719f,.048f,.681f,.074f,.443f,.446f,.354f,.562f,.287f,.599f,.212f,.607f,0,.608f});
            Wire(shade,"Folded edge","Tin",Vector3.zero,.71f,.024f);
            Fuse(body,"Desk lamp");
            var controller = lamp.gameObject.AddComponent<DeskLampController>();
            controller.rocker = Group(lamp,"Lamp rocker",P(-.039f,.257f,-.391f),P(0,0,11));
            Box(controller.rocker,"Worn switch","Worn ivory",Vector3.zero,P(.215f,.061f,.147f),.009f,.009f);
            Engrave(controller.rocker,"Lamp switch scuffs","Rubbed ivory",P(0,.031f,0),
                g=> {g.Stroke(.017f,P(-.087f,0,-.051f),P(.057f,0,-.05f));g.Stroke(.008f,P(-.08f,0,.01f),P(.006f,0,.047f));});
            Hit(controller.rocker,Part.LampSwitch,"Lamp switch",Vector3.zero,P(.34f,.18f,.29f),3,25);
            var lens = Group(lamp,"Lamp reflector",P(-1.134f,1.6f,-.444f),P(25,0,-24));
            controller.bulb = Disk(lens,"Reflector","Glow",P(0,-.008f,0),.691f,.025f).GetComponent<Renderer>();
        }
    }
}
