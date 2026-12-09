using UnityEngine;


public class CriaAux : MonoBehaviour 
    

{
    [SerializeField] private GameObject criaPihuchen;
    public GameObject Enemigos;
    
    void Start()
    {
        
        if(GameManager.Instance.MisionesState == Misiones.BusquedaPihuchen && !GameManager.Instance.cria1Destruida)
        {
            Enemigos.SetActive(true);
            criaPihuchen.SetActive(true);
        }
    }
}