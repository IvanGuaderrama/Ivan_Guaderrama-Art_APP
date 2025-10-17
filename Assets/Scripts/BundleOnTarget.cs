using UnityEngine;
using System.Collections;

public class BundleOnTarget : MonoBehaviour
{
    // Carga muy simple / stub para no romper compilación.
    public void LoadFromUrl(
        string bundleUrl,
        string entryPrefab,
        Transform parentForContent,
        float widthMeters,
        Vector3 localOffset,
        Vector3 eulerLocal,
        float uniformScale)
    {
        Debug.Log($"[BundleOnTarget] (stub) bundleUrl={bundleUrl}, entry={entryPrefab}");
        // Crea un placeholder para visualizar algo y que todo siga anclado.
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "BundlePlaceholder";
        go.transform.SetParent(parentForContent, false);
        go.transform.localPosition = localOffset;
        go.transform.localEulerAngles = eulerLocal;
        float s = Mathf.Max(0.01f, widthMeters) * Mathf.Max(0.01f, uniformScale);
        go.transform.localScale = new Vector3(s, s, s * 0.1f);
    }
}
