using UnityEngine;

/// Controls the sliding of two elevator door panels.
/// Attach this to the elevator root. Assign LeftDoor and RightDoor transforms
/// (the door panel GameObjects). Call Open() from ElevatorInteractable.
public class ElevatorDoors : MonoBehaviour
{
    [Header("Door Panels")]
    [Tooltip("The left door panel transform (slides left when opening).")]
    [SerializeField] Transform leftDoor;

    [Tooltip("The right door panel transform (slides right when opening).")]
    [SerializeField] Transform rightDoor;

    [Header("Slide Settings")]
    [Tooltip("How far each door slides open on its local X axis.")]
    [SerializeField] float slideDistance = 1f;

    [Tooltip("Speed of the sliding animation.")]
    [SerializeField] float slideSpeed = 2f;

    private bool _isOpen = false;
    private Vector3 _leftClosed;
    private Vector3 _rightClosed;
    private Vector3 _leftOpen;
    private Vector3 _rightOpen;

    void Start()
    {
        if (leftDoor != null)
        {
            _leftClosed = leftDoor.localPosition;
            _leftOpen = _leftClosed + Vector3.left * slideDistance;
        }

        if (rightDoor != null)
        {
            _rightClosed = rightDoor.localPosition;
            _rightOpen = _rightClosed + Vector3.right * slideDistance;
        }
    }

    void Update()
    {
        if (!_isOpen) return;

        if (leftDoor != null)
            leftDoor.localPosition = Vector3.MoveTowards(
                leftDoor.localPosition, _leftOpen, slideSpeed * Time.deltaTime);

        if (rightDoor != null)
            rightDoor.localPosition = Vector3.MoveTowards(
                rightDoor.localPosition, _rightOpen, slideSpeed * Time.deltaTime);
    }

    /// <summary>Opens the elevator doors. Called by ElevatorInteractable.</summary>
    public void Open()
    {
        _isOpen = true;
    }

    public bool IsOpen => _isOpen;
}
