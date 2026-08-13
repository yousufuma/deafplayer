using UnityEngine;
using MoreMountains.Tools;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SmartBeamSystem : MonoBehaviour
{
    [Header("0. 触发控制")]
    public KeyCode triggerKey = KeyCode.Space; // 必须按下这个键光柱才会出现

    [Header("1. 连接设置")]
    public Transform startObject; // 起点
    public Transform endObject;   // 终点
    
    [Header("2. 灯光组件")]
    public Light spotLight;       
    public bool autoCalcAngle = true; 

    [Header("3. 光柱网格设置")]
    public int segments = 12;     
    public float textureScrollSpeed = 2f; 

    [Header("4. 音频反应")]
    public MMAudioAnalyzer analyzer;
    public int bandID = 0;
    public float sensitivity = 2f;
    public float smoothSpeed = 15f;

    [Header("5. 亮度/透明度参数")]
    public float minBeamAlpha = 0.1f;
    public float maxBeamAlpha = 0.8f;
    public float minLightIntensity = 0f;
    public float maxLightIntensity = 5f;

    // 内部变量
    private Mesh _mesh;
    private Vector3[] _vertices;
    private int[] _triangles;
    private Vector2[] _uvs;
    private float _currentAudioVal;
    
    private MaterialPropertyBlock _propBlock;
    private int _colorID;
    private MeshRenderer _meshRenderer; // 缓存渲染器引用

    void Start()
    {
        _mesh = new Mesh();
        _mesh.name = "ProceduralBeam";
        _mesh.MarkDynamic(); 
        GetComponent<MeshFilter>().mesh = _mesh;

        _meshRenderer = GetComponent<MeshRenderer>(); // 获取组件
        _propBlock = new MaterialPropertyBlock();

        // 查找 Shader 属性 ID
        _colorID = Shader.PropertyToID("_TintColor");
        if (!_meshRenderer.material.HasProperty(_colorID))
        {
             _colorID = Shader.PropertyToID("_Color");
             if (!_meshRenderer.material.HasProperty(_colorID))
                 _colorID = Shader.PropertyToID("_BaseColor");
        }

        // 游戏开始时先隐藏，防止直接穿帮
        SetBeamActive(false);
    }

    void LateUpdate()
    {
        // 1. 检查按键输入
        if (Input.GetKey(triggerKey))
        {
            // 按下按键：确保光柱可见，并更新逻辑
            SetBeamActive(true);
            UpdateBeamLogic();
        }
        else
        {
            // 松开按键：隐藏光柱，停止计算
            SetBeamActive(false);
        }
    }

    // 控制显示/隐藏的辅助函数
    void SetBeamActive(bool isActive)
    {
        if (_meshRenderer != null && _meshRenderer.enabled != isActive)
        {
            _meshRenderer.enabled = isActive;
        }

        if (spotLight != null && spotLight.enabled != isActive)
        {
            spotLight.enabled = isActive;
        }
    }

    // 原有的更新逻辑，封装在这里
    void UpdateBeamLogic()
    {
        if (startObject == null || endObject == null) return;

        // --- 音频处理 ---
        float rawValue = 0f;
        if (analyzer != null && analyzer.BufferedBandLevels != null && bandID < analyzer.BufferedBandLevels.Length)
        {
            rawValue = analyzer.BufferedBandLevels[bandID];
        }
        _currentAudioVal = Mathf.Lerp(_currentAudioVal, rawValue, Time.deltaTime * smoothSpeed);

        // --- 更新各个部分 ---
        UpdateProceduralMesh();
        UpdateSpotlight();
        UpdateVisuals();
    }

    void UpdateProceduralMesh()
    {
        float startRadius = startObject.localScale.x * 0.5f;
        float endRadius = endObject.localScale.x * 0.5f;

        Vector3 localStart = transform.InverseTransformPoint(startObject.position);
        Vector3 localEnd = transform.InverseTransformPoint(endObject.position);

        int vertexCount = (segments + 1) * 2;
        if (_vertices == null || _vertices.Length != vertexCount)
        {
            _vertices = new Vector3[vertexCount];
            _uvs = new Vector2[vertexCount];
            _triangles = new int[segments * 6];
        }

        Vector3 direction = (localEnd - localStart);
        if (direction == Vector3.zero) direction = Vector3.forward;

        Quaternion lookRot = Quaternion.LookRotation(direction.normalized); 

        float angleStep = 2f * Mathf.PI / segments;
        float uvOffset = Time.time * textureScrollSpeed; 

        for (int i = 0; i <= segments; i++)
        {
            float angle = i * angleStep;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            Vector3 ringOffset = lookRot * new Vector3(cos, sin, 0);

            _vertices[i] = localStart + ringOffset * startRadius;
            _vertices[i + segments + 1] = localEnd + ringOffset * endRadius;

            float u = (float)i / segments;
            _uvs[i] = new Vector2(u, uvOffset);
            _uvs[i + segments + 1] = new Vector2(u, 1 + uvOffset);
        }

        int triIndex = 0;
        for (int i = 0; i < segments; i++)
        {
            int currentStart = i;
            int nextStart = i + 1;
            int currentEnd = i + segments + 1;
            int nextEnd = i + segments + 2;

            _triangles[triIndex++] = currentStart;
            _triangles[triIndex++] = nextStart;
            _triangles[triIndex++] = currentEnd;

            _triangles[triIndex++] = nextStart;
            _triangles[triIndex++] = nextEnd;
            _triangles[triIndex++] = currentEnd;
        }

        _mesh.Clear();
        _mesh.vertices = _vertices;
        _mesh.uv = _uvs;
        _mesh.triangles = _triangles;
        _mesh.RecalculateBounds();
    }

    void UpdateSpotlight()
    {
        if (spotLight == null) return;

        spotLight.transform.position = startObject.position;
        spotLight.transform.LookAt(endObject);

        float distance = Vector3.Distance(startObject.position, endObject.position);
        spotLight.range = distance + 2.0f; 

        if (autoCalcAngle)
        {
            float targetRadius = endObject.localScale.x * 0.5f;
            float angleRad = Mathf.Atan2(targetRadius * 1.5f, distance); 
            float angleDeg = angleRad * Mathf.Rad2Deg * 2f; 
            spotLight.spotAngle = Mathf.Clamp(angleDeg, 1f, 179f);
        }
    }

    void UpdateVisuals()
    {
        float intensityFactor = _currentAudioVal * sensitivity;

        if (spotLight != null)
        {
            spotLight.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, intensityFactor);
        }

        if (_meshRenderer != null)
        {
            _meshRenderer.GetPropertyBlock(_propBlock);
            Color baseColor = (spotLight != null) ? spotLight.color : Color.white;
            baseColor.a = Mathf.Lerp(minBeamAlpha, maxBeamAlpha, intensityFactor);
            _propBlock.SetColor(_colorID, baseColor);
            _meshRenderer.SetPropertyBlock(_propBlock);
        }
    }
}