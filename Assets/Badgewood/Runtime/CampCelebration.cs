using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Badgewood
{
    public sealed class CampCelebration : MonoBehaviour
    {
        private struct Notice { public int achievement; public bool badge; }
        private sealed class Piece { public RectTransform rect; public Vector2 velocity; public float spin; }
        private readonly Queue<Notice> pending = new Queue<Notice>();
        private readonly Queue<Notice> badgePending = new Queue<Notice>();
        private readonly List<Piece> pieces = new List<Piece>();
        private RectTransform layer, popup;
        private Text title, category;
        private Image icon;
        private CanvasGroup fade;
        private AudioSource audioSource;
        private AudioClip confetti, collect;
        private Notice current;
        private float elapsed = 10f;
        private bool showing;
        private static readonly Color gold = new Color(0.91f,0.70f,0.34f);
        public void Initialize(RectTransform parent, Font font)
        {
            layer = MakeRect("Celebrations",parent,0,0,1280,720);
            popup = MakeRect("Badge announcement",layer,270,56,740,114);
            fade = popup.gameObject.AddComponent<CanvasGroup>(); fade.blocksRaycasts=false; fade.interactable=false;
            Image background=popup.gameObject.AddComponent<Image>(); background.color=new Color(0.045f,0.12f,0.09f,0.98f); background.raycastTarget=false;
            Image rule=MakeRect("Gold edge",popup,0,0,7,114).gameObject.AddComponent<Image>();rule.color=gold;rule.raycastTarget=false;
            icon=MakeRect("Badge icon",popup,27,20,74,74).gameObject.AddComponent<Image>();icon.color=gold;icon.raycastTarget=false;
            category=MakeText(popup,font,"Category",126,18,570,24,16,gold);
            title=MakeText(popup,font,"Name",124,49,590,50,30,new Color(0.95f,0.91f,0.80f));
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=0;audioSource.ignoreListenerPause=true;
            confetti=Resources.Load<AudioClip>("CampBadgeConfetti");collect=Resources.Load<AudioClip>("CampRingCollect");
            Color[] colors={gold,new Color(0.39f,0.68f,0.54f),new Color(0.98f,0.87f,0.58f),new Color(0.92f,0.48f,0.33f)};
            for(int i=0;i<72;i++)
            {
                RectTransform rect=MakeRect("Confetti",layer,0,0,7,13);
                Image image=rect.gameObject.AddComponent<Image>();image.color=colors[i%colors.Length];image.raycastTarget=false;
                rect.gameObject.SetActive(false);pieces.Add(new Piece{rect=rect});
            }
            popup.gameObject.SetActive(false);
        }
        public void Enqueue(int achievement,bool badge) { (badge ? badgePending : pending).Enqueue(new Notice{achievement=achievement,badge=badge}); }
        public void Ring() { if(collect!=null) audioSource.PlayOneShot(collect,0.6f); }
        private void Begin(Notice notice)
        {
            current=notice;elapsed=0;showing=true;popup.gameObject.SetActive(true);icon.sprite=CampIcons.Get(notice.achievement);
            if(notice.badge && confetti!=null) audioSource.PlayOneShot(confetti,0.8f);
            foreach(Piece piece in pieces)
            {
                piece.rect.gameObject.SetActive(notice.badge);
                piece.rect.anchoredPosition=new Vector2(Random.Range(270,1010),-75);
                piece.velocity=new Vector2(Random.Range(-220f,220f),Random.Range(70f,310f));
                piece.spin=Random.Range(-350f,350f);piece.rect.localRotation=Quaternion.Euler(0,0,Random.Range(0f,360f));
            }
            popup.SetAsLastSibling();
        }
        private void Update()
        {
            if(layer==null)return;
            if(!showing) { if(badgePending.Count>0)Begin(badgePending.Dequeue()); else if(pending.Count>0)Begin(pending.Dequeue()); else return; }
            layer.SetAsLastSibling();
            elapsed+=Time.unscaledDeltaTime;
            category.text=CampLocalization.Text(current.badge?"BADGE EARNED":"ACHIEVEMENT UNLOCKED");
            title.text=CampLocalization.Text(CampAchievements.All[current.achievement].title);
            fade.alpha=Mathf.Clamp01(elapsed/0.18f)*Mathf.Clamp01((3.6f-elapsed)/0.45f);
            popup.anchoredPosition=new Vector2(270,-56+(1-Mathf.Clamp01(elapsed/0.25f))*28);
            foreach(Piece piece in pieces)
            {
                if(!piece.rect.gameObject.activeSelf)continue;
                piece.velocity+=Vector2.down*(250f*Time.unscaledDeltaTime);
                piece.rect.anchoredPosition+=piece.velocity*Time.unscaledDeltaTime;
                piece.rect.Rotate(0,0,piece.spin*Time.unscaledDeltaTime);
                if(piece.rect.anchoredPosition.y < -750)piece.rect.gameObject.SetActive(false);
            }
            if(elapsed>=3.6f)
            {
                showing=false;popup.gameObject.SetActive(false);
                foreach(Piece piece in pieces)piece.rect.gameObject.SetActive(false);
            }
        }
        private static RectTransform MakeRect(string name,Transform parent,float x,float y,float w,float h)
        {
            RectTransform r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        private static Text MakeText(Transform parent,Font font,string name,float x,float y,float w,float h,int size,Color color)
        {
            Text text=MakeRect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();text.font=font;text.color=color;text.fontSize=size;text.raycastTarget=false;
            text.resizeTextForBestFit=true;text.resizeTextMinSize=14;text.resizeTextMaxSize=size;return text;
        }
    }
}
