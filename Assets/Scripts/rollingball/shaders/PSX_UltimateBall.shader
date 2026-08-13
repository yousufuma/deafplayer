Shader "Custom/PSX_UltimateBall"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color Tint", Color) = (1,1,1,1)
        _SnapRes ("PSX Snap Resolution", Float) = 120

        [Header(Soft Body)]
        _SquishDir ("Squish Direction", Vector) = (0, 1, 0, 0) 
        _SquishAmount ("Squish Amount", Range(0, 0.5)) = 0

        [Header(Sand Flow)]
        [NoScaleOffset] _NoiseTex ("Dissolve Noise", 2D) = "white" {}
        _DissolveAmount ("Dissolve Progress", Range(0, 1)) = 0
        _GravityStrength ("Gravity Strength", Range(0, 10)) = 2.0
        _SandRoughness ("Sand Roughness", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "LightMode"="ForwardBase" }
        LOD 100
        Cull Off // 关闭剔除，为了沙化时能看到背面

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            // --- 结构体定义 ---
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2g
            {
                float4 vertex : POSITION; // 这是经过软体变形后的物体坐标
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct g2f
            {
                float4 vertex : SV_POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float affineW : TEXCOORD3; // 用于 PSX 纹理扭曲
                float randomVal : TEXCOORD4; // 用于沙化随机
            };

            // --- 变量声明 ---
            sampler2D _MainTex; float4 _MainTex_ST;
            sampler2D _NoiseTex;
            float4 _Color;
            float _SnapRes;
            
            // 软体变量
            float4 _SquishDir;
            float _SquishAmount;

            // 沙化变量
            float _DissolveAmount;
            float _GravityStrength;
            float _SandRoughness;

            // 随机函数
            float random(float2 p) {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            // --- 1. 顶点着色器：处理软体变形 ---
            v2g vert (appdata v)
            {
                v2g o;
                
                // [软体逻辑]
                // 计算挤压：迎着挤压方向的顶点会被向内推
                float squishDot = dot(v.normal, normalize(_SquishDir.xyz));
                float deformation = min(0, squishDot) * _SquishAmount;
                
                // 应用挤压变形
                float3 deformedPos = v.vertex.xyz + _SquishDir.xyz * deformation;
                
                o.vertex = float4(deformedPos, 1.0);
                o.normal = v.normal; // 法线暂时保持原样，或者也可以根据形变重新计算
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                
                return o;
            }

            // --- 2. 几何着色器：处理沙化流体 + PSX顶点吸附 ---
            [maxvertexcount(3)]
            void geom(triangle v2g input[3], inout TriangleStream<g2f> tristream)
            {
                // 计算三角形中心 (Object Space)
                float3 centerLocal = (input[0].vertex + input[1].vertex + input[2].vertex) / 3.0;
                
                // 生成随机值
                float rnd = random(centerLocal.xy * 100.0 + centerLocal.zz);

                // [沙化逻辑] 计算下落偏移
                float dropDistance = _DissolveAmount * _DissolveAmount * _GravityStrength;
                float3 drift = float3(sin(rnd * 10 + _Time.y), 0, cos(rnd * 15 + _Time.y)) * 0.2 * _DissolveAmount;
                float3 gravityMovement = float3(0, -dropDistance, 0) + drift;

                for (int i = 0; i < 3; i++)
                {
                    g2f o;
                    
                    // 1. 获取经过软体变形的顶点，转为世界坐标
                    float4 worldVertex = mul(unity_ObjectToWorld, input[i].vertex);

                    // 2. 应用沙化重力
                    worldVertex.xyz += gravityMovement;

                    // 3. 应用沙化缩小 (向三角形中心坍缩)
                    float3 centerWorld = mul(unity_ObjectToWorld, float4(centerLocal, 1.0)).xyz + gravityMovement;
                    worldVertex.xyz = lerp(worldVertex.xyz, centerWorld, _DissolveAmount * 0.8);

                    o.worldPos = worldVertex.xyz;
                    o.normal = UnityObjectToWorldNormal(input[i].normal);
                    o.randomVal = rnd;

                    // 4. [PSX 核心逻辑]
                    float4 clipPos = mul(UNITY_MATRIX_VP, worldVertex);
                    
                    // 保存 W 分量用于仿射纹理映射
                    o.affineW = clipPos.w;

                    // 顶点吸附 (Vertex Snapping)
                    float4 screenPos = clipPos;
                    screenPos.xyz = clipPos.xyz / clipPos.w;
                    screenPos.xy = floor(screenPos.xy * _SnapRes) / _SnapRes;
                    clipPos.xyz = screenPos.xyz * clipPos.w;
                    
                    o.vertex = clipPos;

                    // 仿射纹理预处理：UV 乘以 W
                    o.uv = input[i].uv * clipPos.w;

                    tristream.Append(o);
                }
                tristream.RestartStrip();
            }

            // --- 3. 片元着色器：处理纹理扭曲 + 噪声腐蚀 + 光照 ---
            fixed4 frag (g2f i) : SV_Target
            {
                // [沙化逻辑] 噪声腐蚀
                // 如果 _DissolveAmount 为 0，这一步基本不消耗性能
                if (_DissolveAmount > 0.0)
                {
                    float noise = tex2D(_NoiseTex, i.worldPos.xz * 0.5 + i.randomVal).r;
                    float cutOff = _DissolveAmount * 1.5 - noise * _SandRoughness;
                    if (cutOff > 0.5) discard;
                }

                // [PSX 逻辑] 仿射纹理映射模拟 (除以 W)
                float2 affineUV = i.uv / i.affineW;
                
                fixed4 col = tex2D(_MainTex, affineUV) * _Color;

                // 简单光照
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float NdotL = max(0.2, dot(normalize(i.normal), lightDir));
                col.rgb *= NdotL;

                return col;
            }
            ENDCG
        }
    }
}