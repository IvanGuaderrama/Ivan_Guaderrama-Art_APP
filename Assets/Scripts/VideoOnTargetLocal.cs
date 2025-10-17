using UnityEngine;
using UnityEngine.Video;
using Vuforia;

public class VideoOnTargetLocal : MonoBehaviour
{
    // ========= FUENTE =========
    [Header("Fuente local / URL")]
    public bool   useStreamingAssets = false;
    public string streamingFileName  = "Videos/clip.mp4";
    public VideoClip testClip; // opcional

    // ========= DIMENSIONES / POSICIÓN =========
    [Header("Dimensiones físicas")]
    [Tooltip("Ancho físico del target en metros (ej. 0.20 = 20 cm)")]
    public float targetWidthMeters = 0.20f;

    [Tooltip("Separación del plano respecto al target (m)")]
    public float zOffsetMeters = 0.001f;

    [Tooltip("Escala adicional sobre el tamaño calculado")]
    public float scaleMultiplier = 1.0f;

    [Header("Ajuste de orientación/offset")]
    public Vector3 overlayEulerFix = new Vector3(90, 0, 0);
    public float   xOffsetMeters   = 0f;
    public float   yOffsetMeters   = 0f;

    // ========= CHROMA (opcional) =========
    [Header("Chroma key (opcional)")]
    public bool  useChromaKey     = false;
    public Color keyColor         = Color.green;
    [Range(0,1)] public float threshold  = 0.08f;
    [Range(0,1)] public float tolerance  = 0.04f;
    [Range(0,1)] public float despill    = 0.40f;
    [Range(0,1)] public float satMin     = 0.45f;
    [Range(0,1)] public float valMin     = 0.22f;

    // ========= AUDIO =========
    [Header("Audio")]
    public bool       enableAudio = true;
    public AudioSource outputAudioSource;
    [Range(0,1)] public float audioVolume = 1f;

    // ========= DEBUG =========
    [Header("Debug")]
    public bool logOnScreen = false;

    // ========= PRIVADOS =========
    GameObject       quad;
    MeshRenderer     mr;
    VideoPlayer      vp;
    RenderTexture    rt;
    ObserverBehaviour boundObserver; // si lo encontramos en padres, nos enganchamos

    // ----- Wrappers en PascalCase (compatibilidad con otros scripts) -----
    public bool   UseStreamingAssets { get => useStreamingAssets; set => useStreamingAssets = value; }
    public string StreamingFileName  { get => streamingFileName;  set => streamingFileName  = value; }
    public VideoClip TestClip        { get => testClip;           set => testClip           = value; }

    public float  TargetWidthMeters  { get => targetWidthMeters;  set => targetWidthMeters  = value; }
    public float  ZOffsetMeters      { get => zOffsetMeters;      set => zOffsetMeters      = value; }
    public float  ScaleMultiplier    { get => scaleMultiplier;    set => scaleMultiplier    = value; }

    public Vector3 OverlayEulerFix   { get => overlayEulerFix;    set => overlayEulerFix    = value; }
    public float  XOffsetMeters      { get => xOffsetMeters;      set => xOffsetMeters      = value; }
    public float  YOffsetMeters      { get => yOffsetMeters;      set => yOffsetMeters      = value; }

    public bool   EnableAudio        { get => enableAudio;        set => enableAudio        = value; }

    // =========================================================================

    void Awake()
    {
        // Encuentra el ObserverBehaviour en este objeto o en los padres (ImageTarget creado por CloudReco)
        boundObserver = GetComponent<ObserverBehaviour>();
        if (!boundObserver) boundObserver = GetComponentInParent<ObserverBehaviour>();

        if (boundObserver != null)
            boundObserver.OnTargetStatusChanged += OnStatusChanged;
    }

    void OnDestroy()
    {
        if (boundObserver != null)
            boundObserver.OnTargetStatusChanged -= OnStatusChanged;

        if (rt) rt.Release();
    }

    void OnStatusChanged(ObserverBehaviour o, TargetStatus s)
    {
        bool tracked = (s.Status == Status.TRACKED || s.Status == Status.EXTENDED_TRACKED);
        if (tracked) Show(); else Hide();
    }

