using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menú lateral con la paleta de objetos. Solo se muestra en el estado CreateChoosing.
/// Pivote (1, 0.5) y ancla a la derecha. Posición en pantalla = la que tenga en el editor.
/// </summary>
public class UIObjectMenu : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private float hiddenExtraMargin = 40f;
    [SerializeField] private float slideDuration = 0.3f;

    [Header("Contenido")]
    [SerializeField] private Transform buttonsContainer;
    [SerializeField] private UIObjectButton buttonPrefab;
    [SerializeField] private Button closeButton;
    [SerializeField] private PlaceableData[] placeables;

    private float shownX;
    private bool isVisible;

    private void Awake()
    {
        shownX = panel.anchoredPosition.x;
        panel.anchoredPosition = new Vector2(GetHiddenX(), panel.anchoredPosition.y);

        BuildButtons();
        if (closeButton != null)
            closeButton.onClick.AddListener(() => EditorManager.Instance.CancelCurrentMode());
    }

    private void OnEnable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    private void BuildButtons()
    {
        foreach (PlaceableData data in placeables)
        {
            UIObjectButton button = Instantiate(buttonPrefab, buttonsContainer);
            button.Setup(data, OnPlaceableChosen);
        }
    }

    private void OnPlaceableChosen(PlaceableData data)
    {
        EditorManager.Instance.SelectPlaceableToCreate(data);
    }

    private void HandleStateChanged(EditorState state)
    {
        bool shouldShow = state == EditorState.CreateChoosing;
        if (shouldShow == isVisible) return;

        isVisible = shouldShow;
        float targetX = shouldShow ? shownX : GetHiddenX();

        LeanTween.cancel(panel.gameObject);
        LeanTween.move(panel, new Vector3(targetX, panel.anchoredPosition.y, 0f), slideDuration)
            .setEase(shouldShow ? LeanTweenType.easeOutBack : LeanTweenType.easeInCubic)
            .setIgnoreTimeScale(true);
    }

    private float GetHiddenX()
    {
        return shownX + panel.rect.width + hiddenExtraMargin;
    }
}
