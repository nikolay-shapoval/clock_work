using UnityEngine;
using UnityEngine.Rendering;

namespace LastMinute
{
    // Only the player's perception advances during the catch. All motion and
    // audio cues use the same clock as the input deadline, including after Esc.
    public sealed class TimeStopController : MonoBehaviour
    {
        public ParticleSystem dust;
        public TVController receiver;
        public bool Active { get; private set; }

        static readonly int Stillness = Shader.PropertyToID("_TLMStillness");
        static readonly int CatchFocus = Shader.PropertyToID("_TLMCatchFocus");
        static readonly int CatchBeat = Shader.PropertyToID("_TLMCatchBeat");
        static readonly float[] Beats = { .18f,.867f,1.46f,1.954f,2.351f };

        Camera lens;
        Interactable watch;
        AudioManager sound;
        MeshRenderer scale;
        Mesh scaleMesh;
        Material scaleMaterial;
        Vector3 eye, pivot, travel;
        Vector2 glance;
        Quaternion orientation, orbit;
        bool resumeDust, acquired;
        float weight, hover, elapsed, returnTime;
        int nextBeat;

        // A second track lies on the same plane as the bezel, behind the bow
        // and latch. It has no collider and doesn't affect the bench's UI.
        public void Initialize(InteractionManager scene, AudioManager audio)
        {
            sound = audio;
            watch = scene[Part.Watch];
            lens = scene.view;
            var track = new GameObject("Suspended seconds",typeof(MeshFilter),typeof(MeshRenderer));
            track.SetActive(false);
            track.transform.SetParent(watch.transform,false);
            track.transform.localPosition = Vector3.up*.29f;
            scaleMesh = new Mesh { name = "Catch track" };
            scaleMesh.vertices = new[] { new Vector3(-1.5f,0,-1.5f),new Vector3(-1.5f,0,1.5f),
                new Vector3(1.5f,0,1.5f),new Vector3(1.5f,0,-1.5f) };
            scaleMesh.triangles = new[] { 0,1,2,0,2,3 };
            track.GetComponent<MeshFilter>().sharedMesh = scaleMesh;
            scale = track.GetComponent<MeshRenderer>();
            scale.shadowCastingMode = ShadowCastingMode.Off;
            scale.receiveShadows = false;
            scale.sharedMaterial = scaleMaterial = new Material(Resources.Load<Shader>("Suspended seconds"));
        }

        public void Freeze()
        {
            Active = true;
            receiver.Pause(true);
            resumeDust = dust && dust.isPlaying;
            if (resumeDust) dust.Pause();
            eye = lens.transform.position;
            orientation = lens.transform.rotation;
            pivot = watch.Centre;
            nextBeat = 0;
            acquired = false;
            hover = elapsed = 0;
            glance = Vector2.zero;
            scale.gameObject.SetActive(true);
            Shader.SetGlobalVector(CatchFocus,new Vector4(pivot.x,pivot.y,pivot.z,watch.transform.lossyScale.x));
            weight = .73f;
            Shader.SetGlobalFloat(Stillness,weight);
        }

        static float Thump(float t)
        {
            if (t <= 0 || t >= .26f) return 0;
            float x = 28*t;
            return x*Mathf.Exp(1-x);
        }

        public void FrameCatch(float age, float dt, Vector2 pointer, bool aimed)
        {
            float u = Mathf.Clamp01(age / WatchThrowController.CatchTime);
            float strength = Mathf.SmoothStep(0,1,u);
            if (nextBeat < Beats.Length && age >= Beats[nextBeat])
            {
                nextBeat++;
                sound.Heartbeat(strength);
            }
            float since = nextBeat == 0 ? -1 : age-Beats[nextBeat-1];
            float beat = Thump(since)+.52f*Thump(since-.13f);
            if (aimed && !acquired)
            {
                sound.At(VisitSound.Tink,pivot,.22f,.79f);
                acquired = true;
            }
            hover = Mathf.MoveTowards(hover,aimed ? 1:0,dt*7.5f);
            elapsed = u;
            Shader.SetGlobalVector(CatchBeat,new Vector4(u,beat,hover,Mathf.SmoothStep(0,1,age/.22f)));

            // Orbit and push along the line of sight. The projected centre is
            // invariant even on the off-axis phone camera. Only the rim grows.
            float lean = 1-Mathf.Exp(-age*4.9f);
            float advance = .148f*lean + .112f*u + .019f*hover + .008f*beat;
            float radius = Mathf.Max(1,watch.minimumRadius*InteractionManager.UIScale);
            Vector2 offset = (pointer-(Vector2)lens.WorldToScreenPoint(pivot))/radius;
            Vector2 look = Vector2.ClampMagnitude(offset,1)*(1-Mathf.SmoothStep(0,1,(offset.magnitude-1)/1.5f));
            glance = Vector2.Lerp(glance,look,1-Mathf.Exp(-10*dt));
            var turn = Quaternion.Euler(-2.2f*lean+2.6f*u+.95f*glance.y,
                3.8f*lean+4.8f*u-1.25f*glance.x,-1.1f*lean);
            orbit = orientation*turn*Quaternion.Inverse(orientation);
            travel = pivot + orbit*(eye-pivot)*(1-advance) - eye;
            lens.transform.SetPositionAndRotation(eye+travel,orbit*orientation);
            var centre = lens.WorldToScreenPoint(pivot);
            var edge = lens.WorldToScreenPoint(pivot+lens.transform.right*.85f);
            watch.minimumRadius = Mathf.Max(69,Vector2.Distance(centre,edge)/InteractionManager.UIScale);
        }

        public void Release()
        {
            Active = false;
            scale.gameObject.SetActive(false);
            if (resumeDust && dust) dust.Play();
            receiver.Pause(false);
            returnTime = 0;
            Shader.SetGlobalVector(CatchBeat,new Vector4(elapsed,0,0,0));
        }

        public void Step(float dt)
        {
            if (!Active && weight <= 0) return;
            if (!Active)
            {
                // The shared rig has just written its current pose. Ease our
                // offset out of that pose, never out of last frame's result.
                returnTime += dt;
                float mix = 1-Mathf.SmoothStep(0,1,returnTime/.30f);
                var view = lens.transform;
                view.SetPositionAndRotation(view.position+travel*mix,
                    Quaternion.Slerp(Quaternion.identity,orbit,mix)*view.rotation);
            }
            weight = Mathf.MoveTowards(weight,Active ? 1 : 0,dt*(Active ? 3f : 2.4f));
            Shader.SetGlobalFloat(Stillness,weight);
            if (weight == 0) ClearFocus();
        }

        static void ClearFocus()
        {
            Shader.SetGlobalFloat(Stillness,0);
            Shader.SetGlobalVector(CatchFocus,Vector4.zero);
            Shader.SetGlobalVector(CatchBeat,Vector4.zero);
        }

        void OnDisable()
        {
            if (weight != 0) ClearFocus();
        }

        void OnDestroy()
        {
            if (scaleMaterial) Destroy(scaleMaterial);
            if (scaleMesh) Destroy(scaleMesh);
        }
    }
}
