/// <summary>
/// Estados posibles del editor. El EditorManager es una máquina de estados basada en este enum.
/// </summary>
public enum EditorState
{
    Neutral,
    CreateChoosing,
    CreatePlacing,
    MoveSelecting,
    MoveDragging,
    RotateSelecting,
    RotateRotating,
    DeleteSelecting,
    DeleteConfirming
}
