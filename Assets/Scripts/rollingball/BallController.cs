using UnityEngine;

public class BallController : MonoBehaviour
{
    public float speed = 5f;
    private Rigidbody rb;
    
    // 【关键】控制系数：1=正常，-1=反向
    [HideInInspector]
    public float controlMultiplier = 1f; 

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        // 这里的移动方向乘以了 controlMultiplier
        Vector3 movement = new Vector3(h, 0, v) * speed * controlMultiplier;
        
        rb.AddForce(movement);
    }
}