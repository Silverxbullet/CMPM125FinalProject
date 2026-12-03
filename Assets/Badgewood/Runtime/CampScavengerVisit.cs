using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Badgewood
{
    public sealed class CampScavengerVisit : MonoBehaviour
    {
        private CampGameFlow game;
        private bool busy;
        private Scene visitScene;
        private Vector3 campPosition;
        private float campYaw;
        private PlayerFind finder;
        private PlayerDig digger;
        private TextMesh entranceText;
        public bool Inside { get; private set; }
        public Vector3 Spawn { get; private set; }
        public void Initialize(CampGameFlow owner)
        {
            game=owner;
            GameObject marker=GameObject.CreatePrimitive(PrimitiveType.Cube);marker.name="Scavenger hunt trail entrance";
            marker.transform.localScale=new Vector3(3.4f,1.4f,0.22f);
            PlaceEntranceOnFence(marker.transform);
            marker.GetComponent<Renderer>().material.color=new Color(0.075f,0.19f,0.12f);
            marker.AddComponent<CampWorldInteractable>().kind=CampWorldInteractable.Kind.Scavenger;
            entranceText=CampBadgeBoard.WorldText("SCAVENGER HUNT",marker.transform.position-marker.transform.forward*0.14f,0.045f);
            entranceText.transform.rotation=marker.transform.rotation;
            entranceText.transform.SetParent(marker.transform,true);
            CampLocalization.Changed+=RefreshSign;
        }
        private static void PlaceEntranceOnFence(Transform marker)
        {
            GameObject endMarker=GameObject.Find("Future activity 3 - connection marker");
            Vector3 approach=(endMarker!=null ? endMarker.transform.position : new Vector3(-58f,34f,-59f))+Vector3.up*1.4f;
            GameObject fences=GameObject.Find("Fences");
            BoxCollider nearest=null;Vector3 mount=approach;float distance=float.PositiveInfinity;
            Physics.SyncTransforms();
            if(fences!=null)foreach(BoxCollider fence in fences.GetComponentsInChildren<BoxCollider>(true))
            {
                if(!fence.enabled || !fence.gameObject.activeInHierarchy)continue;
                Vector3 point=fence.ClosestPoint(approach);float squared=(point-approach).sqrMagnitude;
                if(squared<distance){distance=squared;nearest=fence;mount=point;}
            }
            if(nearest==null)
            {
                marker.SetPositionAndRotation(new Vector3(-59.84f,35.4f,-59.07f),Quaternion.Euler(0,-92.15f,0));
                return;
            }
            marker.rotation=Quaternion.Euler(0,nearest.transform.eulerAngles.y,0);
            // TextMesh faces local -Z. Keep that face toward the approaching trail.
            if(Vector3.Dot(-marker.forward,approach-mount)<0)marker.rotation*=Quaternion.Euler(0,180,0);
            marker.position=mount-marker.forward*0.15f;
            marker.SetParent(nearest.transform,true);
        }
        private void RefreshSign(){if(entranceText!=null)entranceText.text=CampLocalization.Text("SCAVENGER HUNT");}
        public void Enter(){if(!Inside&&!busy)StartCoroutine(LoadVisit());}
        private IEnumerator LoadVisit()
        {
            busy=true;campPosition=game.player.transform.position;campYaw=game.player.transform.eulerAngles.y;game.BeginTravel();
            if(!Application.CanStreamedLevelBeLoaded("Scavenger"))
            {
                busy=false;game.ReturnToPlay();game.Notify("The scavenger scene is not included in this build.");yield break;
            }
            AsyncOperation load=SceneManager.LoadSceneAsync("Scavenger",LoadSceneMode.Additive);
            if(load==null){busy=false;game.ReturnToPlay();yield break;}
            yield return load;
            visitScene=SceneManager.GetSceneByName("Scavenger");
            PlayerMovement originalPlayer=null;PlayerDig template=null;PlayerFind originalFinder=null;
            List<FindableObject> items=new List<FindableObject>();
            foreach(GameObject root in visitScene.GetRootGameObjects())
            {
                root.transform.position+=Vector3.right*1200f;
                foreach(PlayerMovement movement in root.GetComponentsInChildren<PlayerMovement>(true))originalPlayer=movement;
                foreach(PlayerDig dig in root.GetComponentsInChildren<PlayerDig>(true))template=dig;
                foreach(PlayerFind find in root.GetComponentsInChildren<PlayerFind>(true))originalFinder=find;
                items.AddRange(root.GetComponentsInChildren<FindableObject>(true));
                foreach(Canvas canvas in root.GetComponentsInChildren<Canvas>(true))canvas.gameObject.SetActive(false);
                foreach(UnityEngine.EventSystems.EventSystem events in root.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true))events.gameObject.SetActive(false);
                foreach(Light light in root.GetComponentsInChildren<Light>(true))light.enabled=false;
            }
            if(originalPlayer==null || items.Count==0)
            {
                yield return SceneManager.UnloadSceneAsync(visitScene);busy=false;game.ReturnToPlay();game.Notify("The scavenger hunt could not be opened.");yield break;
            }
            Spawn=originalPlayer.transform.position+Vector3.up*0.15f;
            float yaw=originalPlayer.transform.eulerAngles.y;
            originalPlayer.gameObject.SetActive(false);
            game.Run.SetScavengerGoal(items.Count);
            foreach(FindableObject item in items)if(game.Run.HasScavengerItem(item.PersistentId))item.gameObject.SetActive(false);
            finder=game.player.gameObject.AddComponent<PlayerFind>();finder.Configure(game.player.view,originalFinder!=null?originalFinder.FindRange:3f);
            if(template!=null){digger=game.player.gameObject.AddComponent<PlayerDig>();digger.ConfigureFrom(template,game.player.view);}
            Physics.SyncTransforms();
            Inside=true;busy=false;game.player.Teleport(Spawn,yaw);game.ReturnToPlay();
        }
        public void ReturnToCamp(){if(Inside&&!busy)StartCoroutine(LeaveVisit());}
        private IEnumerator LeaveVisit()
        {
            busy=true;game.BeginTravel();
            if(finder!=null){finder.enabled=false;Destroy(finder);}if(digger!=null){digger.enabled=false;Destroy(digger);}
            Inside=false;game.player.Teleport(campPosition,campYaw);
            if(visitScene.IsValid()&&visitScene.isLoaded)yield return SceneManager.UnloadSceneAsync(visitScene);
            busy=false;game.ReturnToPlay();
        }
        private void OnDestroy()
        {
            CampLocalization.Changed-=RefreshSign;
            if(entranceText!=null)Destroy(entranceText.gameObject);
        }
    }
}
