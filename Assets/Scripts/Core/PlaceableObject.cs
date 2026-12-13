using UnityEngine;

/// <summary>
/// Marca un objeto como modificable (mover, rotar, eliminar). El suelo y las paredes NO lo llevan,
/// así el EditorManager sabe distinguir un objeto editable de una superficie.
/// También contiene el feedback visual: resaltado y animaciones de colocar y eliminar.
/// </summary>
public class PlaceableObject : MonoBehaviour
{
    [Header("Nombre (clave de localización)")]
    [SerializeField] private string nameKey = "obj.generic";

    [Header("Resaltado")]
    [SerializeField] private Color highlightColor = new Color(1f, 0.9f, 0.4f, 1f);

    [Header("Animaciones")]
    [SerializeField] private Vector3 squashScale = new Vector3(1.2f, 0.8f, 1.2f);
    [SerializeField] private float placeAnimationDuration = 0.2f;
    [SerializeField] private float deleteAnimationDuration = 0.25f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Renderer[] cachedRenderers;
    private MaterialPropertyBlock propertyBlock;
    private Vector3 baseScale;

    /// <summary>Clave de localización del nombre del objeto.</summary>
    public string NameKey => nameKey;

    private void Awake()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
        baseScale = transform.localScale;
    }

    /// <summary>Asigna la clave de nombre (la llama el EditorManager al instanciar).</summary>
    /// <param name="newNameKey">Clave de localización.</param>
    public void Initialize(string newNameKey)
    {
        nameKey = newNameKey;
    }

    /// <summary>Activa o desactiva el resaltado de color.</summary>
    /// <param name="highlighted">True para resaltar el objeto.</param>
    public void SetHighlighted(bool highlighted)
    {
        foreach (Renderer rend in cachedRenderers)
        {
            if (rend == null) continue;

            if (!highlighted)
            {
                rend.SetPropertyBlock(null);
                continue;
            }

            Material material = rend.sharedMaterial;
            if (material == null) continue;

            rend.GetPropertyBlock(propertyBlock);
            if (material.HasProperty(BaseColorId))
                propertyBlock.SetColor(BaseColorId, material.GetColor(BaseColorId) * highlightColor);
            if (material.HasProperty(ColorId))
                propertyBlock.SetColor(ColorId, material.GetColor(ColorId) * highlightColor);
            rend.SetPropertyBlock(propertyBlock);
        }
    }

    /// <summary>Animación de "aterrizaje" (squash and stretch).</summary>
    public void PlayPlaceAnimation()
    {
        LeanTween.cancel(gameObject);
        transform.localScale = baseScale;

        Vector3 squashed = Vector3.Scale(baseScale, squashScale);
        float halfDuration = placeAnimationDuration * 0.5f;

        LeanTween.scale(gameObject, squashed, halfDuration)
            .setEaseOutQuad()
            .setOnComplete(() => LeanTween.scale(gameObject, baseScale, halfDuration).setEaseOutBack());
    }

    /// <summary>Hace desaparecer el objeto escalándolo a cero y lo destruye.</summary>
    public void PlayDeleteAnimation()
    {
        foreach (Collider objectCollider in GetComponentsInChildren<Collider>())
            objectCollider.enabled = false;

        LeanTween.cancel(gameObject);
        LeanTween.scale(gameObject, Vector3.zero, deleteAnimationDuration)
            .setEaseInBack()
            .setOnComplete(() => Destroy(gameObject));
    }
}
