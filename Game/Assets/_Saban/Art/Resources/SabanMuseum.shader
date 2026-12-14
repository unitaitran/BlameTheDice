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
            Name "Lantern cutaway"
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
                // Bare clay rather than painted lawn: the whole course is in
                // section. The lamp wash is baked once, independent of turns.
                half room=1-smoothstep(-1.8,2.2,i.world.y);
                half3 c=i.color.rgb;
                half3 glow=0;
                half occlusion=0;
                half detail=0;
                if(_Ground>.5)
                {
                    float t=mask.r;
                    half route=smoothstep(.355,.435,t);
                    half border=1-smoothstep(.438,.53,t);
                    half thread=1-smoothstep(.008,.033,abs(t-.515));
                    half3 clay=lerp(half3(.30,.173,.128),half3(.217,.123,.121),room);
                    half3 path=lerp(half3(.825,.596,.335),half3(.788,.509,.292),room);
                    half fleck=smoothstep(.65,.89,textureFine.g+.104*wash.r);
                    half lightPool=saturate(.32*wash.g+.78*mask.g);
                    path*=.864+.172*lightPool+.79*grain+.037*fleck;
                    path=lerp(path,half3(.373,.222,.168),border);
                    path=lerp(path,half3(.977,.717,.404),thread*.71);
                    c=lerp(clay+grain*.64,path,route);
                    detail=mask.b;
                    occlusion=mask.a*(1-route*.54);
                    glow=half3(.30,.156,.058)*mask.g*(1-route*.43);
                }
                else if(i.color.a<.75)
                {
                    half strength=i.color.a<.18?_DeskGlow.x:i.color.a<.4?_DeskGlow.y:_DeskGlow.z;
                    clip(strength-.01);
                    return half4(SRGBToLinear(lerp(half3(.377,.275,.137),half3(1,.921,.48),strength)),1);
                }
                else if(i.color.a<.94)
                {
                    // Clay faces use a vertical pigment projection and long,
                    // broken seams. The sawn face is cooler and deliberately
                    // quiet so an overview never turns into a brown maze.
                    float2 uv=float2((p.x+p.y*.74)*.139,i.world.y*.386);
                    half4 grit=Brush(uv+wash.gb*.073);
                    half4 chips=Brush(uv*2.24+grit.rg*.06);
                    half seam=frac(i.world.y*1.15+.29*stain.r+.15*grit.b);
                    half scuff=smoothstep(.937,.998,seam);
                    half facing=saturate(dot(n,half3(.08,.19,-.89)));
                    half3 earth=c*(.736+.197*facing+.176*grit.r+.13*(chips.b-.5)-.115*scuff);
                    // Feathery bands in the exposed cut. Use the existing
                    // pigment taps so no extra texture or pass is needed.
                    float layer=p.y*.51+p.x*.096+.79*sin(p.x*.33+p.y*.21)
                               +.72*wash.r+.23*stain.r+.054*textureFine.b;
                    half band=.5+.5*sin(layer*6.283185);
                    half flecks=smoothstep(.69,.93,textureFine.b+.12*stain.g);
                    half3 crown=c*(.798+.149*wash.g+grain*.78+.116*band)
                               +half3(.039,.021,.012)*(flecks+.46*smoothstep(.89,1,band));
                    half face=1-step(.845,i.color.a);
                    c=lerp(crown,earth,face);
                    glow=half3(.395,.173,.049)*mask.g*face;
                    half outer=smoothstep(48,65,max(abs(p.x),abs(p.y)*1.2));
                    half haze=smoothstep(40,150,distance(_WorldSpaceCameraPos.xyz,i.world));
                    c=lerp(c+glow,half3(.118,.083,.107),saturate(.91*outer+.071*haze));
                    return half4(SRGBToLinear(saturate(c)),1);
                }
                else
                {
                    c*=1+.057*(stain.b-.5)+grain*.21;
                    half hot=smoothstep(.904,.993,c.r)*smoothstep(.58,.81,c.g)*(1-smoothstep(.51,.83,c.b));
                    glow=hot*half3(.55,.315,.118);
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
                half distant=smoothstep(48,65,max(abs(p.x),abs(p.y)*1.2));
                c=lerp(c,half3(.118,.083,.107),saturate(fog+distant*.96));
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
