using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        void Dust()
        {
            var t = Group(null,"Sunlit dust",P(-.94f,1.41f,.842f),P(-87,0,0));
            var motes = t.gameObject.AddComponent<ParticleSystem>();
            motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 145;
            main.duration = 19;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9,16);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.016f,.068f);
            main.startSize = new ParticleSystem.MinMaxCurve(.009f,.04f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1,1,1,.39f),Color.white);
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = P(8.1f,6.8f,2.25f);
            var emissions = motes.emission;
            emissions.rateOverTime = 10;
            var noise = motes.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
            noise.strength = .092f;
            noise.frequency = .45f;
            noise.scrollSpeed = .12f;
            var fade = motes.colorOverLifetime;
            fade.enabled = true;
            var ramp = new Gradient();
            ramp.SetKeys(new [] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new [] {new GradientAlphaKey(0,0), new GradientAlphaKey(1,.18f),
                    new GradientAlphaKey(1,.8f),new GradientAlphaKey(0,1)});
            fade.color = ramp;
            var renderer = t.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Special("Motes","Dust");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void PoolOfLight(Transform lamp)
        {
            Special("Halo","Lamp Glow").SetColor("_Tint",new Color(1,.65f,.23f,.42f));
            Special("Lamplight","Lamp Glow").SetColor("_Tint",new Color(1,.61f,.25f,.17f));
            var core = Glaze(lamp,"Diffuser","Halo",P(-1.028f,1.762f,-.55f),1);
            core.localScale = P(1.37f,1,.648f);
            core.localEulerAngles = P(-45,0,0);
            var halo = Glaze(lamp,"Spill","Lamplight",P(-1.21f,1.191f,-.617f),1);
            halo.localScale = P(2.012f,1,1.475f);
            halo.localEulerAngles = P(-45,0,0);
        }
    }
}
