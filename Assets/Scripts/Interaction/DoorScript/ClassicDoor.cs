using UnityEngine;

public class ClassicDoor : MonoBehaviour
{
    [SerializeField] float openAngle = 90f;
    [SerializeField] float speed = 4f;
    [SerializeField] bool startsOpen = false;

    Quaternion closedRot, openRot;
    bool isOpen;

    void Awake()
    {
        closedRot = transform.rotation;
        openRot   = closedRot * Quaternion.Euler(0f, openAngle, 0f);
        isOpen    = startsOpen;
    }

    public void Toggle() => isOpen = !isOpen;

    void Update()
    {
        Quaternion target = isOpen ? openRot : closedRot;
        transform.rotation = Quaternion.Slerp(
            transform.rotation, target, 1f - Mathf.Exp(-speed * Time.deltaTime)
        );
    }
}