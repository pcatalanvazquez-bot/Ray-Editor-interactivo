using UnityEngine;

/// <summary>
/// Datos de un objeto que se puede crear desde el menú lateral.
/// Crear con: clic derecho > Create > Editor > Placeable Data.
/// </summary>
[CreateAssetMenu(fileName = "PlaceableData", menuName = "Editor/Placeable Data")]
public class PlaceableData : ScriptableObject
{
    [Tooltip("Clave de localización del nombre, por ejemplo obj.chair")]
    [SerializeField] private string nameKey = "obj.chair";
    [SerializeField] private Sprite icon;
    [SerializeField] private GameObject prefab;

    public string NameKey => nameKey;
    public Sprite Icon => icon;
    public GameObject Prefab => prefab;
}
