using TMPro;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void MakeMeter()
        {
            meter = innerCover.gameObject.AddComponent<CalibrationUI>();
            Transform root = Group(innerCover,"Timing scale",P(0,.027f,0));
            meter.instrument = root.gameObject;
            Disk(root,"Scale face","Enamel",Vector3.zero,.712f,.029f,.006f,96);
            Wire(root,"Bezel","Bronze",P(0,.018f,0),.702f,.014f,96);
            for (int k = 0; k <= 26; k++)
            {
                float a = -65 + k*5;
                Box(root,"Division " + k,"Ink",At(a,.566f,.024f),
                    P(.006f,.004f,k%2==0?.071f:.04f),.002f,.001f,P(0,a,0));
            }
            Transform wind = Group(root,"Spring tension");
            Transform tune = Group(root,"Rate");
            meter.tensionScale = wind.gameObject;
            meter.timingScale = tune.gameObject;
            meter.danger = new Renderer[14];
            for (int k = 0; k < 14; ++k)
            {
                float a = 130*WindingController.GreenStart - 65 + k*2;
                meter.danger[k] = Box(wind,"Safe sector " + k,"Green",At(a,.491f,.024f),
                    P(.02f,.004f,.062f),.001f,.001f,P(0,a,0)).GetComponent<Renderer>();
            }
            for (int k = 0; k < 5; ++k)
            {
                float a = k*2 - 4;
                Box(tune,"Centre " + k,"Green",At(a,.494f,.023f),P(.021f,.004f,.078f),.001f,.001f,P(0,a,0));
            }
            meter.normal = materials["Green"];
            meter.warning = materials["Warn"];
            meter.indicator = Group(root,"Index",P(0,.053f,0));
            Box(meter.indicator,"Needle","Ruby",P(0,0,.212f),P(.023f,.011f,.549f),.009f,.004f);
            Disk(root,"Centre","Gold",P(0,.066f,0),.058f,.025f,.008f,36);
            meter.referenceJewel = Disk(tune,"Reference pulse","Green",P(-.214f,.04f,-.304f),.04f,.021f,.008f,32);
            meter.movementJewel = Disk(tune,"Movement pulse","Ruby",P(.214f,.04f,-.304f),.04f,.021f,.008f,32);
            Letter(tune,"Nominal","TARGET",sans,.068f,P(-.214f,.029f,-.416f),"342517");
            Letter(tune,"Real rate","WATCH",sans,.068f,P(.214f,.029f,-.416f),"342517");
            Letter(wind,"Limit","STOP IN GREEN",sans,.086f,P(0,.026f,-.359f),"342517");
            meter.reading = Letter(root,"Reading","TENSION",roman,.126f,P(0,.026f,-.154f),"342517");
            meter.reading.characterSpacing = 5;
            root.gameObject.SetActive(false);
        }
    }
}
