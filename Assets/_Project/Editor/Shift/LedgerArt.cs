using TMPro;
using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        TextMeshPro Ink(Transform parent,string name,float x,float z,float height,float width,
            bool left=false,float y=.012f,bool print=false)
        {
            var label = Letter(parent,name,"",print ? sans : pen,height,P(x,y,z),"142F59",width);
            label.enableAutoSizing = true;
            label.fontSizeMax = height*10;
            label.fontSizeMin = height*6.2f;
            if (left) label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        OrderLedger OrderBook(Transform bench)
        {
            var book = Group(bench,"Order book",P(4.427f,.006f,-.403f),P(0,8,0));
            var ledger = book.gameObject.AddComponent<OrderLedger>();
            var pages = Group(book,"Exercise book");
            Box(pages,"Cover","Panel",P(0,.054f,0),P(2.139f,.108f,2.974f),.051f,.009f);
            Box(pages,"Sheets","Work log",P(.015f,.132f,.005f),P(2.06f,.096f,2.871f),.021f,.005f);
            Box(pages,"Binding","Tin",P(-1.013f,.108f,0),P(.156f,.203f,2.944f),.053f,.036f);
            var prior = Group(pages,"Yesterday",P(.071f,.182f,.012f),P(0,-2,0));
            Box(prior,"Old page","Work log",Vector3.zero,P(1.991f,.009f,2.854f),.021f,.003f);
            string[] old = { "Ани     стекло", "Гагик    рем.", "Севак   ось", "Арам   завод", "Роза    рем." };
            for(int i=0;i<5;i++)
                Letter(prior,"Yesterday's orders",old[i],pen,.158f,P(-.192f,.007f,.72f-.31f*i),"223B70",1.37f,1-i);
            Engrave(prior,"Collected orders","Ballpoint",P(-.12f,.009f,0),p=>{
                p.Stroke(.009f,P(-.653f,0,.691f),P(.364f,0,.749f));
                p.Stroke(.012f,P(-.621f,0,.035f),P(.213f,0,.161f));
            });
            Box(pages,"Fresh sheet","Work log",P(.033f,.195f,0),P(2.006f,.009f,2.874f),.012f,.002f);
            Engrave(pages,"Squared paper","Grid paper",P(0,.201f,0),g =>
            {
                for (int i=-7;i<=8;i++) g.Stroke(.0026f,P(.124f*i,0,-1.42f),P(.124f*i,0,1.416f));
                for (int j=-11;j<=11;j++) g.Stroke(.0026f,P(-.937f,0,.124f*j),P(1.034f,0,.124f*j));
            });
            Engrave(pages,"Ledger margin","Lacquer",P(.601f,.202f,0),g=>
                g.Stroke(.007f,P(0,0,-1.42f),P(0,0,1.089f)));
            Fuse(pages,"Fresh ledger");
            ledger.book = Hit(book,Part.Ledger,"",P(.021f,.16f,0),P(2.15f,.24f,2.945f),0,29,null,pages);
            ledger.heading = Ink(book,"Shift date",.041f,1.237f,.178f,1.87f,false,.21f);
            ledger.total = Ink(book,"Cash total",-.02f,-1.202f,.178f,1.83f,false,.21f);
            ledger.rows = new OrderLedger.Row[5];
            for (int i=0;i<5;i++)
            {
                var row = ledger.rows[i] = new OrderLedger.Row();
                var strip = Group(book,"Order "+(48+i),P(.044f,.207f,.887f-i*.417f));
                var marker = Box(strip,"Rule","Grid paper",P(0,-.002f,-.196f),P(1.878f,.002f,.009f),.001f,.0003f);
                row.paper = Hit(strip,Part.Row1+i,"",Vector3.zero,P(1.954f,.065f,.407f),4,12,null,marker);
                row.owner = Ink(strip,"Job and owner",-.240f,.123f,.136f,1.37f,true);
                row.description = Ink(strip,"Symptom",-.24f,-.005f,.124f,1.37f,true);
                row.repair = Ink(strip,"Service",-.274f,-.125f,.118f,1.284f,true);
                row.cost = Ink(strip,"Rubles",.761f,.072f,.165f,.37f);
                row.paid = Ink(strip,"Paid",.754f,-.088f,.131f,.378f);
                row.check = Group(strip,"Checked",P(.432f,.012f,-.098f));
                Engrave(row.check,"Service complete","Ballpoint",Vector3.zero,g=>
                    g.Stroke(.016f,P(-.056f,0,.012f),P(-.012f,0,-.044f),P(.068f,0,.072f)));
                row.strike = Group(strip,"Collected",P(-.925f,.016f,0));
                Engrave(row.strike,"Ruled through","Ballpoint",Vector3.zero,g=>
                    g.Stroke(.012f,P(0,0,-.076f),P(.96f,0,-.011f),P(1.72f,0,.083f),P(1.884f,0,.074f)));
                row.strike.localScale = P(.001f,1,1);
                row.strike.gameObject.SetActive(false);
                row.check.gameObject.SetActive(false);
            }
            var biro = Group(book,"Ballpoint",P(-.762f,.269f,-1.327f),P(0,88,0));
            ledger.tip = biro;
            Disk(biro,"Nib","Steel",P(0,0,.056f),.019f,.103f,.011f,12,P(90,0,0));
            Disk(biro,"Socket","Ballpoint",P(0,0,.121f),.041f,.097f,.007f,16,P(90,0,0));
            Disk(biro,"Barrel","Bone",P(0,0,.769f),.055f,1.243f,.008f,8,P(90,0,0));
            Disk(biro,"Cap","Ballpoint",P(0,0,1.453f),.068f,.513f,.017f,18,P(90,0,0));
            Box(biro,"Clip","Ballpoint",P(0,.063f,1.413f),P(.053f,.037f,.48f));
            Disk(biro,"End","Steel",P(0,0,1.664f),.058f,.049f,.006f,16,P(90,0,0));
            Fuse(biro,"Ballpoint");
            ledger.pen = Hit(biro,Part.Pen,"",P(0,0,.857f),P(.26f,.17f,1.84f),6,20);
            ShadeBelow(book,P(0,0,0),1.417f,1.944f,0,true);
            MakeReceipts(bench,ledger);
            MakeBoxes(bench,ledger);
            return ledger;
        }

        void MakeReceipts(Transform bench, OrderLedger ledger)
        {
            ledger.landing = Group(bench,"Incoming watch anchor",P(-.09f,.044f,2.78f));
            var stack = Group(bench,"Claim checks",P(-1.276f,.025f,2.72f),P(0,-84,0));
            Box(stack,"Book","Receipt paper",Vector3.zero,P(1.423f,.036f,.645f),.019f,.008f);
            var slip = ledger.receipt = Group(stack,"Duplicate receipt",P(0,.026f,0));
            Box(slip,"Slip","Receipt paper",Vector3.zero,P(1.411f,.013f,.621f),.006f,.002f);
            ledger.shop = Ink(slip,"Gyumri",-.297f,.13f,.105f,.666f,false,.014f,true);
            ledger.number = Ink(slip,"Ticket",.289f,.13f,.134f,.551f,false,.014f,true);
            ledger.signature = Ink(slip,"Master",0,-.102f,.11f,1.214f,false,.014f,true);
            foreach (var label in new[]{ledger.shop,ledger.number,ledger.signature})
                label.color = Colour("504D46");
            ledger.ticket = Group(bench,"Counterfoil");
            Box(ledger.ticket,"Paper","Receipt paper",Vector3.zero,P(1.617f,.019f,.772f),.036f,.006f);
            ledger.ticketNumber = Ink(ledger.ticket,"Ticket number",0,0,.31f,1.416f,false,.019f,true);
            ledger.ticketNumber.color = Colour("504D46");
            ledger.ticket.gameObject.SetActive(false);
        }

        void MakeBoxes(Transform bench, OrderLedger ledger)
        {
            var tray = Group(bench,"Customer boxes",P(-7.467f,.01f,3.546f),P(0,8,0));
            Box(tray,"Label","Paper",P(0,.281f,-.988f),P(1.286f,.264f,.017f));
            Letter(tray,"Contents","Orders",pen,.192f,P(0,.283f,-.999f),"304579",1.16f)
                .transform.localRotation = Quaternion.identity;
            for (int i=0;i<5;i++)
            {
                var row = ledger.rows[i];
                var slot = Group(tray,"Box "+(48+i),P(.941f*(i%3-1),.491f,i<3?-.411f:.411f));
                var lining = Group(slot,"Removable lining");
                Box(lining,"Pressed card","Card",Vector3.zero,P(.873f,.109f,.751f),.048f,.018f);
                Box(lining,"Felt","Felt",P(0,.062f,0),P(.811f,.022f,.694f),.046f,.008f);
                for (int side=-1;side<=1;side+=2)
                    Box(lining,"Edge","Tin",P(side*.419f,.067f,0),P(.038f,.099f,.727f));
                Fuse(lining,"Box lining");
                row.box = Hit(slot,Part.Box1+i,"",P(0,.136f,0),P(.91f,.298f,.763f),4,19,null,lining);
                row.rest = Group(slot,"Movement",P(0,.075f,.064f));
                row.boxTag = Group(slot,"Counterfoil",P(-.015f,.117f,-.326f),P(-23,0,0));
                Box(row.boxTag,"Torn slip","Receipt paper",Vector3.zero,P(.728f,.012f,.198f));
                Letter(row.boxTag,"Number","№ "+(48+i).ToString("000"),sans,.144f,P(-.041f,.012f,0),"24365C",.522f);
                row.boxCheck = Group(row.boxTag,"Checked",P(.25f,.011f,0));
                Engrave(row.boxCheck,"Done tick","Ballpoint",Vector3.zero,g=>
                    g.Stroke(.019f,P(-.065f,0,.017f),P(-.018f,0,-.044f),P(.065f,0,.064f)));
                row.boxCheck.gameObject.SetActive(false);
                row.boxTag.gameObject.SetActive(false);
            }
        }
    }
}
