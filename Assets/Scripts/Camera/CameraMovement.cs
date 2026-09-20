using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    private float turn = 4f;
    private Transform playerTransform;
    private Vector3 offset;
    void Start()
    {
        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
        offset = new Vector3(
            playerTransform.position.x, 
            playerTransform.position.y + 2f, 
            playerTransform.position.z + 5f
        );
    }

    void Update()
    {
        offset = Quaternion.AngleAxis(Input.GetAxis("Mouse X") * turn, Vector3.up) * offset;
        transform.position = playerTransform.position + offset;
        transform.LookAt(playerTransform.position);
    }
}
