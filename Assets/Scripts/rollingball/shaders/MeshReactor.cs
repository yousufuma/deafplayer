using UnityEngine;

public class MeshReactor : MonoBehaviour
{
    private Material _mat;
    private int _hitTimeID;

    void Start()
    {
        // 获取材质实例
        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            _mat = rend.material;
            // 获取 Shader 属性 ID，比直接用字符串更高效
            _hitTimeID = Shader.PropertyToID("_HitTime");
        }
    }

    // 当有物体碰撞时触发
    void OnCollisionEnter(Collision collision)
    {
        // 这里你可以加一个判断，比如只有碰到 Player 才触发
        if (collision.gameObject.CompareTag("Player")) 
        {
            TriggerReaction();
        }
        // 如果想让任何物体碰到都触发，就把上面的 if 去掉，保留下面这行
        // TriggerReaction(); 
    }

    // 如果你的物体是 Trigger 触发器，用这个
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            TriggerReaction();
        }
    }

    void TriggerReaction()
    {
        if (_mat != null)
        {
            // 将当前的游戏时间传给 Shader
            // Shader 里会用当前时间减去这个时间，算出动画进度
            _mat.SetFloat(_hitTimeID, Time.timeSinceLevelLoad);
        }
    }
}