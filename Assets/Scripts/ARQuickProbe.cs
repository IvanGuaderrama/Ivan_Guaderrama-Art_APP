using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Vuforia;

public class ARQuickProbe : MonoBehaviour
{
    [Header("Asignar en Inspector")]
    [SerializeField] private TextMeshProUGUI debugText;
    [SerializeField] private GameObject augmentationPrefab; // lo usaremos en el Paso 3

    private readonly HashSet<ObserverBehaviour> _subscribed = new();
    private readonly Dictionary<ObserverBehaviour, GameObject> _spawned = new();

    void Start()
    {
        StartCoroutine(AttachLoop());
    }

    IEnumerator AttachLoop()
    {
        // Cada 0.5 s busca nuevos targets y se suscribe a sus eventos
        var wait = new WaitForSeconds(0.5f);
        while (true)
        {
            foreach (var ob in FindObjectsOfType<ObserverBehaviour>(true))
            {
                if (!_subscribed.Contains(ob))
                {
                    ob.OnTargetStatusChanged += OnTargetStatusChanged;
                    _subscribed.Add(ob);
                    Log($"[Probe] Suscrito a: {SafeName(ob)}");
                }
            }
            yield return wait;
        }
    }

    void OnDestroy()
    {
        foreach (var ob in _subscribed)
        {
            if (ob) ob.OnTargetStatusChanged -= OnTargetStatusChanged;
        }
        _subscribed.Clear();
    }

    void OnTargetStatusChanged(ObserverBehaviour ob, TargetStatus status)
    {
        bool tracked = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
        string msg = (tracked ? "FOUND " : "LOST  ") + $"[{SafeName(ob)}] {status.Status}/{status.StatusInfo}";
        Log(msg);

        // Mostrar/ocultar la augmentación si ya la tenemos
        if (augmentationPrefab != null)
        {
            if (tracked)
            {
                if (!_spawned.TryGetValue(ob, out var go) || go == null)
                {
                    go = Instantiate(augmentationPrefab, ob.transform);
                    go.transform.localPosition = Vector3.zero;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one * 0.2f; // tamaño razonable
                    _spawned[ob] = go;
                }
                _spawned[ob].SetActive(true);
            }
            else
            {
                if (_spawned.TryGetValue(ob, out var go) && go) go.SetActive(false);
            }
        }
    }

    string SafeName(ObserverBehaviour ob) => 
        !string.IsNullOrEmpty(ob.TargetName) ? ob.TargetName : ob.name;

    void Log(string text)
    {
        Debug.Log(text);
        if (debugText) debugText.text = text;
    }
}
