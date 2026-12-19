using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        AshtrayController BuildAshtray(Transform parent)
        {
            var tray = Group(parent,"Ashtray",P(-6.145f,.007f,1.235f));
            var action = tray.gameObject.AddComponent<AshtrayController>();
            var bowl = Group(tray,"Enamel and ash");

            // Cut four shallow rests into the lip of an old pressed ashtray.
            var shape = Shape("Notched enamel",() =>
            {
                Mesh mesh = WatchMeshes.Lathe(100,new Vector2(0,0),new Vector2(.51f,0),
                    new Vector2(.554f,.036f),new Vector2(.69f,.29f),new Vector2(.692f,.322f),
                    new Vector2(.655f,.35f),new Vector2(.551f,.35f),new Vector2(.506f,.32f),
                    new Vector2(.413f,.133f),new Vector2(.364f,.109f),new Vector2(0,.109f));
                var points = mesh.vertices;
                for (int i=0; i<points.Length; ++i)
                {
                    if (points[i].y < .25f) continue;
                    float a = Mathf.Atan2(points[i].x,points[i].z) + 38 * Mathf.Deg2Rad;
                    points[i].y -= .088f * Mathf.Clamp01(1 - 14*Mathf.Pow(Mathf.Sin(2*a),2));
                }
                mesh.vertices = points;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            });
            Draw(bowl,"Notched lip",shape,"Lamp enamel");
            Wire(bowl,"Foot ring","Iron",P(0,.046f,0),.55f,.019f,48);
            Disk(bowl,"Soot","Silk",P(0,.113f,0),.383f,.012f,.003f,40);
            for (int i=0;i<4;i++)
            {
                int k=i;
                Engrave(bowl,"Nickel rim "+i,"Steel",P(0,.353f,0),g =>
                    g.Arc(.641f,.018f,-29+90*k,43+90*k,default,20));
            }
            var random = new System.Random(147);
            for (int i=0;i<63;i++)
            {
                float distance = .365f*Mathf.Sqrt((float)random.NextDouble());
                var pos = At(random.Next(360),distance,.121f+.019f*(1-distance/.365f));
                var flake = Disk(bowl,"Ash",i%5==1 ? "Bone" : i%2==0 ? "Iron" : "Wool",
                    pos,.029f,.019f,.004f,6,P(random.Next(-31,32),random.Next(179),random.Next(-25,25)));
                flake.localScale = P(.52f+.14f*(i%7),.68f,.65f+.29f*(i%5));
            }
            Fuse(bowl,"Ashtray");
            ShadeBelow(tray,Vector3.zero,.823f,.775f);
            var stub = action.stub = Group(tray,"Cigarette end",P(.115f,.234f,-.124f));
            stub.localRotation = Quaternion.Euler(0,-38,0)*Quaternion.Euler(80,0,0);
            var paper = Group(stub,"Creased paper");
            Disk(paper,"Paper","Paper",P(0,.425f,0),.074f,.674f,.007f,19);
            Disk(paper,"Tobacco","Sepia",P(0,.762f,0),.064f,.007f,.002f,15);
            Disk(paper,"Burn line","Amber",P(0,.097f,0),.077f,.094f,.009f,18);
            Disk(paper,"Char","Ink",P(0,.034f,0),.079f,.084f,.011f,16);
            Disk(paper,"Ash cap","Iron",P(0,-.013f,0),.074f,.058f,.016f,12);
            for (int i=0;i<10;i++)
            {
                var end = At(36*i,.068f,.093f+.032f*Mathf.Sin(3.43f*i));
                Disk(paper,"Singe",i%2==0?"Coffee":"Sepia",end,.012f,.103f,.003f,6);
            }
            for (int i=0;i<14;i++)
            {
                Vector3 chip = At(i*25.71f,.076f,.037f+.025f*Mathf.Sin(i*2.7f));
                Disk(paper,"Flake",i%3==0?"Iron":"Ink",chip,.016f,.038f+i%4*.009f,.004f,6,P(i*16,0,9));
            }
            Fuse(paper,"Burnt paper");
            action.ember = Disk(stub,"Ember","Lacquer",P(0,.041f,0),.083f,.05f,.009f,18)
                .GetComponent<MeshRenderer>();

            var ash = Group(tray,"Crushed tip",P(-.055f,.152f,.051f));
            Disk(ash,"Cinder","Ink",Vector3.zero,.132f,.041f,.011f,12).localScale = P(1.17f,1,.75f);
            for (int i=0;i<8;i++)
                Disk(ash,"Crumb","Iron",At(47*i,.115f,.016f),.034f,.028f,.006f,7,P(i*21,i*37,0));
            Fuse(ash,"Crushed tip");
            action.ashes = ash.gameObject;
            action.ashes.SetActive(false);

            var wisp = Shape("Smoke sheet",() =>
            {
                var mesh = new Mesh {
                    vertices = new[] { P(-.626f,0,0), P(.626f,0,0), P(.626f,2.38f,0), P(-.626f,2.38f,0) },
                    uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                    triangles = new[] { 0,2,1,0,3,2 }
                };
                mesh.RecalculateBounds();
                return mesh;
            });
            action.smoke = Draw(tray,"Smoke",wisp,"Tobacco smoke",stub.localPosition+P(0,.036f,0),
                P(0,-32,0)).GetComponent<MeshRenderer>();
            action.smoke.shadowCastingMode = ShadowCastingMode.Off;
            action.target = Hit(tray,Part.Ashtray,"Put out the cigarette",P(0,.217f,0),
                P(1.39f,.48f,1.39f),1,38,null,paper);
            return action;
        }
    }
}
