using UnityEngine;

public class RemoteContentLoader : MonoBehaviour
{
    public string contentId;
    void Start()
    {
        Debug.Log("[RemoteContentLoader] contentId=" + contentId + " (aquí haremos la petición a tu API y montaremos el contenido remoto)");
    }
}
