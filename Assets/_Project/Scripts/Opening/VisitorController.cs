using UnityEngine;

namespace LastMinute
{
    // Pose the hand targets first, then solve the bent sleeves. Both the cash
    // and the watch are attached to grip markers until the player's next action.
    public sealed partial class VisitorController : MonoBehaviour
    {
        [System.Serializable]
        public class Arm
        {
            public Transform shoulder, upper, lower, wrist, grip, fingers;
            public void Reach(Vector3 end, Quaternion rotation, float side, float curl)
            {
                Vector3 start = shoulder.position;
                Vector3 along = end-start;
                Vector3 shoulderBend = shoulder.parent.TransformDirection(new Vector3(side*.47f,-1,.59f));
                Vector3 bend = Vector3.ProjectOnPlane(shoulderBend,along).normalized;
                // Ease into an almost straight arm without the elbow snapping
                // over as the wrist passes the limit of its reach.
                float bendSquared = 1.52f*1.52f-along.sqrMagnitude*.25f;
                float height = Mathf.Sqrt(.018f + .5f*(bendSquared+Mathf.Sqrt(bendSquared*bendSquared+.016f)));
                var elbow = start+along*.5f+bend*height;
                Bone(upper,start,elbow);
                Bone(lower,elbow,end);
                wrist.SetPositionAndRotation(end,rotation);
                fingers.localRotation = Quaternion.Euler(38*curl,0,0);
            }

            static void Bone(Transform bone, Vector3 start, Vector3 end)
            {
                Vector3 d = end-start;
                bone.SetPositionAndRotation(start, Quaternion.FromToRotation(Vector3.up,d));
                bone.localScale = new Vector3(1,d.magnitude,1);
            }
        }

        public Arm pay, toss;
        public Transform chest, head, mouth, leftBrow, rightBrow, eyeA, eyeB, jaw;
        public Transform[] pupils, corners;
        AudioManager sound;
        Client client;
        bool returning;
        float clock, serviceTime, look, speechTime, speaking, breath, turn, stride, withdraw;
        float relief, anger, wind, release, follow;
        public bool Angry => anger > .5f;
        public const float ReturnTravel = 1.65f;
        public float OfferTime => Mathf.Max(0,serviceTime-1.42f);
        public float ReceivedTime { get; private set; }

        public void Arrive(Client who, bool pickup, AudioManager bank)
        {
            sound = bank;
            client = who;
            returning = pickup;
            clock = serviceTime = look = speechTime = speaking = ReceivedTime = 0;
            // The caller has already reached the window when the first knock sounds.
            Step(VisitStage.Knocking,0,0,Handoff.Pending);
            gameObject.SetActive(true);
        }

        public void Say(float seconds) => speechTime = seconds;

        static float Ease(float x) => Mathf.SmoothStep(0,1,x);
        static float Beat(float t, float start, float length) =>
            Ease((t-start)/(.42f*length)) - Ease((t-start-.42f*length)/(.58f*length));

        public void Step(VisitStage stage, float time, float dt, Handoff outcome)
        {
            clock += dt;
            if (stage >= VisitStage.Approach) serviceTime += dt;
            if (stage == VisitStage.Thanks) ReceivedTime += dt;
            speechTime = Mathf.Max(0,speechTime-dt);
            speaking = Mathf.MoveTowards(speaking,speechTime>0 ? 1 : 0,dt*6);
            bool reacting = stage == VisitStage.Reaction;
            bool missed = reacting && outcome == Handoff.DroppedAndDamaged;
            float reaction = reacting ? time : 0;
            float goodbye = reacting ? time-(missed ? 5.06f : 2.98f) : stage == VisitStage.Leaving ? time : 0;
            withdraw = Mathf.Clamp01(goodbye/.48f);
            turn = Ease((goodbye-.48f)/.49f);
            float exit = Ease((goodbye-.54f)/.73f);
            relief = Ease((ReceivedTime-.83f)/.72f) + (reacting && !missed ? Ease(time/.77f) : 0);
            anger = missed ? Ease((time-.61f)/.36f) : 0;

            bool throwing = stage == VisitStage.Windup || stage == VisitStage.Flight || reacting;
            float tossTime = stage == VisitStage.Windup ? time : throwing ? 1.32f : 0;
            wind = Ease((tossTime-.08f)/.88f);
            release = Ease((tossTime-.94f)/.38f);
            follow = stage == VisitStage.Flight ? Ease(time/1.03f) :
                reacting ? Ease((WatchThrowController.FlightTime+time)/1.03f) : 0;

            bool down = stage == VisitStage.Taking || stage == VisitStage.Booking ||
                stage == VisitStage.Write || stage == VisitStage.Receipt || stage == VisitStage.Select ||
                stage == VisitStage.Place || (stage == VisitStage.Thanks && ReceivedTime < 2.83f) ||
                (reacting && time < .82f);
            look = Mathf.MoveTowards(look,down ? 1 : 0,dt*2.35f);

            PoseBody(exit,reaction,missed,dt);
            PoseHands(stage,time,reaction);
            // The profile of the chin is visible even in the backlit silhouette.
            jaw.localPosition = Vector3.down*(speaking*.043f*Mathf.Abs(Mathf.Sin(clock*12)*Mathf.Cos(clock*5.2f)));
        }

