using UnityEngine;

[ExecuteInEditMode] // 加上这就不用运行也能在Scene窗口看到效果
[RequireComponent(typeof(Camera))]
public class UnderwaterEffect : MonoBehaviour
{
    public Material underwaterMat;

    // 当摄像机完成渲染图像后调用此函数
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (underwaterMat != null)
        {
            // 使用材质处理图像：source -> material -> destination
            Graphics.Blit(source, destination, underwaterMat);
        }
        else
        {
            // 如果没赋值材质，就直接输出原图，不做处理
            Graphics.Blit(source, destination);
        }
    }
}