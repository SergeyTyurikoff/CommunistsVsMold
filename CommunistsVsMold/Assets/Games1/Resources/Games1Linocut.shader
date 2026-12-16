Shader "Games1/Linocut"
{
    Properties {
        [PerRendererData] _MainTex ("Print", 2D) = "white" {}
        _Rose ("Rose ink", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Rose;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 tint : COLOR; };
            Varyings vert(appdata_full v) {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }
            float4 frag(Varyings i) : SV_Target {
                float4 sampleInk = tex2D(_MainTex,i.uv);
                float3 rgb = sampleInk.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToGammaSpace(rgb);
                #endif
                float l = dot(rgb,float3(.27,.58,.15));
                // Hatch in local print coordinates so the grain travels with the sheet.
                float2 p = floor(float2(i.uv.x,1-i.uv.y)*_MainTex_TexelSize.zw);
                float hatch = frac((p.x+2*p.y)/11)<.09 && l>.19 && l<.63 ? .055 : 0;
                float key = saturate((l-.06)*1.12);
                float v = lerp(key,floor(key*9+.5)/9,.48)-hatch;
                float3 ink = lerp(float3(.047,.051,.067),float3(1,.933,.765),v)+(rgb-l)*.94;
                if(_Rose>.5 && (l<.74 || rgb.b<.47))
                    ink = float3(.095,.035,.075)+float3(1.48,.61,.91)*v;
                ink=saturate(ink);
                #ifndef UNITY_COLORSPACE_GAMMA
                    ink = GammaToLinearSpace(ink);
                #endif
                return float4(ink,sampleInk.a)*i.tint;
            }
            ENDCG
        }
    }
}
