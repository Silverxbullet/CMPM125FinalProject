using UnityEngine;

public class birdclick : MonoBehaviour
{
    public BirdWatchingQuest quest;

    public AudioClip chirp;
    public float minDistance = 2f;
    public float maxDistance = 25f;
    private AudioSource birdAudio;
    private bool collected = false;

    private void Awake()
    {
        birdAudio = GetComponent<AudioSource>();

        if (birdAudio == null)
        {
            birdAudio = gameObject.AddComponent<AudioSource>();
        }

        if (chirp != null)
        {
            birdAudio.clip = chirp;
            birdAudio.loop = true;
            birdAudio.playOnAwake = false;

            birdAudio.spatialBlend = 1f;

            birdAudio.rolloffMode = AudioRolloffMode.Linear;
            birdAudio.minDistance = minDistance;
            birdAudio.maxDistance = maxDistance;

            birdAudio.volume = 1f;

            birdAudio.Play();
        }
    }

    private void OnMouseDown()
    {
        // The first-person controller performs a center-screen raycast in the new game.
        if (Badgewood.CampGameFlow.Instance != null) return;
        Observe();
    }

    public void Observe()
    {
        if (!Badgewood.CampGameFlow.CanInteract) return;
        if (collected) return;
        if (Badgewood.CampGameFlow.Instance != null) quest = Badgewood.CampGameFlow.Instance.birds;
        if (quest == null) quest = FindFirstObjectByType<BirdWatchingQuest>();
        if (quest == null) return;
        collected = true;
        
        if (birdAudio != null)
        {
            birdAudio.Stop();
        }
        quest.BirdClicked();
        gameObject.SetActive(false);
    }
}
