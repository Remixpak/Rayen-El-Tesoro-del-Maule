
using UnityEngine;

public class MusicAux : MonoBehaviour {

    [SerializeField] private AudioClip BgMusic;
    void Start()
    {
        AudioManager.PlayMusic(BgMusic);
    }
    
}
