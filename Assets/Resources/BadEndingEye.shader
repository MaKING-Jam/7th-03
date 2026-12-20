Shader "ADMIT ONE/BadEndingEye"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        _PaperTex ("Newspaper", 2D) = "black" {}
        _Pulse ("Eye intensity", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        // Used only while the transition curtain is fully opaque.
        Cull Off ZWrite Off ZTest Always Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _PaperTex;
            float4 _PaperRect; // viewport origin and size
            float4 _PaperUV;   // sprite bounds in its texture
            float _Pulse;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 offset : TEXCOORD1;
            };

            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(vertex);
                float4 screen = ComputeScreenPos(o.vertex);
                float2 paper = (screen.xy / screen.w - _PaperRect.xy) / max(_PaperRect.zw, 0.0001);
                o.uv = lerp(_PaperUV.xy, _PaperUV.zw, paper);
                // newspaper_dark.png: (1600, 809) from the top left, in original pixels.
                o.offset = paper * float2(1920, 1080) - float2(1600, 271);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.offset;
                half3 ink = tex2D(_PaperTex, i.uv).rgb;
                // Keep the printed contour. Exclude the nearby hat, mask and red stains.
                float2 gate = 1.0 - smoothstep(float2(19, 7), float2(24, 11), abs(p));
                float eye = gate.x * gate.y * smoothstep(0.10, 0.56, ink.r - max(ink.g, ink.b));

                p.y -= 0.14 * p.x;
                float2 inner = p / float2(23, 9);
                float2 outer = p / float2(48, 30);
                float halo = 0.23 * exp2(-dot(inner, inner)) + 0.105 * exp2(-dot(outer, outer));
                half3 light = eye * half3(0.70, 0.095, 0.08) * _Pulse
                    + halo * half3(1.0, 0.11, 0.07) * _Pulse * _Pulse;
                #ifndef UNITY_COLORSPACE_GAMMA
                    light = GammaToLinearSpace(saturate(light));
                #endif
                return half4(light, 1.0);
            }
            ENDCG
        }
    }
}
