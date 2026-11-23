Shader "Yueming/Waterfall"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.36, 0.76, 0.94, 1)
        _DeepColor ("Deep Color", Color) = (0.025, 0.18, 0.31, 1)
        _FoamColor ("Foam Color", Color) = (0.90, 0.98, 1.0, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.82
        _FlowSpeed ("Flow Speed", Range(0, 10)) = 3.4
        _StreakContrast ("Streak Contrast", Range(1, 12)) = 5.0
        _NoiseScale ("Noise Scale", Range(1, 20)) = 8.0
        _EdgeSoftness ("Edge Softness", Range(0.005, 0.5)) = 0.10
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.62
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+4"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _ShallowColor;
            fixed4 _DeepColor;
            fixed4 _FoamColor;
            half _Opacity;
            half _FlowSpeed;
            half _StreakContrast;
            half _NoiseScale;
            half _EdgeSoftness;
            half _FoamAmount;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float lateralWarp = sin(i.uv.y * 7.0 - t * 0.55) * 1.7;
                float streakWave = sin(i.uv.x * 52.0 + lateralWarp + sin(i.uv.y * 15.0 - t * 1.35) * 2.2);
                float streaks = pow(saturate(0.5 + 0.5 * streakWave), _StreakContrast);

                float fineWave = sin(i.uv.x * 91.0 - t * 2.45 + sin(i.uv.y * 23.0 - t) * 1.8);
                float fine = saturate(0.5 + 0.5 * fineWave);
                float cloud = saturate(
                    sin(i.uv.x * _NoiseScale * 2.1 + i.uv.y * 7.0 - t * 0.9)
                    + sin(i.uv.x * _NoiseScale * 3.7 - i.uv.y * 11.0 + t * 1.2)
                    + 0.45);

                float edge = smoothstep(_EdgeSoftness, 0.0, abs(i.uv.x - 0.5));
                float topFade = smoothstep(0.015, 0.12, i.uv.y);
                float bottomFade = 1.0 - smoothstep(0.78, 1.0, i.uv.y);

                float bodyMix = saturate(0.28 + streaks * 0.48 + fine * 0.14 + cloud * 0.10);
                float3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, bodyMix);
                float foam = saturate(streaks * _FoamAmount + fine * 0.13);
                color = lerp(color, _FoamColor.rgb, foam * 0.48);

                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float facing = saturate(abs(viewDir.z));
                color += _FoamColor.rgb * pow(facing, 6.0) * 0.12;

                float alpha = _Opacity * edge * topFade * bottomFade;
                alpha *= saturate(0.42 + streaks * 0.58 + fine * 0.10);
                fixed4 result = fixed4(color, alpha);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }

    Fallback "Transparent/Diffuse"
}
