using UnityEngine;
using UnityEngine.UI;

/// <summary>Reproduce un sonido al pulsar el botón. Añadir a cualquier Button.</summary>
[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    [SerializeField] private SfxType sound = SfxType.ButtonClick;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() => AudioManager.Play(sound));
    }
}
