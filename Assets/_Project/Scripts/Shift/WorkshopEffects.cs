using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute
{
    // A few world-space flecks at points of contact. The shift advances their
    // clock explicitly so a frozen catch, pause and automatic replay agree.
    sealed class WorkshopEffects
    {
        readonly TVController receiver;
        readonly ServiceWindowController hatch;
        readonly DeskScratchController desk;
        readonly ParticleSystem dust, drift, fibres, snow;
        readonly System.Random random = new System.Random(4819);
        const float FirstChip = .075f;
        float settled = 1, angle, untilChip = FirstChip;

        public WorkshopEffects(Transform parent, OpeningSequenceController opening, DeskScratchController scratches)
        {
            receiver = opening.television;
            hatch = opening.hatch;
            desk = scratches;
            var material = Resources.Load<Material>("Workshop flecks");
            dust = Emitter(parent,material,"Cabinet dust",12,.14f);
            snow = Emitter(parent,material,"Sill flurry",14,.18f);
            fibres = Emitter(parent,material,"Wood fibres",14,1.45f);
            var grain = new MaterialPropertyBlock();
            grain.SetFloat("_Wood",1);
            fibres.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(grain);
            var table = fibres.collision;
            table.enabled = true;
            table.type = ParticleSystemCollisionType.Planes;
            table.SetPlane(0,fibres.transform);
            table.radiusScale = .3f;
            table.bounce = .16f;
            table.dampen = .79f;

            // The cabinet still sheds fine dust without the optional local atlas.
            var sheet = Resources.Load<Texture2D>("DriftSmokeLil");
            if (sheet)
            {
                drift = Emitter(receiver.transform,material,"Dust off the vents",1,0);
                // This flipbook already animates the lift. The foot of its first
                // frame sits on the rim while the cabinet rocks underneath it.
                var main = drift.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var plume = drift.GetComponent<ParticleSystemRenderer>();
                plume.alignment = ParticleSystemRenderSpace.Local;
                plume.pivot = new Vector3(0,.46f,0);
                var frames = drift.textureSheetAnimation;
                frames.enabled = true;
                frames.numTilesX = frames.numTilesY = 4;
                frames.frameOverTime = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
                var block = new MaterialPropertyBlock();
                block.SetTexture("_Sheet",sheet);
                block.SetFloat("_Drawn",1);
                plume.SetPropertyBlock(block);
            }
            receiver.Struck += ShakeDust;
            desk.CutMade += Scrape;
        }

        public void Detach()
        {
            receiver.Struck -= ShakeDust;
            desk.CutMade -= Scrape;
        }

        static ParticleSystem Emitter(Transform parent, Material material, string name, int capacity, float gravity)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent,false);
            var ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = capacity;
            main.startSize3D = true;
            main.gravityModifier = gravity;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var fade = ps.colorOverLifetime;
            var ramp = new Gradient();
            ramp.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(1,.08f),
                    new GradientAlphaKey(.85f,.42f), new GradientAlphaKey(0,1) });
            fade.enabled = true;
            fade.color = ramp;
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());

        static void Emit(ParticleSystem ps, Vector3 position, Vector3 speed, Color colour,
            float life, float width, float height, float turn = 0, float spin = 0)
        {
            ps.Emit(new ParticleSystem.EmitParams {
                position = position, velocity = speed, startLifetime = life, startColor = colour,
                startSize3D = new Vector3(width,height,height), rotation = turn, angularVelocity = spin
            },1);
        }

        void ShakeDust(float hitX)
        {
            // Repeated strikes shake an already clean rim.
            if (settled < .36f) return;
            var cabinet = receiver.transform;
            float x = Mathf.Clamp(hitX,-1.79f,1.79f);
            if (drift && settled > .76f)
                Emit(drift,new Vector3(x,1.675f,-1.012f),Vector3.zero,
                    new Color(.93f,.83f,.7f,.23f*settled),.54f,1.55f,1.14f);
            int count = Mathf.RoundToInt(8*settled);
            settled = 0;
            for (int i=0;i<count;i++)
            {
                float size = Range(.025f,.061f);
                Emit(dust,cabinet.TransformPoint(x+Range(-.39f,.39f),1.698f,-1.005f),
                    new Vector3(Range(-.72f,.45f),Range(.29f,.92f),Range(-.87f,-.26f)),
                    new Color(1,.89f,.7f,Range(.29f,.54f)),Range(.39f,.76f),size,size);
            }
        }

        void Scrape(Vector3 a,Vector3 b)
        {
            // Space chips along the actual cut rather than emitting per frame.
            float length = Vector3.Distance(a,b);
            Vector3 direction = (b-a)/length;
            Vector3 side = Vector3.Cross(direction,Vector3.up);
            while (untilChip <= length)
            {
                float size = Range(.039f,.071f);
                Vector3 speed = side*Range(-.71f,.71f)+Vector3.up*Range(1.05f,1.75f)-direction*Range(.13f,.64f);
                Emit(fibres,a+direction*untilChip+Vector3.up*.005f,speed,
                    Color.Lerp(new Color(.3f,.17f,.08f,.88f),new Color(1,.83f,.58f,.96f),Range(0,1)),
                    Range(.43f,.74f),size,size*.4f,Range(0,180),Range(-470,470));
                untilChip += Range(.17f,.3f);
            }
            untilChip -= length;
        }

        void Flurry()
        {
            // The latch side opens first. Carry the street wind down and left,
            // below the visitor's face and out over the front edge of the sill.
            var corner = hatch.hinge.position + new Vector3(5.78f,-1.95f,0);
            for (int i=0;i<13;i++)
            {
                float size = Range(.043f,.096f);
                Emit(snow,corner+new Vector3(Range(-1.94f,0),Range(0,.84f),Range(-.19f,.17f)),
                    new Vector3(Range(-3.52f,-1.7f),Range(-.52f,.28f),Range(-3.1f,-1.54f)),
                    new Color(.87f,.95f,1,Range(.38f,.76f)),Range(.58f,1.02f),
                    size*Range(1.45f,2.6f),size,Range(-23,-8),Range(-22,12));
            }
        }

        static void Advance(ParticleSystem ps,float dt)
        {
            if (ps.particleCount > 0) ps.Simulate(dt,false,false,false);
        }

        public void Step(float dt)
        {
            settled = Mathf.Min(1,settled+dt*.49f);
            if (!desk.Active) untilChip = FirstChip;
            if (angle < .24f && hatch.Angle >= .24f) Flurry();
            angle = hatch.Angle;
            Advance(dust,dt);
            if (drift) Advance(drift,dt);
            Advance(fibres,dt);
            Advance(snow,dt);
        }
    }
}
