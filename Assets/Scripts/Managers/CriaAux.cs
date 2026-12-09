using UnityEngine;


public class CriaAux : MonoBehaviour 
    

{
    [SerializeField] private GameObject criaPihuchen;
    
    void Start()
    {
        
        if(GameManager.Instance.MisionesState == Misiones.BusquedaPihuchen && !GameManager.Instance.cria1Destruida)
        {
            criaPihuchen.SetActive(true);
        }
    }
}