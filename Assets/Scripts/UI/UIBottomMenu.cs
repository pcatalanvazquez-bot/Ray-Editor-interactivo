using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Menú de acciones inferior. Tres posiciones: oculto (modo Crear), pestaña visible (reposo)
/// y desplegado (ratón encima o pestaña pulsada).
/// Ancla abajo-centro y pivote (0.5, 0). La imagen del panel debe tener Raycast Target activado.
/// </summary>
public class UIBottomMenu : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private enum MenuPosition { Hidden, Peek, Expanded }

    [Header("Panel")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private float peekHeight = 40f;
    [SerializeField] private float hiddenExtraMargin = 20f;
    [SerializeField] private float slideDuration = 0.3f;

    [Header("Botones")]
    [SerializeField] private Button tabButton;
    [SerializeField] private Button createButton;
    [SerializeField] private Button moveButton;
    [SerializeField] private Button rotateButton;
    [SerializeField] private Button deleteButton;

    [Header("Colores del botón de modo activo")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color activeColor = new Color(1f, 0.85f, 0.3f, 1f);

    private float expandedY;
    private bool pointerInside;
    private bool pinnedOpen;
    private bool hiddenByState;

    private void Awake()
    {
        expandedY = panel.anchoredPosition.y;
        panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, GetTargetY(MenuPosition.Hidden));

        createButton.onClick.AddListener(() => EditorManager.Instance.EnterCreateMode());
        moveButton.onClick.AddListener(() => EditorManager.Instance.EnterMoveMode());
        rotateButton.onClick.AddListener(() => EditorManager.Instance.EnterRotateMode());
        deleteButton.onClick.AddListener(() => EditorManager.Instance.EnterDeleteMode());

        if (tabButton != null) tabButton.onClick.AddListener(TogglePinned);
    }

    private void OnEnable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        Refresh();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        Refresh();
    }

    private void TogglePinned()
    {
        pinnedOpen = !pinnedOpen;
        Refresh();
    }

    private void HandleStateChanged(EditorState state)
    {
        hiddenByState = state == EditorState.CreateChoosing || state == EditorState.CreatePlacing;
        if (hiddenByState)
        {
            pointerInside = false;
            pinnedOpen = false;
        }

        SetButtonColor(createButton, hiddenByState);
        SetButtonColor(moveButton, state == EditorState.MoveSelecting || state == EditorState.MoveDragging);
        SetButtonColor(rotateButton, state == EditorState.RotateSelecting || state == EditorState.RotateRotating);
        SetButtonColor(deleteButton, state == EditorState.DeleteSelecting || state == EditorState.DeleteConfirming);

        Refresh();
    }

    private void Refresh()
    {
        MenuPosition target;
        if (hiddenByState) target = MenuPosition.Hidden;
        else if (pointerInside || pinnedOpen) target = MenuPosition.Expanded;
        else target = MenuPosition.Peek;

        LeanTween.cancel(panel.gameObject);
        LeanTween.move(panel, new Vector3(panel.anchoredPosition.x, GetTargetY(target), 0f), slideDuration)
            .setEase(LeanTweenType.easeOutCubic)
            .setIgnoreTimeScale(true);
    }

    private float GetTargetY(MenuPosition position)
    {
        float height = panel.rect.height;
        switch (position)
        {
            case MenuPosition.Expanded: return expandedY;
            case MenuPosition.Peek: return expandedY - (height - peekHeight);
            default: return expandedY - (height + hiddenExtraMargin);
        }
    }

    private void SetButtonColor(Button button, bool active)
    {
        if (button != null && button.targetGraphic != null)
            button.targetGraphic.color = active ? activeColor : normalColor;
    }
}
