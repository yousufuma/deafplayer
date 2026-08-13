Shader "Custom/SpeedVisualizer"
{
    Properties
    {
        _MainColor ("Base Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        
        // --- 由脚本控制的核心变量 ---
        // 0 = 圆润形态 (D键), 1 = 尖刺形态 (A键)
        _ShapeForm ("Shape Form", Range(0, 1)) = 0.0 
        
        // 音频播放速度 (0.1 = 极慢, 1 = 正常, 3 = 极快)
        // 这个值由 W/S 控制
        _AudioPitch ("Playback Speed", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Cull Off // 关闭背面剔除，适应大幅度变形

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 color : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainColor;
            float _ShapeForm;
            float _AudioPitch;

            // 伪随机函数
            float random (float2 uv) {
                return frac(sin(dot(uv,float2(12.9898,78.233)))*43758.5453123);
            }

            v2f vert (appdata v)
            {
                v2f o;
                
                // 关键逻辑：时间必须乘以音调 (Pitch)
                // 这样当 W 按下时，波纹运动速度也会自然加快
                float speedTime = _Time.y * _AudioPitch * 5.0; // 5.0 是基础速度系数

                float3 offset = float3(0,0,0);

                // --- 1. 形态控制 (A/D) ---
                // 圆润波浪 (Low) vs 尖锐噪点 (High)
                float smoothWave = sin(v.vertex.y * 2.0 + speedTime) * 0.1;
                float spikyNoise = random(v.uv + speedTime * 0.1) * 0.15;
                
                // 根据 _ShapeForm 在两者间混合
                float baseDeform = lerp(smoothWave, spikyNoise, _ShapeForm);
                offset += v.normal * baseDeform;

                // --- 2. 速度反馈可视化 (W/S) ---
                
                // [慢速特效]：当 Pitch < 1 (变慢) 时
                // 物体像融化一样向下垂 (Y轴负方向拉伸)
                float slowFactor = clamp(1.0 - _AudioPitch, 0.0, 1.0);
                // 只有下面部分拉长，模拟重力
                if (slowFactor > 0)
                {
                    offset.y -= slowFactor * 0.5 * (1.0 - v.uv.y); 
                }

                // [快速特效]：当 Pitch > 1 (变快) 时
                // 物体出现横向抖动/残影感
                float fastFactor = clamp(_AudioPitch - 1.0, 0.0, 2.0);
                if (fastFactor > 0)
                {
                    float jitter = sin(v.vertex.y * 50.0 + speedTime * 2.0) * fastFactor * 0.05;
                    offset.x += jitter;
                }

                // 应用变形
                v.vertex.xyz += offset;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);

                // --- 3. 颜色反馈 ---
                // 慢速 = 冷色/暗淡 (蓝色倾向)
                // 快速 = 暖色/高亮 (橙红倾向)
                float3 slowColor = float3(0.2, 0.4, 1.0); // 冰蓝
                float3 normalColor = _MainColor.rgb;
                float3 fastColor = float3(1.0, 0.3, 0.1); // 火红

                // 计算当前处于哪个区间
                float3 finalColor = normalColor;
                if (_AudioPitch < 1.0)
                    finalColor = lerp(normalColor, slowColor, slowFactor);
                else
                    finalColor = lerp(normalColor, fastColor, clamp(fastFactor * 0.5, 0, 1));
                
                // 形态影响 (A/D) 对颜色的微调：尖锐时更白一点
                finalColor += _ShapeForm * 0.2;

                o.color = finalColor;

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                return col * fixed4(i.color, 1.0);
            }
            ENDCG
        }
    }
}