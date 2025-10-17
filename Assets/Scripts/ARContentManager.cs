using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;
using System.Collections;
using System.Collections.Generic;
using Vuforia;
using TMPro;

// Estructuras de datos que coinciden con la respuesta JSON de tu API
[System.Serializable]
public class TargetProperty
{
    public string target_name;
    public string video_link;
}

[System.Serializable]
public class GalleryApiResponse
{
    public string code;
    public string message;
    public List<TargetProperty> TargetPropertyInstance;
}

public class ARContentManager : MonoBehaviour
{
    [Header("Conexiones de la Escena (Asignar en Inspector)")]
    [SerializeField] private GameObject videoQuad;
    [SerializeField] private ObserverBehaviour targetObserver;
    [SerializeField] private TextMeshProUGUI debugText;

    // --- Variables internas del script ---
    private VideoPlayer videoPlayer;
    private Dictionary<string, string> artworkCatalog = new Dictionary<string, string>();
    private bool isCatalogLoaded = false;
    private string currentTrackedTarget = null;
    private bool isVideoLoading = false;

    // URL base para los videos, corregida con tus datos.
    private const string videoBaseUrl = "https://www.ivanguaderramaapp.com/assets/uploads/video/";

    // --- Ciclo de Vida de Unity ---

    void Start()
    {
        InitializeComponents();
        StartCoroutine(LoadCatalogFromAPI());
    }

    void OnEnable()
    {
        // Suscripción a eventos para evitar memory leaks
        if (targetObserver != null)
        {
            targetObserver.OnTargetStatusChanged += OnTargetStatusChanged;
        }
    }

    void OnDisable()
    {
        // Desuscripción de eventos para evitar memory leaks
        if (targetObserver != null)
        {
            targetObserver.OnTargetStatusChanged -= OnTargetStatusChanged;
        }
        
        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.errorReceived -= OnVideoError;
        }
    }

    // --- Inicialización ---

    private void InitializeComponents()
    {
        UpdateDebugText("Inicializando componentes...");

        if (videoQuad == null)
        {
            UpdateDebugText("ERROR: 'videoQuad' no está asignado en el Inspector.");
            return;
        }

        videoPlayer = videoQuad.GetComponent<VideoPlayer>();
        if (videoPlayer == null)
        {
            videoPlayer = videoQuad.AddComponent<VideoPlayer>();
        }
            
        ConfigureVideoPlayer();
    }

    private void ConfigureVideoPlayer()
    {
        videoPlayer.renderMode = VideoRenderMode.MaterialOverride;
        videoPlayer.targetMaterialRenderer = videoQuad.GetComponent<Renderer>();
        videoPlayer.targetMaterialProperty = "_MainTex";
        videoPlayer.isLooping = true;
        videoPlayer.playOnAwake = false;
        
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.errorReceived += OnVideoError;
        
        videoQuad.SetActive(false);
    }

    // --- Lógica de Red y Catálogo ---

    private IEnumerator LoadCatalogFromAPI()
    {
        // URL y Clave de API corregidas con tus datos
        string apiUrl = "https://www.ivanguaderramaapp.com/index.php/api/v1/gallery/gallerylist";
        string apiKeyName = "API-KEY";
        string apiKeyValue = "artgallery";

        UpdateDebugText("Cargando catálogo desde API...");
        
        using (UnityWebRequest request = UnityWebRequest.Get(apiUrl))
        {
            // Usamos el método de cabecera (Header), que es el correcto para tu servidor
            request.SetRequestHeader(apiKeyName, apiKeyValue);
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string jsonResponse = request.downloadHandler.text;
                    GalleryApiResponse response = JsonUtility.FromJson<GalleryApiResponse>(jsonResponse);
                    
                    if (response != null && response.code == "1" && response.TargetPropertyInstance != null)
                    {
                        ProcessCatalogData(response.TargetPropertyInstance);
                    }
                    else
                    {
                        UpdateDebugText("Error: Respuesta JSON inválida o vacía.");
                    }
                }
                catch (System.Exception e)
                {
                    UpdateDebugText($"Error al procesar JSON: {e.Message}");
                }
            }
            else
            {
                UpdateDebugText($"Error de red: {request.error}. Reintentando en 5s...");
                yield return new WaitForSeconds(5f);
                StartCoroutine(LoadCatalogFromAPI());
            }
        }
    }

    private void ProcessCatalogData(List<TargetProperty> targets)
    {
        artworkCatalog.Clear();
        foreach (var target in targets)
        {
            if (!string.IsNullOrEmpty(target.target_name) && !string.IsNullOrEmpty(target.video_link))
            {
                artworkCatalog[target.target_name] = target.video_link;
            }
        }
        
        isCatalogLoaded = true;
        UpdateDebugText($"Catálogo cargado: {artworkCatalog.Count} obras listas.");
    }

    // --- Lógica de Detección de AR ---

    private void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus targetStatus)
    {
        if (targetStatus.Status == Status.TRACKED || targetStatus.Status == Status.EXTENDED_TRACKED)
        {
            HandleTargetFound(behaviour);
        }
        else
        {
            HandleTargetLost();
        }
    }

    private void HandleTargetFound(ObserverBehaviour behaviour)
    {
        string targetName = behaviour.TargetName;

        // Evitar que se active si ya estamos procesando este target o cargando un video
        if (targetName == currentTrackedTarget || isVideoLoading) return;
        
        currentTrackedTarget = targetName;
        UpdateDebugText($"Target DETECTADO: {targetName}");

        if (!isCatalogLoaded)
        {
            UpdateDebugText("Catálogo aún no cargado...");
            return;
        }
        
        if (artworkCatalog.ContainsKey(targetName))
        {
            string videoFileName = artworkCatalog[targetName];
            string fullVideoUrl = videoFileName.StartsWith("http") ? videoFileName : videoBaseUrl + videoFileName;
            
            UpdateDebugText($"Cargando video: {videoFileName}");
            videoPlayer.url = fullVideoUrl;
            isVideoLoading = true;
            videoPlayer.Prepare();
        }
        else
        {
            UpdateDebugText($"AVISO: Target '{targetName}' no encontrado en el catálogo.");
        }
    }
    
    private void HandleTargetLost()
    {
        if (currentTrackedTarget == null) return; // Si ya estaba perdido, no hacer nada

        UpdateDebugText("Target perdido.");
        currentTrackedTarget = null;
        isVideoLoading = false;
        
        if (videoPlayer != null)
        {
            videoPlayer.Stop();
        }
        
        videoQuad.SetActive(false);
    }
    
    // --- Manejadores de Eventos de Video ---

    private void OnVideoPrepared(VideoPlayer source)
    {
        isVideoLoading = false;

        // Doble chequeo para evitar que el video se reproduzca si el target se perdió mientras cargaba
        if (currentTrackedTarget != null)
        {
            videoQuad.SetActive(true);
            videoPlayer.Play();
            UpdateDebugText($"Reproduciendo: {currentTrackedTarget}");
        }
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        isVideoLoading = false;
        UpdateDebugText($"Error de video: {message}");
        videoQuad.SetActive(false);
    }

    // --- Utilidades ---

    private void UpdateDebugText(string message)
    {
        if (debugText != null)
        {
            debugText.text = message;
        }
        Debug.Log($"ARContentManager: {message}");
    }
}