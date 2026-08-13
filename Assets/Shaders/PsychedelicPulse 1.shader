Shader "Custom/PsychedelicPulse"
{
    Properties
    {
        [Header(Base Appearance)]
        _Color ("Main Color (Base)", Color) = (0.1, 0.1, 0.2, 1) // 底色深一点更好看
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}

        [Header(Psychedelic Flow)]
        _FlowTex ("Flow Texture (Rainbow/Holographic)", 2D) = "white" {} 
        _FlowScale ("Flow Texture Scale", Float) = 1.0

        [Header(Audio Reaction Settings)]
        // 这个值将由脚本实时控制 (0 = 平静, 1 = 炸裂)
        _PulseAmount ("Pulse Amount (Script Controlled)", Range(0, 1)) = 0
        
        // 控制平静时的样子
        _MinRimPower ("Min Rim Power (Wide edge at rest)", Range(1, 8)) = 4.0
        _MinEmission ("Min Emission (Brightness at rest)", Range(0, 5)) = 0.5

        // 控制炸裂时的样子
        _MaxRimPower ("Max Rim Power (Narrow edge at peak)", Range(0.1, 3)) = 0.5 
        _MaxEmission ("Max Emission (Brightness at peak)", Range(1, 20)) = 10.0
        
        // 内部流速变量
        [HideInInspector] _FlowOffset ("Flow Offset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows keepalpha

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _FlowTex;
        float _FlowScale;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 viewDir;
            float3 worldNormal;
            INTERNAL_DATA
        };

        fixed4 _Color;
        float _PulseAmount;
        float _MinRimPower, _MaxRimPower;
        float _MinEmission, _MaxEmission;
        float _FlowOffset;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // 1. 基础纹理
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            o.Alpha = c.a;

            // --- 核心视觉逻辑 ---

            // 2. 计算动态参数：根据 _PulseAmount 在最小值和最大值之间插值
            // Rim Power 越小，边缘光越宽。所以 Pulse 越大，我们希望 Power 越小。
            float currentRimPower = lerp(_MinRimPower, _MaxRimPower, _PulseAmount);
            // Emission 越大越亮
            float currentEmissionStr = lerp(_MinEmission, _MaxEmission, _PulseAmount);

            // 3. 计算边缘光强度 (Fresnel)
            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
            // 使用动态的 Power
            rim = pow(rim, currentRimPower);

            // 4. 采样迷幻纹理 (加入基于世界坐标的扰动，让流动更魔幻)
            float2 flowUV = IN.uv_MainTex * _FlowScale;
            flowUV.x += _FlowOffset; 
            // 加入一点基于法线的扭曲
            flowUV += o.Normal.xy * 0.1 * _PulseAmount; 

            fixed4 flowColor = tex2D(_FlowTex, flowUV);

            // 5. 最终发光合成
            // 基础发光 + (迷幻纹理 * 边缘强度 * 动态亮度)
            o.Emission = flowColor.rgb * rim * currentEmissionStr;
            
            // 当 Pulse 很高时，让底色也稍微带点迷幻色，产生“全身过电”的感觉
            o.Albedo += flowColor.rgb * _PulseAmount * 0.3;
        }
        ENDCG
    }
    FallBack "Diffuse"
}