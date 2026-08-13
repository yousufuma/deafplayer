Shader "Custom/UnderwaterDistortion"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _NoiseTex ("Noise Texture (Normal Map)", 2D) = "bump" {} // 扰动纹理
        _DistortionStrength ("Strength", Range(0, 0.1)) = 0.02   // 扭曲强度
        _Speed ("Speed", Range(0, 5)) = 1.0                      // 流动速度
    }
    SubShader
    {
        //这是后处理的标准设置：不裁剪，不深度测试
        Cull Off ZWrite Off ZTest Always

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
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            sampler2D _MainTex;
            sampler2D _NoiseTex;
            float _DistortionStrength;
            float _Speed;
            float4 _NoiseTex_ST; // 用于处理Tiling和Offset

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. 计算噪波图的滚动 UV
                // 使用 _Time.y 让贴图随时间移动
                float2 noiseUV = i.uv * _NoiseTex_ST.xy + _NoiseTex_ST.zw;
                noiseUV += _Time.y * _Speed * 0.1; // 0.1是为了让速度参数更好控制

                // 2. 采样噪波图 (如果是法线贴图，rg分量就是偏移方向)
                fixed4 noise = tex2D(_NoiseTex, noiseUV);

                // 3. 计算偏移量
                // noise.rg 范围是 0~1，减去 0.5 变成 -0.5~0.5，让扭曲有左有右
                float2 offset = (noise.rg - 0.5) * 2.0 * _DistortionStrength;

                // 4. 将偏移量应用到屏幕 UV 上
                float2 finalUV = i.uv + offset;

                // 5. 输出最终颜色
                return tex2D(_MainTex, finalUV);
            }
            ENDCG
        }
    }
}