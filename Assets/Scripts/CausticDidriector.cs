using UnityEngine;
using System.Collections.Generic;

public class CausticDirector : MonoBehaviour
{
    [Header("设置")]
    public Light targetLight; 
    public Texture2D causticSheet; // 拖入那张大图
    
    [Header("图集参数")]
    public int columns = 4; 
    public int rows = 4;    
    
    [Header("动画设置")]
    public float fps = 30f; 

    private List<Texture2D> frames = new List<Texture2D>();
    private int frameIndex;
    private float timer;

    void Start()
    {
        if (targetLight == null) targetLight = GetComponent<Light>();
        
        // 校验：Cookie 必须是 Spotlight 类型才需要严格正方形，但也建议统一处理
        if (targetLight.type == LightType.Spot)
        {
            Debug.Log("检测到聚光灯，正在自动裁剪纹理为正方形...");
        }

        SliceTexture();
    }

    void SliceTexture()
    {
        if (causticSheet == null) return;

        // 1. 计算原始每一格的尺寸
        int rawFrameWidth = causticSheet.width / columns;
        int rawFrameHeight = causticSheet.height / rows;

        // 2. 为了满足聚光灯，我们取宽高中较小的一边，强制做成正方形
        int squareSize = Mathf.Min(rawFrameWidth, rawFrameHeight);

        // 计算居中裁剪的偏移量（为了只取每一格中间的部分）
        int offsetX = (rawFrameWidth - squareSize) / 2;
        int offsetY = (rawFrameHeight - squareSize) / 2;

        for (int y = rows - 1; y >= 0; y--) 
        {
            for (int x = 0; x < columns; x++) 
            {
                // 创建正方形纹理 (关键修正：宽高必须相等)
                Texture2D newTex = new Texture2D(squareSize, squareSize);
                
                // 3. 读取像素 (带偏移量，只读取中间的正方形区域)
                // 计算在大图中的起始读取点
                int startX = (x * rawFrameWidth) + offsetX;
                int startY = (y * rawFrameHeight) + offsetY;

                Color[] pixels = causticSheet.GetPixels(startX, startY, squareSize, squareSize);
                
                newTex.SetPixels(pixels);
                newTex.Apply(); 
                
                newTex.wrapMode = TextureWrapMode.Clamp; 
                frames.Add(newTex);
            }
        }
    }

    void Update()
    {
        if (frames.Count == 0) return;

        timer += Time.deltaTime;
        if (timer >= 1f / fps)
        {
            timer = 0;
            frameIndex = (frameIndex + 1) % frames.Count;
            targetLight.cookie = frames[frameIndex]; 
        }
    }
}