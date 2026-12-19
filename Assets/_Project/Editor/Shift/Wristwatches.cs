using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        Transform Pointer(Transform parent,string name,string colour,float length,float width,float height,float angle)
        {
            var needle = Group(parent,name,P(0,height,0),P(0,angle,0));
            Draw(needle,"Lance",Shape($"Hand {length} {width}",()=>WatchMeshes.Hand(length,width)),colour);
            Disk(needle,"Mount",colour,P(0,.013f,0),width*1.04f,.024f,.005f,21);
            return needle;
        }

        Transform Crown(Transform parent,Vector3 position)
        {
            var crown = Group(parent,"Setting crown",position,P(0,0,90));
            Disk(crown,"Knurled grip","Gold",Vector3.zero,.107f,.119f,.018f,21);
            for (int i=0;i<16;i++)
                Disk(crown,"Rib","Bronze",At(i*22.5f,.102f),.009f,.084f,.004f,7);
            Disk(crown,"Jewel","Ruby",P(0,-.061f,0),.047f,.018f,.006f,16);
            Fuse(crown,"Crown cap");
            return crown;
        }

        void Indices(Transform parent,float radius,float height,bool serif)
        {
            for(int i=1;i<=12;i++)
            {
                if (serif && i%3==0)
                {
                    Letter(parent,"Numeral",i.ToString(),roman,.104f,At(i*30,radius-.043f,height),"322631",.189f);
                    continue;
                }
                var p = At(i*30,radius-.021f,height);
                Box(parent,"Applied marker",serif ? "Blued" : "Gold",p,P(i%3==0?.043f:.021f,i==6?.046f:.018f,i%3==0?.102f:.061f),
                    .007f,.004f,P(0,i*30,0));
            }
        }

        StrapRepair MakeOval(Transform parent)
        {
            var kit = Kit<StrapRepair>(parent,"Silver wristwatch",.25f);
            var shell = Group(kit.body,"Polished case");
            var oval = Group(shell,"Oval",P(0,.017f,0));
            oval.localScale = P(.801f,1,1);
            Disk(oval,"Caseback","Iron",Vector3.zero,.567f,.176f,.041f,56);
            Ring(oval,"Silver edge","Steel",P(0,.079f,0),.484f,.563f,.137f,.019f,68);
            Wire(oval,"Rolled lip","Steel",P(0,.147f,0),.517f,.016f,64);
            Disk(oval,"Mother of pearl","Porcelain",P(0,.112f,0),.49f,.022f,.005f,48);
            Indices(oval,.424f,.132f,true);
            Engrave(oval,"Pearl dial","Iron",P(0,.125f,0),g=>g.Ticks(.473f,.018f,.005f,60,5));
            Letter(oval,"Brand","L U C H",roman,.064f,P(0,.13f,.19f),"443327",.4f);
            Pointer(oval,"Hours","Blued",.27f,.034f,.141f,303);
            Pointer(oval,"Minutes","Iron",.398f,.029f,.163f,64);
            Crown(shell,P(.484f,.054f,0));
            Glaze(oval,"Domed crystal","Crystal",P(0,.227f,0),.487f);
            for (int i=-1;i<=1;i+=2)
            for (int j=-1;j<=1;j+=2)
            {
                Box(shell,"Lug","Steel",P(.313f*i,.026f,.529f*j),P(.077f,.153f,.284f),.029f,.016f,P(0,-j*7*i,0));
                Disk(shell,"Socket","Ink",P(.348f*i,.034f,.618f*j),.031f,.029f,.006f,12,P(0,0,90));
            }
            kit.seconds = Pointer(kit.body,"Sweep","Lacquer",.339f,.015f,.201f,0);
            kit.strapAnchor = Group(kit.body,"Lugs",P(0,.036f,-.622f));
            var fixedHalf = Group(shell,"Buckle end",P(0,.036f,.622f),P(0,180,0));
            kit.tongue = Group(kit.body,"Detached strap",P(.369f,.036f,-.879f),P(0,-12,0));
            for (int i=0;i<2;i++)
            {
                var band = i==0 ? fixedHalf : kit.tongue;
                float length = i==0 ? 1.042f : .802f;
                Box(band,"Hide","Oxblood",P(0,-.058f,-length*.5f),P(.499f,.103f,length),.064f,.021f);
                Box(band,"Welt","Amber",P(0,-.11f,-length*.5f),P(.496f,.037f,length),.059f,.012f);
                Disk(band,"Loop","Oxblood",P(0,-.012f,-.028f),.072f,.483f,.009f,22,P(0,0,90));
                for (int s=-1;s<=1;s+=2)
                    for (int j=0;j<10;j++)
                        Box(band,"Thread","Card",P(s*.204f,-.005f,-.109f-.063f*j),P(.009f,.006f,.038f),.002f,.001f);
                if (i==1)
                    for (int j=0;j<3;j++)
                        Disk(band,"Punch","Silk",P(0,-.005f,-.393f-j*.119f),.033f,.006f,.001f,12);
                else
                {
                    Box(band,"Loop","Oxblood",P(0,0,-.61f),P(.547f,.172f,.123f),.034f,.011f);
                    Rod(band,"Buckle","Steel",.031f,P(-.26f,0,-.857f),P(-.258f,.026f,-1.053f),
                        P(.258f,.026f,-1.053f),P(.26f,0,-.857f));
                    Box(band,"Tongue","Iron",P(0,.041f,-.941f),P(.043f,.037f,.266f));
                }
            }
            Fuse(shell,"Oval watch");
            Fuse(kit.tongue,"Oxblood strap");
            Hit(kit.body,Part.Workpiece,"",Vector3.zero,P(1.13f,.4f,2.77f),-1,39,null,shell);
            Hit(kit.tongue,Part.Strap,"",P(0,0,-.386f),P(.556f,.212f,.842f),3,29);
            kit.eyelet = Group(kit.tongue,"Eyelet",P(0,.054f,-.018f));
            var loop = Disk(kit.eyelet,"Tube","Iron",Vector3.zero,.025f,.484f,.002f,12,P(0,0,90));
            Hit(kit.eyelet,Part.Seat,"",Vector3.zero,P(.649f,.17f,.274f),6,31,null,loop);
            kit.oldPin = Group(kit.body,"Seized bar",P(-.135f,.069f,-.624f));
            Disk(kit.oldPin,"Pin","Iron",Vector3.zero,.034f,.365f,.006f,16,P(0,0,90));
            Disk(kit.oldPin,"Stop","Brass",P(.052f,0,0),.059f,.052f,.009f,20,P(0,0,90));
            Hit(kit.oldPin,Part.Fault,"",Vector3.zero,P(.581f,.193f,.295f),5,34);
            kit.scrap = Group(kit.loose,"Broken bar",P(1.716f,.262f,.791f),P(0,42,0));
            var pin = Stock(kit,"Replacement spring bar",Part.Insert);
            Disk(pin,"Steel tube","Steel",Vector3.zero,.036f,.431f,.005f,21,P(0,0,90));
            for (int i=-1;i<=1;i+=2)
            {
                Disk(pin,"Shoulder","Gold",P(i*.204f,0,0),.043f,.032f,.004f,14,P(0,0,90));
                Disk(pin,"Tip","Steel",P(i*.25f,0,0),.017f,.089f,.005f,16,P(0,0,90));
            }
            Hit(pin,Part.Insert,"",Vector3.zero,P(.629f,.138f,.216f),4,31);
            kit.ruler = Group(kit.body,"Alignment gauge",P(0,.228f,-.831f));
            Box(kit.ruler,"Rule","Iron",Vector3.zero,P(1.302f,.035f,.199f),.029f,.01f);
            kit.notch = Box(kit.ruler,"Gate","Bone",P(0,.019f,0),P(1.12f,.004f,.171f),.005f,.001f);
            Engrave(kit.ruler,"Spring graduations","Steel",P(0,.023f,0),g=>{
                for (int i=-12;i<=12;i++) g.Stroke(.009f,P(i*.0467f,0,-.085f),P(i*.0467f,0,i%3==0?.031f:-.018f));
            });
            kit.pointer = Box(kit.ruler,"Sliding index","Lacquer",P(0,.031f,0),P(.035f,.024f,.257f));
            Hit(kit.ruler,Part.Test,"",Vector3.zero,P(1.362f,.21f,.54f),7,36,null,kit.notch);
            kit.ruler.gameObject.SetActive(false);
            return kit;
        }

        void Facet(Transform parent,bool cracked)
        {
            var plane = Draw(parent,"Cut glass",Shape("Cut glass",()=>WatchMeshes.FlatDisc(8)),"Crystal",
                Vector3.zero,P(0,22.5f,0));
            plane.localScale = Vector3.one*.583f;
            Ring(parent,"Cut edge","Steel",Vector3.zero,.561f,.578f,.021f,.005f,8,P(0,22.5f,0));
            if (!cracked) return;
            Engrave(parent,"Crystal fracture","Iron",P(0,.014f,0),g=>{
                g.Stroke(.016f,P(-.421f,0,.331f),P(-.14f,0,.103f),P(-.08f,0,.123f),P(.071f,0,-.075f),
                    P(.287f,0,-.152f),P(.365f,0,-.376f));
                g.Stroke(.011f,P(.071f,0,-.075f),P(.112f,0,.189f),P(.314f,0,.416f));
                g.Stroke(.009f,P(.071f,0,-.075f),P(-.11f,0,-.191f),P(-.253f,0,-.421f));
                g.Stroke(.009f,P(.287f,0,-.152f),P(.464f,0,-.083f),P(.524f,0,.038f));
            });
            Engrave(parent,"Chipped edge","Bone",P(.01f,.017f,.009f),g=>
                g.Stroke(.009f,P(-.402f,0,.316f),P(-.137f,0,.102f),P(-.076f,0,.121f),P(.073f,0,-.078f),
                    P(.291f,0,-.139f),P(.355f,0,-.314f)));
        }

        FacetedRepair MakeFaceted(Transform parent)
        {
            var kit = Kit<FacetedRepair>(parent,"Octagonal dress watch",.274f);
            var shell = Group(kit.body,"Gold shell");
            var oct = P(0,22.5f,0);
            Disk(shell,"Case","Brass",Vector3.zero,.676f,.189f,.034f,8,oct);
            Ring(shell,"Step","Gold",P(0,.096f,0),.561f,.669f,.081f,.014f,8,oct);
            Disk(shell,"Milk dial","Enamel",P(0,.097f,0),.563f,.029f,.007f,8,oct);
            Indices(shell,.465f,.128f,false);
            Engrave(shell,"Gilt minutes","Bronze",P(0,.115f,0),g=>g.Ticks(.492f,.019f,.007f,60,5));
            Letter(shell,"Brand","Заря",pen,.098f,P(0,.116f,.236f),"63472B",.458f);
            Letter(shell,"Jewels","17",sans,.066f,P(0,.116f,-.23f),"614833",.351f);
            Pointer(shell,"Hours","Iron",.306f,.043f,.137f,305);
            for (int end=-1;end<=1;end+=2)
            {
                Box(shell,"End link","Bronze",P(0,0,.62f*end),P(.644f,.126f,.213f));
                for (int row=0;row<12;row++)
                for (int col=-2;col<=2;col++)
                {
                    float z = .683f+.081f*row+.023f*(col%2);
                    Box(shell,"Braided link",col%2==0 ? "Gold" : "Bronze",P(col*.112f,-.039f,z*end),
                        P(.108f,.1f,.081f),.021f,.018f,P(0,col%2==0?13:-13,0));
                }
            }
            Fuse(shell,"Octagonal bracelet");
            Hit(kit.body,Part.Workpiece,"",Vector3.zero,P(1.477f,.44f,2.9f),-1,39,null,shell);
            kit.stem = Crown(kit.body,P(.694f,.044f,0));
            Hit(kit.stem,Part.Crown,"",Vector3.zero,P(.298f,.307f,.374f),5,32);
            kit.minutePin = Group(kit.body,"Minute pivot",P(0,.175f,0),P(0,179,0));
            kit.spindle = Group(kit.minutePin,"Hand seat");
            var stud = Disk(kit.spindle,"Spindle","Ruby",P(0,.038f,0),.053f,.057f,.009f,24);
            Hit(kit.spindle,Part.Seat,"",Vector3.zero,P(.721f,.183f,.719f),5,42,null,stud);
            kit.bent = Group(kit.spindle,"Bent hand");
            Box(kit.bent,"Needle","Blued",P(0,0,.163f),P(.04f,.019f,.354f));
            Box(kit.bent,"Kink","Blued",P(-.021f,-.013f,.405f),P(.038f,.021f,.171f),.013f,.004f,P(12,-15,0));
            Hit(kit.bent,Part.Test,"",P(0,0,.216f),P(.286f,.149f,.564f),5,36);
            kit.handTray = Group(kit.loose,"Hand tray",P(1.781f,.273f,.086f),P(0,-90,0));
            kit.insert = Pointer(kit.transform,"Straight replacement","Blued",.455f,.032f,0,0);
            Hit(kit.insert,Part.Insert,"",P(0,0,.179f),P(.283f,.158f,.629f),6,35);
            kit.supplySeat.localRotation = Quaternion.Euler(0,171,0);
            kit.crystalSeat = Group(kit.body,"Glass groove",P(0,.253f,0));
            kit.shattered = Group(kit.crystalSeat,"Cracked crystal");
            Facet(kit.shattered,true);
            Hit(kit.shattered,Part.Fault,"",Vector3.zero,P(1.093f,.094f,1.108f),3,43);
            kit.glassTray = Group(kit.loose,"Scrap crystal",P(2.435f,.251f,.099f));
            kit.glassTray.localScale = Vector3.one*.491f;
            kit.glassSeat = Group(kit.loose,"New crystal",P(2.442f,.248f,.817f));
            kit.glassSeat.localScale = Vector3.one*.514f;
            var crystal = Stock(kit,"Clear crystal",Part.Crystal);
            Facet(crystal,false);
            Hit(crystal,Part.Crystal,"",Vector3.zero,P(1.161f,.109f,1.166f),3,33);
            kit.rimSeat = Group(kit.body,"Bezel groove",P(0,.207f,0));
            kit.rim = Group(kit.rimSeat,"Faceted bezel");
            Ring(kit.rim,"Gold surround","Gold",Vector3.zero,.544f,.657f,.134f,.018f,8,oct);
            Ring(kit.rim,"Burnished rim","Bronze",P(0,.066f,0),.599f,.618f,.024f,.004f,8,oct);
            for (int i=0;i<2;i++)
            {
                var side = Group(kit.rim,"Press "+i,P((i==0?-1:1)*.551f,.072f,0));
                Box(side,"Polished flat","Gold",Vector3.zero,P(.073f,.018f,.427f),.004f,.002f);
                Hit(side,Part.BezelLeft+i,"",P((i==0?1:-1)*.226f,0,0),P(.65f,.237f,1.19f),6,29);
                if (i==0) kit.left = side;
                else kit.right = side;
            }
            Hit(kit.rim,Part.Plate,"",Vector3.zero,P(1.392f,.147f,1.389f),2,39);
            kit.rimTray = Group(kit.loose,"Bezel tray",P(1.711f,.279f,.783f));
            kit.rimTray.localScale = Vector3.one*.464f;
            return kit;
        }
    }
}
