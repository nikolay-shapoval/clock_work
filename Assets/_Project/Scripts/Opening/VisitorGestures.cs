using UnityEngine;

namespace LastMinute
{
    public sealed partial class VisitorController
    {
        // Wrist targets in the counter's world space. A hand rises on the street
        // side before reaching through the opening, and retracts in reverse.
        struct Hand
        {
            public Vector3 point;
            public Quaternion rotation;
            public float curl;

            public Hand(Vector3 position, Vector3 tilt, float fold)
            {
                point = position;
                rotation = Quaternion.Euler(tilt);
                curl = fold;
            }

            public static Hand Blend(Hand a, Hand b, float t) => new Hand
            {
                point = Vector3.Lerp(a.point,b.point,t),
                rotation = Quaternion.Slerp(a.rotation,b.rotation,t),
                curl = Mathf.Lerp(a.curl,b.curl,t)
            };
        }

        VisitStage previous;
        Hand left, right, fromLeft, fromRight;
        public Pose OfferedWatch { get; private set; }
        public Pose ReturnedWatch { get; private set; }
        public float OfferedScale { get; private set; }

        Hand Side(Arm arm, float side)
        {
            var p = arm.shoulder.position+chest.right*(side*.21f)-chest.up*2.37f-
                chest.forward*(.14f+.37f*side*stride);
            p.z = Mathf.Max(6.95f,p.z);
            return new Hand
            {
                point = p,
                rotation = chest.rotation*Quaternion.Euler(-42,side*12,side*-18),
                curl = .68f
            };
        }

        static Hand Lift(Hand low, Hand high, float phase)
        {
            Hand h = Hand.Blend(low,high,Ease(phase));
            h.point.y = Mathf.Lerp(low.point.y,high.point.y,Ease(phase/.64f));
            h.point.z = Mathf.Lerp(low.point.z,high.point.z,Ease((phase-.27f)/.73f));
            return h;
        }

        static Hand BackGrip(Pose watch, float side, float edge, float depth = .34f)
        {
            // Fingers reach inward along the dial plane while the palm supports
            // the back of the case or strap. No part of the grip crosses its face.
            Vector3 face = watch.rotation*Vector3.up;
            Vector3 across = Vector3.ProjectOnPlane(Vector3.right,face).normalized*side;
            var wrist = watch.position+across*(edge+.41f)-face*depth;
            wrist.z = Mathf.Max(6.38f,wrist.z);
            return new Hand
            {
                point = wrist,
                rotation = Quaternion.LookRotation(across,face),
                curl = .46f
            };
        }

