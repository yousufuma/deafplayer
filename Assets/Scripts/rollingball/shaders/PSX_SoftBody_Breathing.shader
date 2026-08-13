Shader "Custom/PSX_SoftBody_Breathing"
{
    Properties
    {
        _MainTex ("Base Texture", 2D) = "white" {}
        _Color ("Main Color", Color) = (1,1,1,1)
        _Jitter ("Vertex Jitter", Range(1, 100)) = 40
        _Precision ("Color Precision", Range(1, 64)) = 16

        [Header(Breathing Animation)]
        _BreathSpeed ("Breath Speed", Float) = 2.0
        _BreathAmount ("Breath Amplitude", Range(0, 0.5)) = 0.1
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
                float3 worldNormal : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _Jitter;
            float _Precision;

            float _BreathSpeed;
            float _BreathAmount;

            v2f vert (appdata v)
            {
                v2f o;

                // 1. 软体呼吸逻辑：基于正弦波沿法线挤出
                // 使用 _Time.y 让缩放随时间变化
                float breath = sin(_Time.y * _BreathSpeed) * _BreathAmount;
                
                // 确保缩放不会让模型向内坍塌过多，可以加个偏移
                // 或者保持原样，让它在原始大小上下浮动
                float3 animatedPos = v.vertex.xyz + v.normal * breath;

                // 2. PSX 顶点抖动 (确保在位移之后计算)
                float4 clipPos = UnityObjectToClipPos(float4(animatedPos, 1.0));
                float4 snapPos = clipPos;
                snapPos.xyz /= snapPos.w;
                snapPos.xy = floor(_Jitter * snapPos.xy) / _Jitter;
                snapPos.xyz *= snapPos.w;
                o.pos = snapPos;

                // 3. 仿射纹理映射
                o.uv_affine.xy = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv_affine.w = snapPos.w; 
                o.uv_affine.xy *= snapPos.w;

                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o);
                
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 还原仿射纹理
                float2 uv = i.uv_affine.xy / i.uv_affine.w;
                fixed4 col = tex2D(_MainTex, uv) * _Color;

                // 基础光照
                float3 normal = normalize(i.worldNormal);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndotl = max(0, dot(normal, lightDir));
                
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldNormal);

                float3 diffuse = ndotl * _LightColor0.rgb * atten;
                float3 ambient = UNITY_LIGHTMODEL_AMBIENT.rgb;

                col.rgb *= (diffuse + ambient);

                // 颜色精度限制
                col.rgb = floor(col.rgb * _Precision) / _Precision;

                return col;
            }
            ENDCG
        }

        // Shadow Caster 也要对应修改，否则阴影不会跟着“呼吸”
        Pass
        {
            Tags {"LightMode"="ShadowCaster"}

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            float _BreathSpeed;
            float _BreathAmount;

            struct v2f_shadow { 
                V2F_SHADOW_CASTER;
            };

            v2f_shadow vert(appdata_base v)
            {
                v2f_shadow o;
                // 在阴影通道应用相同的位移逻辑
                float breath = sin(_Time.y * _BreathSpeed) * _BreathAmount;
                v.vertex.xyz += v.normal * breath;
                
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