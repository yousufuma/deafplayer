Shader "Custom/VibratingCharacter"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
        
        // 这些变量将由脚本控制，不需要在材质球手动调
        _VibrateSpeed ("Vibrate Speed", Float) = 10.0
        _VibrateAmp ("Vibrate Amplitude (Direction)", Vector) = (0,0,0,0)
        _Frequency ("Wave Frequency", Range(0, 20)) = 10.0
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

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            
            float _VibrateSpeed;
            float4 _VibrateAmp; // xyz 控制方向和幅度
            float _Frequency;

            v2f vert (appdata v)
            {
                v2f o;
                
                // --- 核心正弦波震动逻辑 ---
                // 基于顶点的高度 (v.vertex.y) 和 时间 (_Time.y) 生成正弦波
                float wave = sin(v.vertex.y * _Frequency + _Time.y * _VibrateSpeed);
                
                // 将波形应用到顶点位置
                // _VibrateAmp 决定了是往 X 方向震动还是 Y 方向震动
                float3 offset = _VibrateAmp.xyz * wave * 0.1; // 0.1 是基础强度系数
                
                v.vertex.xyz += offset;
                
                // 标准坐标转换
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                return col;
            }
            ENDCG
        }
    }
}