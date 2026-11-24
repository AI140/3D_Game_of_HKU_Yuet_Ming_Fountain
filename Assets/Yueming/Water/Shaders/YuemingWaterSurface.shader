Shader "Yueming/Water Surface"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.12, 0.48, 0.66, 1)
        _DeepColor ("Deep Color", Color) = (0.015, 0.14, 0.24, 1)
        _FoamColor ("Foam Color", Color) = (0.80, 0.95, 1.0, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.72
        _WaveScale ("Wave Scale", Range(0.05, 3)) = 0.72
        _WaveSpeed ("Wave Speed", Range(0, 5)) = 0.85
        _WaveStrength ("Wave Strength", Range(0, 1)) = 0.28
        _WaveWeight ("Wave Normal Weight", Range(0, 1)) = 0.75
        _Specular ("Specular", Range(0, 3)) = 0.85
        _EdgeFoam ("Edge Foam", Range(0, 1)) = 0.20
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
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
            half _WaveScale;
            half _WaveSpeed;
            half _WaveStrength;
            half _WaveWeight;
            half _Specular;
            half _EdgeFoam;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = i.worldPos.xz * _WaveScale;

                float2 slope;
                slope.x =
                    cos(dot(p, float2(1.70, 0.55)) * 2.10 + t * 1.65)
                    + 0.55 * cos(dot(p, float2(-0.70, 1.45)) * 4.10 - t * 2.15)
                    + 0.22 * cos(dot(p, float2(2.60, -1.10)) * 7.20 + t * 3.05);
                slope.y =
                    cos(dot(p, float2(-0.60, 1.75)) * 2.35 - t * 1.45)
                    + 0.50 * cos(dot(p, float2(1.30, 0.75)) * 4.55 + t * 2.35)
                    + 0.20 * cos(dot(p, float2(-2.20, 1.05)) * 7.80 - t * 3.20);

                float3 meshNormal = normalize(i.worldNormal);
                float3 waveNormal = normalize(float3(-slope.x * _WaveStrength, 1.0, -slope.y * _WaveStrength));
                float3 normalDir = normalize(lerp(meshNormal, waveNormal, _WaveWeight));
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);

                float fresnel = pow(1.0 - saturate(dot(normalDir, viewDir)), 3.5);
                float glint = pow(saturate(dot(reflect(-lightDir, normalDir), viewDir)), 72.0) * _Specular;
                float ambient = saturate(ShadeSH9(float4(normalDir, 1.0)));
                float shimmer = pow(saturate(0.5 + 0.5 * sin(i.worldPos.x * 19.0 + i.worldPos.z * 13.0 + t * 2.8)), 18.0);
                float ripple = 0.5 + 0.5 * sin(slope.x * 1.7 + slope.y * 1.2 + t);

                float3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.34 + ripple * 0.20 + fresnel * 0.56));
                color += ambient * 0.16;
                color += _LightColor0.rgb * (glint + shimmer * 0.12);

                float radial = length(i.uv);
                float edge = smoothstep(0.94, 1.0, radial);
                float edgePulse = 0.55 + 0.45 * sin(i.worldPos.x * 4.0 + i.worldPos.z * 5.0 + t * 3.0);
                color = lerp(color, _FoamColor.rgb, saturate(edge * _EdgeFoam * edgePulse));

                float alpha = saturate(_Opacity + fresnel * 0.16 + shimmer * 0.05 + edge * _EdgeFoam * 0.25);
                fixed4 result = fixed4(color, alpha);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }

    Fallback "Transparent/Diffuse"
}
