using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        static TVChannel Preset(string key, string name, string video, Reception signal,
            string live = null, string localTitle = null, bool preferMediaSource = false)
        {
            string path = Root + "/Settings/Television/" + key + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<TVChannel>(path);
            if (saved) return saved;
            var channel = ScriptableObject.CreateInstance<TVChannel>();
            channel.station = name;
            channel.signal = signal;
            channel.streamUrl = live;
            channel.browserOnly = !string.IsNullOrEmpty(live);
            channel.preferMediaSource = preferMediaSource;
            channel.fallbackTitle = localTitle;
            if (video != null) channel.fallbackVideo = "Television/" + video + ".mp4";
            AssetDatabase.CreateAsset(channel,path);
            return channel;
        }

        // Rounded escutcheons and signs are cut in the vertical plane.
        Transform Plate(Transform t,string name,string mat,Vector3 centre,Vector3 size,float rounding=.035f,
            float chamfer=.008f) =>
            Box(t,name,mat,centre,P(size.x,size.z,size.y),rounding,chamfer,P(-90,0,0));

        TVController BuildReceiver()
        {
            var set = Group(foyer,"Electron 51",P(5.914f,5.25f,4.432f),P(0,21,0));
            var tv = set.gameObject.AddComponent<TVController>();
            tv.sound = opening.sound;
            tv.channels = new[] {
                Preset("01 News","ВЕСТИ","News",Reception.VeryWeak),
                Preset("02 Song of the Year","ПЕСНЯ ГОДА","SongOfTheYear",Reception.VeryWeak),
                Preset("03 Gangster Petersburg","БАНДИТСКИЙ ПЕТЕРБУРГ","GangsterPetersburg",Reception.VeryWeak),
                Preset("04 Chanson of the Year","ШАНСОН ГОДА","ChansonOfTheYear",Reception.VeryWeak),
                Preset("05 Nibiru","НИБИРУ","Nibiru",Reception.VeryWeak),
                Preset("06 Duduk","ДУДУК","Duduk",Reception.VeryWeak),
                Preset("07 Advertisements","РЕКЛАМА","Advertisements",Reception.VeryWeak)
            };
            tv.picture.staticNoise = 1.35f;
            tv.picture.scanlines = 1.3f;
            tv.picture.colourBleed = 1.35f;
            tv.picture.tearing = 1.15f;
            tv.picture.roll = 1.2f;
            tv.picture.flicker = 1.2f;
            tv.picture.dropouts = .85f;
            var box = Group(set,"Television cabinet");
            BuildConsoleHousing(tv,box);
            var up = P(-90,0,0);
            tv.pilot = Disk(set,"On air","Guide",P(1.634f,-1.265f,-1.273f),.055f,.071f,.01f,20,up)
                .GetComponent<MeshRenderer>();
            var tube = Draw(set,"Curved tube",Shape("CRT surface",PictureTube),"Picture tube",P(-.394f,.058f,-1.355f));
            tv.screen = tube.GetComponent<MeshRenderer>();
            tv.screen.shadowCastingMode = ShadowCastingMode.Off;
            tv.channelLabel = Letter(set,"Channel","",sans,.201f,P(-1.096f,1.013f,-1.524f),"BDFFCD",1.568f);
            tv.statusLabel = Letter(set,"Reception","",sans,.281f,P(-.394f,.1f,-1.548f),"F5F7C8",2.84f);
            foreach (var t in new[]{tv.channelLabel,tv.statusLabel})
            {
                t.transform.localEulerAngles = Vector3.zero;
                t.gameObject.SetActive(false);
            }
            var spill = Group(set,"Phosphor light",P(-.42f,0,-1.623f));
            tv.spill = spill.gameObject.AddComponent<Light>();
            tv.spill.type = LightType.Point;
            tv.spill.color = Colour("89BEFD");
            tv.spill.range = 4;
            Special("Phosphor","Lamp Glow").SetColor("_Tint",new Color(.23f,.48f,.78f,.127f));
            var glow = Glaze(spill,"Glass reflection","Phosphor",Vector3.zero,1);
            glow.localScale=P(3.81f,1,2.92f);
            glow.localEulerAngles=up;
            tv.halo = glow.gameObject;
            return tv;
        }

        internal void BuildConsoleHousing(TVController tv,Transform box)
        {
            Plate(box,"Cabinet","TV bakelite",P(0,0,0),P(4.786f,3.396f,2.214f),.228f,.091f);
            Plate(box,"Back","Charcoal ABS",P(0,0,1.1f),P(4.32f,3.09f,.242f),.13f,.073f);
            Plate(box,"Moulding","TV trim",P(0,0,-1.088f),P(4.697f,3.319f,.128f),.19f,.048f);
            Plate(box,"Fascia","Dark rail",P(0,0,-1.153f),P(4.612f,3.241f,.095f),.158f,.031f);
            Plate(box,"Bezel","Charcoal ABS",P(-.394f,.038f,-1.221f),P(3.621f,2.895f,.171f),.274f,.077f);
            Plate(box,"Reveal","Iron",P(-.394f,.049f,-1.299f),P(3.503f,2.733f,.096f),.24f,.024f);
            Plate(box,"Selector","TV trim",P(1.817f,.056f,-1.214f),P(.729f,2.935f,.062f));
            var up = P(-90,0,0);
            for (int i=0;i<2;++i)
            {
                for (int k=-1;k<=1;k+=2)
                    Box(box,"Foot","Silk",P(1.848f*k,-1.768f,i*1.4f-.686f),P(.364f,.167f,.388f),.059f);
            }
            for(int i=0;i<12;i++)
                Plate(box,"Speaker grille","Ebony",P(1.823f,-.161f-.081f*i,-1.253f),P(.568f,.047f,.024f),.014f);
            for(int i=0;i<19;++i)
                Box(box,"Vent","Ink",P(2.389f,.419f,-.87f+.09f*i),P(.017f,1.472f,.047f));
            Disk(box,"Antenna","Silk",P(0,1.723f,.08f),.305f,.154f,.038f);
            Rod(box,"Aerial A","Steel",.023f,P(.076f,1.718f,.08f),P(1.432f,3.062f,.28f));
            Rod(box,"Aerial B","Steel",.018f,P(-.07f,1.718f,.08f),P(-1.362f,3.581f,.15f));
            AgeCabinet(box);
            Fuse(box,"Console TV");
            WearBadge(box);
            Hit(box,Part.TVCabinet,"Television cabinet",P(0,0,-1.01f),P(4.786f,3.396f,.85f),-2,0);
            var set = tv.transform;
            tv.controls = set.gameObject.AddComponent<TelevisionControls>();
            tv.controls.receiver = tv;
            tv.controls.channelKnob = Group(set,"Channel dial",P(1.817f,1.07f,-1.308f));
            tv.controls.volumeKnob = Group(set,"Volume dial",P(1.817f,.32f,-1.308f));
            BuildWornDial(tv.controls.channelKnob,false,0);
            BuildWornDial(tv.controls.volumeKnob,false,1);
            Hit(tv.controls.channelKnob,Part.TVTuner,"Television tuning",Vector3.zero,P(.65f,.65f,.34f),5,16);
            Hit(tv.controls.volumeKnob,Part.TVVolume,"Television volume",Vector3.zero,P(.65f,.65f,.34f),5,16);
            tv.controls.powerButton = Group(set,"TV power switch",P(1.933f,-1.268f,-1.289f));
            Plate(tv.controls.powerButton,"Push switch","Worn dark plastic",Vector3.zero,P(.262f,.153f,.159f),.034f);
            Engrave(tv.controls.powerButton,"Worn TV power","Rubbed plastic",P(0,0,-.08f),
                g => {g.Stroke(.017f,P(-.086f,0,.044f),P(.075f,0,.049f));g.Stroke(.009f,P(-.10f,0,-.024f),P(-.05f,0,.03f));},up);
            Hit(tv.controls.powerButton,Part.TVPower,"Power",Vector3.zero,P(.42f,.32f,.24f),5,17);
        }

        static Mesh PictureTube()
        {
            const int w=24,h=18;
            var v = new Vector3[(w+1)*(h+1)];
            var uv = new Vector2[v.Length];
            var indices = new int[w*h*6];
            for(int y=0;y<=h;y++)
            for(int x=0;x<=w;x++)
            {
                float u=(float)x/w, t=(float)y/h, a=u*2-1, b=t*2-1;
                int i=y*(w+1)+x;
                v[i] = P(a*1.691f*(1-.025f*b*b),b*1.288f*(1-.032f*a*a),-.152f*(1-a*a)*(1-b*b));
                uv[i] = new Vector2(u,t);
                if (y==h || x==w) continue;
                int k=6*(y*w+x);
                indices[k]=i; indices[k+1]=i+w+1; indices[k+2]=i+1;
                indices[k+3]=i+1; indices[k+4]=i+w+1; indices[k+5]=i+w+2;
            }
            var mesh = new Mesh {vertices=v,uv=uv,triangles=indices};
            mesh.RecalculateNormals();
            return mesh;
        }

        RemoteController BuildRemote()
        {
            var rc = Group(foyer,"Television remote").gameObject.AddComponent<RemoteController>();
            rc.receiver = opening.television;
            var seat = Group(rc.transform,"On the mat",P(-.04f,.179f,.328f),P(0,-12,0));
            rc.shelf = Group(rc.transform,"Rest beside the letter",P(-6.37f,.112f,-.77f),P(0,15,0));
            var body = Group(rc.transform,"Handset",seat.position,seat.eulerAngles);
            var casing = Group(body,"Case");
            Box(casing,"Housing","Charcoal ABS",Vector3.zero,P(.943f,.208f,2.174f),.147f,.061f);
            Box(casing,"Seam","Silk",P(0,.005f,0),P(.946f,.019f,2.178f),.147f,.007f);
            Box(casing,"Button well","Iron",P(0,.107f,.199f),P(.844f,.022f,1.597f),.125f,.006f);
            Box(casing,"Infrared","Ruby",P(0,0,1.087f),P(.32f,.11f,.058f),.01f);
            for(int i=0;i<4;i++) Box(casing,"Grip","Rubber keys",P(0,.106f,-.91f+i*.049f),P(.57f,.017f,.018f));
            Letter(casing,"Manufacturer","ТВ  •  5",sans,.101f,P(0,.117f,-.659f),"D4C9AD",.663f);
            Fuse(casing,"Remote casing");
            var item = Hit(body,Part.Remote,"Pick up the remote",Vector3.zero,P(.98f,.214f,2.18f),0,24,null,casing);
            rc.body = Movable(item,seat,1f);
            rc.caps = new Transform[5];
            string[] hints = {"Power","Volume down","Volume up","Previous channel","Next channel"};
            string[] captions = {"","VOL-","VOL+","CH-","CH+"};
            for (int i=0;i<5;i++)
            {
                bool power = i==0;
                float x = power ? 0 : (i%2==1?-.202f:.202f);
                float z = power ? .71f : i<3 ? -.321f : .171f;
                var cap = Group(body,"Key "+i,P(x,.152f,z));
                rc.caps[i] = cap;
                if (power)
                {
                    Disk(cap,"Red switch","Lacquer",Vector3.zero,.191f,.121f,.028f);
                    Engrave(cap,"Power symbol","Porcelain",P(0,.061f,0),g=>{
                        g.Arc(.094f,.022f,36,324,default,36);
                        g.Stroke(.022f,P(0,0,.138f),P(0,0,.013f));
                    });
                }
                else
                {
                    Box(cap,"Keycap",i<3?"Steel sash":"Rubber keys",Vector3.zero,P(.354f,.112f,.352f),.104f,.037f);
                    Letter(cap,"Function",captions[i],sans,.133f,P(0,.058f,0),"FFFAE3",.39f);
                }
                WearRemoteCap(cap,i);
                Hit(cap,(Part)((int)Part.Power+i),hints[i],P(0,.049f,0),P(.385f,.16f,.413f),8,13);
            }
            return rc;
        }
    }
}
