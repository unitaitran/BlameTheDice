Shader "Saban/Gallery"
{
    Properties
    {
        [NoScaleOffset] _Brush ("Surface grain", 2D) = "white" {}
        [NoScaleOffset] _Wash ("Paths, glades and shade", 2D) = "black" {}
        _Ground ("Terrain", Float) = 0
        _Weather ("Rain and motion", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Memorial garden"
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
                float _Weather;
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

            // Red aggregate garden walks, pale ceremonial paving and green moat water.
            // A wet state changes surface light only, never the ground under a pawn.
            half4 Frag(FragIn i) : SV_Target
            {
                float2 p=i.world.xz;
                half3 n=normalize(i.n);
                half wet=step(.5,_Weather);
                half3 c=i.color.rgb;
                half4 broad=Brush(p*.0033);
                half4 pigment=Brush(p*.016+broad.xy*.012);
                half4 grit=Brush((p+.085*pigment.rg)*float2(.106,.137));
                half grain=(grit.r-.5)*.17+(grit.b-.5)*.12+(pigment.b-.5)*.15;
                half4 mask=SAMPLE_TEXTURE2D(_Wash,sampler_Wash,(p+64)/128);
                mask*=1-smoothstep(59.0,63.5,max(abs(p.x),abs(p.y)));
                half ao=0;
                half shadow=0;
                half gleam=0;
                bool water=_Ground<.5&&i.color.a<.11;
                bool deck=_Ground<.5&&!water&&i.color.a<.78;
                if(water)
                {
                    float time=_Weather>1.5?_Time.y:0;
                    half4 r=Brush(float2(p.x-p.y*.65,p.y)*float2(.016,.073)+pigment.xy*.029+float2(.012,-.011)*time);
                    half ripples=.52*r.r+.21*r.g+.27*pigment.g;
                    c=lerp(half3(.042,.234,.209),half3(.35,.59,.49),.56*ripples+.44*broad.r);
                    c+=smoothstep(.71,.94,ripples)*half3(.38,.36,.24);
                    c=lerp(c,half3(.125,.303,.36),wet*.42);
                }
                else if(deck)
                {
                    // Threshold in the same metres as the sampled paths, not a straight chord.
                    float track=mask.r;
                    clip(track-.39);
                    float2 uv=p*float2(1.24,2.05);
                    uv.x+=frac(floor(uv.y)*.5);
                    float2 seams=abs(frac(uv)-.5);
                    float joint=smoothstep(.43,.49,max(seams.x,seams.y));
                    float edge=1-smoothstep(.39,.47,track);
                    float3 brick=lerp(float3(.716,.475,.362),float3(.914,.737,.59),.7*pigment.g+.3*broad.y);
                    brick=lerp(brick,float3(.665,.552,.431),smoothstep(.2,.67,wet)*.45);
                    c=brick*(1-.114*joint+.42*grain);
                    c=lerp(c,half3(.42,.254,.152),edge*.86);
                    c+=.087*(1-smoothstep(.012,.032,abs(track-.492)));
                    c=lerp(c,half3(.36,.515,.592),wet*smoothstep(.47,.85,pigment.r+grain)*.50);
                    gleam=wet*smoothstep(.60,.89,pigment.r+grit.r*.176)*.073;
                    shadow=mask.a*.57;
                }
                else if(_Ground>.5)
                {
                    half tone=saturate(.54*broad.r+.46*pigment.g+grain);
                    c=lerp(half3(.115,.306,.217),half3(.524,.682,.282),tone);
                    half court=smoothstep(.18,.71,mask.g+grain*.48);
                    float2 block=abs(frac(p*float2(1.2,1.5))-.5);
                    half3 clay=lerp(half3(.40,.324,.29),half3(.79,.682,.546),tone);
                    c=lerp(c,clay*(1-.19*smoothstep(.435,.49,max(block.x,block.y))),court);
                    c=lerp(c,half3(.391,.383,.302),smoothstep(.09,.51,1-n.y));
                    c*=1+grain*.42;
                    // Pale ornamental paving ends inside the colored boardwalk.
                    // Distinguish it by the concentric borders, not floating labels.
                    float radius=length(p);
                    float central=1-smoothstep(10.62,10.86,radius);
                    float approach=(1-smoothstep(2.48,2.65,abs(p.x)))
                        *smoothstep(-49,-46,p.y)*(1-smoothstep(-10,-9,p.y));
                    float2 stone=abs(frac(p*float2(.74,.89))-.5);
                    half joint=smoothstep(.455,.495,max(stone.x,stone.y));
                    half ring=1-smoothstep(.085,.147,min(abs(radius-9.48),abs(radius-10.25)));
                    half sides=1-smoothstep(.07,.13,abs(abs(p.x)-2.18));
                    half3 marble=half3(.774,.731,.655)*(1-.145*joint+grain*.41);
                    marble*=1-.29*max(central*ring,approach*sides);
                    c=lerp(c,marble,max(central,approach));
                    c=lerp(c,half3(.18,.34,.356),wet*smoothstep(.67,.86,pigment.b+grain)*.71);
                    shadow=mask.a;
                    ao=mask.b;
                }
                else
                {
                    c*=1.+(Brush((p+i.world.y*float2(.9,.47))*float2(.072,.191)).g-.5)*.074;
                    gleam=smoothstep(.78,.97,c.r)*(1-smoothstep(.46,.7,c.b))*.33;
                }
                float4 sc=TransformWorldToShadowCoord(i.world,false);
                Light sun=GetMainLight(sc,i.world,half4(1,1,1,1),true,false);
                half exposed=min(sun.shadowAttenuation,1-.86*shadow);
                half lit=saturate(.32+.85*dot(n,sun.direction))*(.11+.89*exposed);
                c*=lerp(half3(.548,.571,.676),half3(1.175,1.045,.870),lit);
                c*=lerp(half3(1,1,1),half3(.76,.875,1.006),wet);
                c*=1-.57*ao;
                c+=gleam*lerp(half3(1,.708,.31),half3(.69,.89,.97),deck?1:0);
                half distanceFog=smoothstep(33,110,distance(_WorldSpaceCameraPos.xyz,i.world))*(.19+.11*wet);
                float edgeFog=smoothstep(56,92,max(abs(p.x),abs(p.y)));
                c=lerp(c,lerp(half3(.615,.660,.603),half3(.362,.464,.53),wet),saturate(distanceFog+edgeFog*.72));
                if(_Weather>1.5)
                {
                    float2 streak=float2(i.p.x+.21*i.p.y,i.p.y+_Time.y*437);
                    float row=floor(streak.x/33);
                    float2 drop=frac(streak/float2(33,173)+float2(.1,row*.733));
                    half thin=1-smoothstep(.014,.044,abs(drop.x-.5));
                    half head=1-smoothstep(.013,.061,abs(drop.y-.5));
                    c+=half3(.119,.138,.134)*thin*head;
                }
                return half4(SRGBToLinear(saturate(c)),1);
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
