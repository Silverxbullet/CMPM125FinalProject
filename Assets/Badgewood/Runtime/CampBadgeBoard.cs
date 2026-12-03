using UnityEngine;

namespace Badgewood
{
    public sealed class CampBadgeBoard : MonoBehaviour
    {
        private CampGameFlow game;
        private readonly Renderer[] medallions=new Renderer[4];
        private readonly TextMesh[] labels=new TextMesh[4];
        private TextMesh heading, hint;
        private readonly Light[] glow=new Light[4];
        private readonly string[] names={"Bird Watching","Campfire Building","Cliff Diving","Scavenger Hunt"};
        public void Initialize(CampGameFlow owner)
        {
            game=owner;
            GameObject board=GameObject.Find("Camp noticeboard");
            if(board==null) { Debug.LogWarning("Camp badge noticeboard was not found.");return; }
            CampWorldInteractable action=board.AddComponent<CampWorldInteractable>();action.kind=CampWorldInteractable.Kind.Board;
            Vector3 center=board.transform.position;
            heading=GameObject.Find("Noticeboard heading")?.GetComponent<TextMesh>();
            GameObject details=GameObject.Find("Noticeboard details");if(details!=null)details.SetActive(false);
            for(int i=0;i<5;i++)
            {
                GameObject token=GameObject.Find("Badge display medallion "+(i+1));if(token==null)continue;
                if(i==4){token.SetActive(false);continue;}
                token.transform.position=new Vector3(center.x-1.5f+i,center.y-0.48f,center.z-0.20f);
                medallions[i]=token.GetComponent<Renderer>();
                if(medallions[i]!=null)medallions[i].material=new Material(medallions[i].sharedMaterial);
                labels[i]=GameObject.Find("Badge label "+i)?.GetComponent<TextMesh>()
                    ?? WorldText(names[i],new Vector3(center.x-1.5f+i,center.y+0.02f,center.z-0.25f),0.025f);
                Light light=new GameObject("Earned badge glow").AddComponent<Light>();light.transform.SetParent(token.transform,false);
                light.transform.position=token.transform.position+Vector3.back*0.22f;light.type=LightType.Point;light.range=0.9f;light.intensity=0;light.color=new Color(1f,0.76f,0.27f);glow[i]=light;
            }
            hint=WorldText("F: view badge progress",new Vector3(center.x,center.y-0.76f,center.z-0.25f),0.03f);
            CampLocalization.Changed+=Refresh;
            Refresh();
        }
        public void Refresh()
        {
            if(game==null)return;
            if(heading!=null)heading.text=CampLocalization.Text("CAMP BADGES");
            if(hint!=null)hint.text=CampLocalization.Text("F: view badge progress");
            for(int i=0;i<4;i++)
            {
                if(labels[i]!=null)
                {
                    string translated=CampLocalization.Text(names[i]);
                    labels[i].text=translated.Replace(" ","\n");
                    int longest=1;foreach(string word in translated.Split(' '))longest=Mathf.Max(longest,word.Length);
                    labels[i].characterSize=0.025f*Mathf.Min(1f,8f/longest);
                }
                bool earned=game.Run.HasBadge((CampBadge)i);
                if(medallions[i]!=null)
                {
                    Material m=medallions[i].material;
                    Color c=earned?new Color(1,0.74f,0.22f):new Color(0.27f,0.34f,0.29f);
                    if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
                    if(m.HasProperty("_Color"))m.SetColor("_Color",c);
                    if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",earned?c*1.6f:Color.black);}
                }
                if(glow[i]!=null)glow[i].intensity=earned?1.1f:0;
            }
        }
        public static TextMesh WorldText(string text,Vector3 position,float size)
        {
            TextMesh t=new GameObject(text).AddComponent<TextMesh>();t.transform.position=position;t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.GetComponent<Renderer>().sharedMaterial=t.font.material;t.fontSize=64;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
            t.color=new Color(0.97f,0.90f,0.70f);t.text=CampLocalization.Text(text);CampWorldSign.Apply(t);return t;
        }
        private void OnDestroy()
        {
            CampLocalization.Changed-=Refresh;
            foreach(Renderer renderer in medallions)if(renderer!=null)Destroy(renderer.material);
            foreach(TextMesh label in labels)if(label!=null)Destroy(label.gameObject);
            if(hint!=null)Destroy(hint.gameObject);
        }
    }
}
