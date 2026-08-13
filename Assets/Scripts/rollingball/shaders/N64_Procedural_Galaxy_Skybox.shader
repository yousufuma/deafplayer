Shader "Custom/N64_Procedural_Galaxy_Skybox"
{
    Properties
    {
        _TopColor ("Space Top Color", Color) = (0.05, 0.0, 0.1, 1)
        _MidColor ("Galaxy Core Color", Color) = (0.4, 0.1, 0.6, 1)
        _BottomColor ("Space Bottom Color", Color) = (0, 0, 0.05, 1)
        
        _StarDensity ("Star Density", Range(0, 1000)) = 400
        _GalaxySpeed ("Galaxy Flow Speed", Float) = 0.5
        _Precision ("N64 Color Depth", Range(1, 32)) = 8
        _DitherStrength ("Dither Strength", Range(0, 0.1)) = 0.02
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float3 texcoord : TEXCOORD0;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float3 viewDir : TEXCOORD0;
            };

            float4 _TopColor;
            float4 _MidColor;
            float4 _BottomColor;
            float _StarDensity;
            float _GalaxySpeed;
            float _Precision;
            float _DitherStrength;

            // 伪随机函数 (模拟 N64 噪声)
            float hash13(float3 p3) {
                p3  = frac(p3 * .1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // 简单的 3D 噪声，用于星云流动
            float noise3D(float3 p) {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash13(i), hash13(i + float3(1, 0, 0)), f.x),
                                 lerp(hash13(i + float3(0, 1, 0)), hash13(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash13(i + float3(0, 0, 1)), hash13(i + float3(1, 0, 1)), f.x),
                                 lerp(hash13(i + float3(0, 1, 1)), hash13(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            v2f vert (appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.viewDir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                float3 dir = normalize(i.viewDir);
                float time = _Time.y * _GalaxySpeed;

                // 1. 基础天空梯度 (模仿 N64 常见的垂直插值)
                float gradient = dir.y * 0.5 + 0.5;
                float3 skyColor = lerp(_BottomColor.rgb, _TopColor.rgb, gradient);
                
                // 2. 动态星云 (程序化流动)
                float3 noisePos = dir * 2.5 + float3(time, time * 0.5, 0);
                float neb1 = noise3D(noisePos);
                float neb2 = noise3D(noisePos * 1.5 - time * 0.2);
                float3 nebula = _MidColor.rgb * pow(neb1 * neb2, 2.0) * 1.5;

                // 3. 远景星点 (类似过采样后的单像素点)
                float stars = hash13(floor(dir * _StarDensity));
                stars = pow(stars, 20.0); // 使星点稀疏且锐利
                
                // 4. 合并颜色
                float3 finalCol = skyColor + nebula + stars;

                // 5. N64 特色：模拟 15-bit/16-bit 色深的 Dithering (抖动)
                // 增加一点微小的随机噪声来打破色带，或者故意保留色带
                float dither = (hash13(dir * 500.0) - 0.5) * _DitherStrength;
                finalCol += dither;

                // 6. 颜色精度削减 (Posterization)
                // N64 的色彩通常不像现代那么平滑
                finalCol = floor(finalCol * _Precision) / _Precision;

                return fixed4(finalCol, 1.0);
            }
            ENDCG
        }
    }
}