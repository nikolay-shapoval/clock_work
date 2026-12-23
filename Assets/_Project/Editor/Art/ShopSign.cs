using UnityEngine;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void ShopSign(Transform bench)
        {
            var board = Group(bench,"Gyumri sign",P(.033f,.735f,3.966f),P(19,-4,-1.7f));
            Box(board,"Frame","Iron",Vector3.zero,P(3.485f,1.386f,.103f),.034f,.024f);
            Box(board,"Faded enamel","Bone",P(0,0,-.055f),P(3.43f,1.341f,.026f),.019f,.009f);
            var face = Group(board,"Paint",P(0,0,-.072f),P(-90,0,0));
            Engrave(face,"Clock shop border","Lacquer",Vector3.zero,p =>
            {
                p.Frame(3.312f,1.21f,.048f,.021f);
                var c = P(-1.133f,0,.001f);
                p.Arc(.372f,.052f,0,360,c,50);
                p.Ticks(.316f,.064f,.021f,12,1,c);
                p.Stroke(.041f,c+P(-.168f,0,.107f),c,c+P(.139f,0,.195f));
            });
            // Hand-painted Armenian lettering. Keep the shop's own lettering on both language settings.
            Engrave(face,"ԺԱՄԱԳՈՐԾ","Lacquer",P(-.59f,0,.356f),p =>
            {
                Vector3 V(float x,float y) => P(x*.00344f,0,-y*.00427f);
                void Paint(params float[] points)
                {
                    var path = new Vector3[points.Length/2];
                    for(int i=0;i<points.Length;i+=2) path[i/2] = V(points[i],points[i+1]);
                    p.Stroke(.039f,path);
                }
                // Ժ
                Paint(70,23,29,23,18,24,10,28,5,35,3,44,4,54,9,62,18,67,30,67,
                    40,63,46,54,48,41,48,0);
                void Ayb(float x)
                {
                    Paint(x,0,x,43,x+2,54,x+7,62,x+15,66,x+27,67,x+37,64,x+44,57,x+47,47,x+47,0);
                    Paint(x+27,49,x+37,58,x+53,68);
                }
                Ayb(86);
                // Մ
                Paint(165,0,165,44,167,54,172,62,181,66,192,67,202,64,209,58,212,48,212,4,230,4);
                Ayb(245);
                // Գ Ո Ր Ծ
                Paint(382,44,341,44,330,41,323,34,321,25,322,16,327,8,334,4,345,2,356,4,
                    363,9,367,16,369,27,369,70);
                Paint(404,70,404,24,406,14,411,7,418,3,429,2,440,4,448,11,451,21,451,70);
                Paint(478,70,478,24,480,14,485,7,492,3,503,2,514,4,521,10,525,18,526,30);
                Paint(552,0,552,15,577,15,591,18,601,23,606,30,608,42,606,53,600,61,590,66,
                    579,67,568,65,559,59,554,50,552,39,554,28,560,16,569,8,580,3,594,2,609,6);
            });
            var caption = Letter(face,"Service","WATCH REPAIR",sans,.286f,P(.467f,.001f,-.265f),"263D43",2.26f);
            caption.characterSpacing=4;
            foreach (int i in new[]{-1,1})
            foreach (int j in new[]{-1,1})
                Disk(face,"Rivet","Iron",P(i*1.596f,.003f,j*.546f),.036f,.013f,.004f,16);
            Fuse(board,"Shop sign");
            ShadeBelow(bench,P(.04f,.008f,3.72f),2.34f,.369f,-4,true);
        }
    }
}
