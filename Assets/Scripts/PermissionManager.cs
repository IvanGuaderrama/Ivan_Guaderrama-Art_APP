using UnityEngine;
#if PLATFORM_ANDROID
using UnityEngine.Android;
#endif

public class PermissionManager : MonoBehaviour
{
    void Awake()
    {
        // Solicitamos los permisos tan pronto como sea posible.
        RequestCameraPermission();
        RequestStoragePermission();
    }

    public void RequestCameraPermission()
    {
        #if PLATFORM_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
        }
        #endif
    }

    public void RequestStoragePermission()
    {
        #if PLATFORM_ANDROID
        // En versiones modernas de Android, este permiso controla el acceso a la galería.
        if (!Permission.HasUserAuthorizedPermission(Permission.ExternalStorageWrite))
        {
            Permission.RequestUserPermission(Permission.ExternalStorageWrite);
        }
        #endif
    }
}