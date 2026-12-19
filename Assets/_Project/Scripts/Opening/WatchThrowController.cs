using UnityEngine;

namespace LastMinute
{
    public enum Handoff { Pending, CaughtCleanly, DroppedAndDamaged }

    public sealed class WatchThrowController : MonoBehaviour
    {
        public Transform cracks;
        [SerializeField, HideInInspector] Transform palm;
        public Transform[] shards;
        public AudioManager sound;
        public Handoff Outcome { get; private set; }
        public bool Landed { get; private set; }
        public const float FlightTime = .42f, CatchTime = 2.5f;
        Transform watch;
        Interactable target;
        Camera lens;
        Vector3 home, desk, size, start, suspended, grip;
        float landingScale = 1;
        Quaternion flat, before, display;
        float hitRadius;
        Vector3[] scatter;
        GameObject shadow;

        public void Initialize(InteractionManager scene)
        {
            target = scene[Part.Watch];
            watch = target.transform;
            desk = home = watch.position;
            size = watch.localScale;
            flat = watch.rotation;
            lens = scene.view;
            hitRadius = target.minimumRadius;
            shadow = watch.Find("Contact penumbra")?.gameObject;
            if (shadow) shadow.SetActive(false);
            watch.gameObject.SetActive(false);
            cracks.SetParent(scene[Part.Cover].transform,false);
            cracks.localPosition = new Vector3(0,.154f,0);
            cracks.gameObject.SetActive(false);
            if (palm) palm.gameObject.SetActive(false);
            scatter = new Vector3[shards.Length];
            for (int i=0;i<shards.Length;i++)
            {
                scatter[i] = shards[i].position;
                shards[i].gameObject.SetActive(false);
            }
        }

        public void AimAt(Vector3 destination, float scale)
        {
            home = destination;
            landingScale = scale;
        }

        public void ClearDebris()
        {
            foreach (var shard in shards) shard.gameObject.SetActive(false);
        }

        public void InHand(Transform hand)
        {
            // Activate at the desk pose first. InspectableObject records that
            // original pose on Awake for all subsequent inspection gestures.
            watch.gameObject.SetActive(true);
            var position = hand.position+hand.up*.26f;
            position.z = Mathf.Min(position.z,5.55f);
            watch.SetPositionAndRotation(position,hand.rotation);
            watch.localScale = size*.47f;
        }

        public void Launch()
        {
            start = watch.position;
            before = watch.rotation;
            suspended = lens.ViewportToWorldPoint(new Vector3(.578f,.466f,6.21f));
            grip = lens.ViewportToWorldPoint(new Vector3(.52f,.245f,4.93f));
            display = Quaternion.Euler(-64,8,-17);
            sound.Play(VisitSound.Throw);
        }

        public void Fly(float t)
        {
            t = Mathf.Clamp01(t/FlightTime);
            // Preserve the launch impulse, then brake into the catch window.
            t = t+t*t*(1-t);
            var position = Vector3.Lerp(start,suspended,t) + Vector3.up*(3.25f*t*(1-t));
            watch.SetPositionAndRotation(position,Quaternion.Slerp(before,display,t)*Quaternion.Euler(0,0,360*t));
            watch.localScale = size*Mathf.Lerp(.47f,.71f,t);
        }

        public void Suspend()
        {
            Fly(FlightTime);
            var centre = lens.WorldToScreenPoint(target.Centre);
            var edge = lens.WorldToScreenPoint(target.Centre + lens.transform.right*.85f);
            target.minimumRadius = Mathf.Max(69,Vector2.Distance(centre,edge)/InteractionManager.UIScale);
            sound.Play(VisitSound.Suspend);
        }

        public void Resolve(bool caught)
        {
            target.minimumRadius = hitRadius;
            Outcome = caught ? Handoff.CaughtCleanly : Handoff.DroppedAndDamaged;
            if (caught) sound.Play(VisitSound.Catch);
        }

        public void React(float seconds)
        {
            if (Outcome == Handoff.CaughtCleanly) Catch(seconds);
            else Fall(seconds);
        }

        void Catch(float time)
        {
            float reach = Mathf.SmoothStep(0,1,time/.36f);
            float lower = Mathf.SmoothStep(0,1,(time-2.37f)/1.92f);
            float settle = Mathf.Max(0,time-.36f);
            var held = Vector3.Lerp(suspended,grip,reach);
            held.y -= .115f*Mathf.Sin(13.5f*settle)*Mathf.Exp(-5.3f*settle);
            held.x += .048f*reach*Mathf.Sin(3.47f*time);
            var p = Vector3.Lerp(held,home,lower);
            p.y += .43f*Mathf.Sin(lower*Mathf.PI);
            var rotation = Quaternion.Slerp(display,Quaternion.Euler(-43,7,8),reach);
            watch.SetPositionAndRotation(p,Quaternion.Slerp(rotation,flat,lower));
            watch.localScale = size * Mathf.Lerp(.71f-.17f*reach,landingScale,lower);
            if (lower >= 1 && !Landed)
            {
                sound.Play(VisitSound.Catch,.24f);
                Restore();
            }
        }

        void Fall(float time)
        {
            float t = Mathf.Clamp01(time/.704f);
            float after = time-.704f;
            Vector3 p = Vector3.Lerp(suspended,home,t);
            p.y = Mathf.Lerp(suspended.y,home.y,t*t);
            p.x += (1-t)*t*.67f;
            watch.localScale = size * Mathf.Lerp(.71f,landingScale,t);
            watch.SetPositionAndRotation(p,Quaternion.Slerp(display,flat,t)*Quaternion.Euler(0,360*t,0));
            if (after < 0) return;
            if (!Landed)
            {
                Restore();
                sound.Play(VisitSound.Impact);
                sound.Play(VisitSound.Shatter,.84f);
                cracks.gameObject.SetActive(true);
                foreach(var shard in shards) shard.gameObject.SetActive(true);
            }
            float bounce = Mathf.Abs(Mathf.Sin(after*17))*Mathf.Exp(-7*after);
            watch.position = home + Vector3.up*(bounce*.351f);
            watch.rotation = flat*Quaternion.Euler(0,0,bounce*13);
            for (int i=0; i<shards.Length; i++)
            {
                float u = Mathf.Clamp01(after/(.38f+.03f*i));
                var at = Vector3.Lerp(home+new Vector3(.36f,.42f,0),home+(scatter[i]-desk)*landingScale,u);
                at.y += u*(1-u)*(.87f+i*.198f);
                shards[i].SetPositionAndRotation(at,Quaternion.Euler(360*u,71*i,720*u));
            }
        }

        void Restore()
        {
            watch.SetPositionAndRotation(home,flat);
            watch.localScale = size*landingScale;
            if (shadow) shadow.SetActive(true);
            Landed = true;
        }

        public void Finish()
        {
            Restore();
        }
    }
}
