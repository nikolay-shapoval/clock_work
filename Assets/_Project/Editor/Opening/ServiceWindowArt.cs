using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        ServiceWindowController BuildHatch()
        {
            var room = Group(foyer,"Service counter");
            var wall = Group(room,"Plaster and paint");
            for(int i=-1;i<=1;i+=2)
            {
                Box(wall,"Partition","Limewash",P(9.092f*i,5.6f,5.725f),P(11.9f,12,.351f));
                Box(wall,"Side wall","Olive paint",P(10.49f*i,4.27f,-2.14f),P(.179f,12.41f,15.92f));
                Box(wall,"Frame","Oak",P(3.14f*i,5.51f,5.341f),P(.309f,4.63f,.536f));
                Box(wall,"Weatherstrip","Dark rail",P(3.023f*i,5.47f,5.388f),P(.079f,4.28f,.42f));
                Box(wall,"Architrave","Rosewood",P(3.201f*i,5.52f,5.019f),P(.463f,4.67f,.14f));
                Box(wall,"Bead","Oak",P(3.38f*i,5.52f,4.926f),P(.071f,4.69f,.058f));
                Box(wall,"Dado","Steel sash",P(7.21f*i,3.126f,5.271f),P(7.43f,.132f,.22f));
            }
            Box(wall,"Spandrel","Limewash",P(0,10.095f,5.735f),P(6.39f,5.098f,.362f));
            Box(wall,"Lintel","Rosewood",P(0,7.708f,5.219f),P(7.058f,.388f,.72f));
            Box(wall,"Sill","Oak",P(0,3.22f,5.229f),P(7.062f,.207f,1.605f),.048f,.025f);
            Box(wall,"Rebate","Dark rail",P(0,3.361f,5.361f),P(6.352f,.073f,.31f));
            // The old desk ends in a low splashback. The opening sits above it.
            Box(wall,"Shelf","Rosewood",P(5.939f,3.339f,4.022f),P(5.552f,.284f,3.207f),.063f,.027f);
            Box(wall,"Edging","Oak",P(5.939f,3.34f,2.426f),P(5.605f,.297f,.069f));
            for(int i=0;i<2;++i)
            {
                float x=4.12f+3.611f*i;
                Box(wall,"Shelf bracket","Iron",P(x,2.618f,5.203f),P(.139f,1.185f,.147f));
                Rod(wall,"Brace "+i,"Iron",.061f,P(x,2.092f,5.163f),P(x,3.197f,2.975f));
            }
            WallPower(wall);
            var clock = WallClock(wall);
            var page = Calendar(wall);
            Fuse(wall,"Shopfront");
            // Keep the hands and the red pencil mark out of the static wall mesh.
            AddWallDisplay(clock,page);
            // Do not cast an extra wall-sized shadow onto the original bench.
            foreach (var renderer in wall.GetComponentsInChildren<MeshRenderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;

            var service = room.gameObject.AddComponent<ServiceWindowController>();
            service.sound = opening.sound;
            var pivot = service.hinge = Group(room,"Left hinge",P(-2.968f,5.398f,4.888f));
            var sash = Group(pivot,"Reeded window",P(2.969f,0,0));
            Plate(sash,"Rubber seal","Dark rail",Vector3.zero,P(5.975f,4.153f,.16f),.036f);
            for(int k=-1;k<=1;k+=2)
            {
                Box(sash,"Stile","Olive paint",P(k*2.841f,0,-.155f),P(.325f,4.132f,.32f),.026f,.017f);
                Box(sash,"Crossbar","Olive paint",P(0,k*1.912f,-.155f),P(5.353f,.309f,.32f),.025f,.012f);
                Box(sash,"Glazing bar","Steel sash",P(k*2.649f,0,-.174f),P(.082f,3.517f,.118f));
                Box(sash,"Moulding","Steel sash",P(0,k*1.759f,-.187f),P(5.298f,.093f,.135f));
                var pin = P(-2.959f,k*1.243f,-.351f);
                Disk(sash,"Hinge pin","Iron",pin,.086f,.649f,.014f,24);
                Plate(sash,"Hinge plate","Iron",pin+Vector3.right*.159f,P(.31f,.447f,.023f));
                for (int j=-1;j<=1;j+=2)
                    Disk(sash,"Scratched screw","Steel",pin+P(.232f,.137f*j,-.023f),.042f,.025f,.007f,16,P(90,0,0));
            }
            Box(sash,"Meeting rail","Olive paint",P(0,.873f,-.192f),P(5.342f,.143f,.217f));
            Box(sash,"Small light","Olive paint",P(-.937f,1.31f,-.192f),P(.143f,.764f,.217f));
            // A second set of glazing beads faces the street when shut.
            var back=Group(sash,"Street side",P(0,0,.104f),P(0,180,0));
            Plate(back,"Glass","Obscure glass",Vector3.zero,P(5.41f,3.54f,.037f));
            for(int i=-1;i<=1;i+=2)
            {
                Box(back,"Bead","Steel sash",P(i*2.694f,0,-.037f),P(.097f,3.605f,.094f));
                Box(back,"Bead","Steel sash",P(0,i*1.758f,-.037f),P(5.426f,.087f,.094f));
                Plate(back,"Paintwork","Olive paint",P(2.842f*i,0,-.032f),P(.305f,4.164f,.122f));
                Plate(back,"Paintwork","Olive paint",P(0,1.914f*i,-.032f),P(5.484f,.284f,.122f));
            }
            Box(back,"Cross rail","Olive paint",P(0,.873f,-.092f),P(5.367f,.139f,.121f));
            Box(back,"Divider","Olive paint",P(.937f,1.305f,-.092f),P(.152f,.802f,.121f));
            Engrave(back,"Reeding","Ruler",P(0,0,-.021f),Reeds,P(-90,0,0));
            Plate(back,"Opening hours","Paper",P(1.612f,-.637f,-.047f),P(1.478f,.871f,.016f));
            Letter(back,"Open","OPEN",sans,.201f,P(1.612f,-.637f,-.058f),"8A2821",1.32f).transform.localEulerAngles=Vector3.zero;
            Fuse(sash,"Sash");

            var glass = service.glass = Group(sash,"Loose pane");
            Plate(glass,"Opaque pane","Obscure glass",P(0,0,-.093f),P(5.568f,3.605f,.058f));
            void Reeds(Engraver g)
            {
                for (int i=-41;i<=41;i++) g.Stroke(.012f,P(i*.063f,0,-1.7f),P(i*.063f,0,1.7f));
            }
            Engrave(glass,"Reeding","Ruler",P(0,0,-.127f),Reeds,P(-90,0,0));
            // Short strips of tape on the inside, beside the handle.
            var card = Group(glass,"Hours",P(-1.612f,-.637f,-.162f),P(0,0,-4));
            Plate(card,"Index card","Work log",Vector3.zero,P(1.478f,.871f,.018f));
            Plate(card,"Old tape","Linen",P(-.067f,.439f,-.018f),P(.608f,.131f,.012f));
            Letter(card,"Schedule","9:00 — 18:00",pen,.211f,P(0,.128f,-.021f),"283356",1.3f).transform.localEulerAngles=Vector3.zero;
            Letter(card,"Lunch","13 — 14",pen,.179f,P(.041f,-.134f,-.021f),"98372D",1.02f).transform.localEulerAngles=Vector3.zero;
            Fuse(glass,"Glazing");

            var latch=service.latch=Group(pivot,"Pull",P(5.363f,-.302f,-.318f));
            Plate(latch,"Backing","Iron",P(0,0,.097f),P(.304f,1.271f,.089f),.089f);
            for (int sign=-1;sign<=1;sign+=2)
            {
                Disk(latch,"Rose","Brass",P(0,sign*.494f,.006f),.162f,.124f,.016f,32,P(90,0,0));
                Disk(latch,"Post","Patina",P(0,sign*.494f,-.111f),.084f,.235f,.014f,24,P(90,0,0));
            }
            Disk(latch,"Grip","Brass",P(0,0,-.234f),.107f,1.187f,.045f,36);
            Disk(latch,"Worn centre","Oak",P(0,0,-.234f),.118f,.787f,.033f,32);
            service.handle = Hit(latch,Part.Handle,"Service window",P(0,0,-.12f),
                P(.633f,1.591f,.65f),2,35).feedback;
            Street(room);
            return service;
        }

        // The bench and counter prefabs share the same origin. Both cable
        // ends sit inside their plug bodies, even when viewed from the side.
        static readonly Vector3 Outlet = P(8.29f,1.43f,5.4f);
        static Vector3 PowerPlug(int side) => Outlet + P(.31f*side,0,-.386f);

        void WallPower(Transform wall)
        {
            Plate(wall,"Outlet gasket","Ebony",Outlet-P(0,0,.026f),P(1.37f,.763f,.076f),.078f);
            Plate(wall,"Bakelite outlet","Work log",Outlet-P(0,0,.12f),P(1.33f,.727f,.154f),.084f,.032f);
            var face = P(90,0,0);
            for (int side=-1;side<=1;side+=2)
            {
                var plug = PowerPlug(side);
                Disk(wall,"Socket recess","Iron",plug+P(0,0,.187f),.235f,.024f,.009f,32,face);
                Disk(wall,"Plug flange","Ebony",plug+P(0,0,.144f),.209f,.085f,.016f,32,face);
                Disk(wall,"Plug","Silk",plug+P(0,0,.047f),.166f,.154f,.024f,32,face);
                Disk(wall,"Cord sleeve","Ebony",plug+P(0,.202f*side,0),.063f,.194f,.012f,16);
                Disk(wall,"Fastener","Iron",Outlet+P(0,.221f*side,-.202f),.033f,.021f,.005f,16,face);
            }
            // Route the receiver lead around the right edge of the wooden shelf.
            var tv = PowerPlug(1);
            Rod(wall,"TV power cord","Silk",.034f,P(7.79f,4.14f,4.44f),P(8.265f,3.852f,4.827f),
                P(8.527f,3.723f,4.97f),P(8.704f,3.624f,5.035f),P(8.825f,3.488f,5.064f),
                P(8.87f,3.26f,5.066f),P(8.859f,2.923f,5.048f),P(8.71f,2.429f,5.023f),
                tv+Vector3.up*.51f,tv);
        }

        Transform WallClock(Transform t)
        {
            var clock = Group(t,"Wall clock",P(-5.016f,5.98f,5.367f),P(-90,0,0));
            Disk(clock,"Case","Rosewood",Vector3.zero,1.225f,.236f,.058f,84);
            Disk(clock,"Dial","Paper",P(0,.123f,0),1.061f,.081f,.028f,82);
            Wire(clock,"Rim","Bronze",P(0,.162f,0),1.077f,.039f,76);
            Engrave(clock,"Markers","Ink",P(0,.173f,0),g=>{
                g.Ticks(.993f,.085f,.018f,60);
                g.Ticks(.993f,.133f,.049f,12);
            });
            for(int i=1;i<=12;++i)
                Letter(clock,"Number",i.ToString(),sans,.226f,At(i*30,.726f,.169f),"2B2825",.295f);
            Disk(clock,"Axis","Ebony",P(0,.219f,0),.067f,.033f);
            return clock;
        }

        Transform Calendar(Transform t)
        {
            var page = Group(t,"Tear-off calendar",P(-7.594f,5.239f,5.411f),P(0,1,-3));
            Plate(page,"Board","Card",Vector3.zero,P(2.223f,3.187f,.075f));
            Plate(page,"Leaves","Work log",P(0,-.15f,-.077f),P(2.102f,2.691f,.104f));
            Plate(page,"Print","Outdoor glazing",P(0,.644f,-.137f),P(1.978f,1.014f,.014f));
            Disk(page,"Sun","Card",P(.418f,.772f,-.15f),.234f,.023f,.009f,32,P(90,0,0));
            Engrave(page,"Aragats","Paper",P(0,.547f,-.187f),g=>
                g.Stroke(.051f,P(-.92f,0,-.155f),P(-.687f,0,-.018f),P(-.384f,0,.326f),P(-.205f,0,.262f),
                    P(.012f,0,.354f),P(.309f,0,.084f),P(.495f,0,.12f),P(.889f,0,-.169f)),P(-90,0,0));
            Disk(page,"Nail","Iron",P(0,1.419f,-.106f),.066f,.127f,.015f,20,P(90,0,0));
            return page;
        }

        void AddWallDisplay(Transform clock, Transform page)
        {
            var wall = clock.gameObject.AddComponent<WallTimeDisplay>();
            wall.stop = opening.stop;
            wall.hour = Engrave(clock,"Hour hand","Ink",P(0,.181f,0),
                g => g.Stroke(.079f,P(0,0,-.076f),P(0,0,.54f)));
            wall.minute = Engrave(clock,"Minute hand","Ink",P(0,.192f,0),
                g => g.Stroke(.053f,P(0,0,-.109f),P(0,0,.823f)));
            wall.second = Engrave(clock,"Second hand","Lacquer",P(0,.201f,0),g =>
            {
                g.Stroke(.024f,P(0,0,-.211f),P(0,0,.906f));
                g.Arc(.042f,.023f,0,360,P(0,0,-.252f),18);
            });
            wall.heading = Letter(page,"Month","",sans,.201f,P(0,-.054f,-.143f),"8C2822",1.94f);
            wall.heading.transform.localRotation = Quaternion.identity;
            wall.heading.enableAutoSizing = true;
            wall.heading.fontSizeMin = 1.65f;
            wall.heading.fontSizeMax = 2.01f;
            var rows = wall.weeks = new TextMeshPro[6];
            for (int i = -1; i < rows.Length; i++)
            {
                bool header = i < 0;
                var text = Letter(page,header ? "Weekdays" : "Week","",sans,header ? .12f : .141f,
                    P(0,WallTimeDisplay.WeekY(i),-.143f),header ? "50463B" : "222635",1.89f);
                text.transform.localRotation = Quaternion.identity;
                text.alignment = TextAlignmentOptions.Left;
                if (header) wall.weekdays = text;
                else rows[i] = text;
            }
            wall.today = Engrave(page,"Pencilled circle","Lacquer",Vector3.zero,g =>
                g.Curve(t =>
                {
                    float angle = t * 7.12f;
                    return P(.112f*Mathf.Cos(angle),0,.085f*Mathf.Sin(angle)-.016f*Mathf.Cos(angle)+.013f*t);
                },.023f,40),P(-90,0,0));
            wall.Display(System.DateTime.Now);
        }

        void Street(Transform room)
        {
            var outside = Group(room,"Across the street");
            Box(outside,"Sky","Winter sky",P(0,6,19.5f),P(34,21,.11f));
            Box(outside,"Road","Pavement",P(0,-.21f,12.5f),P(28,.32f,17));
            for(int i=-3;i<=3;i++)
            {
                var hill = Box(outside,"Hill","Distant hills",P(i*4,2.9f+i%2,16.9f),P(5.2f,7.8f,1.06f),.149f,.077f);
                hill.localEulerAngles=P(0,9,i%2==0?32:-24);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var house = Group(outside,"Tuff house",P(i*5.874f,0,i==1?11.8f:13.12f),P(0,16*i,0));
                float high = i==1?6.24f:7.81f;
                Box(house,"Facade","Apricot tuff",P(0,high*.5f,0),P(7.812f,high,1.45f));
                for(int j=0;j<13;j++)
                    Box(house,"Stone","Pavement",P(0,high-.6f*j,-.744f),P(7.82f,.037f,.041f));
                Box(house,"Cornice","Dark rail",P(0,high+.11f,0),P(8.154f,.342f,2.035f));
                for (int j=-1;j<=1;j++)
                {
                    var p=P(2.46f*j,high-1.947f,-.832f);
                    Plate(house,"Surround","Work log",p,P(1.49f,2.299f,.153f));
                    Plate(house,"Pane","Outdoor glazing",p+P(0,0,-.081f),P(1.23f,2.013f,.04f));
                    Box(house,"Wood","Linen",p+P(0,0,-.128f),P(.079f,2.036f,.077f));
                    Box(house,"Transom","Linen",p+P(0,.314f,-.128f),P(1.261f,.083f,.073f));
                    Box(house,"Balcony","Olive paint",p+P(0,-1.289f,-.263f),P(1.97f,.128f,.703f));
                    for (int m=-4;m<=4;++m)
                        Box(house,"Bar","Iron",p+P(m*.203f,-.806f,-.605f),P(.034f,.94f,.038f));
                    Box(house,"Rail","Iron",p+P(0,-.304f,-.605f),P(1.924f,.068f,.061f));
                }
            }
            for(int i=0;i<3;i++)
                Rod(outside,"Telephone cable "+i,"Ink",.015f,P(-8,8.5f+i*.21f,10),P(-4,7.52f+i*.24f,10),
                    P(1,7.01f+i*.285f,10),P(5,7.23f+i*.27f,10),P(8,7.845f+i*.249f,10));
            Fuse(outside,"Street");
            foreach (var r in outside.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
