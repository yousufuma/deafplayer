using UnityEngine;
using System.Collections;

public class VanishingTile : MonoBehaviour
{
    public float delayBeforeVanish = 1.0f; // 踩上去几秒后消失
    public float respawnTime = 3.0f;       // 消失几秒后出现

    private MeshRenderer meshRenderer;
    private Collider tileCollider;
    private bool isVanishing = false;

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        tileCollider = GetComponent<Collider>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player") && !isVanishing)
        {
            StartCoroutine(VanishProcess());
        }
    }

    IEnumerator VanishProcess()
    {
        isVanishing = true;

        // 1. 变色警告 (可选，这里简单闪一下)
        yield return new WaitForSeconds(delayBeforeVanish);

        // 2. 消失 (禁用渲染和碰撞，而不是销毁物体)
        meshRenderer.enabled = false;
        tileCollider.enabled = false;

        // 3. 等待重生
        yield return new WaitForSeconds(respawnTime);

        // 4. 重生
        meshRenderer.enabled = true;
        tileCollider.enabled = true;
        isVanishing = false;
    }
}