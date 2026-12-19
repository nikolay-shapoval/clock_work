using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        Transform Butterfly(Transform root,bool stripped)
        {
            var key = Group(root,stripped?"Worn butterfly":"Alarm butterfly");
            string finish = stripped ? "Iron" : "Steel";
            Ring(key,"Hollow square",finish,Vector3.zero,stripped?.085f:.062f,.135f,.141f,.009f,4,P(0,45,0));
            for (int i=-1;i<=1;i+=2)
            {
                var wing = Group(key,"Wing",P(.194f*i,0,0),P(0,-i*14,0));
                Box(wing,"Web",finish,P(-i*.043f,0,0),P(.148f,.067f,.098f));
                Ring(wing,"Bow",finish,P(.026f*i,0,0),.064f,.122f,.073f,.011f,21);
            }
            if (stripped)
            {
                Disk(key,"Rounded hole","Silk",P(0,.039f,0),.073f,.019f,.004f,21);
                Box(key,"Split","Silk",P(.088f,.072f,0),P(.088f,.005f,.017f),.002f,.002f,P(0,-18,0));
            }
            Fuse(key,stripped ? "Old key":"New key");
            return key;
        }

        AlarmRepair MakeAlarm(Transform parent)
        {
            var kit = Kit<AlarmRepair>(parent,"Red alarm clock",.691f);
            var shell = Group(kit.body,"Sloping Bakelite case");
            Box(shell,"Shoulder","Lacquer",P(0,0,.139f),P(1.808f,.577f,1.569f),.212f,.084f);
            Box(shell,"Base moulding","Lacquer",P(0,0,-.565f),P(2.014f,.598f,.668f),.157f,.069f);
            for (int i=-1;i<=1;i+=2)
            {
                Box(shell,"Sloping edge","Lacquer",P(.816f*i,0,-.046f),P(.321f,.59f,1.536f),.127f,.061f,P(0,-9*i,0));
                Disk(shell,"Foot","Ink",P(.68f*i,0,-.98f),.134f,.236f,.039f,27,P(90,0,0));
                Disk(shell,"Collar","Brass",P(.68f*i,0,-.896f),.15f,.063f,.016f,25,P(90,0,0));
                Box(shell,"Gold pinstripe","Piping",P(.873f*i,.298f,-.104f),P(.013f,.009f,1.172f),.003f,.002f,P(0,-9*i,0));
            }
            Disk(shell,"Dial","Paper",P(0,.297f,0),.755f,.063f,.019f,61);
            Ring(shell,"Gold edge","Brass",P(0,.354f,0),.721f,.819f,.162f,.029f,58);
            Wire(shell,"Front rim","Gold",P(0,.426f,0),.773f,.019f);
            Engrave(shell,"Alarm minutes","Iron",P(0,.337f,0),g=>g.Ticks(.705f,.033f,.009f,60,5));
            for (int i=1;i<=12;i++)
                Letter(shell,"Hour "+i,i.ToString(),sans,.182f,At(i*30,.56f,.342f),"261F1A",.248f);
            Letter(shell,"Trade mark","Витязь",pen,.103f,P(0,.339f,.294f),"762F24",.617f);
            Letter(shell,"Origin","СССР",sans,.062f,P(0,.339f,-.357f),"604C36",.478f);
            Pointer(shell,"Hours","Silk",.349f,.054f,.351f,301);
            Pointer(shell,"Minute","Silk",.51f,.044f,.37f,53);
            Disk(shell,"Axle","Gold",P(0,.427f,0),.06f,.031f,.008f,23);
            Glaze(shell,"Glass","Crystal",P(0,.443f,0),.719f);
            Disk(shell,"Snooze","Bone",P(0,0,.959f),.122f,.147f,.017f,26,P(90,0,0));
            Engrave(shell,"Alarm target","Lacquer",P(0,.344f,0),g=>g.Arc(.666f,.042f,196,204,default,12));
            Fuse(shell,"Red alarm body");
            kit.seconds = Pointer(kit.body,"Running seconds","Gold",.61f,.014f,.411f,0);
            kit.alarm = Pointer(kit.body,"Wake up","Lacquer",.633f,.048f,.389f,136);
            kit.setting = Crown(kit.body,P(.998f,.158f,-.152f));
            Hit(kit.setting,Part.Crown,"",Vector3.zero,P(.367f,.293f,.336f),5,31);
            Hit(kit.body,Part.Workpiece,"",Vector3.zero,P(2.13f,.784f,2.1f),-2,48,null,shell);
            var back = Group(kit.body,"Alarm movement",P(0,-.302f,0),P(0,0,180));
            var plate = Group(back,"Back cover");
            Disk(plate,"Steel back","Iron",Vector3.zero,.836f,.069f,.022f,59);
            Ring(plate,"Rim","Tin",P(0,.048f,0),.721f,.805f,.051f,.012f,48);
            Disk(plate,"Bell","Brass",P(0,.06f,.486f),.232f,.113f,.029f,34);
            for (int i=-1;i<=1;i+=2)
            {
                var cap = Group(plate,"Key seat",P(.359f*i,.039f,-.223f));
                Disk(cap,"Escutcheon","Bronze",Vector3.zero,.196f,.034f,.009f,23);
                Engrave(cap,"Winding arc","Bone",P(0,.019f,0),g=>g.Arc(.217f,.014f,50,279,default,24));
                Letter(cap,"Winding",i==1?"ALARM":"TIME",sans,.071f,P(0,.027f,-.288f),"E6CCA3",.442f);
                if (i<0)
                {
                    Ring(cap,"Bow","Brass",P(0,.107f,0),.087f,.142f,.176f,.019f,25);
                    Box(cap,"Blade","Gold",P(0,.211f,0),P(.36f,.044f,.064f));
                }
                ScrewHead(plate,"Rivet",.045f).localPosition = P(i*.541f,.116f,.512f);
            }
            Fuse(plate,"Alarm reverse");
            kit.square = Group(back,"Alarm drive",P(.359f,.144f,-.223f));
            Box(kit.square,"Square drive","Gold",Vector3.zero,P(.079f,.164f,.079f));
            Hit(kit.square,Part.Seat,"",Vector3.zero,P(.551f,.263f,.437f),4,32);
            kit.broken = Butterfly(kit.square,true);
            Hit(kit.broken,Part.Fault,"",Vector3.zero,P(.669f,.149f,.371f),5,36);
            kit.scrap = Group(kit.loose,"Broken winding key",P(1.683f,.293f,.789f),P(0,36,0));
            kit.insert = Butterfly(kit.transform,false);
            Hit(kit.insert,Part.Insert,"",Vector3.zero,P(.679f,.204f,.363f),5,31);
            kit.hammer = Group(back,"Striker",P(0,.137f,.067f));
            Box(kit.hammer,"Steel stem","Steel",P(0,.033f,.25f),P(.043f,.064f,.468f));
            Disk(kit.hammer,"Hammer","Gold",P(0,.061f,.509f),.084f,.189f,.021f,21,P(0,0,90));
            kit.testPin = Group(kit.hammer,"Struck");
            Disk(kit.testPin,"Pivot","Gold",P(0,.078f,0),.087f,.061f,.012f,17);
            kit.marker = Disk(back,"Hammer mark","Bone",P(.273f,.119f,.517f),.121f,.04f,.008f,21);
            Hit(Group(back,"Test lever"),Part.Test,"",P(0,.224f,.376f),P(1.059f,.311f,.865f),4,46,null,kit.marker);
            return kit;
        }
    }
}
