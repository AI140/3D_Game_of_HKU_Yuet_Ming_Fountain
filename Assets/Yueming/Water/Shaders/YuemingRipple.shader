Shader "Yueming/Impact Ripple"
{
    Properties
    {
        _Tint ("Ripple Tint", Color) = (0.70, 0.94, 1.0, 1)
        _Intensity ("Intensity", Range(0, 3)) = 1.15
        _RippleSpeed ("Ripple Speed", Range(0, 2)) = 0.32
        _RingWidth ("Ring Width", Range(0.005, 0.12)) = 0.025
        _RippleCount ("Ripple Count", Range(1, 8)) = 5
        _CoreGlow ("Impact Glow", Range(0, 3)) = 0.75
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+10"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Tags { "LightMode" = "Always" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            fixed4 _Tint;
            half _Intensity;
            half _RippleSpeed;
            half _RingWidth;
            half _RippleCount;
            half _CoreGlow;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float radius = length(i.uv);
                half rings = 0;
                half core = 0;

                for (int n = 0; n < 8; n++)
                {
                    if (n >= _RippleCount)
                        break;

                    float seed = frac(t * _RippleSpeed + n * (1.0 / _RippleCount));
                    float ringRadius = seed * 0.98;
                    float width = _RingWidth + seed * 0.018;
                    float ring = exp(-pow((radius - ringRadius) / width, 2.0));
                    float fade = pow(1.0 - seed, 1.35);
                    rings += ring * fade;
                }

                core = exp(-radius * radius * 9.0);
                float subtleWave = 0.5 + 0.5 * sin(radius * 42.0 - t * 5.0);
                float alpha = saturate((rings * 0.72 + core * 0.28) * _Intensity);
                float edgeFade = 1.0 - smoothstep(0.90, 1.02, radius);
                alpha *= edgeFade;

                float3 color = _Tint.rgb * (rings * _Intensity + core * _CoreGlow);
                color += _Tint.rgb * subtleWave * core * 0.18;
                fixed4 result = fixed4(color, alpha);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }

    Fallback "Transparent/Diffuse"
}