        void PoseBody(float exit, float reaction, bool missed, float dt)
        {
            float tempo = client switch
            {
                Client.Gia => 3.04f, Client.Nina => 1.89f, Client.Astafiy => 1.74f,
                Client.Seda => 2.14f, _ => 2.58f
            };
            float walking = turn;
            float cadence = 5.73f+.6f*tempo;
            float gait = clock*cadence;
            stride = walking*Mathf.Sin(gait);
            breath = Mathf.Sin(tempo*clock+.31f*Mathf.Sin(.84f*clock));
            float height = client == Client.Nina ? -.21f : client == Client.Astafiy ? .105f : 0;
            float lean = Ease((serviceTime-.12f)/1.04f)*(1-turn);
            float sway = .066f*Mathf.Sin(1.63f*clock)+.024f*breath;
            float dip = speaking*(.65f*Mathf.Sin(5.2f*clock)+.35f*Mathf.Sin(8.7f*clock));
            float nod = Beat(ReceivedTime,1.68f,.83f) + (missed ? 0 : Beat(reaction,.48f,.78f));
            float flinch = missed ? Beat(reaction,.57f,.55f) : 0;
            float throwWeight = wind-1.78f*release+.78f*follow;

            // Stay at the glass while waiting; only walk when leaving.
            chest.position = new Vector3(
                -.18f+6.37f*exit+sway+.072f*stride+.114f*throwWeight,
                3.59f+height+.037f*breath-.121f*relief-.072f*nod+.019f*dip+
                .063f*walking*Mathf.Cos(gait*2)+.09f*flinch,
                7.68f+.93f*exit-.16f*lean-.14f*anger+.21f*throwWeight);
            chest.localRotation = Quaternion.Euler(
                -3-5*lean-3*anger+6*flinch+5*throwWeight-2*nod,
                -57*turn+3*stride+12*throwWeight+1.6f*breath,
                1.1f*breath+2.6f*stride+.77f*dip-3.1f*throwWeight);

            // A step lands at the low point of each half-stride. Crossing
            // the phase boundary works even on irregular browser frames.
            int step = Mathf.FloorToInt(gait/Mathf.PI+.5f);
            if (walking > .25f && step > Mathf.FloorToInt((gait-dt*cadence)/Mathf.PI+.5f))
            {
                float gain = Mathf.Lerp(.6f,.18f,exit)*walking;
                float pitch = client == Client.Astafiy ? .86f : client == Client.Nina ? 1.08f : 1;
                sound.At((step & 1)==0 ? VisitSound.SnowLeft : VisitSound.SnowRight,
                    chest.position,gain,pitch+.035f*breath);
            }

            float tilt = client == Client.Nina ? 7 : client == Client.Seda ? -5 : 0;
            float glance = client == Client.Gia ? 13*Beat(Mathf.Repeat(clock,4.6f),2.74f,1.31f) : 0;
            float shake = anger*12*Mathf.Sin((reaction-.82f)*8.8f)*Mathf.Exp(-.87f*Mathf.Max(0,reaction-1));
            head.localRotation = Quaternion.Euler(
                6+1.61f*breath-14*Ease(look)-13*nod+5*anger+3.5f*dip-6*throwWeight,
                -2-21*turn-16*Ease(look)+glance+shake+28*sway-9*throwWeight,
                tilt-2.1f*breath+3*relief+1.3f*dip+4*flinch);
        }
    }
}
