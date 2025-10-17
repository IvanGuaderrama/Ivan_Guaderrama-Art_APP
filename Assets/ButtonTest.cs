using UnityEngine;
using TMPro;

public class ButtonTest : MonoBehaviour
{
    public TextMeshProUGUI statusText;

    public void OnButtonClick()
    {
        if (statusText != null)
        {
            statusText.text = "¡EL BOTÓN FUNCIONA!";
        }
        Debug.Log("¡EL BOTÓN FUNCIONA!");
    }
}