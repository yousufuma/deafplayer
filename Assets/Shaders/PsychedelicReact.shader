Shader "Custom/PsychedelicReact"
{
    Properties
    {
        _MainColor ("Base Color (Silence)", Color) = (0,0,0,1)
        _Amplitude ("Volume", Range(0, 1)) = 0.0
        _Frequency ("Frequency", Range(0, 1)) = 0.0
        _NoiseScale ("Pattern Density", Range(1, 50)) = 10.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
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
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            float4 _MainColor;
            float _Amplitude;
            float _Frequency;
            float _NoiseScale;

            // 改进的 HSV 转 RGB 函数
            float3 hsv2rgb(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, clamp(p - K.xxx, 0.0, 1.0), c.y);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. 无声检测：如果音量非常小，快速衰减到背景色
                if (_Amplitude < 0.001) return _MainColor;

                float2 uv = i.uv * _NoiseScale;
                float time = _Time.y;

                // 2. 形状干扰：音量越大，画面越扭曲
                // _Frequency 也参与扭曲，这样高音会让波纹变得更细碎
                float distortionStrength = _Amplitude * 3.0;
                
                float val = 0.0;
                // 使用双重正弦波产生油膜效果
                val += sin(uv.x + time * 0.5 + distortionStrength * sin(uv.y + time));
                val += sin(uv.y - time * 0.5 + distortionStrength * cos(uv.x + time));
                
                // 3. 颜色计算 (关键修改)
                // Hue: 基础色相由 _Frequency 决定
                // + (val * 0.2): 让颜色随波纹本身流动
                // + (_Amplitude * 0.2): 声音越大，颜色也会稍微偏移
                float hue = _Frequency + (val * 0.15) + (_Amplitude * 0.1);
                
                // Saturation (饱和度): 保持较高，显得迷幻
                float sat = 0.8;
                
                // Value (亮度): 
                // 核心逻辑：没有声音时亮度为0，声音越大亮度越高
                // 使用 smoothstep 让亮度变化更干脆
                float brightness = smoothstep(0.1, 0.8, 0.5 + 0.5 * sin(val));
                brightness *= _Amplitude; // 全局亮度受音量控制

                float3 noiseColor = hsv2rgb(float3(frac(hue), sat, brightness));

                // 4. 最终混合
                return fixed4(noiseColor, 1.0);
            }
            ENDCG
        }
    }
}