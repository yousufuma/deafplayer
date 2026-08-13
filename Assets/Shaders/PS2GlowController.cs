using UnityEngine;
using MoreMountains.Tools;

public class PS2GlowController : MonoBehaviour
{
    [Header("核心组件")]
    public MMAudioAnalyzer analyzer;
    
    [Header("渲染器列表 (支持多个)")]
    // ★修改点：现在这是一个数组，你可以把两个眼珠都拖进来
    public Renderer[] targetRenderers; 

    [Header("音频设置")]
    public int bandID = 0; // 0=低音, 7=高音
    public float sensitivity = 2.0f; // 反应灵敏度
    public float smoothSpeed = 15f;  // 闪烁平滑度

    [Header("Shader 属性")]
    public string audioPropName = "_AudioLevel"; 

    // 内部变量
    private MaterialPropertyBlock _propBlock;
    private int _propID;
    private float _currentAudioVal;

    void Start()
    {
        _propBlock = new MaterialPropertyBlock();
        _propID = Shader.PropertyToID(audioPropName);
        
        // 如果你忘了拖拽，并且脚本挂在物体自身上，尝试自动获取
        if ((targetRenderers == null || targetRenderers.Length == 0))
        {
            Renderer r = GetComponent<Renderer>();
            if (r != null)
            {
                targetRenderers = new Renderer[] { r };
            }
        }
    }

    void Update()
    {
        if (analyzer == null || targetRenderers == null) return;

        // 1. 获取音频数据
        float rawValue = 0f;
        if (analyzer.BufferedBandLevels != null && bandID < analyzer.BufferedBandLevels.Length)
        {
            rawValue = analyzer.BufferedBandLevels[bandID];
        }

        // 2. 平滑处理
        _currentAudioVal = Mathf.Lerp(_currentAudioVal, rawValue, Time.deltaTime * smoothSpeed);

        // 3. 循环应用到所有眼珠
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer r = targetRenderers[i];
            if (r == null) continue;

            // 获取该物体的 PropertyBlock (保留它可能有的其他独立属性)
            r.GetPropertyBlock(_propBlock);
            
            // 设置发光强度
            _propBlock.SetFloat(_propID, _currentAudioVal * sensitivity);
            
            // 应用回去
            r.SetPropertyBlock(_propBlock);
        }
    }
}