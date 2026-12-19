using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void FinishCase(Transform shell)
        {
            var edge = Group(shell,"Reeded edge");
            for (int i=0; i<156; ++i)
            {
                float a = i * 360f/156;
                Box(edge,"Reed","Brass",At(a,1.017f,.184f),P(.016f,.093f,.013f),.004f,.003f,P(0,a,0));
            }
            for (int i=0; i<4; ++i)
                Wire(edge,"Hairline","Bronze",P(0,.118f+i*.044f,0),1.012f,.0055f,128);
            Transform crown = Group(edge,"Onion crown",P(0,.195f,1.169f),P(90,0,0));
            Spun(crown,"Crown blank","Brass",Vector3.zero,new[]
            {
                0,-.1f,.084f,-.1f,.108f,-.082f,.134f,-.047f,.145f,0f,.135f,.045f,
                .108f,.079f,.082f,.094f,0,.094f
            });
            for (int i=0; i<28; ++i)
            {
                float a = 360f*i/28;
                Box(crown,"Flute","Gold",At(a,.137f,.002f),P(.011f,.108f,.022f),.005f,.004f,P(0,a,0));
            }
            for (int i=0; i<3; ++i)
                Disk(edge,"Hinge knuckle","Brass",P(-.988f,.398f,.155f*(i-1)),.068f,.124f,.008f,24,P(90,0,0));
            for (int i=-1; i<=1; i+=2)
            {
                Disk(edge,"Hinge button","Blued",P(-.988f,.398f,.252f*i),.043f,.032f,.008f,24,P(90,0,0));
                Disk(edge,"Bow pivot","Brass",P(.145f*i,.19f,1.193f),.052f,.077f,.009f,28,P(0,0,90));
            }
            Fuse(edge,"Case");
        }

        void FinishDial(Transform cover)
        {
            Engrave(cover,"Chapter ring","Bronze",P(0,.0631f,0),g =>
            {
                g.Arc(.838f,.004f);
                g.Arc(.751f,.003f);
                g.Arc(.521f,.004f);
                g.Arc(.508f,.0024f);
                g.Arc(.154f,.003f,0,360,P(0,0,-.321f),64);
                g.Ticks(.147f,.017f,.0037f,60,5,P(0,0,-.321f));
                for (int i=0; i<12; ++i)
                    g.Arc(.016f,.005f,0,360,At(i*30,.795f),14);
            });
            Engrave(cover,"Craquelure","Sepia",P(0,.0634f,0),g =>
            {
                g.Stroke(.0036f,P(-.716f,0,-.482f),P(-.687f,0,-.451f),P(-.664f,0,-.452f),
                    P(-.615f,0,-.399f),P(-.569f,0,-.392f),P(-.515f,0,-.339f));
                g.Stroke(.0024f,P(-.615f,0,-.399f),P(-.605f,0,-.365f),P(-.559f,0,-.312f));
                g.Stroke(.003f,P(.737f,0,.437f),P(.702f,0,.424f),P(.624f,0,.418f),P(.593f,0,.373f));
                g.Stroke(.0026f,P(.624f,0,.418f),P(.572f,0,.457f),P(.544f,0,.446f));
            });
            var detail = Group(cover,"Dial furniture");
            Ring(detail,"Dished seconds","Bone",P(0,.063f,-.321f),.036f,.113f,.001f,.0002f,48);
            Disk(detail,"Seconds pin","Gold",P(0,.085f,-.321f),.02f,.015f,.0035f,24);
            Wire(detail,"Flange","Bronze",P(0,.11f,0),.909f,.006f,144);
            Wire(detail,"Convex rim","Brass",P(0,.103f,0),.947f,.014f,128);
            Wire(detail,"Inner bevel","Gold",P(0,.092f,0),.859f,.009f,128);
            Disk(detail,"Blued pivot","Blued",P(0,.143f,0),.029f,.01f,.005f,24);
            for (int i=0; i<12; ++i)
                Disk(detail,"Hour stud","Brass",At(i*30,.796f,.066f),.013f,.006f,.002f,12);
            for (int i=0; i<100; ++i)
                Disk(detail,"Milled bead","Gold",At(i*3.6f,.886f,.114f),.009f,.009f,.003f,8);
            Fuse(detail,"Dial furniture");
            Engrave(cover,"Bezel chasing","Bronze",P(0,.114f,0),g =>
                g.Rosette(.929f,.0105f,69,2,.0035f));
            foreach (Transform hand in new [] { watch.hands.hour, watch.hands.minute })
            {
                float length = hand==watch.hands.minute ? .766f:.488f;
                float radius = hand==watch.hands.minute ? .016f:.023f;
                Wire(hand,"Gold eye","Gold",P(0,.008f,.724f*length),radius+.002f,.0045f,24);
                Disk(hand,"Aperture","Enamel",P(0,.009f,.724f*length),radius-.002f,.003f,.001f,24);
                Box(hand,"Gilding","Steel",P(0,.009f,.337f*length),P(.003f,.002f,length*.507f),.001f,.0005f);
            }
            Letter(cover,"Manufacture","SUISSE",sans,.044f,P(0,.067f,-.533f),"603F2A");
        }

        void ChaseLid(Transform lid)
        {
            Engrave(lid,"Turned ground","Patina",P(0,.0114f,0),g =>
            {
                for (int i = 0; i < 40; ++i) g.Arc(.564f+i*.006f,.002f);
                g.Rosette(.66f,.081f,24,6,.0019f);
            });
            Engrave(lid,"Rose engine","Gold",P(0,.0124f,0),g =>
            {
                g.Rosette(.652f,.088f,24,7,.0035f);
                g.Arc(.748f,.006f);
                g.Arc(.556f,.006f);
                g.Arc(.528f,.004f);
                g.Arc(.814f,.003f);
                g.Ticks(.809f,.023f,.006f,144,6);
            });
            Engrave(lid,"Cartouche","Bronze",P(0,.013f,0),g =>
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    float angle = i<0?180:0;
                    g.Arc(.476f,.004f,angle-53,angle+53);
                    g.Arc(.465f,.002f,angle-48,angle+48);
                    for (int j = -2; j <= 2; ++j)
                    {
                        Vector3 origin = P(0,0,.272f*i);
                        float a = angle + j*32;
                        g.Curve(t => origin + At(a+Mathf.Sin(t*Mathf.PI*2)*14,
                            (.064f+.044f*Mathf.Cos(j*.65f))*(1-Mathf.Cos(t*Mathf.PI*2))*.74f),.0045f,30);
                    }
                }
            });
            // The inner plate carries the maker's seal.
            var guard = Group(lid,"Inner dust shield",P(0,.014f,0));
            watch.lid.dustShield = guard.gameObject;
            Disk(guard,"Satin shield","Brass",Vector3.zero,.532f,.004f,.001f,96);
            Engrave(guard,"Lid seal","Bronze",P(0,.0031f,0),g =>
            {
                g.Rosette(.306f,.187f,9,7,.0031f);
                g.Arc(.115f,.006f);
                g.Arc(.101f,.003f);
                g.Arc(.505f,.004f);
            });
            Letter(guard,"Monogram","B",roman,.2f,P(0,.005f,0),"603616");
            Letter(guard,"Maker's number","N°  4819",roman,.068f,P(0,.005f,-.527f),"633C20");
        }

        void MovementPlate(Transform works)
        {
            Engrave(works,"Perlage","Patina",P(0,.147f,0),g =>
            {
                for (int i=-6;i<=6;++i)
                    for (int j=-6;j<=6;++j)
                    {
                        var c = P(i*.109f+j%2*.05f,0,j*.109f);
                        if (c.magnitude > .773f) continue;
                        g.Arc(.069f,.003f,82,337,c,20);
                        g.Arc(.057f,.002f,82,337,c,20);
                    }
            });
            Engrave(works,"Plate number ring","Gold",P(0,.154f,0),g =>
            {
                g.Arc(.805f,.004f);
                g.Ticks(.833f,.016f,.0034f,160,8);
            });

            var fixedParts = Group(works,"Jewelled plate");
            void Stud(Vector3 point, float r, bool ruby)
            {
                Disk(fixedParts,"Bush","Gold",point,r*1.56f,.033f,.008f,24);
                Disk(fixedParts,"Eye","Iron",point+P(0,.017f,0),r*1.11f,.021f,.004f,24);
                Disk(fixedParts,"Pivot",ruby?"Ruby":"Steel",point+P(0,.031f,0),r,.015f,.005f,24);
                if (ruby) Disk(fixedParts,"Pin","Gold",point+P(0,.041f,0),r*.33f,.009f,.003f,12);
                else Box(fixedParts,"Cut","Ink",point+P(0,.039f,0),P(r*1.87f,.003f,r*.245f),
                    .002f,.001f,P(0,point.z*179f,0));
            }
            var ratchet = Gear(works,"Ratchet wheel",P(.071f,.195f,.355f),.124f,18,4,false,"Steel");
            gears.Add(new GearController { wheel=ratchet, windingRatio=-.783f, degreesPerBeat=.76f });
            Stud(P(.071f,.202f,.355f),.027f,true);
            // Contoured stepped cocks at the perimeter leave the working train exposed.
            for (int i = 0; i < 3; ++i)
            {
                float a = new[] { 4f,143f,281f }[i];
                var point = At(a,.695f,.184f);
                var cock = Group(fixedParts,"Cock",point,P(0,a,0));
                Box(cock,"Foot","Brass",P(0,-.003f,-.039f),P(.31f,.051f,.258f),.108f,.011f);
                Box(cock,"Shoulder","Gold",P(0,.023f,-.015f),P(.299f,.015f,.175f),.086f,.005f);
                Stud(point+P(0,.038f,0),.041f,false);
            }
            Stud(P(-.683f,.185f,.049f),.04f,true);
            Stud(P(.632f,.181f,.407f),.031f,false);
            Stud(P(.54f,.183f,-.505f),.029f,true);
            Stud(P(.178f,.184f,-.683f),.03f,false);
            Stud(P(-.225f,.183f,-.113f),.029f,true);
            Stud(P(-.408f,.182f,-.122f),.028f,false);
            Stud(P(.745f,.184f,-.084f),.03f,false);
            Stud(P(-.014f,.189f,-.504f),.026f,true);
            var anchor = Group(fixedParts,"Pallet fork",P(-.017f,.217f,-.494f),P(0,-21,0));
            Box(anchor,"Fork","Steel",Vector3.zero,P(.245f,.026f,.042f),.018f,.004f);
            Box(anchor,"Pallet","Ruby",P(.104f,.024f,.042f),P(.029f,.026f,.085f),.008f,.003f);
            Rod(fixedParts,"Ratchet spring","Blued",.012f,P(.251f,.189f,.683f),P(.377f,.184f,.604f),
                P(.51f,.19f,.543f),P(.655f,.191f,.438f));
            Rod(fixedParts,"Regulator swan neck","Steel",.019f,P(-.397f,.225f,-.128f),
                P(-.457f,.221f,-.153f),P(-.579f,.225f,-.165f),P(-.629f,.233f,-.204f),
                P(-.656f,.237f,-.251f),P(-.639f,.238f,-.315f),P(-.573f,.238f,-.339f));
            Wire(fixedParts,"Regulator collet","Brass",P(-.623f,.261f,-.264f),.079f,.014f,40);
            Fuse(fixedParts,"Jewelled plate");
            Letter(works,"Jewel count","17 RUBIS",sans,.047f,P(.421f,.163f,.522f),"F7DAA7",.23f,39);
            Letter(works,"Patent","BREVET",sans,.047f,P(.238f,.162f,-.595f),"FFE5AC",.23f,-21);
            Letter(works,"Serial","4819",roman,.054f,P(.722f,.157f,.174f),"FAD190",.2f,76);
        }

        void FinishMechanism(Transform barrel, Transform broken, Transform balance)
        {
            Engrave(barrel,"Sun wheel","Bronze",P(0,.028f,0),g =>
            {
                g.Arc(.172f,.004f);
                g.Arc(.134f,.005f);
                g.Rosette(.196f,.019f,21,3,.0028f);
                g.Ticks(.161f,.015f,.003f,60,5);
            });
            Ring(barrel,"Key collet","Blued",P(0,.038f,0),.066f,.094f,.021f,.005f,40);
            Wire(barrel,"Winding bush","Gold",P(0,.046f,0),.092f,.009f,48);
            Engrave(broken,"Split brass","Ink",P(0,.0225f,0),g =>
            {
                g.Stroke(.011f,At(47,.21f),At(49,.197f),At(47,.188f),At(52,.172f));
                g.Stroke(.008f,At(111,.211f),At(113,.19f),At(107,.176f));
                g.Stroke(.006f,At(213,.213f),At(208,.192f),At(209,.181f));
            });
            var weights = Group(balance,"Compensation weights");
            for(int i=0; i<14; ++i)
            {
                Disk(weights,"Weight","Bronze",At(i*360f/14,.246f,.025f),.015f,.017f,.003f,16);
                Disk(weights,"Gold cap","Gold",At(i*360f/14,.246f,.036f),.01f,.009f,.003f,12);
            }
            Fuse(weights,"Balance weights");
        }
    }
}
