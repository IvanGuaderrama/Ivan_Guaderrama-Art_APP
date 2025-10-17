using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;
using Vuforia;
using TMPro;
using UnityEngine.SceneManagement;

public class CameraFeaturesController : MonoBehaviour
{
    [Header("Main UI")]
    public GameObject mainCanvas;

    [Header("Preview UI")]
    public GameObject previewCanvas;
    public UnityEngine.UI.Image previewImage;
    
    [Header("Notification UI")]
    public GameObject notificationPanel;
    public TextMeshProUGUI notificationText;

    [Header("Debug UI (Optional)")]
    public TextMeshProUGUI debugText;

    #pragma warning disable CS0414 // Desactivamos el aviso para esta variable específica, ya que sí la usamos.
    private bool isFlashOn = false;
    #pragma warning restore CS0414 // Reactivamos el aviso para el resto del código.

    private string lastScreenshotPath;

    void Start()
    {
        if (previewCanvas != null) previewCanvas.SetActive(false);
        if (notificationPanel != null) notificationPanel.SetActive(false);
        if (debugText != null) debugText.text = "App started.";
    }

    // NOTA: Asegúrate de que una escena llamada "WelcomeScene" esté añadida en tus Build Settings (File -> Build Settings).
    public void GoToWelcomeScene()
    {
        SceneManager.LoadScene("WelcomeScene");
    }

    public void ToggleFlash()
    {
        #if UNITY_EDITOR
        Debug.LogWarning("Flash cannot be activated in the Unity Editor.");
        #else
        bool newFlashState = !isFlashOn;
        bool success = VuforiaBehaviour.Instance.CameraDevice.SetFlash(newFlashState);
        
        if (success)
        {
            isFlashOn = newFlashState;
            if (debugText != null) debugText.text = "Flash is " + (isFlashOn ? "ON" : "OFF");
        }
        #endif
    }

    public void TakePhoto()
    {
        if (debugText != null) debugText.text = "Initiating photo capture...";
        StartCoroutine(CaptureAndShowPreview());
    }

    private IEnumerator CaptureAndShowPreview()
    {
        if (mainCanvas != null) mainCanvas.SetActive(false);
        yield return new WaitForEndOfFrame();

        Texture2D ss = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        ss.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        ss.Apply();
        
        lastScreenshotPath = Path.Combine(Application.persistentDataPath, "temp_photo.png");
        File.WriteAllBytes(lastScreenshotPath, ss.EncodeToPNG());

        Sprite previewSprite = Sprite.Create(ss, new Rect(0.0f, 0.0f, ss.width, ss.height), new Vector2(0.5f, 0.5f), 100.0f);
        
        if (previewImage != null)
        {
            previewImage.sprite = previewSprite;
            AspectRatioFitter fitter = previewImage.GetComponent<AspectRatioFitter>();
            if (fitter != null)
            {
                //fitter.aspectRatio = (float)ss.width / (float)ss.height;
            }
        }
        
        if (previewCanvas != null) previewCanvas.SetActive(true);
        if (debugText != null) debugText.text = "Showing preview.";
    }
    
    // NOTA: Esta función depende de un asset de terceros llamado "NativeGallery".
    // Asegúrate de tenerlo importado en tu proyecto.
    public void OnDownloadButtonClick()
    {
        if (string.IsNullOrEmpty(lastScreenshotPath))
        {
            ClosePreview();
            return;
        }
        
        NativeGallery.SaveImageToGallery(lastScreenshotPath, "Ivan Guaderrama Art", "AR_Photo_{0}.png");

        ClosePreview();
        
        StartCoroutine(ShowNotification("Saved to gallery!"));
    }
    
    public void OnClosePreviewClick()
    {
        ClosePreview();
    }

    private void ClosePreview()
    {
        if (previewImage != null && previewImage.sprite != null)
        {
            Destroy(previewImage.sprite.texture);
            previewImage.sprite = null;
        }

        if (previewCanvas != null) previewCanvas.SetActive(false);

        if (mainCanvas != null) mainCanvas.SetActive(true);
        if (debugText != null) debugText.text = "Preview closed.";
    }

    private IEnumerator ShowNotification(string message)
    {
        if (notificationPanel == null || notificationText == null) yield break;

        notificationText.text = message;
        notificationPanel.SetActive(true);

        yield return new WaitForSeconds(2.5f);

        notificationPanel.SetActive(false);
    }
}