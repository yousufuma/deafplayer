using UnityEngine;
using UnityEngine.SceneManagement; // 必须引用此命名空间

public class SceneResetter : MonoBehaviour
{
    [Header("设置")]
    [Tooltip("指定可以触发重置的标签，例如 'Player'")]
    public string targetTag = "Player";

    // 当物体进入触发器时调用 (要求物体勾选了 Is Trigger)
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(targetTag))
        {
            ResetCurrentScene();
        }
    }

    // 或者：当物体发生物理碰撞时调用 (非 Trigger 模式)
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(targetTag))
        {
            ResetCurrentScene();
        }
    }

    private void ResetCurrentScene()
    {
        // 获取当前活动场景的名字并重新加载
        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }
}