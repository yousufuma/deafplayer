Shader "Custom/CartoonSmokeDissolve"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("Main Texture (Shape)", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)

        [Header(Dissolve Settings)]
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _EdgeColor ("Dissolve Edge Color", Color) = (1, 1, 1, 1)
        _EdgeWidth ("Edge Width", Range(0.0, 0.2)) = 0.05
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Transparent" 
            "IgnoreProjector"="True" 
            "RenderType"="Transparent" 
            "PreviewType"="Plane"
        }
        
        // 关键设置：关闭深度写入，开启Alpha混合，关闭剔除(双面显示)
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR; // 接收粒子系统的颜色
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uvNoise : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            
            sampler2D _NoiseTex;
            float4 _NoiseTex_ST;
            
            fixed4 _Color;
            fixed4 _EdgeColor;
            float _EdgeWidth;

            v2f vert (appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                
                // 传递UV
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uvNoise = TRANSFORM_TEX(v.uv, _NoiseTex);
                
                // 传递粒子颜色 (关键：Alpha值将用于控制溶解进度)
                o.color = v.color * _Color;
                
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. 采样基础形状（圆形或团块）
                fixed4 mainCol = tex2D(_MainTex, i.uv);
                
                // 2. 采样噪声图
                fixed noiseValue = tex2D(_NoiseTex, i.uvNoise).r;

                // 3. 计算溶解阈值
                // 粒子系统的Alpha从 1 变到 0，我们需要 Cutoff 从 0 变到 1
                // 加上 _EdgeWidth 是为了让最后完全消失时不残留
                float cutoff = 1.0 - i.color.a; 

                // 4. 核心卡通化逻辑 (使用 step 函数产生硬边)
                // 如果 noiseValue < cutoff，则透明度为 0，否则为 1
                // 还要乘以 mainCol.a 确保形状贴图本身的透明区域也被扣除
                float alpha = step(cutoff, noiseValue) * mainCol.a;

                // 5. 计算边缘颜色
                // 边缘范围：cutoff 到 cutoff + width 之间
                float isEdge = step(cutoff, noiseValue) - step(cutoff + _EdgeWidth, noiseValue);
                
                // 6. 混合最终颜色
                // 如果是边缘，显示 EdgeColor；如果是内部，显示粒子颜色
                fixed3 finalRGB = lerp(i.color.rgb, _EdgeColor.rgb, isEdge);
                
                // 如果完全透明，丢弃像素 (Clip)，优化性能
                if (alpha < 0.01) discard;

                return fixed4(finalRGB, alpha);
            }
            ENDCG
        }
    }
}