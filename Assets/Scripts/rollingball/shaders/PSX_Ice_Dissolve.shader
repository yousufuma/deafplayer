Shader "Custom/PSX_Ice_Dissolve"
{
    Properties
    {
        _MainTex ("Ice Texture", 2D) = "white" {}
        _Color ("Ice Color (Alpha for Transparency)", Color) = (0.5, 0.8, 1, 0.6)
        _Jitter ("Vertex Jitter", Range(1, 100)) = 40
        _Precision ("Color Precision", Range(1, 64)) = 16
        
        [Header(Dissolve)]
        _Dissolve ("Dissolve Amount", Range(0, 1)) = 0 // 0 为完整，1 为完全消融
        _DissolveScale ("Dissolve Noise Scale", Float) = 20
    }
    SubShader
    {
        // 渲染队列设置为透明
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "LightMode"="ForwardBase" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite On // 保持深度写入，防止半透明物体内部乱序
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
                float3 worldPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _Jitter;
            float _Precision;
            float _Dissolve;
            float _DissolveScale;

            // 简单的伪随机函数用于消融噪声
            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. PSX 顶点抖动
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
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 3. 消融逻辑
                // 使用世界坐标产生静态的颗粒感噪声
                float dNoise = hash(floor(i.worldPos * _DissolveScale)); 
                // 如果噪声值小于当前消融进度，则丢弃像素
                clip(dNoise - _Dissolve);

                // 4. 纹理与颜色
                float2 uv = i.uv_affine.xy / i.uv_affine.w;
                fixed4 tex = tex2D(_MainTex, uv);
                fixed4 col = tex * _Color;

                // 5. 颜色精度限制
                col.rgb = floor(col.rgb * _Precision) / _Precision;

                // 冰块边缘感：稍微增加一点基于噪声的透明度扰动
                col.a *= saturate(dNoise + 0.5); 

                return col;
            }
            ENDCG
        }
    }
    FallBack "Transparent/VertexLit"
}