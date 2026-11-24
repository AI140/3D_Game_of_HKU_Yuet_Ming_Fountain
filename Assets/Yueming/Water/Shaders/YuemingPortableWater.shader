Shader "Yueming/Portable Water"
{
    Properties
    {
        [Enum(Pool Surface, 0, Waterfall, 1, Expanding Ripples, 2)]
        _Mode ("Effect Mode", Float) = 0

        _DeepColor ("Deep Color", Color) = (0.015, 0.12, 0.20, 1)
        _ShallowColor ("Shallow Color", Color) = (0.13, 0.54, 0.70, 1)
        _FoamColor ("Foam Color", Color) = (0.86, 0.97, 1.0, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.72

        _WaveScale ("Wave Scale", Range(0.05, 4)) = 0.82
        _WaveSpeed ("Wave Speed", Range(0, 4)) = 0.72
        _WaveStrength ("Wave Strength", Range(0, 1)) = 0.24
        _WaveWeight ("Wave Normal Weight", Range(0, 1)) = 0.72
        _Specular ("Specular", Range(0, 4)) = 1.05
        _EdgeFoam ("Edge Foam", Range(0, 1)) = 0.20

        _FlowSpeed ("Flow Speed", Range(0, 8)) = 3.6
        _FlowScale ("Flow Scale", Range(1, 24)) = 8.0
        _FlowContrast ("Flow Contrast", Range(1, 10)) = 4.2
        _WaterfallOpacity ("Waterfall Opacity", Range(0, 1)) = 0.82
        _TopFoam ("Top Lip Foam", Range(0, 2)) = 0.95
        _ImpactFoam ("Impact Foam", Range(0, 2)) = 0.90

        _ImpactCenter ("Impact Center (World XZ)", Vector) = (0, 0, -0.355, 0)
        _ImpactRadius ("Impact Radius", Float) = 2.70
        _RippleSpacing ("Ripple Spacing", Range(1, 20)) = 8.0
        _RippleSpeed ("Ripple Speed", Range(0, 4)) = 0.62
        _RippleStrength ("Ripple Strength", Range(0, 2)) = 0.72
        _RippleFade ("Ripple Distance Fade", Range(0.1, 20)) = 7.0
        _RippleColor ("Ripple Color", Color) = (0.68, 0.94, 1.0, 1)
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
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _FoamColor;
            float _Opacity;

            float _WaveScale;
            float _WaveSpeed;
            float _WaveStrength;
            float _WaveWeight;
            float _Specular;
            float _EdgeFoam;

            float _FlowSpeed;
            float _FlowScale;
            float _FlowContrast;
            float _WaterfallOpacity;
            float _TopFoam;
            float _ImpactFoam;

            float4 _ImpactCenter;
            float _ImpactRadius;
            float _RippleSpacing;
            float _RippleSpeed;
            float _RippleStrength;
            float _RippleFade;
            fixed4 _RippleColor;
            float _Mode;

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
                float3 displaced = v.vertex.xyz;
                if (_Mode < 0.5)
                {
                    // Gentle pool surface undulation (object-space XZ waves).
                    float t = _Time.y * _WaveSpeed;
                    float2 xz = v.vertex.xz;
                    float w1 = sin(xz.x * _WaveScale * 3.15 + t * 2.15);
                    float w2 = sin(xz.y * _WaveScale * 2.45 - t * 1.72);
                    float w3 = sin((xz.x + xz.y) * _WaveScale * 1.55 + t * 1.28);
                    float height =
                        (w1 * 0.45 + w2 * 0.35 + w3 * 0.20) *
                        _WaveStrength * 0.14;
                    displaced.y += height;
                }
                else if (_Mode > 0.5 && _Mode < 1.5)
                {
                    // Keep motion column-based so displacement doesn't read as horizontal bands.
                    float t = _Time.y * _FlowSpeed;
                    float3 nrm = normalize(v.normal.xyz);
                    float column = sin(v.uv.x * 42.0 + t * 0.35);
                    float flutter = column * sin(v.uv.y * 6.5 - t * 3.4) * 0.018;
                    float sway = sin(v.uv.x * 14.0 + t * 0.9) * (0.15 + v.uv.y * 0.55) * 0.014;
                    displaced += nrm * flutter;
                    displaced.x += sway * nrm.z;
                    displaced.z -= sway * nrm.x;
                }

                o.pos = UnityObjectToClipPos(float4(displaced, 1.0));
                o.worldPos = mul(unity_ObjectToWorld, float4(displaced, 1.0)).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 34.56);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 local = frac(p);
                float2 blend = local * local * (3.0 - 2.0 * local);
                float a = Hash21(cell);
                float b = Hash21(cell + float2(1.0, 0.0));
                float c = Hash21(cell + float2(0.0, 1.0));
                float d = Hash21(cell + float2(1.0, 1.0));
                return lerp(lerp(a, b, blend.x), lerp(c, d, blend.x), blend.y);
            }

            float BrokenWaterNoise(float2 p)
            {
                float value = 0.0;
                float amplitude = 0.56;
                for (int octave = 0; octave < 2; octave++)
                {
                    value += ValueNoise(p) * amplitude;
                    p = p * 2.07 + float2(17.3, 9.1);
                    amplitude *= 0.48;
                }
                return value;
            }

            fixed4 PoolSurface(v2f i)
            {
                float t = _Time.y * _WaveSpeed;
                float2 worldXZ = i.worldPos.xz;
                float2 noiseCoord =
                    worldXZ * _WaveScale * 0.72 +
                    float2(t * 0.075, -t * 0.052);
                float warp = BrokenWaterNoise(noiseCoord * 0.61 + 4.7);
                float height = BrokenWaterNoise(
                    noiseCoord +
                    float2(warp * 0.55, -warp * 0.38));
                float2 offset = float2(0.035, 0.0);
                float heightX = BrokenWaterNoise(
                    noiseCoord + offset +
                    float2(warp * 0.55, -warp * 0.38));
                float heightZ = BrokenWaterNoise(
                    noiseCoord + offset.yx +
                    float2(warp * 0.55, -warp * 0.38));
                float2 slope = float2(
                    heightX - height,
                    heightZ - height) * 0.38;

                float2 impactDelta = worldXZ - _ImpactCenter.xz;
                float impactDistance = max(0.0, length(impactDelta) - _ImpactRadius);
                float outwardWave = sin(impactDistance * _RippleSpacing - _Time.y * _RippleSpeed * 6.2831853);
                outwardWave *= saturate(1.0 - impactDistance / max(0.01, _RippleFade));
                float2 impactDirection = impactDelta / max(0.001, length(impactDelta));
                slope += impactDirection * outwardWave * _RippleStrength;

                float3 meshNormal = normalize(i.worldNormal);
                float3 waveNormal = normalize(float3(-slope.x * _WaveStrength, 1.0, -slope.y * _WaveStrength));
                float3 normalDir = normalize(lerp(meshNormal, waveNormal, _WaveWeight));
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);

                float fresnel = pow(1.0 - saturate(dot(normalDir, viewDir)), 4.0);
                float3 ambient = saturate(ShadeSH9(float4(normalDir, 1.0)));

                float rippleLight = saturate(outwardWave * 0.16 + 0.50);
                float3 color = lerp(
                    _DeepColor.rgb,
                    _ShallowColor.rgb,
                    saturate(
                        0.36 +
                        height * 0.17 +
                        rippleLight * 0.16 +
                        fresnel * 0.28));
                color += ambient * 0.06;
                color += _LightColor0.rgb * _Specular * 0.018;

                // Ellipse meshes use centered UVs in about [-1,1]; clamp so
                // malformed rim-only UVs cannot turn the whole pool into foam.
                float radialUV = min(length(i.uv), 1.25);
                float edgeFoam = smoothstep(0.88, 1.01, radialUV) * _EdgeFoam;
                float impactFoam = exp(-impactDistance * 2.7) * (_ImpactFoam - 1.0);
                impactFoam = saturate(impactFoam);
                float rippleMask =
                    pow(saturate(0.5 + 0.5 * outwardWave), 10.0) *
                    saturate(1.0 - impactDistance / max(0.01, _RippleFade)) *
                    _RippleStrength;
                rippleMask *= smoothstep(0.12, 0.72, height);
                color = lerp(color, _RippleColor.rgb, rippleMask * 0.38);
                float foam = saturate(
                    edgeFoam +
                    impactFoam * 0.22 +
                    rippleMask * 0.08);
                color = lerp(color, _FoamColor.rgb, foam);

                float alpha = saturate(
                    _Opacity +
                    fresnel * 0.05 +
                    edgeFoam * 0.14 +
                    impactFoam * 0.08 +
                    rippleMask * 0.08);
                fixed4 result = fixed4(color, alpha);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }

            fixed4 Waterfall(v2f i)
            {
                // uv.x = along overflow arc (column), uv.y = top lip -> bottom.
                // Streams are born at the upper-pool rim, then fall as vertical ribbons.
                float time = _Time.y * _FlowSpeed;
                float contrast = max(1.5, _FlowContrast);
                float fromLip = saturate(1.0 - i.uv.y / 0.12); // 1 at rim, 0 after leaving edge

                float columnWarp =
                    (ValueNoise(float2(i.uv.x * _FlowScale * 0.35 + 3.1, 8.4)) - 0.5) * 0.45;
                float columnCoord = i.uv.x * _FlowScale * 1.15 + columnWarp;
                float streamPulse = 0.5 + 0.5 * sin(columnCoord * 6.2831853);
                // Soft columns at the rim (overflow lip), sharpen into separate streams below.
                float lipContrast = lerp(1.35, contrast, 1.0 - fromLip);
                float streamMask = pow(saturate(streamPulse), lipContrast);
                float columnGroup = 0.5 + 0.5 * sin(columnCoord * 2.15 + 0.7);
                float groupKeep = lerp(0.72, 0.22, 1.0 - fromLip);
                streamMask *= lerp(groupKeep, 1.0, pow(saturate(columnGroup), 1.35));
                // Keep every ribbon attached to the 2F rim instead of fading at the top.
                streamMask = max(streamMask, fromLip * pow(saturate(streamPulse), 1.2) * 0.85);

                float fineCoord = columnCoord * 2.4 + 1.3;
                float threadMask =
                    pow(saturate(0.5 + 0.5 * sin(fineCoord * 6.2831853)), contrast * 1.6) * 0.7;
                threadMask *= saturate(streamMask + fromLip * 0.35);

                float fall = i.uv.y * (6.0 + _FlowScale * 0.35) - time * 1.35;
                float beadA = pow(saturate(0.5 + 0.5 * sin(fall + columnCoord * 0.35)), 6.0);
                float beadB = pow(
                    saturate(0.5 + 0.5 * sin(fall * 1.7 + columnCoord * 1.1 + 2.0)),
                    10.0) * 0.55;
                float falling = saturate(beadA + beadB) * (1.0 - fromLip * 0.65);

                float edge =
                    smoothstep(0.0, 0.025, i.uv.x) *
                    smoothstep(0.0, 0.025, 1.0 - i.uv.x);
                float topFoam = fromLip * _TopFoam;
                float bottomFoam = smoothstep(0.82, 0.995, i.uv.y);
                float spray = bottomFoam * saturate(streamMask * 0.85 + threadMask * 0.35);
                float foam = saturate(
                    topFoam +
                    spray * _ImpactFoam +
                    falling * streamMask * 0.18);

                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float facing = saturate(abs(dot(normalize(i.worldNormal), viewDir)));
                float bodyMix = saturate(
                    0.28 +
                    streamMask * 0.38 +
                    threadMask * 0.16 +
                    falling * 0.18 +
                    fromLip * 0.2 +
                    spray * 0.08);

                float3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, bodyMix);
                color = lerp(color, _FoamColor.rgb, saturate(foam * 0.3 + fromLip * 0.12));
                color += _FoamColor.rgb * falling * streamMask * 0.1;
                color += _FoamColor.rgb * pow(facing, 4.5) * 0.03;

                float alpha = _Opacity * _WaterfallOpacity * edge;
                alpha *= saturate(
                    streamMask * 0.82 +
                    threadMask * 0.25 +
                    falling * streamMask * 0.16 +
                    fromLip * 0.55 +
                    spray * 0.2);
                // Do not fade the rim — streams must read as leaving the 2F edge.
                alpha *= lerp(1.0, 0.2, smoothstep(0.93, 1.0, i.uv.y));

                fixed4 result = fixed4(color, saturate(alpha));
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }

            fixed4 ExpandingRipples(v2f i)
            {
                float2 impactDelta = i.worldPos.xz - _ImpactCenter.xz;
                float radialDistance = length(impactDelta) - _ImpactRadius;
                if (radialDistance < 0.0)
                    return fixed4(0, 0, 0, 0);

                float phase = radialDistance * _RippleSpacing - _Time.y * _RippleSpeed * 6.2831853;
                float ringA = pow(saturate(0.5 + 0.5 * sin(phase)), 9.0);
                float ringB = pow(saturate(0.5 + 0.5 * sin(phase * 1.72 + 1.8)), 15.0) * 0.42;
                float forceDistance = saturate(1.0 - radialDistance / _RippleFade);
                float poolEdge = 1.0 - smoothstep(0.83, 1.03, length(i.uv));
                float angleBreakup = 0.78 + 0.22 * sin(i.uv.x * 31.0 + i.uv.y * 17.0 - _Time.y);

                float rings = (ringA + ringB) * forceDistance * poolEdge * angleBreakup;
                float coreFoam = exp(-radialDistance * 4.8) * saturate(_ImpactFoam);
                float alpha = saturate((rings * _RippleStrength + coreFoam * 0.75) * _Opacity);
                float3 color = lerp(_RippleColor.rgb, _FoamColor.rgb, coreFoam * 0.88);

                fixed4 result = fixed4(color * (0.75 + coreFoam * 0.35), alpha);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_Mode < 0.5)
                    return PoolSurface(i);
                if (_Mode < 1.5)
                    return Waterfall(i);
                return ExpandingRipples(i);
            }
            ENDCG
        }
    }

    Fallback "Transparent/Diffuse"
}
