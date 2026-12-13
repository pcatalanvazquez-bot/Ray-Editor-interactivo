using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel de instrucciones. Muestra un mensaje distinto según el estado del editor.
/// Ancla arriba-centro y pivote (0.5, 1). Posición en pantalla = la que tenga en el editor.
/// </summary>
public class UIMessagePanel : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button cancelButton;

    [Header("Animación")]
    [SerializeField] private Vector2 hiddenOffset = new Vector2(0f, 200f);
    [SerializeField] private float slideDuration = 0.35f;
    [SerializeField] private float punchScale = 1.08f;
    [SerializeField] private float punchDuration = 0.15f;

    private Vector2 shownPosition;
    private bool isVisible;
    private string currentKey;
    private int punchTweenId = -1;

    private void Awake()
    {
        shownPosition = panel.anchoredPosition;
        panel.anchoredPosition = shownPosition + hiddenOffset;

        if (cancelButton != null)
            cancelButton.onClick.AddListener(() => EditorManager.Instance.CancelCurrentMode());
    }

    private void OnEnable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged += HandleStateChanged;
        LocalizationManager.LanguageChanged += RefreshText;
    }

    private void OnDisable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged -= HandleStateChanged;
        LocalizationManager.LanguageChanged -= RefreshText;
    }

    private void HandleStateChanged(EditorState state)
    {
        string key = GetMessageKey(state);
        if (key == null)
        {
            Hide();
            return;
        }

        currentKey = key;
        RefreshText();

        if (!isVisible) Slide(true);
        else Punch();
    }

    private static string GetMessageKey(EditorState state)
    {
        switch (state)
        {
            case EditorState.CreateChoosing: return "msg.create.choose";
            case EditorState.CreatePlacing: return "msg.create.place";
            case EditorState.MoveSelecting: return "msg.move.select";
            case EditorState.MoveDragging: return "msg.move.drag";
            case EditorState.RotateSelecting: return "msg.rotate.select";
            case EditorState.RotateRotating: return "msg.rotate.rotate";
            case EditorState.DeleteSelecting: return "msg.delete.select";
            default: return null; // Neutral y DeleteConfirming (el popup ya informa)
        }
    }

    private void RefreshText()
    {
        if (!string.IsNullOrEmpty(currentKey)) messageText.text = LocalizationManager.Get(currentKey);
    }

    private void Hide()
    {
        if (!isVisible) return;
        Slide(false);
    }

    private void Slide(bool show)
    {
        isVisible = show;
        Vector2 target = show ? shownPosition : shownPosition + hiddenOffset;

        LeanTween.cancel(panel.gameObject);
        panel.localScale = Vector3.one;
        LeanTween.move(panel, new Vector3(target.x, target.y, 0f), slideDuration)
            .setEase(show ? LeanTweenType.easeOutBack : LeanTweenType.easeInCubic)
            .setIgnoreTimeScale(true);
    }

    private void Punch()
    {
        if (punchTweenId != -1) LeanTween.cancel(punchTweenId);

        panel.localScale = Vector3.one;
        punchTweenId = LeanTween.scale(panel.gameObject, Vector3.one * punchScale, punchDuration)
            .setLoopPingPong(1)
            .setIgnoreTimeScale(true)
            .id;
    }
}