    // ================== SETUP ==================
    void EnsureSetup()
    {
        if (quad != null) return;

        quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "VideoPlane";
        quad.transform.SetParent(transform, false);
        quad.transform.localPosition    = new Vector3(xOffsetMeters, yOffsetMeters, zOffsetMeters);
        quad.transform.localEulerAngles = overlayEulerFix;

        mr = quad.GetComponent<MeshRenderer>();
        mr.material = new Material(Shader.Find("Unlit/Texture"));

        // Shader de chroma (si existe)
        if (useChromaKey)
        {
            Shader sh = Resources.Load<Shader>("Shaders/ChromaKeyMobile");
            if (!sh) sh = Shader.Find("Unlit/ChromaKeyMobile");
            if (sh) mr.material.shader = sh;

            mr.material.SetColor("_KeyColor", keyColor);
            mr.material.SetFloat("_Threshold", threshold);
            mr.material.SetFloat("_Tolerance", tolerance);
            mr.material.SetFloat("_Despill", despill);
            mr.material.SetFloat("_SatMin",  satMin);
            mr.material.SetFloat("_ValMin",  valMin);
        }

        vp = quad.AddComponent<VideoPlayer>();
        vp.playOnAwake  = false;
        vp.isLooping    = true;
        vp.renderMode   = VideoRenderMode.RenderTexture;
        vp.errorReceived    += (p, m) => Debug.LogError("[VideoOnTargetLocal] " + m);
        vp.prepareCompleted += OnPrepared;

        if (enableAudio)
        {
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            if (!outputAudioSource) outputAudioSource = gameObject.AddComponent<AudioSource>();
            outputAudioSource.playOnAwake = false;
            outputAudioSource.volume      = audioVolume;
            vp.SetTargetAudioSource(0, outputAudioSource);
        }
        else
        {
            vp.audioOutputMode = VideoAudioOutputMode.None;
        }

        rt = new RenderTexture(1024, 1024, 0, RenderTextureFormat.ARGB32);
        rt.Create();
        vp.targetTexture = rt;
        mr.material.mainTexture = rt;
    }

    // ================== PREPARE CALLBACK ==================
    void OnPrepared(VideoPlayer p)
    {
        float aspect = 16f / 9f;
        if (p.texture != null) aspect = (float)p.texture.width / p.texture.height;

        float width  = targetWidthMeters * Mathf.Max(0.01f, scaleMultiplier);
        float height = width / aspect;

        quad.transform.localScale = new Vector3(width, height, 1f);

        p.Play();
        if (enableAudio && outputAudioSource) outputAudioSource.Play();
    }

    // ================== API PÚBLICA ==================
    public void Show()
    {
        EnsureSetup();

        // Si solo quieres visibilidad, comenta este bloque de reproducción
        if (useStreamingAssets)
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, streamingFileName);
#if UNITY_ANDROID && !UNITY_EDITOR
            PlayFromUrl(path);
#else
            PlayFromUrl("file://" + path);
#endif
        }
        else if (testClip)
        {
            vp.source = VideoSource.VideoClip;
            vp.clip   = testClip;
            quad.SetActive(true);
            vp.Prepare();
        }
        else
        {
            quad.SetActive(true);
        }
    }

    public void Hide()
    {
        StopIfPlaying();
        if (quad) quad.SetActive(false);
    }

    public void StopIfPlaying()
    {
        if (vp != null && vp.isPlaying) vp.Stop();
        if (enableAudio && outputAudioSource && outputAudioSource.isPlaying) outputAudioSource.Stop();
    }

    public void PlayFromUrl(string url)
    {
        EnsureSetup();
        vp.source = VideoSource.Url;
        vp.url    = url;
        quad.SetActive(true);
        vp.Prepare();
        Debug.Log("[VideoOnTargetLocal] PlayFromUrl: " + url);
    }

    public void PlayFromUrl(string url, Transform parent)
    {
        if (parent && transform.parent != parent)
            transform.SetParent(parent, false);

        PlayFromUrl(url);
    }
}
