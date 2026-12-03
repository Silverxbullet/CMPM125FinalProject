using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Badgewood
{
    public sealed partial class CampGameFlow
    {
        public CampRunState Run { get; private set; } = new CampRunState();
        private CampCelebration celebrations;
        private CampBadgeBoard badgeBoard;
        private CampScavengerVisit scavengerVisit;
        private Text achievementTitle, achievementDescription, achievementState, achievementCount, completionTime;
        private Text[] achievementNames, achievementStates, progressDetails;
        private Image[] achievementIcons, achievementFrames;
        private Image detailIcon;
        private int selectedAchievement;
        private bool completionPresented;
        private static bool beginNextStay;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRunStatics(){beginNextStay=false;}
        public bool InScavenger => scavengerVisit != null && scavengerVisit.Inside;
        public Vector3 WorldSpawn => InScavenger ? scavengerVisit.Spawn : player.spawnPoint;
        public float FallLimit => InScavenger ? -25f : 5f;

        private void InitializeProgress()
        {
            celebrations=gameObject.AddComponent<CampCelebration>();celebrations.Initialize(design,font);
            badgeBoard=gameObject.AddComponent<CampBadgeBoard>();badgeBoard.Initialize(this);
            scavengerVisit=gameObject.AddComponent<CampScavengerVisit>();scavengerVisit.Initialize(this);
            // The outer cabin shields the keepsake from both the commons and arrival path.
            Transform hidingCabin=null;
            GameObject grove=GameObject.Find("05 - Cedar cabin grove");
            if(grove!=null)foreach(Transform candidate in grove.transform)
                if(candidate.name=="Cedar cabin" && (hidingCabin==null || candidate.position.x<hidingCabin.position.x))hidingCabin=candidate;
            GameObject secret=GameObject.CreatePrimitive(PrimitiveType.Cube);secret.name="Hidden golden keepsake";
            secret.transform.position=hidingCabin!=null ? hidingCabin.TransformPoint(new Vector3(4.5f,0.33f,0.8f)) : new Vector3(-41.42f,34.33f,-83.10f);
            secret.transform.localScale=new Vector3(0.26f,0.32f,0.26f);
            secret.transform.rotation=Quaternion.Euler(0,45,25);secret.GetComponent<Renderer>().material.color=gold;
            secret.AddComponent<CampWorldInteractable>().kind=CampWorldInteractable.Kind.Secret;
            BuildProgressUI();
        }

        private void UpdateProgress()
        {
            Run.Tick(Time.unscaledDeltaTime,GameplayActive && InputFocused);
            if(campfire!=null && campfire.Completed)AwardBadge(CampBadge.Campfire);
            if(birds!=null && birds.Completed)AwardBadge(CampBadge.Birds);
            if(diving.BadgeEarned)AwardBadge(CampBadge.Diving);
            if(Run.ScavengerCount>=Run.ScavengerGoal)AwardBadge(CampBadge.Scavenger);
            if(Run.Completed && !completionPresented)
            {
                completionPresented=true;UnlockAchievement(6,false);ShowPage(Page.Complete);
                RefreshProgressUI();
            }
            if(!GameplayInputAllowed)return;
            if(InScavenger && Keyboard.current!=null && Keyboard.current.bKey.wasPressedThisFrame){scavengerVisit.ReturnToCamp();return;}
            if(Physics.Raycast(player.view.transform.position,player.view.transform.forward,out RaycastHit hit,5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                CampWorldInteractable target=hit.collider.GetComponentInParent<CampWorldInteractable>();
                if(target!=null)
                {
                    objective.text=CampLocalization.Text(target.Prompt);
                    if(Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame)target.Use(this);
                }
            }
        }

        private void AwardBadge(CampBadge badge)
        {
            if(!Run.AwardBadge(badge))return;
            CampAchievements.Unlock((int)badge);
            celebrations.Enqueue((int)badge,true);
            badgeBoard.Refresh();RefreshProgressUI();
        }
        private void UnlockAchievement(int index,bool announce=true)
        {
            if(!CampAchievements.Unlock(index))return;
            if(announce)celebrations.Enqueue(index,false);
            RefreshProgressUI();
        }
        public void DiscoverSecret(){UnlockAchievement(5);}
        public void ReportDiveLaunch(int stage){Run.DiveLaunched(stage);}
        public void ReportDiveClear(int stage)
        {
            Run.DiveCleared(stage);
            if(Run.Flawless)UnlockAchievement(4);
        }
        public void RingCollected(){celebrations.Ring();}
        public void RegisterScavengerItem(string id)
        {
            if(Run.FoundScavengerItem(id))Notify("Item found.");
        }
        public void BeginTravel(){ShowPage(Page.Loading);}
        public void EnterScavenger(){if(GameplayInputAllowed)scavengerVisit.Enter();}
        public void OpenBadgeBoard(){backPage=Page.Play;RefreshProgressUI();ShowPage(Page.Progress);}
        private void OpenAchievements()
        {
            backPage=page;RefreshProgressUI();ShowPage(Page.Achievements);
        }
        private void CloseSubpage()
        {
            if(backPage==Page.Play)ReturnToPlay();else ShowPage(backPage);
        }
        private void NewStay()
        {
            beginNextStay=true;
            Time.timeScale=1;AudioListener.pause=false;
            SceneManager.LoadScene(gameObject.scene.name,LoadSceneMode.Single);
        }
        private void RefreshProgressUI()
        {
            if(achievementNames==null)return;
            int unlocked=0;
            for(int i=0;i<CampAchievements.All.Length;i++)
            {
                bool earned=CampAchievements.Earned(i);if(earned)unlocked++;
                achievementNames[i].text=CampLocalization.Text(CampAchievements.All[i].title);
                achievementStates[i].text=CampLocalization.Text(earned?"EARNED":"LOCKED");
                achievementIcons[i].color=earned?gold:sage*0.7f;
                achievementFrames[i].color=earned?new Color(0.16f,0.27f,0.18f):new Color(0.075f,0.14f,0.10f);
            }
            achievementCount.text=CampLocalization.Text("{0} / {1} collected",unlocked,CampAchievements.All.Length);
            SelectAchievement(selectedAchievement);
            for(int i=0;i<4;i++)
            {
                string details=i==0?CampLocalization.Text("Birds observed: {0} / 5",birds!=null?birds.BirdsSeen:0)
                    :i==1?CampLocalization.Text("Rocks: {0} / 5   •   Sticks: {1} / 5",campfire!=null?campfire.Rocks:0,campfire!=null?campfire.Sticks:0)
                    :i==2?CampLocalization.Text("Diving stages: {0} / 3",diving.StagesCleared)
                    :CampLocalization.Text("Hidden items: {0} / {1}",Run.ScavengerCount,Run.ScavengerGoal);
                progressDetails[i].text=CampLocalization.Text(Run.HasBadge((CampBadge)i)?"BADGE EARNED":"IN PROGRESS")+"\n\n"+details;
            }
            completionTime.text=CampLocalization.Text("Time at camp: {0}",Run.CompletionTime);
        }
        private void SelectAchievement(int index)
        {
            selectedAchievement=index;CampAchievements.Entry entry=CampAchievements.All[index];
            achievementTitle.text=CampLocalization.Text(entry.title);achievementDescription.text=CampLocalization.Text(entry.description);
            achievementState.text=CampLocalization.Text(CampAchievements.Earned(index)?"EARNED":"LOCKED");
            detailIcon.sprite=CampIcons.Get(index);detailIcon.color=CampAchievements.Earned(index)?gold:sage;
        }
        private void BuildProgressUI()
        {
            GameObject achievements=Panel(Page.Achievements,"ACHIEVEMENTS","");
            achievementNames=new Text[7];achievementStates=new Text[7];achievementIcons=new Image[7];achievementFrames=new Image[7];
            for(int i=0;i<7;i++)
            {
                int index=i;float x=80+(i%4)*183,y=250+(i/4)*165;
                Image frame=Fill("Achievement card",achievements.transform,x,y,166,150,forest);achievementFrames[i]=frame;
                Button button=frame.gameObject.AddComponent<Button>();button.targetGraphic=frame;button.onClick.AddListener(()=>SelectAchievement(index));
                CampAchievementHover hover=frame.gameObject.AddComponent<CampAchievementHover>();hover.show=()=>SelectAchievement(index);
                Image icon=Fill("Icon",frame.transform,54,13,58,58,gold);icon.sprite=CampIcons.Get(i);icon.raycastTarget=false;achievementIcons[i]=icon;
                Text name=Label("Name","",frame.transform,8,80,150,38,17,cream,FontStyle.Bold);name.alignment=TextAnchor.MiddleCenter;achievementNames[i]=name;
                Text state=Label("State","",frame.transform,8,124,150,22,12,sage);state.alignment=TextAnchor.MiddleCenter;achievementStates[i]=state;
            }
            Fill("Achievement detail",achievements.transform,848,250,352,315,forest);
            detailIcon=Fill("Selected icon",achievements.transform,977,273,90,90,gold);detailIcon.raycastTarget=false;
            achievementTitle=Label("Title","",achievements.transform,870,378,308,48,28,gold,FontStyle.Bold);
            achievementDescription=Label("Description","",achievements.transform,870,441,308,85,20,cream);
            achievementState=Label("Unlock status","",achievements.transform,870,535,308,24,15,sage);
            achievementCount=Label("Achievement count","",achievements.transform,848,585,352,30,18,sage);
            BackButton(achievements.transform);
            GameObject progress=Panel(Page.Progress,"CAMP BADGES","");progressDetails=new Text[4];
            string[] badgeTitles={"Bird Watching","Campfire Building","Cliff Diving","Scavenger Hunt"};
            for(int i=0;i<4;i++)
            {
                float x=80+i*285;Fill("Progress card",progress.transform,x,250,265,310,forest);
                Image icon=Fill("Badge icon",progress.transform,x+88,270,88,88,gold);icon.sprite=CampIcons.Get(i);icon.raycastTarget=false;
                Text name=Label("Badge name",badgeTitles[i],progress.transform,x+16,378,233,48,25,gold,FontStyle.Bold);name.alignment=TextAnchor.MiddleCenter;
                progressDetails[i]=Label("Progress","",progress.transform,x+18,450,229,98,19,cream);
            }
            BackButton(progress.transform);
            GameObject complete=Panel(Page.Complete,"A STAY TO REMEMBER","");
            Label("Congratulations","Congratulations, camper!",complete.transform,100,240,1080,70,48,gold,FontStyle.Bold);
            Label("Goodbye","All four badges earned.\nWe hope you enjoyed your stay at camp!",complete.transform,104,330,1050,100,30,cream);
            completionTime=Label("Completion time","",complete.transform,106,462,1000,42,26,sage);
            ActionButton("Achievements","ACHIEVEMENTS",complete.transform,104,560,440,OpenAchievements,true);
            ActionButton("Main menu","MAIN MENU",complete.transform,650,560,440,()=>ShowPage(Page.Main));
            Panel(Page.Loading,"LOADING...","");
            RefreshProgressUI();
        }
    }
}
