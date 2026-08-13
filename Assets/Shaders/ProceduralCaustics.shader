Shader "Custom/Water/ProceduralCausticsAdd"
{
    Properties
    {
        // 核心纹理：建议使用一张无缝的噪波图（Perlin Noise 或 Voronoi Noise 效果最好）
        // 如果实在没有，用你刚才生成的法线贴图也可以凑合，但效果不如专用噪波图
        [NoScaleOffset] _NoiseTex ("Noise Texture (Greyscale best)", 2D) = "white" {}
        
        [HDR] _Color ("Caustics Color", Color) = (1, 1, 1, 1) // 焦散颜色 (支持HDR)
        
        _Scale ("Global Scale", Float) = 1.0         // 整体图案的大小
        
        // 两层波纹的滚动速度 (X方向速度, Y方向速度, 占位, 占位)
        _SpeedLayer1 ("Layer 1 Speed (XY)", Vector) = (0.05, 0.03, 0, 0)
        _SpeedLayer2 ("Layer 2 Speed (XY)", Vector) = (-0.04, 0.06, 0, 0)
        
        // 关键参数：控制焦散的锐利度。值越高，光斑越细、越亮。
        _Sharpness ("Sharpness (Power)", Range(1, 20)) = 8.0
        
        // 整体亮度增强
        _Brightness ("Brightness Boost", Range(0, 10)) = 2.0
    }

    SubShader
    {
        // 设置为透明渲染队列，并且在不透明物体之后渲染
        Tags { "RenderType"="Transparent" "Queue"="Transparent+100" "IgnoreProjector"="True" }
        LOD 100

        // 关键设置：开启叠加混合模式。
        // 黑色背景变透明，亮色叠加到背景上。
        Blend SrcAlpha One
        // 关闭深度写入，防止焦散面片遮挡其他物体
        ZWrite Off
        // 稍微向摄像机方向偏移一点深度，防止与地面发生Z-Fighting闪烁
        Offset -1, -1

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                // 我们不需要模型的UV，我们将使用世界坐标来生成UV
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 worldUV : TEXCOORD0;
            };

            sampler2D _NoiseTex;
            float4 _Color;
            float _Scale;
            float4 _SpeedLayer1;
            float4 _SpeedLayer2;
            float _Sharpness;
            float _Brightness;

            v2f vert (appdata v)
            {
                v2f o;
                // 标准的顶点位置转换
                o.vertex = UnityObjectToClipPos(v.vertex);

                // --- 核心逻辑：世界坐标平面映射 ---
                // 获取顶点的世界坐标
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                // 使用世界坐标的 X 和 Z 轴作为纹理的 UV。
                // 这样无论你的焦散平面怎么拉伸，或者把它放在哪个物体上，
                // 焦散图案的大小在世界中都是一致的，不会变形。
                o.worldUV = worldPos.xz * _Scale;

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float time = _Time.y;

                // --- 计算两层滚动的 UV ---
                // 原始世界UV + (速度向量 * 时间)
                float2 uv1 = i.worldUV + _SpeedLayer1.xy * time;
                float2 uv2 = i.worldUV + _SpeedLayer2.xy * time;

                // --- 采样纹理 ---
                // 我们只需要纹理的一个通道 (比如 R 通道) 来代表亮度值。
                // 如果你用的是法线贴图，它读取的就是红色的分量。
                fixed tex1 = tex2D(_NoiseTex, uv1).r;
                fixed tex2 = tex2D(_NoiseTex, uv2).r;

                // --- 混合 ---
                // 取两层采样的最小值。这是一种模拟波纹交汇形成网格的常见技巧。
                // 也可以尝试相乘 (tex1 * tex2)，效果不同。
                fixed causticValue = min(tex1, tex2);

                // --- 锐化处理 (关键步骤) ---
                // 通过幂运算 (pow) 增加对比度。
                // 接近0的值会变得更小(更黑)，接近1的值保持不变。
                // 这会让模糊的噪波变成锐利的光线条纹。
                causticValue = pow(causticValue, _Sharpness);

                // --- 最终颜色合成 ---
                // 颜色 * 计算出的亮度 * 亮度增强系数
                fixed4 finalColor = _Color * causticValue * _Brightness;

                // 因为使用了 Blend SrcAlpha One，Alpha值其实主要控制整体强度。
                // 这里简单设置为与亮度一致即可。
                finalColor.a = causticValue;

                return finalColor;
            }
            ENDCG
        }
    }
}