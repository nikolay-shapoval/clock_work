using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        MoneyInteraction BuildBanknotes()
        {
            var payment = Group(foyer,"Advance").gameObject.AddComponent<MoneyInteraction>();
            payment.offer = opening.visitor.pay.grip;
            payment.seat = Group(payment.transform,"Paid",P(1.882f,.028f,2.658f),P(0,-8,0));
            var bundle = Group(payment.transform,"Banknotes");
            payment.notes = new GameObject[4];
            for (int j=0;j<4;j++)
            {
                var slip = Group(bundle,"Fanned note",P((j-1)*.12f,(j-1)*.022f,-j*.083f),P(0,(j-1)*13,0));
                Box(slip,"Cotton stock",j==1?"Bill lilac":"Bill green",Vector3.zero,P(1.748f,.011f,.845f),.014f,.002f);
                Engrave(slip,"Watermark and border","Intaglio",P(0,.006f,0),g=>{
                    g.Frame(1.66f,.771f,.021f,.017f);
                    g.Frame(1.59f,.708f,.025f,.005f);
                    g.Arc(.218f,.014f,0,360,P(-.438f,0,0),32);
                    for(int i=0;i<8;i++)
                        g.Arc(.209f,.007f,0,360,P(-.438f,0,0)+At(i*45,.057f),40);
                    for(int i=0;i<5;i++)
                        g.Stroke(.006f,P(.026f*i-.086f,0,-.246f),P(.021f*i-.081f,0,.248f));
                });
                Letter(slip,"Value","50",sans,.261f,P(.324f,.009f,0),"25446A",.832f);
                Letter(slip,"Currency","РУБЛЕЙ",sans,.1f,P(.497f,.009f,-.243f),"304D72",.628f);
                Letter(slip,"Note","50",sans,.149f,P(-.432f,.011f,0),"30465F",.479f);
                Box(slip,"Strip","Linen",P(.717f,.007f,0),P(.064f,.003f,.702f),.001f,.001f);
                Fuse(slip,"Bill "+j);
                payment.notes[j] = slip.gameObject;
                if (j == 3) slip.gameObject.SetActive(false);
            }
            var hit = Hit(bundle,Part.Banknotes,"Banknotes",Vector3.zero,P(2.121f,.261f,1.235f),4,56);
            payment.money = Movable(hit,payment.offer,1);
            return payment;
        }

        WatchThrowController BuildThrow()
        {
            var thrower = Group(foyer,"Catch").gameObject.AddComponent<WatchThrowController>();
            thrower.sound=opening.sound;
            thrower.cracks=Group(thrower.transform,"Splintered cover");
            void Fractures(Engraver g)
            {
                var centre=P(.492f,0,.312f);
                g.Arc(.066f,.013f,0,360,centre,8);
                g.Arc(.041f,.009f,0,360,centre,7);
                g.Stroke(.017f,centre,P(.321f,0,.248f),P(.293f,0,.104f),P(.18f,0,.014f),
                    P(.178f,0,-.181f),P(.063f,0,-.334f),P(.094f,0,-.377f),P(-.151f,0,-.796f));
                g.Stroke(.011f,P(.18f,0,.014f),P(.111f,0,-.022f),P(.006f,0,-.2f));
                g.Stroke(.011f,P(.063f,0,-.334f),P(-.133f,0,-.436f),P(-.316f,0,-.71f));
                g.Stroke(.014f,centre,P(.318f,0,.392f),P(.129f,0,.362f),P(-.072f,0,.49f),
                    P(-.179f,0,.475f),P(-.405f,0,.692f));
                g.Stroke(.016f,centre,P(.559f,0,.145f),P(.688f,0,.019f),P(.797f,0,-.219f));
                g.Stroke(.011f,centre,P(.524f,0,.489f),P(.417f,0,.711f));
                g.Stroke(.014f,centre,P(.657f,0,.208f),P(.798f,0,.267f));
                g.Stroke(.009f,P(.318f,0,.392f),P(.283f,0,.509f),P(.087f,0,.667f));
            }
            Engrave(thrower.cracks,"Cracks","Ink",Vector3.zero,Fractures);
            Engrave(thrower.cracks,"Cut edges","Porcelain",P(.008f,.001f,.007f),Fractures);
            var positions=new[]{P(-1.278f,.084f,.62f),P(-1.212f,.085f,.341f),P(-1.674f,.082f,.326f),
                P(.129f,.082f,-1.212f),P(-.417f,.081f,-1.338f),P(.393f,.084f,-1.524f),P(-1.009f,.082f,-.732f)};
            thrower.shards=new Transform[positions.Length];
            for(int i=0;i<positions.Length;i++)
            {
                var shape=Shape("Crystal fragment",()=>{
                    var mesh=new Mesh{vertices=new[]{P(-.051f,0,-.043f),P(.002f,.021f,.102f),P(.082f,0,-.025f),
                        P(-.021f,.005f,-.049f)},triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0}};
                    mesh.RecalculateNormals();
                    return mesh;
                });
                var piece=Draw(thrower.transform,"Crystal splinter",shape,i%2==0?"Shard":"Steel",positions[i]);
                piece.localScale=P(.44f+.207f*(i%4),1,1.28f-.3f*(i%3));
                thrower.shards[i]=piece;
            }
            return thrower;
        }
    }
}
