using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public class WelcomeSceneManager : MonoBehaviour
{
    [Header("Paneles de UI")]
    public GameObject menuPanel; // Arrastra tu MenuPanel aquí

    void Start()
    {
        // Aseguramos que el panel del menú esté oculto al iniciar.
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }
    }

    // --- LÓGICA DEL MENÚ DE HAMBURGUESA ---
    public void ToggleMenuPanel()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(!menuPanel.activeSelf);
        }
    }
    
    public void OnWebsiteButton() // Botón DENTRO del menú
    {
        Application.OpenURL("https://www.ivanguaderrama.com/");
    }

    public void OnStoreButton() // Botón DENTRO del menú
    {
        Application.OpenURL("https://www.ivanguaderramaonlinestore.com/");
    }

    public void OnIvanGuaderramaBioButton() // Botón DENTRO del menú
    {
        Application.OpenURL("https://www.ivanguaderrama.com/contemporary-christian-artist/");
    }

    // --- FUNCIONES DE LA PANTALLA PRINCIPAL ---

    public void OnEnjoyButton()
    {
        SceneManager.LoadScene("Ivan_Guaderrama-Art");
    }

    public void OnShopButton() // Botón "Shop Now!" de la pantalla principal
    {
        Application.OpenURL("https://www.ivanguaderramaonlinestore.com/");
    }
    
    // --- FUNCIONES DE REDES SOCIALES ---

    public void OnInstagramButton()
    {
        Application.OpenURL("instagram://user?username=ivanguaderramaart");
    }

    public void OnFacebookButton()
    {
        Application.OpenURL("fb://page/142103389182310");
    }

    public void OnYouTubeButton()
    {
        Application.OpenURL("https://www.youtube.com/@IvanGuaderrama");
    }

    public void OnPinterestButton()
    {
        Application.OpenURL("pinterest://user/ivanguaderrama");
    }

    public void OnPrivacyPolicyButton()
    {
        Application.OpenURL("https://ivanguaderrama.com/policies/privacy-policy");
    }

    // --- FUNCIONES DE UTILIDAD ---
    
    public void OnTroubleshootButton()
    {
        // URL actualizada.
        Application.OpenURL("https://www.ivanguaderrama.com/app-troubleshooting/"); 
    }

    public void OnCleanAppButton()
    {
        string persistentDataPath = Application.persistentDataPath;
        if (Directory.Exists(persistentDataPath))
        {
            Directory.Delete(persistentDataPath, true);
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}