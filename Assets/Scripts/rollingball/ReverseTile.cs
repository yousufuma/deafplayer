using UnityEngine;

public class ReverseTile : MonoBehaviour
{
    // 当玩家踩在这个方块上时
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            BallController player = collision.gameObject.GetComponent<BallController>();
            if (player != null)
            {
                player.controlMultiplier = -1f; // 变为反向
            }
        }
    }

    // 当玩家离开这个方块时 (或者你可以设计为永久反向直到吃到解药，这里写的是离开恢复)
    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            BallController player = collision.gameObject.GetComponent<BallController>();
            if (player != null)
            {
                player.controlMultiplier = 1f; // 恢复正常
            }
        }
    }
}