Shader "Custom/KelpBuiltInShader"
{
    Properties
    {
        _Color ("Color", Color) = (0,1,0,1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
        
        // --- 海带参数 ---
        _SwaySpeed ("Sway Speed", Float) = 1.0
        _SwayAmount ("Base Sway Amount", Float) = 0.1
        _StretchAmount ("Stretch Strength", Float) = 2.0
        _AudioSwayAmount ("Audio Sway Strength", Float) = 0.35
        [HDR] _AudioEmissionColor ("Audio Emission Color", Color) = (0.15, 1.0, 0.3, 1)
        _AudioEmissionStrength ("Audio Emission Strength", Range(0,10)) = 3.0
        _AudioEmissionExponent ("Audio Emission Response", Range(0.2,3)) = 1.0
        
        // 这个属性不需要在材质面板手动调，而是由脚本控制
        // PerRendererData 让它支持 MaterialPropertyBlock
        [PerRendererData] _AudioValue ("Audio Value", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        // addshadow: 告诉 Unity 根据顶点偏移后的形状计算阴影，否则阴影会留在原地
        // vertex:vert: 告诉 Unity 我们要使用名为 vert 的函数修改顶点
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0

        // 开启 GPU Instancing 支持
        #pragma multi_compile_instancing

        sampler2D _MainTex;

        struct Input
        {
            float2 uv_MainTex;
        };

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;
        
        float _SwaySpeed;
        float _SwayAmount;
        float _StretchAmount;
        float _AudioSwayAmount;
        half4 _AudioEmissionColor;
        float _AudioEmissionStrength;
        float _AudioEmissionExponent;

        // 由每个 Renderer 的 MaterialPropertyBlock 独立设置。
        float _AudioValue;

        // 顶点修改函数
        void vert (inout appdata_full v) 
        {
            float audioVal = saturate(_AudioValue);

            // 1. 伸缩逻辑 (Stretching)
            // 假设模型底部在 Y=0，向上生长。直接把 Y 轴乘以系数。
            // 如果你的模型中心在物体中心，这个逻辑可能需要调整（见文末注释）
            float stretchFactor = 1.0 + (audioVal * _StretchAmount);
            v.vertex.y *= stretchFactor;

            // 2. 摆动逻辑 (Swaying)
            // 使用正弦波，加上 Y 轴偏移让海带呈现波浪状
            // 乘以 v.vertex.y 是为了让底部 (y=0) 不动，越往上摆动越大
            float wave = sin(_Time.y * _SwaySpeed + v.vertex.y);
            float currentSway = _SwayAmount + (audioVal * _AudioSwayAmount);
            
            // 将摆动应用到 X 轴
            v.vertex.x += wave * currentSway * (v.vertex.y * 0.5); 
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            
            float audioVal = saturate(_AudioValue);

            o.Albedo = c.rgb;
            // 同一个频段响度值同时控制动作和发光；越响越亮，0 时不发光。
            float emissionResponse = pow(audioVal, max(_AudioEmissionExponent, 0.001));
            o.Emission = _AudioEmissionColor.rgb * emissionResponse * _AudioEmissionStrength;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
