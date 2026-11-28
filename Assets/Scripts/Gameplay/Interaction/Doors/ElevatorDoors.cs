using UnityEngine;

public class ElevatorDoors : MonoBehaviour
{
    [Header("Door Panels")]
    [SerializeField] Transform leftDoor;
    [SerializeField] Transform rightDoor;

    [Header("Slide Settings")]
    [SerializeField] float slideDistance = 1f;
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

    public void Open()
    {
        _isOpen = true;
    }

    public bool IsOpen => _isOpen;
}
