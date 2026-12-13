using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Botón de la paleta lateral: muestra el icono y el nombre de un PlaceableData.</summary>
[RequireComponent(typeof(Button))]
public class UIObjectButton : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private LocalizedText label;

    /// <summary>Configura el botón.</summary>
    /// <param name="data">Objeto que representa.</param>
    /// <param name="onClicked">Acción al pulsarlo.</param>
    public void Setup(PlaceableData data, Action<PlaceableData> onClicked)
    {
        if (iconImage != null) iconImage.sprite = data.Icon;
        if (label != null) label.SetKey(data.NameKey);

        GetComponent<Button>().onClick.AddListener(() => onClicked?.Invoke(data));
    }
}
