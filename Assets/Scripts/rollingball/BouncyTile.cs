using UnityEngine;

public class BouncyTile : MonoBehaviour
{
    public float bounceForce = 10f; // 弹力大小

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Rigidbody rb = collision.gameObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // 重置Y轴速度，确保每次弹起高度一致
                Vector3 vel = rb.velocity;
                vel.y = 0;
                rb.velocity = vel;

                // 向上施加瞬间冲击力
                rb.AddForce(Vector3.up * bounceForce, ForceMode.Impulse);
            }
        }
    }
}