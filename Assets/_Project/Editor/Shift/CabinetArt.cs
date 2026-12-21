using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        PartsCabinet DrawerUnit(Transform bench)
        {
            var unit = Group(bench,"Hardware drawers",P(-3.77f,0,4.379f),P(0,3,0));
            var cabinet = unit.gameObject.AddComponent<PartsCabinet>();
            cabinet.slots = new PartsCabinet.Slot[6];
            var frame = Group(unit,"Frame and rails");
            Box(frame,"Back","Panel",P(0,.86f,.475f),P(3.99f,1.72f,.107f),.035f,.023f);
            for (int i=0;i<4;i++)
                Box(frame,"Carcase","Panel",P((i-1.5f)*1.291f,.86f,0),P(.069f,1.72f,1.047f));
            for (int i=0;i<2;i++)
                Box(frame,"Slide","Panel",P(0,.057f+.789f*i,0),P(3.959f,.076f,1.035f));
            Box(frame,"Shelf","Oak",P(0,1.728f,0),P(4.079f,.084f,1.114f));
            Fuse(frame,"Drawer rails");
            string[] contents = {"Spring bars","Alarm keys","Hands","Screws","Wheels","Crystals"};
            float[] loose = {0,.047f,.012f,.02f,.123f,.019f};
            for (int i=0;i<contents.Length;i++)
            {
                var slot = cabinet.slots[i] = new PartsCabinet.Slot();
                var t = Group(unit,contents[i],P((i%3-1)*1.291f,i<3 ? 1.275f : .48f,-.536f-loose[i]));
                var front = Group(t,"Pressed steel");
                Box(front,"Plate","Tin",P(0,0,-.088f),P(1.262f,.763f,.106f),.023f,.019f);
                var strip = Group(front,"Masking tape",P(-.025f,.129f,-.145f),P(0,0,(5-i)%3*3-3.5f));
                Box(strip,"Label","Paper",Vector3.zero,P(.926f,.304f,.009f),.003f,.002f);
                float height = (Drawer)i is Drawer.Springs or Drawer.Keys ? .18f : .204f;
                Letter(strip,"Pencil",contents[i],pen,height,P(0,.008f,-.009f),"243B57",.9f)
                    .transform.localEulerAngles=Vector3.zero;
                Disk(front,"Mount","Iron",P(0,-.183f,-.14f),.106f,.078f,.006f,24,P(90,0,0));
                var pull = Disk(t,"Pull","Ebony",P(0,-.183f,-.221f),.088f,.131f,.027f,24,P(90,0,0));
                slot.knob = pull.gameObject.AddComponent<HoverFeedback>();
                slot.knob.surfaces = new Renderer[]{pull.GetComponent<MeshRenderer>()};
                var metal = Group(t,"Compartments");
                Box(metal,"Base","Iron",P(0,-.274f,.414f),P(1.189f,.081f,.841f));
                Box(metal,"Lining","Velvet",P(0,.137f,.417f),P(1.159f,.049f,.852f));
                for (int k=-1;k<=1;k+=2)
                    Box(metal,"Cheek","Tin",P(k*.57f,-.014f,.412f),P(.05f,.621f,.885f));
                Box(metal,"Rear","Tin",P(0,-.014f,.83f),P(1.161f,.621f,.052f));
                Box(metal,"Divider","Iron",P(.195f,.187f,.414f),P(.023f,.096f,.799f));
                for (int k=0;k<3;k++)
                {
                    Vector3 p = P(.365f,.19f,.17f+k*.229f);
                    if (i==0 || i==4)
                        Wire(metal,"Coil","Brass",p,.083f+k*.006f,.009f,22);
                    else if (i==1 || i==3)
                    {
                        Disk(metal,"Shaft","Steel",p,.023f,.136f,.003f,12,P(0,21,90));
                        Disk(metal,"Head","Blued",p+P(.072f,.016f,-.03f),.058f,.029f,.003f,12,P(0,21,90));
                    }
                    else if (i==2)
                        Draw(metal,"Spare hand",Shape("Short spares",()=>WatchMeshes.Hand(.179f,.03f)),"Gold",
                            p+P(-.074f,0,0),P(0,82+13*k,0));
                    else Ring(metal,"Glass","Steel",p,.084f,.097f,.023f,.004f,16);
                }
                Fuse(metal,"Spare bin "+i);
                Fuse(front,"Fascia "+i);
                slot.face = Hit(t,Part.Springs+i,"",P(0,0,-.129f),P(1.246f,.749f,.211f),2,17,null,front);
                var recess = Group(t,"Seat",P(-.183f,.176f,.404f));
                Box(recess,"Cushion","Felt",Vector3.zero,P(.684f,.023f,.691f),.094f,.009f);
                slot.bed = Group(recess,"Stock",P(0,i==3?.115f:.056f,0));
                if (i==2) slot.bed.localPosition -= Vector3.forward*.161f;
                if (i==5) slot.bed.localScale = Vector3.one*.52f;
                if (i==3) slot.bed.localScale = Vector3.one*1.41f;
                if (i==0) Letter(recess,"Pins","Pins",pen,.11f,P(0,.019f,-.164f),"EAD6A2",.591f);
                slot.socket = Hit(recess,Part.PinSupply+i,"",P(0,.061f,0),P(.684f,.173f,.69f),5,27);
            }
            ShadeBelow(bench,P(-3.77f,.007f,3.88f),2.71f,.79f,3,true);
            return cabinet;
        }
    }
}
