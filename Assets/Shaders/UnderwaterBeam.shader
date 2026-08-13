Shader "Custom/UnderwaterBeam"
{
    Properties
    {
        [HDR] _TintColor ("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        _MainTex ("Caustics Texture (Grayscale)", 2D) = "black" {}
        
        [Header(Water Movement)]
        _ScrollSpeedX ("Flow Speed X", Float) = 1.0
        _ScrollSpeedY ("Flow Speed Y", Float) = 0.5
        _WobbleFrequency ("Wobble Frequency", Float) = 2.0
        _WobbleAmplitude ("Wobble Amplitude", Float) = 0.1
        _WobbleSpeed ("Wobble Speed", Float) = 1.0

        [Header(Depth Blending)]
        _InvFade ("Soft Factor", Range(0.01, 3.0)) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Blend SrcAlpha One // Additive 混合模式 (越叠越亮)
        ColorMask RGB
        Cull Off 
        Lighting Off 
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_particles
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _TintColor;
            
            // 水流参数
            float _ScrollSpeedX;
            float _ScrollSpeedY;
            float _WobbleFrequency;
            float _WobbleAmplitude;
            float _WobbleSpeed;
            
            // 软粒子深度参数
            sampler2D_float _CameraDepthTexture;
            float _InvFade;

            struct appdata_t {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 projPos : TEXCOORD1; // 用于深度计算
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata_t v)
            {
                v2f o;
                
                // --- 1. 顶点扰动 (模拟水流扭曲) ---
                // 基于顶点的高度 (v.vertex.z 或 y) 和时间计算偏移
                // 注意：由于你的 Mesh 是程序化生成的，通常沿着 Z 轴或 Y 轴延伸
                float offset = sin(_Time.y * _WobbleSpeed + v.vertex.z * _WobbleFrequency) * _WobbleAmplitude;
                
                // 在模型空间的 X 轴方向施加偏移
                v.vertex.x += offset;

                // --- 2. 标准变换 ---
                o.vertex = UnityObjectToClipPos(v.vertex);
                
                // --- 3. 纹理坐标 (支持 Tiling) ---
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                
                // --- 4. 颜色传递 ---
                o.color = v.color;
                
                // --- 5. 深度纹理投影坐标 ---
                o.projPos = ComputeScreenPos(o.vertex);
                COMPUTE_EYEDEPTH(o.projPos.z);

                UNITY_TRANSFER_FOG(o,o.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // --- 1. 软粒子计算 (Soft Particles) ---
                // 计算场景深度与当前像素深度的差值，用于边缘淡出
                float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.projPos)));
                float partZ = i.projPos.z;
                float fade = saturate(_InvFade * (sceneZ - partZ));

                // --- 2. 焦散采样 (Caustics Sampling) ---
                // 采样两次纹理，以不同速度移动，模拟复杂的波纹干扰
                float2 uv1 = i.texcoord + _Time.y * float2(_ScrollSpeedX, _ScrollSpeedY);
                float2 uv2 = i.texcoord - _Time.y * float2(_ScrollSpeedX * 0.5, _ScrollSpeedY * 1.2); // 反向慢速流动

                fixed4 tex1 = tex2D(_MainTex, uv1);
                fixed4 tex2 = tex2D(_MainTex, uv2);
                
                // 混合两种波纹
                fixed4 texColor = tex1 * tex2 * 2.0; // *2 增加亮度

                // --- 3. 最终合成 ---
                // 纹理 * 颜色属性 * 顶点颜色(如有) * 深度淡出因子
                fixed4 col = 2.0f * _TintColor * texColor * i.color * fade;
                
                // 保持 Additive 混合的透明度特性
                col.a = saturate(col.a); 

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}