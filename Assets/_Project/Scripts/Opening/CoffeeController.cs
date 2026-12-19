using UnityEngine;

namespace LastMinute
{
    public sealed class CoffeeController : MonoBehaviour
    {
        public Transform cup, liquid;
        public int Sips { get; private set; }
        public bool Drinking { get; private set; }
        Vector3 restPosition;
        Quaternion restRotation;
        float elapsed;
        bool swallowed;
        AudioManager sound;
        const int Capacity = 4;
        public bool Empty => Sips >= Capacity;

        public void Initialize(AudioManager bank)
        {
            sound = bank;
            restPosition = cup.localPosition;
            restRotation = cup.localRotation;
        }

        public void Drink()
        {
            if (Drinking || Empty) return;
            sound.At(VisitSound.CupLift,cup.position,.72f);
            Drinking = true;
            elapsed = 0;
            swallowed = false;
        }

        public void Step(Camera view,float dt)
        {
            if (!Drinking) return;
            elapsed += dt;
            Vector3 home = transform.TransformPoint(restPosition);
            Quaternion resting = transform.rotation*restRotation;
            float lift = Mathf.SmoothStep(0,1,elapsed/.52f);
            float lower = Mathf.SmoothStep(0,1,(elapsed-1.08f)/.58f);
            float amount = lift*(1-lower);
            Vector3 mouth = view.ViewportToWorldPoint(new Vector3(.48f,.075f,2.1f));
            Quaternion pose = view.transform.rotation*Quaternion.Euler(-44,-9,8);
            cup.SetPositionAndRotation(Vector3.Lerp(home,mouth,amount),
                Quaternion.Slerp(resting,pose,amount));
            if (!swallowed && elapsed >= .63f)
            {
                swallowed = true;
                Sips++;
                sound.At(VisitSound.Sip,cup.position,.77f,.975f+.015f*Sips);
                liquid.localPosition = new Vector3(0,.656f-Sips*.112f,0);
                float width = 1-Sips*.067f;
                liquid.localScale = new Vector3(width,1,width);
                liquid.gameObject.SetActive(!Empty);
            }
            if (elapsed >= 1.66f) SetDown();
        }

        public void SetDown()
        {
            if (Drinking) sound.At(VisitSound.CupSet,transform.TransformPoint(restPosition),.81f);
            Drinking = false;
            cup.localPosition = restPosition;
            cup.localRotation = restRotation;
        }
    }
}
