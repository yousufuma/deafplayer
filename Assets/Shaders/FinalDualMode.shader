Shader "Custom/FinalDualMode"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("Texture", 2D) = "white" {}
        _MainColor ("Base Color", Color) = (1, 1, 1, 1)
        
        [Header(Toon Settings)]
        _ShadowColor ("Shadow Color", Color) = (0.4, 0.4, 0.6, 1)
        _ToonThreshold ("Shadow Threshold", Range(0, 1)) = 0.5
        _OutlineWidth ("Outline Width", Range(0, 0.05)) = 0.02
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)

        [Header(Interaction)]
        // 这些变量由脚本自动控制
        _Speed ("Visual Speed", Float) = 1.0
        _ModeA ("Mode A (Glitch)", Range(0, 1)) = 0.0
        _ModeD ("Mode D (Liquid)", Range(0, 1)) = 0.0
        
        // 强度设置
        _GlitchIntensity ("Glitch Intensity", Range(0, 0.5)) = 0.05
        _LiquidIntensity ("Liquid Intensity", Range(0, 1.0)) = 0.3
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    // --- 共享变量 ---
    float _Speed;
    float _ModeA;
    float _ModeD;
    float _GlitchIntensity;
    float _LiquidIntensity;

    // --- 共享变形函数 (保证描边和物体动得一模一样) ---
    float3 CalculateDeformation(float4 vertex, float3 normal, float time)
    {
        float3 offset = float3(0,0,0);

        // A键: 故障
        if (_ModeA > 0.01)
        {
            float noise = frac(sin(dot(float2(vertex.y * 10.0, floor(time * 10.0)), float2(12.9898,78.233)))*43758.5453);
            float shake = (noise - 0.5) * _GlitchIntensity * _ModeA;
            offset.x += shake;
        }

        // D键: 液态
        if (_ModeD > 0.01)
        {
            float wave = sin(vertex.y * 2.0 + time) * _LiquidIntensity * _ModeD;
            offset.x += wave;
            offset.z += cos(vertex.y * 2.0 + time) * _LiquidIntensity * 0.5 * _ModeD;
        }

        // S键: 融化 (仅向下，不改变宽窄)
        if (_Speed < 1.0)
        {
            float slowFactor = (1.0 - _Speed);
            offset.y -= slowFactor * 0.15 * (vertex.y + 0.5);
        }

        return offset;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        // ======================================================
        // Pass 1: 描边 (Outline)
        // 原理：剔除正面，只渲染背面，并沿着法线向外推一点点，涂黑
        // ======================================================
        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode"="Always" }
            Cull Front // 剔除正面，只画背面
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float _OutlineWidth;
            float4 _OutlineColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. 先计算变形 (必须和主物体一致)
                float time = _Time.y * _Speed * 3.0;
                float3 deform = CalculateDeformation(v.vertex, v.normal, time);
                v.vertex.xyz += deform;

                // 2. 核心描边逻辑：沿着法线膨胀
                // 将顶点转换到裁剪空间再膨胀，这样描边宽度在远近都一致
                float3 norm = normalize(v.normal);
                float3 pos = v.vertex.xyz + norm * _OutlineWidth;
                
                o.pos = UnityObjectToClipPos(float4(pos, 1.0));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }

        // ======================================================
        // Pass 2: 卡通主物体 (Toon Shading)
        // ======================================================
        Pass
        {
            Name "TOON"
            Tags { "LightMode"="ForwardBase" }
            Cull Back // 正常剔除背面

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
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
                float3 worldNormal : TEXCOORD1;
                float3 colorOverlay : TEXCOORD3;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainColor;
            float4 _ShadowColor;
            float _ToonThreshold;

            v2f vert (appdata v)
            {
                v2f o;
                
                // 1. 计算时间
                float time = _Time.y * _Speed * 3.0;

                // 2. 应用变形
                float3 deform = CalculateDeformation(v.vertex, v.normal, time);
                v.vertex.xyz += deform;

                // 3. 标准变换
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);

                // 4. 计算速度带来的颜色 (W变红, S变蓝)
                float3 baseCol = float3(0,0,0);
                if (_Speed > 1.0) 
                {
                    float heat = clamp((_Speed - 1.0) * 0.5, 0, 1);
                    baseCol = float3(1.0, 0.2, 0.0) * heat;
                }
                else if (_Speed < 1.0)
                {
                    float freeze = clamp((1.0 - _Speed) * 0.5, 0, 1);
                    baseCol = float3(0.0, 0.4, 0.8) * freeze;
                }
                o.colorOverlay = baseCol;

                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. 光照计算 (Lambert)
                // 获取场景主光源方向
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float NdotL = dot(normalize(i.worldNormal), lightDir);

                // 2. 卡通色阶 (Toon Ramp)
                // 如果光照强度 > 阈值，就是亮色；否则就是暗色 (硬切分，无过渡)
                float lightIntensity = step(_ToonThreshold, NdotL);
                
                // 3. 采样贴图
                fixed4 texCol = tex2D(_MainTex, i.uv) * _MainColor;
                
                // [故障特效] RGB分离 (仅在A键+高速时触发)
                if (_ModeA > 0.1 && _Speed > 1.2)
                {
                    float split = 0.02 * _ModeA;
                    fixed4 r = tex2D(_MainTex, i.uv + float2(split, 0));
                    fixed4 b = tex2D(_MainTex, i.uv - float2(split, 0));
                    texCol.r = r.r;
                    texCol.b = b.b;
                }

                // 4. 混合阴影色
                // 亮部用原色，暗部用 ShadowColor 混合
                fixed4 finalCol = lerp(texCol * _ShadowColor, texCol, lightIntensity);

                // 5. 叠加 W/S 的发光色 (Add模式)
                finalCol.rgb += i.colorOverlay;

                return finalCol;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}