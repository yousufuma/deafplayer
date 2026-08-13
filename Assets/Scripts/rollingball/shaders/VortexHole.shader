Shader "Custom/VortexHole"
{
    Properties
    {
        _MainColor ("Surface Color", Color) = (0.3, 0.2, 0.1, 1)
        _HoleColor ("Deep Color", Color) = (0, 0, 0, 1)
        _Depth ("Fake Depth", Range(0, 1)) = 0.5
        _SpiralSpeed ("Spiral Speed", Float) = 5.0
        _Density ("Spiral Density", Float) = 10.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            float4 _MainColor;
            float4 _HoleColor;
            float _Depth;
            float _SpiralSpeed;
            float _Density;

            v2f vert (appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                
                // 获取切线空间下的视线方向 (简化版以适应平面)
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = normalize(worldPos - _WorldSpaceCameraPos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                // 1. 极坐标转换
                float2 centeredUV = i.uv * 2.0 - 1.0;
                
                // --- 2. 核心视差逻辑 (实现深度感) ---
                // 根据视线方向的 XY 分量偏移 UV
                // 视线越斜，偏移越大，纹理看起来就越深
                float2 parallaxOffset = i.viewDir.xy * _Depth;
                centeredUV += parallaxOffset;

                float dist = length(centeredUV);
                float angle = atan2(centeredUV.y, centeredUV.x);

                // 3. 算法生成螺旋 (卡通硬边缘)
                // 用 step 函数替代 smoothstep，获得 PSX 时代的锐利边缘
                float spiralPattern = sin(angle + dist * _Density - _Time.y * _SpiralSpeed);
                float cartoonMask = step(0.0, spiralPattern); 

                // 4. 深度色彩偏移
                // 越靠近虚拟中心越黑
                float centerDarkness = smoothstep(0.0, 0.7, dist);
                
                // 5. 最终混合
                fixed4 col = lerp(_HoleColor, _MainColor, cartoonMask);
                col.rgb *= centerDarkness;

                // 6. 圆形遮罩 (防止视差偏移超出范围)
                float mask = step(length(i.uv * 2.0 - 1.0), 0.98);
                
                return col * mask;
            }
            ENDCG
        }
    }
}