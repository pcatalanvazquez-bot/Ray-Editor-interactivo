using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// "Cerebro" del editor. Máquina de estados (enum + switch) que gestiona crear, mover, rotar y eliminar.
/// La UI llama a sus métodos públicos y escucha el evento OnStateChanged; nunca toca los objetos 3D.
/// </summary>
[DefaultExecutionOrder(-50)]
public class EditorManager : MonoBehaviour
{
    /// <summary>Instancia única accesible desde la UI.</summary>
    public static EditorManager Instance { get; private set; }

    /// <summary>Se lanza cada vez que cambia el estado del editor.</summary>
    public event Action<EditorState> OnStateChanged;

    /// <summary>Estado actual de la máquina de estados.</summary>
    public EditorState CurrentState { get; private set; } = EditorState.Neutral;

    /// <summary>Objeto con el que se está trabajando (puede ser null).</summary>
    public PlaceableObject CurrentTarget { get; private set; }

    [Header("Referencias")]
    [SerializeField] private Camera mainCamera;

    [Header("Capas")]
    [Tooltip("Capas donde se colocan y arrastran objetos (Ground)")]
    [SerializeField] private LayerMask groundMask;
    [Tooltip("Capas que se pueden pulsar para seleccionar: Ground, Wall y Placeable")]
    [SerializeField] private LayerMask selectionMask = ~0;

    [Header("Ajustes")]
    [SerializeField] private float rayMaxDistance = 500f;
    [SerializeField] private float rotationDegreesPerPixel = 0.5f;
    [SerializeField] private float rotationTickStepDegrees = 15f;

    [Header("Efectos")]
    [SerializeField] private GameObject placeEffectPrefab;
    [SerializeField] private float effectLifetimeSeconds = 2f;

