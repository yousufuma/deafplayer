Shader "Custom/BlackHoleAccretion"
{
    Properties
    {
        [Header(Colors)]
        _CoreColor ("Core Color (Deep Purple)", Color) = (0.2, 0.0, 0.5, 1)
        _RimColor ("Rim Color (Bright Violet)", Color) = (0.8, 0.3, 1.0, 1)
        _HighlightColor ("Highlight Color (Sparks)", Color) = (1.0, 0.9, 0.8, 1)

        [Header(Black Hole Shape)]
        _HoleRadius ("Event Horizon Radius", Range(0, 0.5)) = 0.15
        _HoleSoftness ("Horizon Softness", Range(0.001, 0.1)) = 0.02
        _DiskWidth ("Disk Width Falloff", Float) = 3.0

        [Header(Animation)]
        _SwirlSpeed ("Swirl Speed", Float) = 2.0
        _InwardSpeed ("Inward Suction Speed", Float) = 1.5
        
        [Header(Noise Details)]
        _NoiseScale ("Noise Scale", Float) = 5.0
        _SparkSharpness ("Spark Sharpness (Power)", Float) = 8.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Blend SrcAlpha One // Additive blending for glowing effect
        ZWrite Off
        Cull Off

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

            float4 _CoreColor;
            float4 _RimColor;
            float4 _HighlightColor;
            float _HoleRadius;
            float _HoleSoftness;
            float _DiskWidth;
            float _SwirlSpeed;
            float _InwardSpeed;
            float _NoiseScale;
            float _SparkSharpness;

            // --- Simple Pseudo-Random Noise Function ---
            // (Replaces texture lookup for procedural generation)
            float2 hash(float2 p) {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
            }

            float noise(float2 p) {
                const float K1 = 0.366025404; // (sqrt(3)-1)/2;
                const float K2 = 0.211324865; // (3-sqrt(3))/6;
                float2 i = floor(p + (p.x + p.y) * K1);
                float2 a = p - i + (i.x + i.y) * K2;
                float2 o = (a.x > a.y) ? float2(1.0, 0.0) : float2(0.0, 1.0);
                float2 b = a - o + K2;
                float2 c = a - 1.0 + 2.0 * K2;
                float3 h = max(0.5 - float3(dot(a, a), dot(b, b), dot(c, c)), 0.0);
                float3 n = h * h * h * h * float3(dot(a, hash(i + 0.0)), dot(b, hash(i + o)), dot(c, hash(i + 1.0)));
                return dot(n, float3(70.0, 70.0, 70.0));
            }

            // --- Fractal Brownian Motion (FBM) for richer texture ---
            float fbm(float2 p) {
                float f = 0.0;
                float weight = 0.5;
                int octaves = 3; // Number of noise layers
                for (int i = 0; i < octaves; i++) {
                    f += weight * noise(p);
                    p *= 2.0;
                    weight *= 0.5;
                }
                return f;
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
                // 1. Normalize UVs to center (-1 to 1 range)
                float2 centeredUV = i.uv * 2.0 - 1.0;

                // 2. Convert to Polar Coordinates
                float radius = length(centeredUV);
                float angle = atan2(centeredUV.y, centeredUV.x);

                // --- The Event Horizon (Black Hole Center) ---
                // Create a dark spot in the center. Smoothstep creates a soft edge.
                float holeMask = smoothstep(_HoleRadius, _HoleRadius + _HoleSoftness, radius);

                // --- Coordinate Distortion for Swirling ---
                // The closer to the center, the faster it swirls.
                // We add an offset to radius to prevent division by zero at the exact center.
                float swirlOffset = _Time.y * _SwirlSpeed / (radius + 0.1);
                float inwardOffset = _Time.y * _InwardSpeed;

                // Create twisted UVs for the noise lookup.
                // X deals with inward flow, Y deals with rotation.
                float2 twistedUV = float2(radius * _DiskWidth + inwardOffset, angle * 3.0 + swirlOffset);

                // --- Generate Noise Texture ---
                // Use FBM noise and scale it.
                float noiseVal = fbm(twistedUV * _NoiseScale);
                
                // Sharpen the noise to create discrete "sparks" instead of cloudy fog.
                // We clamp to ensure negative noise values don't create artifacts, then raise to power.
                float sparks = pow(max(0.0, noiseVal), _SparkSharpness);

                // --- Color Gradient ---
                // Mix between deep core color and bright rim color based on the noise.
                float3 finalColor = lerp(_CoreColor.rgb, _RimColor.rgb, saturate(noiseVal * 2.0));
                
                // Add super bright highlights based on the sharp sparks.
                finalColor += _HighlightColor.rgb * sparks;

                // --- Intensity Falloff ---
                // Make it brighter near the horizon and fade out outwards.
                float glowIntensity = 1.0 / (radius * radius * 20.0 + 0.1);
                finalColor *= glowIntensity;

                // Apply the central hole mask (multiply by black at center).
                finalColor *= holeMask;

                // Final alpha is determined by the brightness.
                float alpha = saturate(max(finalColor.r, max(finalColor.g, finalColor.b)));

                return fixed4(finalColor, alpha);
            }
            ENDCG
        }
    }
}