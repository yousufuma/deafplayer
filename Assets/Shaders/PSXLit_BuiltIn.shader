Shader "Custom/PSX_Lit_Building_BuiltIn"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
        
        [Header(PSX Settings)]
        _JitterRes ("Jitter Resolution (Lower is more wobbly)", Float) = 240
        // Affine效果在Built-in管线较难完美模拟，主要依靠Jitter
        
        [Header(Lighting)]
        _SpecularColor ("Specular Color", Color) = (0.1, 0.1, 0.1, 1)
        _Shininess ("Shininess", Range(0.1, 100)) = 10
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        // ------------------------------------------------------------------
        // Pass 1: Forward Base
        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardBase"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            #include "UnityCG.cginc"
            #include "Lighting.cginc" 
            #include "AutoLight.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : NORMAL;
                float3 worldPos : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _JitterRes;
            float4 _SpecularColor;
            float _Shininess;

            v2f vert (appdata v)
            {
                v2f o;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.pos = UnityObjectToClipPos(v.vertex);

                // --- PSX Jitter ---
                float4 clipPos = o.pos;
                if (clipPos.w == 0) clipPos.w = 0.00001;
                float2 screenPos = clipPos.xy / clipPos.w;
                float2 resolution = float2(_JitterRes * (_ScreenParams.x / _ScreenParams.y), _JitterRes);
                screenPos.xy = floor(screenPos.xy * resolution) / resolution;
                clipPos.xy = screenPos.xy * clipPos.w;
                o.pos = clipPos;
                // ------------------

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;

                float3 normal = normalize(i.worldNormal);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);

                float NdotL = max(0, dot(normal, lightDir));
                
                float3 halfVector = normalize(lightDir + viewDir);
                float NdotH = max(0, dot(normal, halfVector));
                float specular = pow(NdotH, _Shininess) * (NdotL > 0);

                // --- 修复点：正确使用宏 ---
                // 宏会自动声明 'attenuation' 变量并计算值
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPos);

                float3 lighting = ShadeSH9(half4(normal,1));
                lighting += _LightColor0.rgb * attenuation * (NdotL + specular * _SpecularColor.rgb);

                col.rgb *= lighting;
                return col;
            }
            ENDCG
        }

        // ------------------------------------------------------------------
        // Pass 2: Forward Add (用于多光源)
        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardAdd"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One 
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows

            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : NORMAL;
                float3 worldPos : TEXCOORD1;
                LIGHTING_COORDS(2, 3)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _JitterRes;
            float4 _SpecularColor;
            float _Shininess;

            v2f vert (appdata v)
            {
                v2f o;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.pos = UnityObjectToClipPos(v.vertex);

                // --- PSX Jitter ---
                float4 clipPos = o.pos;
                if (clipPos.w == 0) clipPos.w = 0.00001;
                float2 screenPos = clipPos.xy / clipPos.w;
                float2 resolution = float2(_JitterRes * (_ScreenParams.x / _ScreenParams.y), _JitterRes);
                screenPos.xy = floor(screenPos.xy * resolution) / resolution;
                clipPos.xy = screenPos.xy * clipPos.w;
                o.pos = clipPos;
                // ------------------

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                float3 normal = normalize(i.worldNormal);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                
                #ifdef USING_DIRECTIONAL_LIGHT
                    float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                #else
                    float3 lightDir = normalize(_WorldSpaceLightPos0.xyz - i.worldPos);
                #endif

                float NdotL = max(0, dot(normal, lightDir));
                float3 halfVector = normalize(lightDir + viewDir);
                float NdotH = max(0, dot(normal, halfVector));
                float specular = pow(NdotH, _Shininess) * (NdotL > 0);

                // --- 修复点：ForwardAdd 中同样使用该宏 ---
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.worldPos);

                float3 lighting = _LightColor0.rgb * attenuation * (NdotL + specular * _SpecularColor.rgb);

                return fixed4(col.rgb * lighting, 1.0);
            }
            ENDCG
        }

        // ------------------------------------------------------------------
        // Pass 3: Shadow Caster
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2f { 
                V2F_SHADOW_CASTER; 
            };
            
            float _JitterRes;

            v2f vert(appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                
                // Jitter Shadow
                float4 clipPos = o.pos;
                if (clipPos.w == 0) clipPos.w = 0.00001;
                float2 screenPos = clipPos.xy / clipPos.w;
                float2 resolution = float2(_JitterRes * (_ScreenParams.x / _ScreenParams.y), _JitterRes);
                screenPos.xy = floor(screenPos.xy * resolution) / resolution;
                clipPos.xy = screenPos.xy * clipPos.w;
                o.pos = clipPos;
                
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}