    private Vector3 dragOffset;
    private Vector3 dragStartPosition;
    private float lastMouseX;
    private float rotationTickAccumulator;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (mainCamera == null) mainCamera = Camera.main;
    }

    private void Start()
    {
        // Avisa a la UI del estado inicial (todas se suscribieron en OnEnable).
        OnStateChanged?.Invoke(CurrentState);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) ||
            (CurrentState == EditorState.CreatePlacing && Input.GetMouseButtonDown(1)))
        {
            CancelCurrentMode();
            return;
        }

        switch (CurrentState)
        {
            case EditorState.CreatePlacing:    UpdateCreatePlacing(); break;
            case EditorState.MoveSelecting:    HandleSelectionClick(BeginMove); break;
            case EditorState.MoveDragging:     UpdateMoveDragging(); break;
            case EditorState.RotateSelecting:  HandleSelectionClick(BeginRotate); break;
            case EditorState.RotateRotating:   UpdateRotateRotating(); break;
            case EditorState.DeleteSelecting:  HandleSelectionClick(BeginDeleteConfirmation); break;
        }
    }

    // ------------------------------------------------------------------
    // API pública (la usa la UI)
    // ------------------------------------------------------------------

    /// <summary>Entra en modo Crear (muestra la paleta de objetos).</summary>
    public void EnterCreateMode() => EnterMode(EditorState.CreateChoosing);

    /// <summary>Entra en modo Mover.</summary>
    public void EnterMoveMode() => EnterMode(EditorState.MoveSelecting);

    /// <summary>Entra en modo Rotar.</summary>
    public void EnterRotateMode() => EnterMode(EditorState.RotateSelecting);

    /// <summary>Entra en modo Eliminar.</summary>
    public void EnterDeleteMode() => EnterMode(EditorState.DeleteSelecting);

    /// <summary>
    /// Instancia el objeto elegido en el menú lateral y hace que siga al ratón.
    /// </summary>
    /// <param name="data">Datos del objeto a crear.</param>
    public void SelectPlaceableToCreate(PlaceableData data)
    {
        if (CurrentState != EditorState.CreateChoosing || data == null || data.Prefab == null) return;

        GameObject instance = Instantiate(data.Prefab, Vector3.zero, Quaternion.identity);
        PlaceableObject placeable = instance.GetComponent<PlaceableObject>();
        if (placeable == null) placeable = instance.AddComponent<PlaceableObject>();
        placeable.Initialize(data.NameKey);

        // Oculto hasta que el rayo toque el suelo por primera vez.
        instance.SetActive(false);
        CurrentTarget = placeable;
        SetState(EditorState.CreatePlacing);
    }

    /// <summary>Confirma la eliminación del objeto seleccionado (botón Eliminar del popup).</summary>
    public void ConfirmDelete()
    {
        if (CurrentState != EditorState.DeleteConfirming || CurrentTarget == null) return;

        PlaceableObject target = CurrentTarget;
        CurrentTarget = null;
        target.SetHighlighted(false);
        target.PlayDeleteAnimation();
        AudioManager.Play(SfxType.Delete);
        SetState(EditorState.DeleteSelecting);
    }

    /// <summary>Cierra el popup sin eliminar (botón "Mejor no").</summary>
    public void CancelDelete()
    {
        if (CurrentState != EditorState.DeleteConfirming) return;

        if (CurrentTarget != null) CurrentTarget.SetHighlighted(false);
        CurrentTarget = null;
        AudioManager.Play(SfxType.Cancel);
        SetState(EditorState.DeleteSelecting);
    }

    /// <summary>Cancela el modo actual y vuelve al estado neutral (botón Cancelar / tecla Esc).</summary>
    public void CancelCurrentMode()
    {
        switch (CurrentState)
        {
            case EditorState.Neutral: break;
            case EditorState.DeleteConfirming: CancelDelete(); break;
            default: ExitToNeutral(); break;
        }
    }

    // ------------------------------------------------------------------
    // Gestión de estados
    // ------------------------------------------------------------------

    private void SetState(EditorState newState)
    {
        CurrentState = newState;
        OnStateChanged?.Invoke(newState);
    }

    private void EnterMode(EditorState newState)
    {
        DiscardCurrentTarget();
        AudioManager.Play(SfxType.ToolSelected);
        SetState(newState);
    }

    private void ExitToNeutral()
    {
        DiscardCurrentTarget();
        AudioManager.Play(SfxType.Cancel);
        SetState(EditorState.Neutral);
    }

    /// <summary>Limpia el objeto en curso según el estado en el que estemos.</summary>
    private void DiscardCurrentTarget()
    {
        if (CurrentTarget == null) return;

        switch (CurrentState)
        {
            case EditorState.CreatePlacing:
                Destroy(CurrentTarget.gameObject);
                break;
            case EditorState.MoveDragging:
                CurrentTarget.transform.position = dragStartPosition;
                CurrentTarget.SetHighlighted(false);
                break;
            default:
                CurrentTarget.SetHighlighted(false);
                break;
        }
        CurrentTarget = null;
    }

    // ------------------------------------------------------------------
    // Crear
    // ------------------------------------------------------------------

    private void UpdateCreatePlacing()
    {
        if (CurrentTarget == null || IsPointerOverUI()) return;
        if (!TryGetGroundPoint(out Vector3 point)) return;

        if (!CurrentTarget.gameObject.activeSelf) CurrentTarget.gameObject.SetActive(true);
        CurrentTarget.transform.position = point;

        if (Input.GetMouseButtonDown(0)) PlaceCurrentObject();
    }

    private void PlaceCurrentObject()
    {
        PlaceableObject placed = CurrentTarget;
        CurrentTarget = null;

        placed.PlayPlaceAnimation();
        SpawnEffect(placed.transform.position);
        AudioManager.Play(SfxType.Place);
        SetState(EditorState.Neutral);
    }

    // ------------------------------------------------------------------
    // Selección común (mover, rotar y eliminar)
    // ------------------------------------------------------------------

    /// <summary>
    /// Espera un clic: si es sobre un objeto editable ejecuta la acción; si es sobre suelo o pared, sale a Neutral.
    /// </summary>
    private void HandleSelectionClick(Action<PlaceableObject> onObjectClicked)
    {
        if (!Input.GetMouseButtonDown(0) || IsPointerOverUI()) return;
        if (!TryPick(out PlaceableObject placeable)) return;

        if (placeable != null) onObjectClicked(placeable);
        else ExitToNeutral();
    }

    // ------------------------------------------------------------------
    // Mover
    // ------------------------------------------------------------------

    private void BeginMove(PlaceableObject placeable)
    {
        CurrentTarget = placeable;
        CurrentTarget.SetHighlighted(true);
        dragStartPosition = placeable.transform.position;

        dragOffset = Vector3.zero;
        if (TryGetGroundPoint(out Vector3 point))
        {
            dragOffset = placeable.transform.position - point;
            dragOffset.y = 0f;
        }

        AudioManager.Play(SfxType.Select);
        SetState(EditorState.MoveDragging);
    }

    private void UpdateMoveDragging()
    {
        if (CurrentTarget == null) return;

        if (TryGetGroundPoint(out Vector3 point))
        {
            CurrentTarget.transform.position =
                new Vector3(point.x + dragOffset.x, point.y, point.z + dragOffset.z);
        }

        if (Input.GetMouseButtonUp(0)) EndMove();
    }

    private void EndMove()
    {
        CurrentTarget.SetHighlighted(false);
        CurrentTarget.PlayPlaceAnimation();
        CurrentTarget = null;
        AudioManager.Play(SfxType.Drop);
        SetState(EditorState.MoveSelecting);
    }

    // ------------------------------------------------------------------
    // Rotar (solo eje Y)
    // ------------------------------------------------------------------

    private void BeginRotate(PlaceableObject placeable)
    {
        CurrentTarget = placeable;
        CurrentTarget.SetHighlighted(true);
        lastMouseX = Input.mousePosition.x;
        rotationTickAccumulator = 0f;

        AudioManager.Play(SfxType.Select);
        SetState(EditorState.RotateRotating);
    }

    private void UpdateRotateRotating()
    {
        if (CurrentTarget == null) return;

        float currentMouseX = Input.mousePosition.x;
        float angle = (currentMouseX - lastMouseX) * rotationDegreesPerPixel;
        lastMouseX = currentMouseX;

        CurrentTarget.transform.Rotate(0f, angle, 0f, Space.World);

        rotationTickAccumulator += Mathf.Abs(angle);
        if (rotationTickAccumulator >= rotationTickStepDegrees)
        {
            rotationTickAccumulator %= rotationTickStepDegrees;
            AudioManager.Play(SfxType.RotateTick);
        }

        if (Input.GetMouseButtonDown(0) && !IsPointerOverUI()) EndRotate();
    }

    private void EndRotate()
    {
        CurrentTarget.SetHighlighted(false);
        CurrentTarget = null;
        AudioManager.Play(SfxType.Drop);
        SetState(EditorState.RotateSelecting);
    }

    // ------------------------------------------------------------------
    // Eliminar
    // ------------------------------------------------------------------

    private void BeginDeleteConfirmation(PlaceableObject placeable)
    {
        CurrentTarget = placeable;
        CurrentTarget.SetHighlighted(true);
        AudioManager.Play(SfxType.Select);
        SetState(EditorState.DeleteConfirming);
    }

    // ------------------------------------------------------------------
    // Raycasting y utilidades
    // ------------------------------------------------------------------

    private Ray GetMouseRay() => mainCamera.ScreenPointToRay(Input.mousePosition);

    /// <summary>Punto 3D del suelo bajo el ratón (solo choca con groundMask).</summary>
    private bool TryGetGroundPoint(out Vector3 point)
    {
        if (Physics.Raycast(GetMouseRay(), out RaycastHit hit, rayMaxDistance, groundMask))
        {
            point = hit.point;
            return true;
        }
        point = default;
        return false;
    }

    /// <summary>
    /// Devuelve true si el rayo toca algo seleccionable. placeable es null si lo tocado es suelo o pared.
    /// </summary>
    private bool TryPick(out PlaceableObject placeable)
    {
        placeable = null;
        if (!Physics.Raycast(GetMouseRay(), out RaycastHit hit, rayMaxDistance, selectionMask)) return false;

        placeable = hit.collider.GetComponentInParent<PlaceableObject>();
        return true;
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void SpawnEffect(Vector3 position)
    {
        if (placeEffectPrefab == null) return;
        GameObject effect = Instantiate(placeEffectPrefab, position, Quaternion.identity);
        Destroy(effect, effectLifetimeSeconds);
    }
}
