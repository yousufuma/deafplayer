Shader "Custom/PSX_FlowingNoise"
{
    Properties
    {
        _MainTex ("Base Texture", 2D) = "white" {}
        _Color ("Main Color", Color) = (1,1,1,1)
        _Jitter ("Vertex Jitter", Range(1, 100)) = 40
        _Precision ("Color Precision", Range(1, 64)) = 16
        
        // 噪声属性
        _NoiseScale ("Noise Scale", Range(0.1, 10)) = 2
        _NoiseSpeed ("Noise Speed", Range(0.1, 5)) = 1
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.3
        _NoiseColor ("Noise Color", Color) = (0.0, 0.0, 0.0, 1.0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "LightMode"="ForwardBase" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Lighting.cginc"

            // --- 2D Simplex Noise Function (Simplified for Shader) ---
            // A common, compact way to implement noise in shaders.
            // Not a true Simplex noise, but provides good pseudo-randomness.
            float hash22(float2 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p = p * dot(p, p + 19.19);
                return frac(p.x * p.y);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                float a = hash22(i);
                float b = hash22(i + float2(1.0, 0.0));
                float c = hash22(i + float2(0.0, 1.0));
                float d = hash22(i + float2(1.0, 1.0));

                float2 u = f * f * (3.0 - 2.0 * f); // Smootherstep interpolation
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }
            // --- End Noise Function ---

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv_affine : TEXCOORD0;
                float3 worldPos : TEXCOORD1; // 需要世界坐标来计算流动的噪声
                float3 worldNormal : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _Jitter;
            float _Precision;
            
            float _NoiseScale;
            float _NoiseSpeed;
            float _NoiseStrength;
            float4 _NoiseColor;

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. 顶点抖动
                float4 clipPos = UnityObjectToClipPos(v.vertex);
                float4 snapPos = clipPos;
                snapPos.xyz /= snapPos.w;
                snapPos.xy = floor(_Jitter * snapPos.xy) / _Jitter;
                snapPos.xyz *= snapPos.w;
                o.pos = snapPos;

                // 2. 仿射纹理映射
                o.uv_affine.xy = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv_affine.w = snapPos.w; 
                o.uv_affine.xy *= snapPos.w;

                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                
                TRANSFER_SHADOW(o);
                
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 还原纹理坐标
                float2 uv = i.uv_affine.xy / i.uv_affine.w;
                fixed4 baseColor = tex2D(_MainTex, uv) * _Color;

                // 3. 计算流动的混乱噪声
                float2 noiseCoord = i.worldPos.xz * _NoiseScale; // 使用世界坐标的xz平面，让噪声在表面流动
                noiseCoord += _Time.y * _NoiseSpeed; // 随时间流动

                float noiseVal = noise2D(noiseCoord); // 获取0-1范围的噪声值
                
                // 将噪声值映射到 [-_NoiseStrength, _NoiseStrength] 范围，并与主颜色混合
                // 这样噪声可以使颜色变亮或变暗
                float3 noiseEffect = lerp(float3(0,0,0), _NoiseColor.rgb, noiseVal) * _NoiseStrength; // 可以调整噪声的颜色和强度

                // 应用光照
                float3 normal = normalize(i.worldNormal);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndotl = max(0, dot(normal, lightDir));
                
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldNormal);

                float3 diffuse = ndotl * _LightColor0.rgb * atten;
                float3 ambient = UNITY_LIGHTMODEL_AMBIENT.rgb;

                baseColor.rgb *= (diffuse + ambient);

                // 将噪声叠加到光照后的颜色上
                baseColor.rgb += noiseEffect;

                // 4. 颜色精度限制
                baseColor.rgb = floor(baseColor.rgb * _Precision) / _Precision;

                return baseColor;
            }
            ENDCG
        }

        // Shadow Caster Pass (保持不变)
        Pass
        {
            Tags {"LightMode"="ShadowCaster"}

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2f_shadow { 
                V2F_SHADOW_CASTER;
            };

            v2f_shadow vert(appdata_base v)
            {
                v2f_shadow o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f_shadow i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}