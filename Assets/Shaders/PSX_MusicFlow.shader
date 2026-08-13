Shader "Custom/PSX_MusicFlow"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)

        [Header(PSX Settings)]
        _SnapStrength ("Vertex Snapping", Range(1, 256)) = 80.0 // 抖动精度，越小越抖
        
        [Header(Music Interaction)]
        _Emission ("Brightness (Emission)", Range(1, 5)) = 1.0 // 亮度
        _HueShift ("Hue Shift", Range(0, 1)) = 0.0 // 色相偏移 (0-1)
        _Saturation ("Saturation", Range(0, 2)) = 1.0 // 饱和度增强
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // 开启 fog 使得远处物体淡出，符合 PSX 风格
            #pragma multi_compile_fog 

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _SnapStrength;
            float _Emission;
            float _HueShift;
            float _Saturation;

            // --- 核心工具函数：RGB 转 HSV ---
            float3 RGBtoHSV(float3 c)
            {
                float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float d = q.x - min(q.w, q.y);
                float e = 1.0e-10;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }

            // --- 核心工具函数：HSV 转 RGB ---
            float3 HSVtoRGB(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, clamp(p - K.xxx, 0.0, 1.0), c.y);
            }

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. 世界坐标转换
                float4 pos = UnityObjectToClipPos(v.vertex);

                // 2. PSX 顶点捕捉 (Snapping) - 模拟低精度抖动
                // 将顶点坐标捕捉到网格上
                if (_SnapStrength > 0.0)
                {
                    float4 snapPos = pos;
                    snapPos.xyz = pos.xyz / pos.w; // 透视除法
                    snapPos.x = floor(snapPos.x * _SnapStrength) / _SnapStrength;
                    snapPos.y = floor(snapPos.y * _SnapStrength) / _SnapStrength;
                    pos.xyz = snapPos.xyz * pos.w;
                }
                
                o.vertex = pos;

                // 3. PSX 纹理精度丢失 (Affine Texture Mapping 模拟)
                // 在 PSX 上，UV 不会进行透视校正。这里我们不做完全模拟(因为很难受)，
                // 而是保留普通的 UV，主要靠顶点抖动传达风格。
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                
                o.color = v.color;
                UNITY_TRANSFER_FOG(o,o.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 采样基础颜色
                fixed4 col = tex2D(_MainTex, i.uv) * _Color * i.color;

                // 1. 转换到 HSV 空间
                float3 hsv = RGBtoHSV(col.rgb);

                // 2. 增加色相 (Hue Shift)
                hsv.x += _HueShift;
                if (hsv.x > 1.0) hsv.x -= 1.0;

                // 3. 调整饱和度 (变亮时通常希望色彩更鲜艳)
                hsv.y *= _Saturation;

                // 4. 转回 RGB
                float3 finalRGB = HSVtoRGB(hsv);

                // 5. 应用亮度 (Emission)
                finalRGB *= _Emission;

                // 应用 Fog
                fixed4 finalColor = fixed4(finalRGB, col.a);
                UNITY_APPLY_FOG(i.fogCoord, finalColor);
                
                return finalColor;
            }
            ENDCG
        }
    }
}