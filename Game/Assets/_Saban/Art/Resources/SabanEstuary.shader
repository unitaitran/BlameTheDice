Shader "Saban/Estuary"
{
    Properties
    {
        [NoScaleOffset] _Brush ("Surface grain", 2D) = "white" {}
        [NoScaleOffset] _Wash ("Paths, glades and shade", 2D) = "black" {}
        _Ground ("Terrain", Float) = 0
        _Tide ("Water line", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Tidal daylight"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Wash); SAMPLER(sampler_Wash);
            TEXTURE2D(_Brush); SAMPLER(sampler_Brush);
            CBUFFER_START(UnityPerMaterial)
                float _Ground;
                float _Tide;
            CBUFFER_END

            struct Attr { float3 p : POSITION; float3 n : NORMAL; half4 color : COLOR; };
            struct FragIn { float4 p : SV_POSITION; float3 world : TEXCOORD0; half3 n : TEXCOORD1; half4 color : COLOR; };
            FragIn Vert(Attr v)
            {
                FragIn o;
                o.world = TransformObjectToWorld(v.p);
                o.p = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.n);
                o.color = v.color;
                return o;
            }

            half4 Brush(float2 uv) { return SAMPLE_TEXTURE2D(_Brush, sampler_Brush, uv); }

            // Independent pigments for the reed banks, the dry dyke and moving tide.
            half4 Frag(FragIn i) : SV_Target
            {
                float2 p = i.world.xz;
                half4 big = Brush(p*.0028);
                half4 mid = Brush(p*.019 + big.xy*.009);
                half4 grit = Brush((p + mid.rg*.07)*float2(.105,.126));
                half grain = .22*(grit.r-.5) + .19*(grit.g-.5) + .12*(mid.b-.5) + .12*(grit.a-.5);
                half3 color = i.color.rgb;
                half3 n = normalize(i.n);
                half shade = 0;
                bool water = _Ground<.5 && i.color.a<.5;
                if (water)
                {
                    float t=_Time.y;
                    // Red is a bank-distance gradient from the curved river mesh.
                    // Keep the water readable as one current through the bends.
                    float2 flow = p*float2(.024,.096)+float2(.001,-.018)*t + mid.gr*.042;
                    half4 wake = Brush(flow);
                    half4 crest = Brush(flow*float2(.58,1.42)+float2(.04,.024)*t);
                    half ripple = wake.r*.48 + crest.b*.22 + mid.g*.30;
                    half shine = smoothstep(.72,.92,ripple + .16*(wake.g-.5));
                    half edge = smoothstep(.54,.97,i.color.r+.115*(mid.g-.5));
                    color = lerp(half3(.084,.252,.268),half3(.317,.563,.493),.45*big.r+.55*ripple);
                    color += half3(.138,.128,.068)*edge + half3(.37,.325,.234)*shine;
                    color += half3(.042,.081,.083)*(ripple-.31);
                }
                else if (_Ground>.5)
                {
                    half4 mask = SAMPLE_TEXTURE2D(_Wash, sampler_Wash, (p+64)/128);
                    mask *= 1-smoothstep(56,63,max(abs(p.x),abs(p.y)));
                    shade = mask.a;
                    half warmth = saturate(.57*big.g + .43*mid.g + grain);
                    half3 grass = lerp(half3(.166,.328,.233),half3(.62,.67,.326),warmth);
                    half wet = 1-smoothstep(_Tide+.015,_Tide+.47,i.world.y+grain*.77);
                    half flats = smoothstep(3,19,p.x)*smoothstep(4,19,-p.y)*(1-smoothstep(25,44,p.x+mid.g*6));
                    half3 silt = lerp(half3(.304,.343,.276),half3(.77,.679,.447),warmth);
                    color = lerp(grass,silt,saturate(flats*.51 + wet + (1-n.y)*3.6));
                    color = lerp(color,half3(.29,.398,.34),wet*.64);
                    half raised = smoothstep(1.3,2.57,i.world.y);
                    color = lerp(color,color*half3(1.23,1.09,.91),raised*big.b);
                    half track = mask.r + .15*(mid.r-.5) + grain*.39;
                    half3 dust = lerp(half3(.586,.426,.267),half3(.931,.781,.523),warmth);
                    color = lerp(color,dust*.71,smoothstep(.11,.33,track));
                    color = lerp(color,dust,smoothstep(.30,.46,track));
                    color *= 1 + grain*.32 - .058*(1-smoothstep(.018,.088,abs(track-.66)));
                    color *= lerp(half3(1,1,1),half3(.346,.408,.384),mask.b);
                }
                else
                {
                    color *= 1 + (Brush((p+i.world.y*float2(.8,.42))*float2(.081,.193)).g-.5)*.107;
                }
                float4 sc = TransformWorldToShadowCoord(i.world,false);
                Light sun = GetMainLight(sc,i.world,half4(1,1,1,1),true,false);
                half visible = min(sun.shadowAttenuation,1-.83*shade);
                half light = saturate(.28+.86*dot(n,sun.direction))*(.12+.88*visible);
                color *= lerp(half3(.497,.601,.712),half3(1.134,1.062,.962),light);
                half dist = distance(_WorldSpaceCameraPos.xyz,i.world);
                half mist = smoothstep(39,136,dist)*.20 + smoothstep(50,124,max(abs(p.x),abs(p.y)))*.78;
                color = lerp(color,half3(.439,.579,.609),mist);
                return half4(SRGBToLinear(saturate(color)),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ValleyShadow"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Depth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Cast(float3 p : POSITION, float3 n : NORMAL) : SV_POSITION
            {
                float3 wp = ApplyShadowBias(TransformObjectToWorld(p),TransformObjectToWorldNormal(n),_LightDirection);
                return ApplyShadowClamping(TransformWorldToHClip(wp));
            }
            half4 Depth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
