using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void MakeBench()
        {
            Transform bench = Group(null, "Walnut desk");
            Box(bench,"Top","Rosewood",P(0,-.374f,.5f),P(21,.49f,11),.16f,.057f);
            Joinery(bench);
            DeskLamp(bench);
            BenchProps(bench);
            bench.gameObject.AddComponent<DeskScratchController>().finish = materials["Scuff"];
            var floor = bench.gameObject.AddComponent<BoxCollider>();
            bench.gameObject.layer = 2;
            floor.center = P(0,-.09f,0);
            floor.size = P(21,.195f,11);
            SavePrefab(bench,"Environment/Walnut Desk");
        }

        void MakeTray()
        {
            tray = Group(null,"Parts Tray",P(2.067f,.057f,.432f));
            Box(tray,"Base","Panel",P(0,.07f,0),P(1.602f,.14f,1.539f),.1f,.037f);
            Box(tray,"Baize","Velvet",P(0,.145f,0),P(1.451f,.021f,1.395f),.069f,.009f);
            for (int i = -1; i <= 1; i += 2)
            {
                Box(tray,"Long rail " + i,"Tin",P(0,.181f,i*.722f),P(1.55f,.11f,.084f),.035f,.019f);
                Box(tray,"Short rail " + i,"Tin",P(.751f*i,.18f,0),P(.077f,.11f,1.415f),.023f,.016f);
            }
            Box(tray,"Divider","Tin",P(0,.18f,0),P(1.456f,.068f,.052f),.021f,.01f);
            Box(tray,"Upper divider","Tin",P(0,.174f,.349f),P(.052f,.065f,.69f));
            TrayInlays(tray);
            Hit(tray,Part.Tray,"Parts tray",P(0,.167f,0),P(1.66f,.29f,1.61f),0,54);
            Seat(tray,Part.DamagedGear,Part.Tray,P(-.369f,.196f,.343f),.381f,.263f);
            Seat(tray,Part.Bridge,Part.Tray,P(-.229f,.214f,-.352f),.37f,.19f,180,-63.57f);
            Seat(tray,Part.LeftScrew,Part.Tray,P(.307f,.245f,-.351f),.24f,.099f);
            Seat(tray,Part.RightScrew,Part.Tray,P(.586f,.245f,-.351f),.24f,.099f);
            var sparePosition = P(.371f,.194f,.343f);
            var spare = Gear(tray,"Spare wheel",sparePosition,.235f,32,5,false,"Gold");
            spare.localEulerAngles = P(0,48,0);
            var gear = Hit(spare,Part.SpareGear,"Spare wheel",Vector3.zero,P(.56f,.127f,.581f),2,26);
            Movable(gear, Group(tray,"Spare seat",sparePosition,spare.localEulerAngles),.692f);
            var wheel = Group(spare,"Pinion axis");
            for (int i = 0; i < 2; i++) spare.GetChild(0).SetParent(wheel,false);
            gears.Add(new GearController { wheel=wheel, windingRatio=.3988f, degreesPerBeat=-.427f });
            marks.Add(Box(spare,"Wheel datum","Guide",P(0,.037f,.189f),P(.021f,.016f,.068f),.006f,.003f).gameObject);
            foreach (var mark in marks) mark.SetActive(false);
        }

        void MakeTools()
        {
            Tool(Part.Loupe,"Magnifying glass",P(-1.406f,.152f,-1.144f),-113,P(0,-113,0),
                P(-.01f,0,.19f),P(.78f,.18f,1.19f),1.27f);
            Tool(Part.Tweezers,"Tweezers",P(-1.021f,.114f,1.17f),-81,P(-47,-62,0),
                P(0,0,.73f),P(.256f,.175f,1.679f),.675f);
            Tool(Part.Driver,"Screwdriver",P(1.14f,.16f,-.625f),113,P(-59,112,0),
                P(0,0,.745f),P(.277f,.251f,1.72f),.595f);
            Tool(Part.Key,"Winding key",P(.82f,.16f,1.302f),73,P(-90,0,0),
                P(0,0,.441f),P(.402f,.181f,1.147f),.607f);
        }

        void Tool(Part id, string title, Vector3 at, float yaw, Vector3 grip, Vector3 centre, Vector3 bounds, float height)
        {
            Transform stand = Group(null,title,at,P(0,yaw,0));
            Transform seat = Group(stand,"Rest");
            Transform handle = Group(stand,"Grip");
            switch (id)
            {
                case Part.Loupe:
                    Glaze(handle,"Polished lens","Loupe",P(0,.02f,0),.352f);
                    Ring(handle,"Lens rim","Iron",Vector3.zero,.346f,.397f,.139f,.022f,88);
                    Wire(handle,"Lens lip","Steel",P(0,.054f,0),.372f,.018f,88);
                    Disk(handle,"Ferrule","Steel",P(0,0,.443f),.083f,.172f,.011f,40,P(90,0,0));
                    Disk(handle,"Handle","Ebony",P(0,0,.77f),.093f,.568f,.031f,40,P(90,0,0));
                    break;
                case Part.Driver:
                case Part.Regulator:
                    bool driver = id == Part.Driver;
                    Disk(handle,"Blade","Steel",P(0,0,.289f),driver?.033f:.021f,.528f,.008f,24,P(90,0,0));
                    Box(handle,"Bit","Iron",P(0,0,.04f),P(.063f,.019f,.096f),.007f,.004f);
                    Disk(handle,"Ferrule","Steel",P(0,0,.56f),driver?.084f:.067f,.236f,.011f,32,P(90,0,0));
                    Disk(handle,"Grip",driver?"Lacquer":"Blued",P(0,0,driver?1.014f:.794f),
                        driver?.108f:.07f,driver?.89f:.457f,.031f,48,P(90,0,0));
                    Disk(handle,"Rest","Iron",P(0,0,driver?1.496f:1.036f),driver?.133f:.085f,.114f,.019f,40,P(90,0,0));
                    break;
                case Part.Tweezers:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var tong = Group(handle,"Tong " + i,P(0,0,1.5f));
                        Box(tong,"Spring steel","Steel",P(i*.053f,0,-.624f),P(.035f,.087f,1.212f),
                            .013f,.005f,P(0,-i*4.5f,0));
                        Box(tong,"Tip","Steel",P(i*.083f,0,-1.349f),P(.023f,.052f,.325f),
                            .009f,.004f,P(0,i*11,0));
                        if (i < 0) tool.tongA=tong;
                        else tool.tongB=tong;
                    }
                    Box(handle,"Rivet","Steel",P(0,0,1.411f),P(.066f,.109f,.19f));
                    break;
                case Part.Key:
                    Ring(handle,"Hollow stem","Brass",P(0,0,.279f),.045f,.079f,.553f,.011f,36,P(90,0,0));
                    Disk(handle,"Shoulder","Gold",P(0,0,.511f),.106f,.094f,.018f,36,P(90,0,0));
                    Wire(handle,"Key bow","Brass",P(0,0,.723f),.192f,.046f,52);
                    break;
            }
            FinishTool(id,handle);
            var item = Hit(handle,id,title,centre,bounds,2,25);
            Movable(item,seat,height,grip);
            SavePrefab(stand, "Tools/" + title);
        }
    }
}
