using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using UnityEngine.Networking;

public class NewsletterManager : MonoBehaviour
{
    [Header("UI del Formulario")]
    public GameObject formPanel;
    public TMP_InputField nameField;
    public TMP_InputField emailField;

    [Header("UI de Notificación")]
    public GameObject notificationPanel;
    public TextMeshProUGUI notificationText;

    void Start()
    {
        if (notificationPanel != null) notificationPanel.SetActive(false);
        if (formPanel == null) Debug.LogError("ERROR: El 'formPanel' no está asignado en el Inspector.");
        if (PlayerPrefs.GetInt("HasCompletedNewsletter", 0) == 1)
        {
            GoToWelcomeScene();
        }
    }

    public void OnSubmitButton()
    {
        if (formPanel != null) formPanel.SetActive(false);
        string userName = nameField.text;
        string userEmail = emailField.text;

        if (string.IsNullOrEmpty(userEmail) || !userEmail.Contains("@"))
        {
            StartCoroutine(ShowTemporaryNotification("Por favor, introduce un correo válido.", 2.5f, false, true));
            return;
        }
        
        StartCoroutine(SubmissionProcess(userName, userEmail));
    }

    public void OnSkipButton()
    {
        PlayerPrefs.SetInt("HasCompletedNewsletter", 1);
        GoToWelcomeScene();
    }

    private IEnumerator SubmissionProcess(string name, string email)
    {
        StartCoroutine(ShowTemporaryNotification("Enviando...", 15f));

        string authToken = "99d20ff7803446fb8eed90aea29cd308";
        string listId = "1157359";
        string apiUrl = "https://acumbamail.com/api/1/addSubscriber/";

        WWWForm form = new WWWForm();
        form.AddField("auth_token", authToken);
        form.AddField("list_id", listId);
        form.AddField("update_subscriber", "1");
        form.AddField("double_optin", "0");
        
        // --- INTENTO DEFINITIVO: ENVIAR EL EMAIL EN AMBOS FORMATOS ---
        // 1. Email como campo principal (para satisfacer el mensaje de error del servidor)
        form.AddField("email", email);
        
        // 2. Email y Nombre dentro de merge_fields (para satisfacer la documentación de la función y los campos de la lista)
        form.AddField("merge_fields[*|EMAIL|*]", email);
        if (!string.IsNullOrEmpty(name))
        {
            form.AddField("merge_fields[*|NAME|*]", name);
        }
        
        using (UnityWebRequest www = UnityWebRequest.Post(apiUrl, form))
        {
            yield return www.SendWebRequest();

            if (notificationPanel != null) notificationPanel.SetActive(false);

            if (www.responseCode == 200 || www.responseCode == 201)
            {
                Debug.Log("Suscripción exitosa: " + www.downloadHandler.text);
                PlayerPrefs.SetInt("HasCompletedNewsletter", 1);
                StartCoroutine(ShowTemporaryNotification("¡Gracias por suscribirte!", 3f, true));
            }
            else
            {
                string serverResponse = www.downloadHandler.text;
                Debug.LogError("Error en la suscripción: " + www.responseCode + " - " + serverResponse);
                StartCoroutine(ShowTemporaryNotification("Error: " + serverResponse, 4f, false, true));
            }
        }
    }
    
    private void GoToWelcomeScene()
    {
        SceneManager.LoadScene("WelcomeScene");
    }
    
    private IEnumerator ShowTemporaryNotification(string message, float duration = 2.5f, bool changeSceneAfter = false, bool reactivateFormPanel = false)
    {
        if (notificationPanel == null || notificationText == null)
        {
            Debug.LogError("No se puede mostrar la notificación porque los paneles no están asignados en el Inspector.");
            yield break;
        }

        notificationText.text = message;
        notificationPanel.SetActive(true);

        yield return new WaitForSeconds(duration);


        notificationPanel.SetActive(false);

        if (reactivateFormPanel && formPanel != null)
        {
            formPanel.SetActive(true);
        }

        if (changeSceneAfter)
        {
            GoToWelcomeScene();
        }
    }
}