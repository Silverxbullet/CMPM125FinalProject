using UnityEngine;

namespace Badgewood
{
    public sealed class CampWorldInteractable : MonoBehaviour
    {
        public enum Kind { Board, Scavenger, Secret }
        public Kind kind;
        private Vector3 original;
        private bool initialized;
        private void Start(){original=transform.position;initialized=true;}
        private void Update()
        {
            if(kind!=Kind.Secret || !initialized)return;
            transform.Rotate(0,35*Time.deltaTime,0,Space.World);
            transform.position=original+Vector3.up*(Mathf.Sin(Time.time*2f)*0.07f);
        }
        public string Prompt => kind==Kind.Board?"F: read the badge board":kind==Kind.Scavenger?"F: enter the scavenger hunt":"F: take the keepsake";
        public void Use(CampGameFlow game)
        {
            if(kind==Kind.Board)game.OpenBadgeBoard();
            else if(kind==Kind.Scavenger)game.EnterScavenger();
            else {game.DiscoverSecret();gameObject.SetActive(false);}
        }
    }
}