        void PoseHands(VisitStage stage, float time, float reaction)
        {
            if (previous != stage)
            {
                fromLeft = left;
                fromRight = right;
                previous = stage;
            }
            var low = Side(pay,-1);
            var lowRight = Side(toss,1);
            var rest = new Hand(new Vector3(-1.39f,3.99f,6.65f),new Vector3(-7,-13,5),.18f);
            var restRight = new Hand(new Vector3(1.13f,4.02f,6.65f),new Vector3(-6,11,-7),.26f);
            var cash = new Hand(new Vector3(-1.36f+.045f*breath,4.54f+.042f*breath,6.46f+.04f*breath),
                new Vector3(4,-17,13+2*breath),.91f);
            var a = Lift(low,rest,(serviceTime-1.27f)/.91f);
            var b = Lift(lowRight,restRight,(serviceTime-1.36f)/.93f);
            float blend = 1;

            if (!returning && client == Client.Gagik)
            {
                a = Lift(low,cash,(serviceTime-2.54f)/1.45f);
                b = lowRight;
                if (stage == VisitStage.Windup || stage == VisitStage.Flight || stage == VisitStage.Reaction)
                {
                    a = Hand.Blend(cash,rest,stage == VisitStage.Windup ? Ease(time/.77f) : 1);
                    var draw = new Hand(new Vector3(1.49f,5.08f,7.07f),new Vector3(-16,14,-18),1);
                    var pitch = new Hand(new Vector3(.84f,4.77f,6.47f),new Vector3(14,18,10),0);
                    b = Hand.Blend(Hand.Blend(lowRight,draw,wind),pitch,release);
                    b.point.y += .28f*Mathf.Sin(release*Mathf.PI);
                    float protest = anger*(Beat(reaction,.81f,1.34f)+Beat(reaction,2.39f,1.82f));
                    restRight.point += new Vector3(-.29f,.98f,-.58f)*protest;
                    restRight.rotation *= Quaternion.Euler(24*protest,0,58*protest);
                    a.point.y += anger*.21f*(1+breath);
                    b = Hand.Blend(b,restRight,follow);
                }
            }
            else if (!returning && (stage == VisitStage.Approach || stage == VisitStage.Offer))
            {
                ShowWatch(ref a,ref b,low,lowRight);
            }
            else if (stage == VisitStage.Taking)
            {
                blend = Ease(time/.64f);
            }
            else if (stage == VisitStage.Receipt)
            {
                float reach = Ease((time-.36f)/.95f);
                float withdraw = Ease((time-1.83f)/1.19f);
                a = Hand.Blend(a,cash,reach);
                a = Hand.Blend(a,new Hand(new Vector3(-1.09f,4.33f,6.87f),new Vector3(-8,-9,24),.83f),withdraw);
                a.curl = .13f+.76f*Ease((time-1.41f)/.28f);
            }
            else if (stage == VisitStage.Approach || stage == VisitStage.Select || stage == VisitStage.Place)
            {
                float stub = stage == VisitStage.Place ? 1-time/.63f : (serviceTime-1.03f)/1.05f;
                a = Lift(low,cash,stub);
            }
            else if (stage == VisitStage.Payment)
            {
                a = Lift(low,cash,time/.79f);
            }
            else if (stage == VisitStage.Thanks || stage == VisitStage.Leaving && returning)
            {
                InspectReturn(ref a,ref b);
                blend = Ease(ReceivedTime/.73f);
            }

            if (stage == VisitStage.Leaving && !returning)
            {
                a = fromLeft;
                b = fromRight;
            }
            left = blend < 1 ? Hand.Blend(fromLeft,a,blend) : a;
            right = blend < 1 ? Hand.Blend(fromRight,b,blend) : b;
            if (withdraw > 0)
            {
                // Withdraw through the opening before turning down the street.
                left = Lift(low,left,1-withdraw);
                right = Lift(lowRight,right,1-withdraw);
            }
            if (returning && (stage == VisitStage.Thanks || stage == VisitStage.Leaving))
            {
                // Carry the displayed watch out with the retreating wrist.
                var adjustment = right.rotation*Quaternion.Inverse(b.rotation);
                ReturnedWatch = new Pose(right.point+adjustment*(ReturnedWatch.position-b.point),
                    adjustment*ReturnedWatch.rotation);
            }
            pay.Reach(left.point,left.rotation,-1,left.curl);
            toss.Reach(right.point,right.rotation,1,right.curl);
        }

