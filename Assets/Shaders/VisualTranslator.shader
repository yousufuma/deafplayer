Shader "Custom/VisualTranslator"
{
    Properties
    {
        _MainTex ("Character Texture", 2D) = "white" {}
        _MainColor ("Tint Color", Color) = (1,1,1,1)

        // --- 以下变量由脚本驱动 ---
        
        // 速度 (1 = 正常, >1 = 快, <1 = 慢)
        _VisualSpeed ("Visual Speed", Float) = 1.0
        
        // 状态 (0 = 无, 1 = A键/横向, -1 = S键/纵向)
        _VibrateState ("Vibrate State", Range(-1, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Cull Off // 关闭背面剔除，让大幅度震动不穿帮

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
                float3 colorOverlay : TEXCOORD1; // 用于传递速度带来的颜色变化
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainColor;
            
            float _VisualSpeed;
            float _VibrateState;

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. 计算时间因子：速度越快，时间流逝越快
                float animTime = _Time.y * _VisualSpeed * 10.0;
                
                float3 offset = float3(0,0,0);
                
                // 2. 震动逻辑
                
                // [状态 A] (> 0): 横向高频震动 (Left/Right)
                // 模拟急促、尖锐的信号
                if (_VibrateState > 0.1) 
                {
                    // 使用 sin 制造左右快速摆动
                    float shake = sin(v.vertex.y * 20.0 + animTime) * 0.05 * _VibrateState;
                    offset.x += shake;
                }
                
                // [状态 S] (< 0): 纵向波浪震动 (Up/Down)
                // 模拟低沉、缓慢的呼吸
                else if (_VibrateState < -0.1)
                {
                    // 使用 abs(_VibrateState) 因为此时它是负数
                    float intensity = abs(_VibrateState);
                    float wave = sin(v.vertex.x * 5.0 + animTime) * 0.05 * intensity;
                    offset.y += wave;
                    
                    // 额外效果：当速度很慢时，模型向下“融化/拉长”
                    if (_VisualSpeed < 0.8)
                    {
                        float melt = (1.0 - _VisualSpeed) * 0.2; // 速度越慢，拉得越长
                        offset.y -= melt * (v.vertex.y + 0.5); // 向下拉
                    }
                }

                v.vertex.xyz += offset;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);

                // 3. 颜色通感逻辑 (基于速度)
                // 慢速 = 蓝色/冷 (Cold/Slow)
                // 快速 = 红色/热 (Hot/Fast)
                float3 baseColor = float3(0,0,0);
                
                if (_VisualSpeed > 1.2) // 变快 -> 泛红
                {
                    float heat = clamp(_VisualSpeed - 1.0, 0, 1) * 0.5;
                    baseColor = float3(1.0, 0.2, 0.0) * heat;
                }
                else if (_VisualSpeed < 0.8) // 变慢 -> 泛蓝
                {
                    float freeze = clamp(1.0 - _VisualSpeed, 0, 1) * 0.5;
                    baseColor = float3(0.0, 0.5, 1.0) * freeze;
                }

                o.colorOverlay = baseColor;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _MainColor;
                
                // 将速度颜色叠加到贴图上 (Screen 模式混合，让亮部更亮)
                col.rgb += i.colorOverlay;
                
                return col;
            }
            ENDCG
        }
    }
}