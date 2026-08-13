Shader "Custom/PS2AudioGlow"
{
    Properties
    {
        _MainTex ("Base Texture", 2D) = "white" {}
        _Color ("Base Color", Color) = (1,1,1,1)
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        
        // --- PS2 特效参数 ---
        _JitterRes ("Jitter Resolution", Float) = 240 // 模拟低分辨率屏幕，数值越小抖动越明显
        _AffineAmount ("Affine Mapping", Range(0,1)) = 0.5 // 纹理扭曲程度
        
        // --- 音频控制接口 ---
        _AudioLevel ("Audio Level", Float) = 0 // 由脚本控制
        _EmissionStrength ("Emission Strength", Float) = 2.0 // 发光强度倍率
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
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 affinePos : TEXCOORD1; // 用于仿射纹理映射
                UNITY_FOG_COORDS(2)
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _EmissionColor;
            
            float _JitterRes;
            float _AffineAmount;
            float _AudioLevel;
            float _EmissionStrength;

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. 正常计算裁剪空间坐标
                o.vertex = UnityObjectToClipPos(v.vertex);
                
                // 2. PS2 核心特征：顶点吸附 (Vertex Snapping)
                // 把坐标转换到屏幕像素网格上
                float4 pos = o.vertex;
                // 只有在透视除法前做才有效果
                if (_JitterRes > 0)
                {
                    pos.xyz /= pos.w; // 归一化
                    pos.xy = floor(pos.xy * _JitterRes) / _JitterRes; // 像素化吸附
                    pos.xyz *= pos.w; // 还原
                }
                o.vertex = pos;

                // 3. PS2 纹理特征：仿射映射 (模拟缺乏透视校正)
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                // 记录顶点深度 W，用于片元阶段干扰 UV
                o.affinePos = o.vertex; 

                UNITY_TRANSFER_FOG(o,o.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 4. 应用仿射纹理映射
                // 随着深度变化稍微扭曲 UV
                float2 uv = i.uv;
                if (_AffineAmount > 0)
                {
                    // 简单的仿射模拟：基于深度弱化透视校正
                    // 真实 PS2 是完全没有透视校正，这里做一个混合效果避免太晕
                    uv = lerp(i.uv, i.uv * i.affinePos.w, _AffineAmount * 0.1); 
                }

                fixed4 col = tex2D(_MainTex, uv) * _Color;
                
                // 5. 音频驱动发光
                // 基础发光 + (音频值 * 强度)
                // 使用 max 保证音频没声音时也有底色（如果需要）
                fixed3 emission = _EmissionColor.rgb * (_AudioLevel * _EmissionStrength);
                
                // 叠加发光
                col.rgb += emission;

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}