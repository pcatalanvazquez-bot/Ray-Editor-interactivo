using TMPro;
using UnityEngine;

/// <summary>
/// Traduce automáticamente un TMP_Text a partir de una clave y se refresca al cambiar de idioma.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;

    private TMP_Text label;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        LocalizationManager.LanguageChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        LocalizationManager.LanguageChanged -= Refresh;
    }

    /// <summary>Cambia la clave y actualiza el texto.</summary>
    /// <param name="newKey">Nueva clave de localización.</param>
    public void SetKey(string newKey)
    {
        key = newKey;
        Refresh();
    }

    private void Refresh()
    {
        if (label == null || string.IsNullOrEmpty(key)) return;
        label.text = LocalizationManager.Get(key);
    }
}
