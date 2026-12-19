using UnityEngine;
using UnityEngine.UI;

namespace LastMinute
{
    /// <summary>On-screen camera navigation and the touch Escape control. All work on a clock,
    /// including the timed gestures, still happens on its 3D components.</summary>
    public sealed class TouchNavigation
    {
        readonly GameManager game;
        readonly RectTransform pause, back, left, right, languages;
        readonly RectTransform backArrows;
        readonly Image backPanel;
        readonly Image[] backMarks;
        readonly Color gold = new Color(.97f,.856f,.65f,.97f);
        readonly CanvasScaler scaler;
        readonly Vector2 oldAnchor;
        bool mobile;

        public TouchNavigation(GameManager owner)
        {
            game = owner;
            var canvas = game.repair.hints.canvas;
            scaler = canvas.GetComponent<CanvasScaler>();
            languages = (RectTransform)game.ui.language.transform;
            oldAnchor = languages.anchoredPosition;
            pause = Icon(canvas.transform,"Pause",false);
            back = Shape(canvas.transform,"Step back",0,0,124,62,0,Color.clear);
            back.anchorMin = back.anchorMax = new Vector2(.5f,0);
            back.SetSiblingIndex(game.repair.hints.transform.GetSiblingIndex());
            backPanel = Shape(back,"Panel",0,0,108,46,0,new Color(.078f,.057f,.044f,.82f)).GetComponent<Image>();
            backArrows = Shape(back,"Change view",0,0,64,40,0,Color.clear);
            backMarks = new Image[4];
            for (int row=0;row<2;row++)
            for (int side=0;side<2;side++)
            {
                int sign = side == 0 ? -1 : 1;
                backMarks[row*2+side] = Shape(backArrows,"Chevron",sign*8.3f,7-row*12,
                    23,4.6f,sign*38,gold).GetComponent<Image>();
            }
            left = Icon(canvas.transform,"Look left",true);
            right = Icon(canvas.transform,"Look right",true);
            left.anchorMin = left.anchorMax = new Vector2(0,.5f);
            right.anchorMin = right.anchorMax = new Vector2(1,.5f);
            left.anchoredPosition = new Vector2(43,0);
            right.anchoredPosition = new Vector2(-43,0);
            right.localRotation = Quaternion.Euler(0,0,180);
            Show(false);
        }

        static RectTransform Shape(Transform parent,string name,float x,float y,float width,
            float height,float angle,Color tint)
        {
            var obj = new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(width,height);
            rect.anchoredPosition = new Vector2(x,y);
            rect.localRotation = Quaternion.Euler(0,0,angle);
            var image = obj.GetComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            return rect;
        }

        static RectTransform Icon(Transform parent,string name,bool arrow)
        {
            var holder = Shape(parent,name,0,0,78,78,0,Color.clear);
            holder.anchorMin = holder.anchorMax = new Vector2(0,1);
            Shape(holder,"Panel",0,0,59,59,0,new Color(.078f,.057f,.044f,.82f));
            var gold = new Color(.97f,.856f,.65f,.97f);
            for (int i=-1;i<=1;i+=2)
            {
                if (arrow) Shape(holder,"Chevron",-2,i*6.8f,22,4,i*44,gold);
                else Shape(holder,"Line",i*6,0,4.7f,25,0,gold);
            }
            return holder;
        }

        public void Layout(bool touch)
        {
            mobile = touch;
            float aspect = Screen.width/(float)Mathf.Max(1,Screen.height);
            float designHeight = Mathf.Max(touch ? 750 : 900,(touch ? 680 : 700)/aspect);
            scaler.referenceResolution = new Vector2(1600,designHeight);
            game.repair.hints.Layout(designHeight*aspect,touch || aspect < 1.14f);
            languages.localScale = Vector3.one*(touch ? 1.29f : 1);
            languages.anchoredPosition = touch ? new Vector2(-105,-48) : oldAnchor;
            pause.anchoredPosition = new Vector2(50,-48);
            back.anchoredPosition = new Vector2(0,32);
            back.localScale = Vector3.one*(touch ? 1.14f : 1);
        }

        public void Show(bool touch)
        {
            bool active = (game.State == Session.Arrival || game.State == Session.Playing) && !game.shift.Finished;
            bool play = touch && mobile && active;
            var rig = game.repair.cameraRig;
            bool pan = active && game.shift.CanPan;
            Visible(left,pan && rig.Look > -.99f);
            Visible(right,pan && rig.Look < .99f);
            bool canReturn = active && (!game.opening.Serving ||
                game.opening.Choosing && game.shift.ledger.Open ||
                game.opening.remote.Held || game.repair.Coffee.Drinking) && !game.opening.Catching;
            Visible(pause,play);
            Visible(back,canReturn);
            game.repair.hints.AvoidCameraButton(canReturn);
            backArrows.localRotation = Quaternion.Euler(0,0,rig.Mode == ViewMode.Room ? 180 : 0);
        }

        public void Feedback(Vector2 point)
        {
            if (!back.gameObject.activeSelf) return;
            bool needed = game.shift.CameraBackSuggested;
            bool hover = Inside(back,point);
            float pulse = needed ? .55f+.45f*Mathf.Sin(Time.unscaledTime*5) : 0;
            float light = Mathf.Max(pulse,hover ? .8f : 0f);
            var tint = Color.Lerp(gold,new Color(1,.79f,.12f),light);
            foreach (var mark in backMarks) mark.color = tint;
            backPanel.color = Color.Lerp(new Color(.078f,.057f,.044f,.82f),
                new Color(.40f,.25f,.025f,.97f),light);
        }

        static void Visible(RectTransform icon,bool show)
        {
            if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show);
        }

        public int PanAt(Vector2 point) => Inside(left,point) ? -1 : Inside(right,point) ? 1 : 0;

        static bool Inside(RectTransform icon,Vector2 point) => icon.gameObject.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(icon,point);
        public bool BackAt(Vector2 point) => Inside(back,point);
        public bool PauseAt(Vector2 point) => Inside(pause,point);
    }
}
