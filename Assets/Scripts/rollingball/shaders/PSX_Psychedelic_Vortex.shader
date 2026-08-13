Shader "Custom/PSX_Psychedelic_Vortex"
{
    Properties
    {
        _MainTex ("Vortex Texture", 2D) = "white" {}
        _Color ("Base Color", Color) = (0.1, 0, 0.2, 1) // 建议深紫色或黑色
        _VortexColor ("Vortex Detail Color", Color) = (0.5, 0, 1, 1)
        
        _RotationSpeed ("Rotation Speed", Float) = 2.0
        _TwistAmount ("Twist Intensity", Float) = 5.0
        _PulseSpeed ("Pulse Speed", Float) = 1.5
        
        _Jitter ("Vertex Jitter", Range(1, 100)) = 40
        _Precision ("Color Precision", Range(1, 32)) = 8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "LightMode"="ForwardBase" }
        LOD 100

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
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv_affine : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float4 _VortexColor;
            float _RotationSpeed;
            float _TwistAmount;
            float _PulseSpeed;
            float _Jitter;
            float _Precision;

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. 顶点抖动 (PSX 标志)
                float4 clipPos = UnityObjectToClipPos(v.vertex);
                float4 snapPos = clipPos;
                snapPos.xyz /= snapPos.w;
                snapPos.xy = floor(_Jitter * snapPos.xy) / _Jitter;
                snapPos.xyz *= snapPos.w;
                o.pos = snapPos;

                // 2. 仿射 UV (去掉透视校正，增加扭动感)
                o.uv_affine.xy = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv_affine.w = snapPos.w;
                o.uv_affine.xy *= snapPos.w;

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 还原仿射 UV
                float2 uv = i.uv_affine.xy / i.uv_affine.w;
                
                // 3. 极坐标变换 (将平面 UV 转为漩涡)
                float2 centerUV = uv - 0.5;
                float dist = length(centerUV);
                float angle = atan2(centerUV.y, centerUV.x);

                // 4. 旋转与扭曲逻辑
                // 角度随距离增加而旋转更多，形成漩涡
                float twist = dist * _TwistAmount;
                float activeRotation = _Time.y * _RotationSpeed;
                float finalAngle = angle + twist + activeRotation;

                // 5. 呼吸脉动效果
                float pulse = sin(_Time.y * _PulseSpeed) * 0.1;
                float finalDist = dist + pulse;

                // 将极坐标转回采样坐标
                float2 vortexUV = float2(finalDist, finalAngle / 6.2831);
                
                // 采样贴图 (建议使用带线条或噪点的贴图)
                fixed4 tex = tex2D(_MainTex, vortexUV);
                
                // 6. 迷幻色彩混合 (卡通风格：强烈的明暗对比)
                fixed4 finalCol = lerp(_Color, _VortexColor, tex.r);
                
                // 增加一点动态对比度
                finalCol.rgb *= (1.0 + sin(finalAngle * 3.0) * 0.2);

                // 7. 极致的色彩精度限制 (实现卡通色阶感)
                finalCol.rgb = floor(finalCol.rgb * _Precision) / _Precision;

                return finalCol;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}