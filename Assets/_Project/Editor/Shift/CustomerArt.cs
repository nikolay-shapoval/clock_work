using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void DressCustomer(VisitorController v, Client client)
        {
            if (client == Client.Gagik) return;
            var head = v.head;
            bool woman = client == Client.Nina || client == Client.Seda;
            var clothes = v.chest.Find("Wool overcoat");
            string coat = client switch
            {
                Client.Nina => "Jersey", Client.Gia => "Leather", Client.Seda => "Dark rail", _ => "Wool"
            };
            foreach (var r in v.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.sharedMaterial == materials["Coat"]) r.sharedMaterial = materials[coat];
                else if (r.sharedMaterial == materials["Lapel"]) r.sharedMaterial = materials[client == Client.Gia ? "Ebony" : coat];
                else if (client == Client.Astafiy && r.sharedMaterial == materials["Hair"])
                    r.sharedMaterial = materials["Silver hair"];
            }
            var detail = Group(head,"Headwear");
            if (woman)
            {
                v.chest.localScale = P(.876f,.959f,.946f);
                head.localScale = P(1.046f,.927f,1);
                var colour = client == Client.Nina ? "Linen" : "Hair";
                Oval(detail,"Parting",colour,P(0,.81f,.15f),P(.941f,.556f,.963f),P(-13,0,0));
                for (int j=-1;j<=1;j+=2)
                    Oval(detail,"Fold",colour,P(j*.796f,-.009f,.048f),P(.221f,.951f,.627f),P(0,0,j*6));
            }
            if (client == Client.Nina)
            {
                for (int i=-1;i<=1;i+=2)
                {
                    Rod(detail,"Kerchief "+i,"Linen",.132f,P(i*.871f,-.246f,-.247f),P(i*.679f,-.724f,-.482f),P(i*.273f,-1.062f,-.518f),P(0,-1.085f,-.628f));
                    Oval(detail,"Knot","Linen",P(.207f*i,-1.221f,-.724f),P(.179f,.354f,.116f),P(0,0,38*i));
                    Wire(detail,"Spectacles","Brass",P(.344f*i,.063f,-.844f),.239f,.024f,36,P(90,0,0));
                }
                Rod(detail,"Nose piece","Brass",.023f,P(-.108f,.081f,-.846f),P(0,.13f,-.881f),P(.108f,.081f,-.846f));
            }
            if (client == Client.Gia)
            {
                head.localScale = P(.932f,1.028f,1);
                for (int i=-3;i<=3;i++)
                    Oval(detail,"Curls","Hair",P(.216f*i,.936f+.172f*Mathf.Cos(i),-.288f),P(.273f,.368f,.392f),P(0,-11*i,-22));
                var keys = Group(v.toss.fingers,"Van keys",P(.137f,-.12f,-.135f));
                Wire(keys,"Keyring","Steel",Vector3.zero,.176f,.026f,26,P(90,0,0));
                for(int i=-1;i<=1;i++)
                {
                    var key = Group(keys,"Van key",P(0,-.186f,-.028f*i),P(0,0,i*31));
                    Disk(key,"Bow","Brass",Vector3.zero,.089f,.036f,.009f,19,P(90,0,0));
                    Box(key,"Blade","Steel",P(0,-.198f,0),P(.047f,.286f,.026f));
                    Box(key,"Teeth","Steel",P(.039f,-.282f,0),P(.082f,.069f,.026f));
                }
                Fuse(keys,"Keys");
                for (int i=-1;i<=1;i+=2)
                    Disk(clothes,"Snap fastener","Tin",P(i*.592f,.847f,-.793f),.051f,.059f,.006f,16,P(90,0,0));
            }
            if (client == Client.Seda)
            {
                Oval(detail,"Bun","Hair",P(.446f,1.26f,.307f),P(.537f,.537f,.566f));
                for (int j=-1;j<=1;j+=2) Oval(detail,"Pearl","Bone",P(.778f*j,-.396f,-.421f),P(.051f,.067f,.059f));
                Rod(v.pay.wrist,"Cotton thread","Lacquer",.014f,P(.129f,0,0),P(.281f,-.149f,-.092f),
                    P(.257f,-.48f,-.157f),P(.349f,-.557f,-.14f));
            }
            if (client == Client.Astafiy)
            {
                head.localScale = P(1.11f,1.017f,1.04f);
                v.pay.wrist.localScale = v.toss.wrist.localScale = Vector3.one*1.2f;
                Oval(detail,"Wool hat","Olive paint",P(0,.841f,0),P(.928f,.665f,.952f));
                Disk(detail,"Folded brim","Wool",P(0,.612f,0),.972f,.335f,.071f,44);
                for (int i=-1;i<=1;i+=2)
                    Oval(detail,"Whiskers","Silver hair",P(i*.144f,-.397f,-.78f),P(.263f,.116f,.091f),P(0,0,-18*i));
            }
            Fuse(detail,"Headwear "+client);
        }
    }
}
