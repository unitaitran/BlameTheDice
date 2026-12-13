Shader "Saban/Vinyl"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Input { float3 pos : POSITION; float3 normal : NORMAL; half4 paint : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; half3 n : TEXCOORD0; half4 paint : COLOR; };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                o.n = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normal));
                o.paint = v.paint;
                return o;
            }

            // Paint is authored in sRGB. A camera-relative studio light keeps the
            // expressions legible when the map and the portrait use different cameras.
            half4 Frag(Varyings i) : SV_Target
            {
                half3 c = i.paint.rgb;
                half gloss = i.paint.a;
                if (gloss > 0)
                {
                    half3 n = normalize(i.n);
                    half diffuse = dot(n, half3(-.48,.68,.55));
                    half wrap = smoothstep(-.79,.94,diffuse);
                    c *= lerp(half3(.67,.63,.73),half3(1.10,1.075,1.035),wrap);
                    half edge = pow(saturate(1-n.z),3);
                    half rim = edge * saturate(.32 + n.y + .42*n.x);
                    c += rim * half3(.32,.29,.22);
                    c += half3(.065,.035,.025) * saturate(-n.y);
                    half h = saturate(dot(n,normalize(half3(-.38,.51,.8))));
                    c += gloss * (.24*pow(h,20) + .37*smoothstep(.983,.998,h));
                    c *= 1 - .18*edge;
                }
                return half4(SRGBToLinear(saturate(c)),1);
            }
            ENDHLSL
        }
    }
}