        void ShowWatch(ref Hand a, ref Hand b, Hand low, Hand lowRight)
        {
            // One moving frame drives the watch, both hands and the hit target.
            // There is no second clock to restart when the player can pick it up.
            float t = OfferTime;
            float lift = Ease(t/.91f);
            float reach = Ease((t-.98f)/.87f);
            float pulse = Mathf.Sin(3.43f*t);
            Vector3 at, tilt;
            float leftEdge, rightEdge;
            switch (client)
            {
                case Client.Nina:
                    at = new Vector3(-.44f,4.22f,5.26f);
                    tilt = new Vector3(-48+4*breath,2,2*pulse);
                    OfferedScale = .616f;
                    leftEdge = 1.05f;
                    rightEdge = 1.04f;
                    break;
                case Client.Astafiy:
                    at = new Vector3(-.27f,4.48f,5.34f);
                    tilt = new Vector3(-76+3*breath,9*Mathf.Sin(1.68f*t),2*breath);
                    OfferedScale = .68f;
                    leftEdge = rightEdge = .99f;
                    break;
                case Client.Seda:
                    at = new Vector3(-.63f,4.37f,5.24f);
                    tilt = new Vector3(-59,8*breath,-7+3*pulse);
                    OfferedScale = .523f;
                    leftEdge = rightEdge = .88f;
                    break;
                default:
                    at = new Vector3(-.93f,4.42f,5.24f);
                    tilt = new Vector3(-58,7,-9+4*pulse);
                    OfferedScale = .56f;
                    leftEdge = .53f;
                    rightEdge = .82f;
                    break;
            }
            // Even the deep alarm case stays entirely behind the sill until
            // its lower edge has cleared the opening.
            var point = new Vector3(chest.position.x+at.x+.18f,2.02f,7.08f);
            point.y = Mathf.Lerp(point.y,at.y+.039f*breath,lift)+.139f*Mathf.Sin(Mathf.PI*reach);
            point.z = Mathf.Lerp(point.z,at.z+.041f*pulse,reach);
            point.x = Mathf.Lerp(point.x,at.x+.034f*breath,reach);
            var tiltRotation = Quaternion.Euler(tilt)*Quaternion.Euler(0,client == Client.Nina ? 86 : client == Client.Seda ? -76 : 0,0);
            OfferedWatch = new Pose(point,tiltRotation);

            float depth = client == Client.Astafiy ? .44f : .34f;
            a = BackGrip(OfferedWatch,-1,leftEdge,depth);
            if (client != Client.Gia)
                b = BackGrip(OfferedWatch,1,rightEdge,depth);
            else
            {
                // Support the case from its back, and press a side pusher.
                // Both wrist poses are defined in the watch's frame.
                var side = tiltRotation*Vector3.right;
                var face = tiltRotation*Vector3.up;
                var upper = tiltRotation*Vector3.forward;
                float press = Beat(Mathf.Repeat(t,3.7f),1.2f,1.51f);
                var wrist = point+side*(1.34f-.18f*press)-face*.24f+upper*.18f;
                wrist.z = Mathf.Max(6.38f,wrist.z);
                var pusher = new Hand
                {
                    point = wrist,
                    rotation = Quaternion.LookRotation(side,face),
                    curl = .12f
                };
                b = Hand.Blend(b,pusher,Ease(press*1.6f));
            }
            a = Hand.Blend(low,a,Ease(serviceTime/1.26f));
            b = Hand.Blend(lowRight,b,Ease(serviceTime/1.29f));
        }

        void InspectReturn(ref Hand a, ref Hand b)
        {
            float t = ReceivedTime;
            float lift = Ease((t-ReturnTravel)/.85f);
            float study = Beat(t,ReturnTravel,1.85f);
            bool listen = client == Client.Gagik;
            var at = new Vector3(.87f,4.53f+.04f*breath,5.86f);
            at += (listen ? new Vector3(.52f,1.15f,.3f) : new Vector3(.03f,.42f,.26f))*lift;
            float tilt = client == Client.Seda ? 32*study : client == Client.Gia ? -14*study : 0;
            Quaternion rotation = Quaternion.Euler(-53+11*study,14+tilt,-10+10*study);
            if (client == Client.Nina) rotation *= Quaternion.Euler(0,86,0);
            if (client == Client.Seda) rotation *= Quaternion.Euler(0,-76,0);
            ReturnedWatch = new Pose(at+new Vector3(-.32f,.22f,-.63f),rotation);
            float edge = client switch
            {
                Client.Nina => .76f,
                Client.Seda => .78f,
                Client.Astafiy => .61f,
                Client.Gia => .38f,
                _ => .46f
            };
            float depth = client == Client.Astafiy ? .37f : .31f;
            b = BackGrip(ReturnedWatch,1,edge,depth);
            if (listen) return;
            a = Hand.Blend(a,BackGrip(ReturnedWatch,-1,edge,depth),Ease((t-ReturnTravel+.55f)/.69f));
        }
    }
}
