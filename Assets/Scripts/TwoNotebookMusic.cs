
using UnityEngine;

public class TwoNotebookMusic : MonoBehaviour
{
    public GameControllerScript gameController;
    public AudioSource audioSource;
    public AudioClip music;

    private bool musicPlayed = false;

    void Update()
    {
        if (gameController == null || audioSource == null || music == null)
            return;

        int count = gameController.notebooks;

        if (!musicPlayed && count >= 2)
        {
            musicPlayed = true;
            audioSource.clip = music;
            audioSource.loop = true;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 1f;
            audioSource.mute = false;
            audioSource.Play();

            Debug.Log("Defter müziði baþlatýldý! Defter sayýsý: " + count
                + " | Ses çalýyor mu: " + audioSource.isPlaying);
        }
    }
}
