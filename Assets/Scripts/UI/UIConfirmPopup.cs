using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup de confirmación al eliminar. Se muestra en DeleteConfirming.
/// Colocar en un objeto a pantalla completa (fondo oscuro) con CanvasGroup; el panel va como hijo.
/// </summary>
public class UIConfirmPopup : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private float animationDuration = 0.25f;

    private bool isVisible;

    private void Awake()
    {
        confirmButton.onClick.AddListener(() => EditorManager.Instance.ConfirmDelete());
        cancelButton.onClick.AddListener(() => EditorManager.Instance.CancelDelete());

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        panel.localScale = Vector3.zero;
    }

    private void OnEnable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        if (EditorManager.Instance != null) EditorManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(EditorState state)
    {
        if (state == EditorState.DeleteConfirming) Show();
        else Hide();
    }

    private void Show()
    {
        PlaceableObject target = EditorManager.Instance.CurrentTarget;
        string objectName = target != null ? LocalizationManager.Get(target.NameKey) : string.Empty;
        questionText.text = LocalizationManager.Get("ui.popup.delete_question", objectName);

        isVisible = true;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        LeanTween.cancel(canvasGroup.gameObject);
        LeanTween.cancel(panel.gameObject);
        canvasGroup.alpha = 0f;
        panel.localScale = Vector3.zero;

        LeanTween.alphaCanvas(canvasGroup, 1f, animationDuration).setIgnoreTimeScale(true);
        LeanTween.scale(panel.gameObject, Vector3.one, animationDuration)
            .setEaseOutBack()
            .setIgnoreTimeScale(true);
    }

    private void Hide()
    {
        if (!isVisible) return;
        isVisible = false;

        // Se desactiva ya para que el fondo no bloquee clics mientras se anima la salida.
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        LeanTween.cancel(canvasGroup.gameObject);
        LeanTween.cancel(panel.gameObject);
        LeanTween.alphaCanvas(canvasGroup, 0f, animationDuration).setIgnoreTimeScale(true);
        LeanTween.scale(panel.gameObject, Vector3.zero, animationDuration)
            .setEaseInBack()
            .setIgnoreTimeScale(true);
    }
}
