Shader "Saban/Museum"
{
    Properties
    {
        [NoScaleOffset] _Brush ("Surface grain", 2D) = "white" {}
        [NoScaleOffset] _Wash ("Paths, glades and shade", 2D) = "black" {}
        _Ground ("Terrain", Float) = 0
        _DeskGlow ("Spotlight groups", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Cutaway garden"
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
                float4 _DeskGlow;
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

            // No displaced deck, overlay plane or alpha-tested walk surface. Note
            // that the decorative desk stars have no bearing on the walk mesh.
            half4 Frag(FragIn i) : SV_Target
            {
                float2 p=i.world.xz;
                half3 n=normalize(i.n);
                half4 mask=SAMPLE_TEXTURE2D(_Wash,sampler_Wash,(p+64)/128);
                mask*=1-smoothstep(59,63.5,max(abs(p.x),abs(p.y)));
                half4 wash=Brush(p*.0052);
                half4 stain=Brush(p*.027+wash.rg*.028);
                half4 textureFine=Brush(p*float2(.091,.14)+stain.gb*.013);
                half grain=dot(textureFine.rgb-.5,half3(.09,.07,.036))+.092*(stain.r-.5);
                half room=1-smoothstep(-1.98,.7,i.world.y);
                half3 c=i.color.rgb;
                half3 glow=0;
                half occlusion=0;
                half detail=0;
                if(_Ground>.5)
                {
                    half herb=.64*wash.g+.36*stain.g;
                    half3 garden=lerp(half3(.094,.255,.168),half3(.596,.673,.279),herb+grain);
                    half court=smoothstep(.08,.63,mask.g+grain);
                    float2 tile=abs(frac(p*.83)-.5);
                    half mortar=smoothstep(.445,.495,max(tile.x,tile.y));
                    half3 brick=lerp(half3(.545,.321,.192),half3(.745,.506,.347),stain.g);
                    garden=lerp(garden,brick*(1-mortar*.116),court);
                    half seam=1-smoothstep(.008,.038,abs(frac((p.x+p.y)*.068)-.5));
                    half3 hall=lerp(half3(.47,.265,.192),half3(.166,.312,.353),smoothstep(-6,6,p.x));
                    float2 block=abs(frac((p+float2(1.21,.54))*.54)-.5);
                    hall*=.917+.147*wash.b-.175*smoothstep(.47,.496,max(block.x,block.y));
                    hall+=half3(.058,.048,.026)*seam;
                    c=lerp(garden,hall,room);
                    c+=grain*.47;
                    half exposed=smoothstep(.13,.63,1-n.y);
                    half strata=frac(i.world.y*.92+.23*wash.g+.053*textureFine.g);
                    c=lerp(c,lerp(half3(.313,.164,.111),half3(.663,.397,.241),strata),exposed);
                    // Continuous sandstone ribbon with paired brass edge insets.
                    float t=mask.r;
                    half route=smoothstep(.362,.431,t);
                    half border=1-smoothstep(.43,.495,t);
                    half thread=1-smoothstep(.009,.031,abs(t-.511));
                    float2 v=p*float2(.75,1.49);
                    v.x+=floor(v.y)*.5;
                    float2 uv=abs(frac(v)-.5);
                    half joint=smoothstep(.438,.488,max(uv.x,uv.y));
                    half3 rail=lerp(half3(.285,.213,.146),half3(.178,.156,.169),room);
                    half3 path=lerp(half3(.859,.711,.472),half3(.786,.601,.424),room);
                    path*=.933+.095*wash.g+.64*grain-.062*joint;
                    path=lerp(path,rail,border);
                    path=lerp(path,half3(1,.84,.552),thread*.79);
                    c=lerp(c,path,route);
                    detail=mask.b;
                    occlusion=mask.a*(1-route*.54);
                    glow=half3(.344,.179,.042)*mask.g*room;
                }
                else if(i.color.a<.75)
                {
                    half strength=i.color.a<.18?_DeskGlow.x:i.color.a<.4?_DeskGlow.y:_DeskGlow.z;
                    clip(strength-.01);
                    return half4(SRGBToLinear(lerp(half3(.377,.275,.137),half3(1,.921,.48),strength)),1);
                }
                else
                {
                    c*=1+.057*(stain.b-.5)+grain*.21;
                    half hot=smoothstep(.904,.993,c.r)*smoothstep(.58,.81,c.g)*(1-smoothstep(.51,.83,c.b));
                    glow=hot*half3(.55,.315,.118);
                    room=1-smoothstep(-6,-1,p.y);
                }
                float4 sc=TransformWorldToShadowCoord(i.world,false);
                Light sun=GetMainLight(sc,i.world,half4(1,1,1,1),true,false);
                half shadow=min(sun.shadowAttenuation,1-.82*occlusion);
                half light=saturate(.344+.846*dot(n,sun.direction))*(.11+.89*shadow);
                c*=lerp(half3(.536,.607,.677),half3(1.15,1.07,.926),light);
                c*=lerp(half3(1,1,1),half3(.968,.889,.947),room);
                c*=1-.586*detail;
                c+=glow;
                half fog=smoothstep(42,135,distance(_WorldSpaceCameraPos.xyz,i.world))*.135;
                half distant=smoothstep(57.5,87,max(abs(p.x),abs(p.y)));
                c=lerp(c,lerp(half3(.576,.688,.586),half3(.25,.302,.307),room),saturate(fog+distant*.86));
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
