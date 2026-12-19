using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void BenchProps(Transform bench)
        {
            CoffeeCup(bench);
            Radio(bench);
            var caddy = Group(bench,"Small parts",P(-2.87f,.015f,2.573f),P(0,8,0));
            var frame = Group(caddy,"Sundries");
            Box(frame,"Drawer","Panel",P(0,.082f,0),P(1.805f,.16f,1.041f),.057f,.023f);
            Box(frame,"Lining","Leather",P(0,.166f,0),P(1.731f,.021f,.968f),.05f,.007f);
            for (int k=-1;k<=1;k+=2)
            {
                Box(frame,"Front","Tin",P(0,.237f,.497f*k),P(1.796f,.248f,.061f),.014f,.008f);
                Box(frame,"Cheek","Tin",P(.879f*k,.237f,0),P(.061f,.248f,.976f),.014f,.008f);
                Box(frame,"Cell","Tin",P(.307f*k,.237f,0),P(.051f,.2f,.961f),.014f,.008f);
            }
            var rng = new System.Random(6109);
            for (int k=0;k<19;++k)
            {
                float x = (float)rng.NextDouble()-.5f;
                float z = (float)rng.NextDouble()-.5f;
                var scrap = Group(frame,"Spring pin",P(.577f+x*.312f,.198f+(k%3)*.014f,z*.689f),
                    P(rng.Next(0,8),rng.Next(1,360),90));
                Disk(scrap,"Thread","Steel",Vector3.zero,.016f,.168f,.004f,10);
                Disk(scrap,"Head","Blued",P(0,.077f,0),.035f,.037f,.003f,12);
            }
            for (int k = 0; k < 7; ++k)
            {
                Wire(frame,"Escapement",k%2 == 0?"Bronze":"Brass",P(-.601f,.205f+k*.019f,.161f*Mathf.Cos(k)),
                    .137f+k%3*.023f,.015f,28,P(k*1.7f,k*40,0));
            }
            for (int k=0; k<3; ++k)
                Gear(frame,"Pinion",P(.042f*Mathf.Sin(k),.204f+k*.041f,.2f*(k-1)),.155f,18,4);
            Fuse(frame,"Findings");
            ShadeBelow(caddy,P(0,-.01f,0),1.256f,.798f,0,true);
        }

        void CoffeeCup(Transform bench)
        {
            var service = Group(bench,"Morning coffee",P(-4.89f,.008f,2.241f),P(0,-17,0));
            BuildCoffeeService(service);
            ShadeBelow(service,P(0,0,0),.97f,.97f);
            Engrave(bench,"Cup stain","Scuff",P(-4.209f,.004f,1.58f),g =>
            {
                g.Arc(.304f,.019f,9,119);
                g.Arc(.296f,.013f,143,324);
                g.Arc(.334f,.011f,180,302);
                g.Arc(.029f,.024f,0,360,P(.41f,0,.18f),12);
            });
        }

        internal void BuildCoffeeService(Transform service)
        {
            var saucer = Group(service,"Saucer");
            Spun(saucer,"Saucer","Porcelain",Vector3.zero,new[]{
                0,0,.446f,0,.643f,.039f,.804f,.128f,.806f,.161f,.768f,.176f,.589f,.094f,.461f,.071f,0,.071f});
            Wire(saucer,"Blue line","Ballpoint",P(0,.155f,0),.737f,.015f);
            Draw(saucer,"Old spills",Shape("Saucer spills",() => CoffeeStains(false,true)),"Sepia");
            Draw(saucer,"Dried coffee",Shape("Saucer stains",() => CoffeeStains(true,true)),"Coffee");
            Fuse(saucer,"Coffee saucer");
            var cup = Group(service,"Demitasse");
            Spun(cup,"Coffee cup","Porcelain",P(0,.071f,0),new[]{
                0,0,.269f,0,.286f,.026f,.286f,.077f,.339f,.128f,.394f,.264f,.439f,.642f,
                .448f,.682f,.444f,.7f,.403f,.7f,.396f,.633f,.344f,.281f,.279f,.143f,0,.082f});
            // End both feet inside the porcelain wall. A closed torus would
            // leave its inner arc visible as the coffee level goes down.
            var handle = new Vector3[33];
            for (int i=0;i<handle.Length;i++)
            {
                float a = Mathf.PI*i/(handle.Length-1);
                float height = .5f-.5f*Mathf.Cos(a);
                handle[i] = P(-Mathf.Lerp(.349f,.404f,height)-.242f*Mathf.Sin(a),
                    Mathf.Lerp(.292f,.594f,height),0);
            }
            Rod(cup,"Porcelain handle","Porcelain",.044f,handle);
            Wire(cup,"Lip","Ballpoint",P(0,.771f,0),.431f,.013f);
            Wire(cup,"Band","Ballpoint",P(0,.644f,0),.43f,.015f);
            Wire(cup,"Band","Ballpoint",P(0,.608f,0),.426f,.006f);
            Draw(cup,"Old spills",Shape("Cup spills",() => CoffeeStains(false)),"Sepia");
            Draw(cup,"Dried coffee",Shape("Cup stains",() => CoffeeStains(true)),"Coffee");
            Fuse(cup,"Coffee cup");
            var liquid = Group(cup,"Liquid",P(0,.656f,0));
            Disk(liquid,"Coffee","Coffee",Vector3.zero,.399f,.02f);
            Wire(liquid,"Crema","Sepia",P(0,.009f,0),.381f,.009f);
            for (int i=0;i<27;i++)
            {
                var point = At(i*5.7f,.352f+.018f*Mathf.Sin(3.2f*i),.012f);
                Wire(liquid,"Bubbles","Sepia",point,.005f+.005f*(i%3),.0026f,10);
            }
            Fuse(liquid,"Coffee liquid");
            var coffee = service.gameObject.AddComponent<CoffeeController>();
            coffee.cup = cup;
            coffee.liquid = liquid;
            Hit(cup,Part.Coffee,"Coffee cup",P(0,.42f,0),P(1.33f,.85f,.96f),2,32);
        }

        void Radio(Transform bench)
        {
            var unit=Group(bench,"Transistor radio",P(3.26f,.015f,4.27f),P(0,-9,0));
            BuildTransistor(unit);
            ShadeBelow(bench,P(3.26f,.009f,3.966f),1.795f,.79f,-9,true);
        }

        void BuildTransistor(Transform unit)
        {
            // The lamp hangs in front of the far half of the set. Keep both
            // controls on the near half, accessible from either seated view.
            Box(unit,"Bakelite","Lacquer",P(0,.664f,0),P(2.68f,1.308f,.818f),.092f,.061f);
            Box(unit,"Face","Card",P(0,.678f,-.409f),P(2.467f,1.089f,.07f),.034f,.009f);
            for(int j=0;j<14;j++)
                Box(unit,"Speaker","Silk",P(.611f,.257f+.064f*j,-.446f),P(.997f,.033f,.014f),.007f,.004f);
            for(int i=0;i<24;i++)
                Box(unit,"Scale","Paper",P(-1.06f+.041f*i,.89f,-.483f),P(.008f,i%4==0?.146f:.068f,.007f),.001f,.001f);
            Fuse(unit,"Transistor");

            var radio = unit.gameObject.AddComponent<RadioController>();
            radio.stations = new[] {
                new RadioStation {name="Lav Radio",streamUrl="https://eu.stream4cast.com/proxy/lavradio/stream"},
                new RadioStation {name="Public Radio of Armenia",streamUrl="https://eu1.stream4cast.com/proxy/publicra/stream"},
                new RadioStation {name="Radio Marshall",streamUrl="https://eu.stream4cast.com/proxy/marshallfm/stream"}
            };
            radio.speaker = unit.gameObject.AddComponent<AudioSource>();
            radio.speaker.playOnAwake = false;
            radio.speaker.spatialBlend = .89f;
            radio.speaker.minDistance = 13;
            radio.speaker.maxDistance = 26;
            radio.speaker.rolloffMode = AudioRolloffMode.Linear;
            radio.speaker.dopplerLevel = 0;
            radio.scale = Box(unit,"Tuner","Silk",P(-.59f,.868f,-.46f),P(1.084f,.388f,.039f)).GetComponent<Renderer>();
            radio.needle = Box(unit,"Needle","Lacquer",P(-1.04f,.864f,-.494f),P(.036f,.312f,.008f));
            radio.lamp = Disk(unit,"Pilot","Amber",P(-.018f,.422f,-.457f),.051f,.061f,.005f,20,P(90,0,0)).GetComponent<Renderer>();

            Transform Knob(Transform mount,int index)
            {
                var grip = Group(mount,"Grip");
                BuildWornDial(grip,true,index);
                return grip;
            }
            radio.volumeKnob = Knob(Group(unit,"Volume",P(-.881f,.418f,-.538f)),0);
            var tuner = Group(unit,"Station",P(-.309f,.418f,-.538f));
            radio.tuningKnob = Knob(tuner,1);
            Hit(unit,Part.Radio,"Switch on the radio",P(0,.678f,-.32f),P(2.68f,1.3f,.685f),
                0,18,radio.volumeKnob,radio.volumeKnob);
            Hit(tuner,Part.RadioTuner,"Change station",P(-.012f,.211f,.06f),P(.558f,.986f,.403f),
                0,18,radio.tuningKnob,radio.tuningKnob);
        }
    }
}
