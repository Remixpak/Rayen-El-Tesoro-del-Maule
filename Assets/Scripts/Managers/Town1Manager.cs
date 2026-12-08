using UnityEngine;

public class Town1Manager : LevelManager
{
    [SerializeField] private GameObject criaPihuchen;
    [SerializeField] private AudioClip BgMusic;
    protected override void Start()
    {
        base.Start();
        
        AudioManager.PlayMusic(BgMusic);
        if (GameManager.Instance.MisionesState == Misiones.BusquedaPihuchen && !GameManager.Instance.cria2Destruida)
        {
            criaPihuchen.SetActive(true);
        }
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
