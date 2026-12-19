using UnityEngine;

namespace LastMinute
{
    public sealed class MoneyInteraction : MonoBehaviour
    {
        public DraggableObject money;
        public Transform offer, seat;
        public bool Accepted { get; private set; }

        public GameObject[] notes;

        public void Clear()
        {
            Accepted = false;
            money.gameObject.SetActive(false);
        }

        public void Offer(int price = 150)
        {
            Accepted = false;
            money.Grab();
            if (notes != null)
                for (int i=0;i<notes.Length;i++) notes[i].SetActive(i*50 < price);
            money.gameObject.SetActive(true);
            money.transform.SetPositionAndRotation(offer.position,offer.rotation);
        }

        public void Step(bool take)
        {
            if (Accepted) return;
            if (take)
            {
                Accepted = true;
                money.ReturnTo(seat,seconds:.62f,arc:.57f);
                return;
            }
            money.transform.SetPositionAndRotation(offer.position,offer.rotation);
        }
    }
}
