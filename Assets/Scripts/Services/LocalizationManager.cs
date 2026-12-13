using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Idiomas disponibles.</summary>
public enum Language
{
    Spanish,
    English
}

/// <summary>Una entrada del diccionario de textos.</summary>
[Serializable]
public class LocalizationEntry
{
    public string key;
    [TextArea] public string spanish;
    [TextArea] public string english;
}

/// <summary>
/// Diccionario de textos. Uso: LocalizationManager.Get("msg.move.select");
/// Al añadir el componente se cargan las traducciones por defecto.
/// </summary>
[DefaultExecutionOrder(-100)]
public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    /// <summary>Se lanza al cambiar de idioma para que los textos se refresquen.</summary>
    public static event Action LanguageChanged;

    [SerializeField] private Language currentLanguage = Language.Spanish;
    [SerializeField] private List<LocalizationEntry> entries = new List<LocalizationEntry>();

    private readonly Dictionary<string, LocalizationEntry> lookup = new Dictionary<string, LocalizationEntry>();

    /// <summary>Idioma actual.</summary>
    public Language CurrentLanguage => currentLanguage;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        foreach (LocalizationEntry entry in entries) lookup[entry.key] = entry;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Devuelve el texto traducido de una clave (o la propia clave si no existe).</summary>
    /// <param name="key">Clave de localización.</param>
    public static string Get(string key)
    {
        if (Instance == null || string.IsNullOrEmpty(key)) return key;
        return Instance.Translate(key);
    }

    /// <summary>Devuelve el texto traducido aplicando string.Format con los argumentos.</summary>
    /// <param name="key">Clave de localización.</param>
    /// <param name="args">Valores para {0}, {1}...</param>
    public static string Get(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }

    /// <summary>Cambia el idioma y avisa a todos los LocalizedText.</summary>
    /// <param name="language">Nuevo idioma.</param>
    public void SetLanguage(Language language)
    {
        currentLanguage = language;
        LanguageChanged?.Invoke();
    }

    private string Translate(string key)
    {
        if (!lookup.TryGetValue(key, out LocalizationEntry entry))
        {
            Debug.LogWarning($"[Localization] Clave sin traducir: {key}");
            return key;
        }

        string text = currentLanguage == Language.Spanish ? entry.spanish : entry.english;
        return string.IsNullOrEmpty(text) ? key : text;
    }

    private void Reset()
    {
        LoadDefaultEntries();
    }

    [ContextMenu("Cargar traducciones por defecto")]
    private void LoadDefaultEntries()
    {
        entries.Clear();

        Add("ui.action.create", "Crear", "Create");
        Add("ui.action.move", "Mover", "Move");
        Add("ui.action.rotate", "Rotar", "Rotate");
        Add("ui.action.delete", "Eliminar", "Delete");
        Add("ui.cancel", "Cancelar", "Cancel");
        Add("ui.menu.create_title", "Crear", "Create");
        Add("ui.popup.delete_question", "¿Quieres eliminar {0}?", "Do you want to delete {0}?");
        Add("ui.popup.delete_confirm", "Eliminar", "Delete");
        Add("ui.popup.delete_cancel", "Mejor no", "Better not");

        Add("msg.create.choose", "Elige un objeto del menú", "Choose an object from the menu");
        Add("msg.create.place", "Mueve el ratón y haz clic para colocar el objeto", "Move the mouse and click to place the object");
        Add("msg.move.select", "Haz clic sobre un objeto para moverlo", "Click an object to move it");
        Add("msg.move.drag", "Mueve el ratón para mover el objeto y suelta el clic para terminar", "Move the mouse to move the object and release to finish");
        Add("msg.rotate.select", "Haz clic sobre un objeto para rotarlo", "Click an object to rotate it");
        Add("msg.rotate.rotate", "Mueve el ratón a derecha o izquierda para rotar y haz clic para terminar", "Move the mouse left or right to rotate and click to finish");
        Add("msg.delete.select", "Haz clic sobre un objeto para eliminarlo", "Click an object to delete it");

        Add("obj.generic", "Objeto", "Object");
        Add("obj.chair", "Silla", "Chair");
        Add("obj.table", "Mesa", "Table");
        Add("obj.lamp", "Lámpara", "Lamp");
        Add("obj.plant", "Planta", "Plant");
    }

    private void Add(string key, string spanish, string english)
    {
        entries.Add(new LocalizationEntry { key = key, spanish = spanish, english = english });
    }
}
