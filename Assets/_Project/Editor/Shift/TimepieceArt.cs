using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        RepairKit MakeKit(Transform parent, Client client)
        {
            switch (client)
            {
                case Client.Gia: return MakeDigital(parent);
                case Client.Nina: return MakeOval(parent);
                case Client.Seda: return MakeFaceted(parent);
                case Client.Astafiy: return MakeAlarm(parent);
                default: throw new System.ArgumentOutOfRangeException(nameof(client));
            }
        }

        T Kit<T>(Transform parent,string name,float thickness) where T:RepairKit
        {
            var root = Group(parent,name);
            var kit = root.gameObject.AddComponent<T>();
            kit.body = Group(root,"Case pivot",P(0,thickness/2,0));
            kit.loose = Group(parent,"Detached parts");
            kit.supplySeat = Group(kit.loose,"Replacement",P(2.447f,.298f,.796f));
            return kit;
        }

        Transform Stock(RepairKit kit,string name, Part id)
        {
            var part = Group(kit.transform,name);
            if (id == Part.Crystal) kit.crystal = part;
            else kit.insert = part;
            return part;
        }

        Transform ScrewHead(Transform parent, string name, float radius, bool broken=false)
        {
            var bolt = Group(parent,name);
            Disk(bolt,"Shank","Iron",P(0,-.071f,0),radius*.429f,broken?.047f:.118f,.004f,16);
            Disk(bolt,"Screw","Steel",Vector3.zero,radius,.062f,.009f,26);
            Box(bolt,"Slot","Silk",P(0,.032f,0),P(radius*1.82f,.004f,radius*.216f),.002f,.001f,P(0,21,0));
            if (broken)
                Box(bolt,"Stripped slot","Iron",P(.008f,.034f,0),P(.044f,.004f,.041f),.002f,.001f,P(0,55,0));
            return bolt;
        }

        static readonly Vector3 BoltTarget = new Vector3(.247f,.13f,.241f);

        DigitalRepair MakeDigital(Transform parent)
        {
            var kit = Kit<DigitalRepair>(parent,"Digital wristwatch",.383f);
            var face = Group(kit.body,"Resin case");
            Box(face,"Case","Charcoal ABS",Vector3.zero,P(1.47f,.254f,1.267f),.193f,.048f);
            Box(face,"Raised edge","Worn dark plastic",P(0,.135f,0),P(1.385f,.097f,1.211f),.174f,.027f);
            Box(face,"Brushed trim","Iron",P(0,.178f,0),P(1.285f,.036f,1.007f),.138f,.011f);
            Box(face,"Blue insert","Blued",P(0,.189f,0),P(1.259f,.032f,.979f),.14f,.01f);
            Box(face,"Gasket","Silk",P(0,.205f,0),P(1.147f,.017f,.654f),.119f,.006f);
            Box(face,"LCD","Ruler",P(0,.217f,0),P(1.063f,.026f,.562f),.083f,.01f);
            for (int j=-1;j<=1;j+=2)
            {
                var strap = Group(face,"Rubber band",P(0,0,.581f*j),P(0,j<0?180:0,0));
                Box(strap,"Rubber","Silk",Vector3.zero,P(.919f,.161f,.379f),.043f,.022f);
                Box(strap,"Band","Charcoal ABS",P(0,-.079f,.543f),P(.826f,.093f,1.048f),.075f,.024f);
                for (int i=0;i<8;i++)
                    Box(strap,"Rib","Worn dark plastic",P(0,-.026f,.183f+.094f*i),P(.778f,.066f,.055f),.014f,.012f);
                for(int i=0;i<3;i++)
                    Box(strap,"Buckle hole","Silk",P(0,.006f,.56f+.161f*i),P(.129f,.015f,.074f));
                if (j==1) Box(strap,"Keeper","Ebony",P(0,.01f,.764f),P(.953f,.206f,.184f),.038f,.024f);
                for (int k=-1;k<=1;k+=2)
                    Disk(face,"Pusher","Steel",P(j*.736f,0,k*.322f),.093f,.117f,.018f,21,P(0,0,90));
            }
            Engrave(face,"Digital trim","Tin",P(0,.211f,0),g=>g.Frame(1.205f,.905f,.083f,.008f));
            Letter(face,"Model","ELECTRONIKA     5",sans,.082f,P(0,.212f,.383f),"EEEADA",1.14f);
            Letter(face,"Rating","QUARTZ     ·     30 M",sans,.072f,P(0,.212f,-.385f),"D2E1DB",1.04f);
            Fuse(face,"Resin shell");
            Hit(kit.body,Part.Workpiece,"",Vector3.zero,P(1.618f,.39f,2.4f),-1,39,null,face);
            var display = Group(kit.body,"LCD segments",P(0,.233f,0));
            kit.digits = display.gameObject;
            kit.time = Letter(display,"Time","16 38",sans,.391f,Vector3.zero,"132523",1.049f);
            kit.colon = Letter(display,"Seconds",":",sans,.314f,P(.017f,.001f,.002f),"152420",.117f).gameObject;
            Letter(display,"Day","FR     19",sans,.089f,P(-.26f,0,.197f),"172924",.486f);

            var back = Group(kit.body,"Battery housing",P(0,-.13f,0),P(0,0,180));
            var cell = Group(back,"Movement");
            Box(cell,"Printed circuit","Panel",Vector3.zero,P(1.237f,.032f,.978f),.125f,.011f);
            for (int i=-1;i<=1;i+=2)
                for(int j=0;j<4;j++)
                    Box(cell,"Terminal","Brass",P(.531f*i,.026f,-.196f+j*.124f),P(.128f,.017f,.044f));
            Disk(cell,"Cell rim","Ebony",P(-.102f,.031f,0),.362f,.029f,.007f,40);
            Disk(cell,"Battery","Steel",P(-.102f,.054f,0),.32f,.043f,.009f,44);
            Ring(cell,"Seal","Iron",P(-.102f,.076f,0),.273f,.29f,.007f,.001f,38);
            Letter(cell,"Cell markings","+  1.5 V",sans,.119f,P(-.129f,.079f,.143f),"233234",.461f);
            Fuse(cell,"Digital battery");
            kit.clamp = Group(back,"Clamp",P(-.408f,.092f,0));
            Box(kit.clamp,"Contact","Bronze",P(.404f,0,0),P(.882f,.024f,.156f),.048f,.009f);
            Box(kit.clamp,"Steel leaf","Steel",P(.379f,.015f,0),P(.758f,.008f,.086f));
            Disk(kit.clamp,"Pivot","Gold",P(.027f,.019f,0),.057f,.033f,.006f,16);
            kit.mount = Group(back,"Clamp thread",P(.354f,.155f,0));
            var thread = Ring(kit.mount,"Tapped socket","Silk",P(0,-.049f,0),.044f,.086f,.021f,.005f,21);
            Hit(kit.mount,Part.Seat,"",Vector3.zero,P(.454f,.194f,.439f),4,36,null,thread);
            kit.ruined = ScrewHead(kit.mount,"Damaged screw",.091f,true);
            Hit(kit.ruined,Part.Fault,"",Vector3.zero,BoltTarget,5,28);
            kit.scrap = Group(kit.loose,"Stripped screw",P(1.712f,.32f,.081f));
            kit.insert = ScrewHead(kit.transform,"M1.2 short",.083f);
            Hit(kit.insert,Part.Insert,"",Vector3.zero,BoltTarget,5,33);

            kit.lidSeat = Group(back,"Cover seat",P(0,.191f,0));
            kit.lid = Group(kit.lidSeat,"Battery cover");
            Box(kit.lid,"Gasket","Silk",P(0,-.023f,0),P(1.313f,.036f,1.098f),.151f,.009f);
            Box(kit.lid,"Caseback","Steel",Vector3.zero,P(1.273f,.051f,1.053f),.139f,.015f);
            Engrave(kit.lid,"Resin back etching","Iron",P(0,.027f,0),g=>{
                g.Frame(1.189f,.977f,.119f,.009f);
                g.Arc(.291f,.008f);
                g.Arc(.324f,.006f);
            });
            Letter(kit.lid,"Series","5 · 29367",sans,.122f,P(0,.03f,0),"2A353D",.718f);
            Letter(kit.lid,"Caseback","STAINLESS STEEL BACK",sans,.062f,P(0,.03f,-.395f),"1A282E",.887f);
            kit.lidTray = Group(kit.loose,"Lid tray",P(1.705f,.252f,.792f));
            kit.lidTray.localScale = Vector3.one*.488f;
            kit.capSeats = new Transform[2];
            kit.bolts = new Transform[2];
            kit.inTray = new Transform[2];
            for(int i=0;i<2;i++)
            {
                int sign = i==0?-1:1;
                Vector3 p = P(.481f*sign,.068f,-.36f*sign);
                Disk(kit.lid,"Thread","Iron",p-Vector3.up*.039f,.083f,.009f,.002f,22);
                kit.capSeats[i] = Group(kit.lidSeat,"Cover screw "+i,p);
                kit.bolts[i] = ScrewHead(kit.capSeats[i],"Bolt "+i,.073f);
                kit.inTray[i] = Group(kit.loose,"Bolt tray "+i,P(2.314f+.352f*i,.326f,.088f));
                Hit(kit.bolts[i],Part.FastenerA+i,"",Vector3.zero,BoltTarget,4,26);
            }
            Hit(kit.lid,Part.Plate,"",Vector3.zero,P(1.297f,.13f,1.108f),1,38);
            return kit;
        }
    }
}
