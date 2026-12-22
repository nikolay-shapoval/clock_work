using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        static readonly Vector3 WheelAxis = P(.413f,.202f,.126f);
        static readonly Vector3 BridgeAxis = P(.413f,.278f,.126f);
        static readonly Vector3 BridgeVector = P(.171f,0,-.344f);

        void MakeWatch()
        {
            timepiece = Group(null, "Pocket Watch", P(0,.071f,0));
            watch = timepiece.gameObject.AddComponent<PocketWatchController>();
            watch.inspection = timepiece.gameObject.AddComponent<InspectableObject>();
            watch.lid = timepiece.gameObject.AddComponent<WatchCoverController>();
            Transform shell = Group(timepiece,"Turned case");
            Disk(shell,"Case back","Bronze",P(0,.06f,0),.989f,.11f,.03f,128);
            Ring(shell,"Case band","Brass",P(0,.19f,0),.899f,1.018f,.235f,.047f,144);
            Wire(shell,"Lower moulding","Gold",P(0,.085f,0),.988f,.028f,112);
            Wire(shell,"Rolled lip","Gold",P(0,.306f,0),.961f,.028f,144);
            Ring(shell,"Case lining","Iron",P(0,.202f,0),.869f,.909f,.135f,.006f,128);
            Disk(shell,"Movement plate","Bronze",P(0,.121f,0),.897f,.05f,.009f,128);
            Wire(shell,"Movement seat","Brass",P(0,.157f,0),.843f,.014f,112);
            Disk(shell,"Crown stem","Bronze",P(0,.19f,1.07f),.062f,.26f,.012f,40,P(90,0,0));
            FinishCase(shell);
            Wire(shell,"Bow","Brass",P(0,.19f,1.382f),.226f,.033f,64);
            Hit(timepiece, Part.Watch, "Examine the watch", P(0,.2f,0),P(1.85f,.41f,1.85f),-4,38,null,shell);
            ShadeBelow(timepiece,P(0,-.0031f,0),1.22f,1.22f,0,true);
            MakeLid(shell);
            MakeMovement();
            MakeBridge();
            watch.wheels = gears.ToArray();
            watch.alignmentMarks = marks.ToArray();
        }

        void MakeLid(Transform shell)
        {
            var lid = watch.lid;
            Vector3 pivot = P(-.978f,.398f,0);
            Disk(shell,"Hinge pin","Gold",pivot,.062f,.49f,.012f,32,P(90,0,0));
            lid.hinge = Group(timepiece,"Hinge",pivot);
            var cover = Group(lid.hinge,"Dial cover",P(.978f,0,0));
            Disk(cover,"Carriage","Brass",Vector3.zero,.987f,.079f,.024f,128);
            Ring(cover,"Bezel","Gold",P(0,.058f,0),.859f,.969f,.11f,.031f,144);
            Disk(cover,"Porcelain dial","Enamel",P(0,.049f,0),.86f,.02f,.004f,144);
            Wire(cover,"Inner rail","Bronze",P(0,.06f,0),.765f,.006f,112);
            Wire(cover,"Outer rail","Bronze",P(0,.06f,0),.825f,.006f,112);
            string[] hours = { "XII","I","II","III","IIII","V","VI","VII","VIII","IX","X","XI" };
            for (int i = 0; i < 60; ++i)
            {
                bool major = i % 5 == 0;
                Box(cover, "Minute " + i,"Ink",At(i*6,.795f,.061f),
                    P(major ? .014f : .006f,.002f,major ? .065f : .038f),.001f,.0001f,P(0,i*6,0));
                if (major)
                    Letter(cover,"Hour " + i/5,hours[i/5],roman,.204f,At(i*6,.65f,.064f),"201813",.38f,i*6);
            }
            Letter(cover,"Watchmaker","B E L L E R I V E",roman,.088f,P(0,.063f,.303f),"432519");
            Letter(cover,"Town","GENÈVE",sans,.054f,P(0,.063f,.217f),"634427");
            Transform hoursPivot = Group(cover, "Hours", P(0,.085f,0));
            Transform minutesPivot = Group(cover, "Minutes", P(0,.104f,0));
            Transform secondsPivot = Group(cover, "Small seconds", P(0,.078f,-.321f));
            Wire(cover,"Seconds ring","Bronze",P(0,.064f,-.321f),.161f,.005f,48);
            Draw(hoursPivot,"Fleur",Shape("Short hand",()=>WatchMeshes.Hand(.488f,.065f)),"Blued");
            Draw(minutesPivot,"Lance",Shape("Long hand",()=>WatchMeshes.Hand(.766f,.046f)),"Blued");
            Box(secondsPivot,"Needle","Ruby",P(0,0,.05f), P(.012f,.009f,.19f),.003f,.002f);
            Disk(cover,"Pinion","Gold",P(0,.121f,0),.052f,.041f,.009f,32);
            watch.hands = new WatchHandController { hour=hoursPivot, minute=minutesPivot, seconds=secondsPivot };
            watch.hands.Set(0);
            FinishDial(cover);
            innerCover = Group(cover,"Inner lid",P(0,-.04f,0),P(0,0,180));
            Disk(innerCover,"Guilloche ground","Brass", P(0,.005f,0),.88f,.012f,.004f,120);
            Wire(innerCover,"Inlaid circle","Gold",P(0,.012f,0),.854f,.02f,112);
            Wire(innerCover,"Engraved circle","Bronze",P(0,.012f,0),.762f,.009f,112);
            Glaze(cover,"Crystal","Crystal",P(0,.148f,0),.866f);
            Hit(cover,Part.Cover,"Close cover",Vector3.zero,P(1.83f,.137f,1.83f),1,44);
            ChaseLid(innerCover);
            lid.latch = Group(timepiece,"Catch",P(.994f,.304f,0));
            Box(lid.latch,"Thumb tab","Bronze",P(.023f,.045f,0),P(.158f,.13f,.298f),.048f,.023f);
            Box(lid.latch,"Catch lip","Gold",P(-.016f,.136f,0),P(.159f,.06f,.282f),.038f,.014f);
            Disk(lid.latch,"Cabochon","Ruby",P(-.005f,.176f,0),.05f,.043f,.018f,32);
            Hit(lid.latch,Part.Latch,"Latch",P(.026f,.119f,0),P(.339f,.233f,.482f),6,28);
        }

        Transform Gear(Transform parent, string name, Vector3 point, float radius, int count, int spokes,
            bool broken = false, string material = "Brass")
        {
            var root = Group(parent,name,point);
            var shape = Shape($"Wheel {count} {spokes} {broken}", () => WatchMeshes.Gear(count,spokes,broken));
            var rim = Draw(root, broken ? "Cracked rim" : "Toothed rim",shape,material);
            rim.localScale = Vector3.one * radius;
            Wire(root,"Hub edge","Gold",Vector3.up * (.122f * radius),radius * .19f,radius*.021f,32);
            return root;
        }

        void Shaft(Transform root, Vector3 axis, float radius, string material = "Steel")
        {
            Disk(root,"Shaft","Steel",axis,radius,.13f,.005f,24);
            Disk(root,"Pivot jewel",material,axis + Vector3.up * .064f,radius*.586f,.019f,.005f,20);

        }

        void MakeMovement()
        {
            Transform works = Group(timepiece,"Movement");
            ShadeBelow(works,P(-.359f,.15f,.341f),.373f,.373f,0,true);
            ShadeBelow(works,P(.01f,.151f,-.042f),.25f,.25f,0,true);
            ShadeBelow(works,P(-.304f,.153f,-.462f),.315f,.315f);
            Vector3 barrelAxis = P(-.359f,.198f,.341f);
            var barrel = Gear(works,"Mainspring barrel",barrelAxis,.323f,44,7,false,"Gold");
            Disk(barrel,"Barrel lid","Brass",P(0,.006f,0),.267f,.04f,.006f,64);
            Wire(barrel,"Barrel seam","Bronze",P(0,.027f,0),.23f,.009f);
            Hit(barrel,Part.Barrel,"Mainspring barrel",Vector3.zero,P(.55f,.1f,.55f),2,25);
            gears.Add(new GearController { wheel=barrel, windingRatio=.29f, degreesPerBeat=-.31f });
            watch.windingSquare = Group(works,"Square arbor",barrelAxis + P(0,.064f,0));
            Box(watch.windingSquare,"Arbor","Blued",Vector3.zero,P(.1f,.093f,.1f),.012f,.007f);
            Hit(watch.windingSquare,Part.Arbor,"Winding arbor",P(0,.057f,0),P(.29f,.139f,.29f),4,32);
            watch.barrelIndex = Wire(watch.windingSquare,"Key index","Yellow index",P(0,.014f,0),.113f,.008f,32).gameObject;
            watch.barrelIndex.SetActive(false);

            Vector3 centreAxis = P(.01f,.205f,-.042f);
            var central = Gear(works,"Centre wheel",centreAxis,.221f,30,5,false,"Gold");
            Hit(central,Part.Centre,"Centre wheel",Vector3.zero,P(.37f,.12f,.37f),2,23);
            gears.Add(new GearController { wheel=central, windingRatio=-.4253f, degreesPerBeat=.455f, rest=6 });
            Shaft(works,centreAxis,.029f);
            Vector3 escapeAxis = P(.227f,.189f,-.348f);
            var escape = Gear(works,"Escape wheel",escapeAxis,.164f,22,5,false,"Copper");
            Hit(escape,Part.Transfer,"Escape wheel",Vector3.zero,P(.298f,.092f,.298f),2,22);
            gears.Add(new GearController { wheel=escape, windingRatio=.58f, degreesPerBeat=-4.09f });
            Shaft(works,escapeAxis,.023f);

            Seat(works,Part.SpareGear,Part.Spindle,WheelAxis,.31f,.255f,15);
            Disk(works,"Wheel recess","Iron",P(WheelAxis.x,.155f,WheelAxis.z),.242f,.012f,.004f,64);
            Disk(works,"Wheel pin","Steel",WheelAxis,.023f,.135f,.004f,24);
            Transform pin = Group(works,"Spindle",WheelAxis);
            Hit(pin,Part.Spindle,"Wheel shaft",Vector3.zero,P(.41f,.1f,.41f),1,28);
            var notch = Box(works,"Shaft datum","Guide",WheelAxis+P(0,.047f,.275f),
                P(.019f,.019f,.078f),.006f,.003f).gameObject;
            marks.Add(notch);
            notch.SetActive(false);
            var broken = Gear(works,"Damaged wheel",WheelAxis,.235f,32,5,true);
            var damaged = Hit(broken,Part.DamagedGear,"Damaged wheel",Vector3.zero,P(.433f,.104f,.433f),2,24);
            Movable(damaged,Group(works,"Damaged seat",WheelAxis),.69f);
            MakeBalance(works);
            MovementPlate(works);
            FinishMechanism(barrel,broken,watch.balance);
        }

        void MakeBalance(Transform works)
        {
            Vector3 axis = P(-.304f,.204f,-.462f);
            var balance = Group(works,"Balance wheel",axis);
            watch.balance = balance;
            Ring(balance,"Balance rim","Gold",Vector3.zero,.221f,.265f,.052f,.009f,80);
            for (int i = 0; i < 3; ++i)
                Box(balance,"Arm " + i,"Brass",At(120*i,.113f,0),P(.036f,.029f,.228f),.01f,.004f,P(0,120*i,0));
            Hit(balance,Part.Balance,"Balance",Vector3.zero,P(.451f,.14f,.451f),2,24);
            Shaft(works,axis,.045f,"Ruby");
            watch.coil = Draw(works,"Hairspring",Shape("Hairspring",
                () => WatchMeshes.Spring(.039f,.186f,4.75f,0,.0062f)),"Blued",axis + Vector3.up*.034f);
            watch.regulator = Group(works,"Regulator stud",P(-.623f,.259f,-.264f));
            Disk(watch.regulator,"Stud","Steel",Vector3.zero,.068f,.086f,.008f,36);
            Box(watch.regulator,"Slot","Blued",P(0,.044f,0),P(.113f,.007f,.018f),.006f,.001f);
            Hit(watch.regulator,Part.Adjuster,"Regulator screw",P(0,.045f,0),P(.246f,.135f,.238f),4,31);
            watch.adjusterIndex = Wire(watch.regulator,"Regulator index","Yellow index",P(0,.04f,0),.096f,.009f,32).gameObject;
            watch.adjusterIndex.SetActive(false);
        }

        void MakeBridge()
        {
            seats = Group(timepiece,"Bridge mounts");
            Transform bridge = Group(timepiece, "Retaining bridge",BridgeAxis);
            var beam = Group(bridge,"Polished bridge");
            Box(beam,"Bearing bar","Steel",Vector3.zero,P(.108f,.066f,.779f),.05f,.012f,P(0,-26.43f,0));
            Disk(beam,"Jewel bearing","Gold",Vector3.zero,.092f,.097f,.012f,48);
            Wire(beam,"Bearing rim","Bronze",P(0,.046f,0),.068f,.006f,40);
            Box(beam,"Polished inlay","Blued",P(0,.033f,0),P(.039f,.006f,.644f),.012f,.002f,P(0,-26.43f,0));
            Disk(beam,"End stone","Ruby",P(0,.053f,0),.042f,.023f,.01f,32);
            var screws = new ScrewController[2];
            const float eyeRadius = .107f;
            watch.bridgePosts = new GameObject[2];
            watch.holes = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                var v = BridgeVector * (i == 0 ? -1 : 1);
                var hole = i == 0 ? Part.LeftHole : Part.RightHole;
                var id = i == 0 ? Part.LeftScrew : Part.RightScrew;
                Ring(beam,"Eye " + i,"Steel",v,.045f,eyeRadius,.077f,.01f,40);
                Disk(seats,"Socket " + i,"Bronze",BridgeAxis + v + P(0,-.067f,0),.096f,.129f,.005f,36);
                Vector3 centre = BridgeAxis + v + P(0,.067f,0);
                watch.bridgePosts[i] = Wire(seats,"Post " + i,"Guide",centre-Vector3.up*.062f,.087f,.012f,32).gameObject;
                watch.holes[i] = Disk(beam,"Thread " + i,"Ink",v+P(0,.035f,0),.047f,.019f,.005f,20).gameObject;
                watch.bridgePosts[i].SetActive(false);
                watch.holes[i].SetActive(false);
                var point = Seat(seats,Part.LeftScrew,hole,centre,.216f,.087f);
                var screw = Group(timepiece,id.ToString(),centre);
                var head = Group(screw,"Head");
                Disk(head,"Shoulder","Blued",Vector3.zero,.079f,.064f,.009f,40);
                Wire(head,"Chamfer","Steel",P(0,.028f,0),.071f,.0045f,40);
                Draw(head,"Thread ridge",Shape("Thread",() => WatchMeshes.Spring(.031f,.031f,5,.084f,.005f)),
                    "Iron",P(0,-.115f,0));
                Box(head,"Slot","Ink",P(0,.032f,0),P(.136f,.003f,.021f),.004f,.001f);
                Disk(head,"Thread","Steel",P(0,-.071f,0),.03f,.107f,.005f,20);
                var tip = Group(head,"Screwdriver seat",P(0,.035f,0));
                var item = Hit(screw,id,"Retaining screw",P(0,.04f,0),P(.271f,.255f,.271f),5,28,tip);
                Movable(item,point.Anchor,.66f);
                screws[i] = new ScrewController { screw=item, head=head, slotAngle=i == 0 ? -37 : 18 };
            }
            watch.screws = screws;
            var mount = Seat(seats,Part.Bridge,Part.Bridge,BridgeAxis,.341f,.18f,18);
            mount.symmetry = 2;
            // Both eyes extend beyond the diagonal bar, including when it lies in the tray.
            const float reach = eyeRadius + .022f;
            var size = P(2 * (Mathf.Abs(BridgeVector.x) + reach),.14f,2 * (Mathf.Abs(BridgeVector.z) + reach));
            var bridgeHit = Hit(bridge,Part.Bridge,"Retaining bridge",Vector3.zero,size,3,30);
            Movable(bridgeHit,mount.Anchor,.68f);
        }
    }
}
