Shader "Kommunisty/Selective Monochrome"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _PrimaryAccentColor ("Primary Accent", Color) = (1, 0, 0, 1)
        _PrimaryAccentTolerance ("Primary Accent Tolerance", Range(0, 1)) = 0.15
        _BossAccentColor ("Boss Accent", Color) = (1, 0, 1, 1)
        _BossAccentTolerance ("Boss Accent Tolerance", Range(0, 1)) = 0.15
        _BossAccentEnabled ("Boss Accent Enabled", Float) = 0
        _MonochromeEnabled ("Monochrome Enabled", Float) = 1
        _FilmGrainEnabled ("Film Grain Enabled", Float) = 0
        _FilmGrainStrength ("Film Grain Strength", Range(0, 0.12)) = 0.035
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _PrimaryAccentColor;
            float _PrimaryAccentTolerance;
            fixed4 _BossAccentColor;
            float _BossAccentTolerance;
            float _BossAccentEnabled;
            float _MonochromeEnabled;
            float _FilmGrainEnabled;
            float _FilmGrainStrength;

            float3 RgbToHsv(float3 color)
            {
                float4 k = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(color.bg, k.wz), float4(color.gb, k.xy), step(color.b, color.g));
                float4 q = lerp(float4(p.xyw, color.r), float4(color.r, p.yzx), step(p.x, color.r));
                float delta = q.x - min(q.w, q.y);
                float epsilon = 1e-6;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * delta + epsilon)), delta / (q.x + epsilon), q.x);
            }

            float AccentMask(float3 source, float3 accent, float tolerance)
            {
                float3 sourceHsv = RgbToHsv(source);
                float3 accentHsv = RgbToHsv(accent);

                // Hue preserves shades of the chosen colour; RGB distance keeps the exact accent crisp.
                float hueDistance = abs(sourceHsv.x - accentHsv.x);
                hueDistance = min(hueDistance, 1.0 - hueDistance);
                float hueRange = max(0.025, tolerance * 0.25);
                float hueMask = 1.0 - smoothstep(hueRange, hueRange * 1.5, hueDistance);
                float saturationMask = smoothstep(0.12, 0.3, sourceHsv.y);
                float colourDistance = distance(source, accent);
                float distanceMask = 1.0 - smoothstep(tolerance, max(tolerance * 1.4, tolerance + 0.025), colourDistance);

                return saturate(max(hueMask * saturationMask, distanceMask));
            }

            float Grain(float2 uv)
            {
                float2 pixelUv = uv * _ScreenParams.xy + _Time.yy * 73.0;
                return frac(sin(dot(pixelUv, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
            }

            fixed4 frag(v2f_img input) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, input.uv);
                float luminance = dot(source.rgb, float3(0.2126, 0.7152, 0.0722));
                float3 monochrome = luminance.xxx;

                float accentMask = AccentMask(source.rgb, _PrimaryAccentColor.rgb, _PrimaryAccentTolerance);
                if (_BossAccentEnabled > 0.5)
                {
                    accentMask = max(accentMask, AccentMask(source.rgb, _BossAccentColor.rgb, _BossAccentTolerance));
                }

                float3 result = lerp(source.rgb, lerp(monochrome, source.rgb, accentMask), saturate(_MonochromeEnabled));
                if (_FilmGrainEnabled > 0.5)
                {
                    result = saturate(result + Grain(input.uv) * _FilmGrainStrength);
                }

                return fixed4(result, source.a);
            }
            ENDCG
        }
    }
}
