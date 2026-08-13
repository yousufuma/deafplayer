using UnityEngine;

public class IceDissolveTrigger : MonoBehaviour
{
    public float dissolveSpeed = 0.8f; // 消融速度
    private Material mat;
    private bool isDissolving = false;
    private float dissolveValue = 0f;

    void Start()
    {
        mat = GetComponent<Renderer>().material;
    }

    void Update()
    {
        if (isDissolving)
        {
            dissolveValue += Time.deltaTime * dissolveSpeed;
            mat.SetFloat("_Dissolve", dissolveValue);

            // 当完全消融后销毁物体
            if (dissolveValue >= 1.0f)
            {
                Destroy(gameObject);
            }
        }
    }

    // 碰撞检测触发消融
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isDissolving = true;
        }
    }
}