Shader "Custom/PsychedelicRim"
{
    Properties
    {
        [Header(Base)]
        _Color ("Main Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}

        [Header(Psychedelic Effect)]
        _FlowTex ("Flow Texture (Rainbow/Noise)", 2D) = "white" {} // 拖入一张彩虹或噪声图
        _RimPower ("Rim Power (Edge Width)", Range(0.5, 8.0)) = 3.0
        _EmissionStrength ("Emission Strength", Range(0, 10)) = 2.0
        
        // 这个变量由脚本控制，不要手动调
        _FlowOffset ("Flow Offset", Float) = 0 
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        // 使用 Standard 光照模型
        #pragma surface surf Standard fullforwardshadows

        // 声明变量
        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _FlowTex;
        
        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float2 uv_FlowTex;
            float3 viewDir; // 视角方向，用于计算边缘光
        };

        fixed4 _Color;
        half _RimPower;
        half _EmissionStrength;
        float _FlowOffset;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // 1. 基础纹理和法线
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));

            // 2. 计算边缘光 (Fresnel)
            // dot(viewDir, Normal) 越靠近边缘越小，所以 1 - dot 就是边缘越亮
            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
            
            // 3. 计算流动的纹理
            // 让 FlowTex 的 UV 随 _FlowOffset 移动
            float2 flowUV = IN.uv_FlowTex;
            flowUV.x += _FlowOffset; // 横向流动
            // flowUV.y += _FlowOffset * 0.5; // 如果想斜着流，可以把这行取消注释
            
            fixed4 flowColor = tex2D(_FlowTex, flowUV);

            // 4. 合成发光 (Emission)
            // 边缘光强度(rim) * 迷幻纹理颜色 * 强度
            o.Emission = flowColor.rgb * pow(rim, _RimPower) * _EmissionStrength;
            
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}