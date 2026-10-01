using UnityEngine;

public class ScriptController : MonoBehaviour
{
    private Animator anim;
    void Start()
    {
        anim = GetComponent<Animator>();
    }

    
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Space))
        {
            anim.SetTrigger("Jump");
        }
        if(Input.GetKeyDown(KeyCode.E))
        {
            anim.SetBool("isMoving", true);
        }
        if(Input.GetKeyUp(KeyCode.E))
        {
            anim.SetBool("isMoving", false);
        }
    }
}
