Shader "Saban/Valley"
{
    Properties
    {
        [NoScaleOffset] _Brush ("Surface grain", 2D) = "white" {}
        [NoScaleOffset] _Wash ("Paths, glades and shade", 2D) = "black" {}
        _Ground ("Terrain", Float) = 0
        _MuongThanh ("Muong Thanh basin", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Woodland"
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
                float _MuongThanh;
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

            // A small linear control texture follows the actual game paths. The finest
            // scuffs / blades are sampled in metres so the route stays sharp when zoomed.
            half3 Earth(float2 p, half outside, out half bakedShade)
            {
                half4 mask = SAMPLE_TEXTURE2D(_Wash, sampler_Wash, (_MuongThanh>.5?(p+float2(34,26))/float2(132,112):(p+12)/float2(80,60)));
                half boardMargin = _MuongThanh>.5 ? max(max(-p.x-25,p.x-83),max(-p.y-24,p.y-73)) : outside;
                mask *= _MuongThanh>.5 ? 1-smoothstep(6.5,9.8,boardMargin) : 1-smoothstep(9,11.95,outside);
                bakedShade = mask.a;
                half4 big = Brush(p * .00147);
                half4 mid = Brush(p * .015 + big.xy * .006);
                half4 grit = Brush((p + mid.rg*.07) * float2(.090,.137));
                half grain = .25 * (grit.x-.5) + .19 * (grit.g-.5) + .16 * (mid.b-.5) + .115*(grit.a-.5);
                half warm = smoothstep(.06,.96,.77*big.r+.23*mid.r+.18*(big.g-.5)+grain*.24);
                half3 grass = lerp(half3(.222,.359,.239), half3(.604,.634,.335), warm);
                half dry = smoothstep(.60,.86,big.b*.64+mid.g*.36+grain*.36);
                grass = lerp(grass,half3(.653,.566,.335),dry*.47);
                half shade = smoothstep(-1.9,4.4,outside+(mid.r-.5)*2.1+(big.r-.5)*3.0);
                grass = lerp(grass,lerp(half3(.085,.185,.174),half3(.32,.453,.247),mid.g),shade*.91);

                // Warm paths, uneven shoulders, two quieter ruts and scattered light grit.
                half track = mask.r + (mid.g-.5)*.13 + grain*.42;
                half edge = smoothstep(.17,.36,track);
                half road = smoothstep(.29,.46,track);
                half wear = 1-smoothstep(.025,.115,abs(track-.671));
                half3 mud = lerp(half3(.445,.310,.190),half3(.744,.566,.345),mid.r);
                half3 dust = lerp(half3(.642,.442,.26),half3(.943,.761,.489),mid.x*.31+big.y*.69);
                half camp = smoothstep(.31,.83,mask.g + grain*.69 + (mid.g-.5)*.38);
                if(_MuongThanh>.5)
                {
                    grass = lerp(grass,half3(dot(grass,half3(.24,.57,.19)),dot(grass,half3(.24,.57,.19)),dot(grass,half3(.24,.57,.19))),.39);
                    grass *= half3(.73,.84,.81);
                    mud = lerp(half3(.238,.209,.178),half3(.513,.429,.342),mid.r);
                    // Damp shoulders, lighter worn footpath and small wet patches.
                    dust = lerp(half3(.453,.370,.296),half3(.718,.606,.470),mid.x*.31+big.y*.52);
                    dust *= 1-.18*smoothstep(.62,.86,mid.b+.14*grit.b);
                }
                half3 c = lerp(grass,mud*1.2,camp*.91);
                c = lerp(c,mud,edge);
                c = lerp(c,dust*(1-.088*wear),road);
                c *= 1+grain*.91+(mid.a-.5)*.086+smoothstep(.68,.94,grit.b)*.067;
                half bend = smoothstep(.0,6.5,outside);
                float river = abs(p.x-28.0 + bend*(.86*sin(p.y*.174)+.31*sin(p.y*.29)));
                if (_MuongThanh > .5)
                {
                    float z=p.y;
                    float center=28.0+saturate(abs(z-18.0)/5.0)*saturate(abs(z+11.0)/3.0)*
                        (1.55*sin((z-1.0)*.163)+.64*sin(z*.31));
                    float halfWidth=1.32+.51*(1-smoothstep(0,1,abs(z-18.0)/3.4))+.13*sin(z*.3);
                    river=abs(p.x-center)*1.26/halfWidth;
                }
                half bank = river + (mid.x-.5)*.245 + grain*.34;
                c = lerp(c,lerp(half3(.452,.367,.225),half3(.790,.697,.471),mid.g)*(.93+grain),
                    1-smoothstep(1.36,1.92,bank));
                float2 uvW=p*float2(.128,.021)+mid.rg*.002;
                if(_MuongThanh>.5) uvW.y+=_Time.y*.019;
                half4 water = Brush(uvW);
                half3 stream = lerp(half3(.075,.32,.37),half3(.177,.675,.629),
                    saturate(.35*water.x+.36*mid.g+.32*river));
                stream += half3(.103,.155,.11)*smoothstep(.68,.86,water.g);
                stream = lerp(stream,half3(.574,.82,.694),smoothstep(.84,1.32,bank)*.82);
                stream += half3(.19,.16,.12)*(1-smoothstep(.01,.061,abs(bank-1.18)));
                if (_MuongThanh > .5)
                {
                    stream=lerp(stream,stream*half3(.73,.81,.80)+half3(.089,.050,.031),.83);
                    half glint = smoothstep(.60,.81,Brush(uvW*float2(1.13,2.1)).b) *
                        (1-smoothstep(.70,1.15,river));
                    stream += glint*half3(.080,.113,.111);
                }
                c = lerp(c,stream,1-smoothstep(1.20,1.32,bank));
                return c * lerp(half3(1,1,1),half3(.315,.391,.374),mask.b);
            }

            half4 Frag(FragIn i) : SV_Target
            {
                float2 p = i.world.xz;
                half outside = _MuongThanh>.5?max(abs(p.x-28)-54,abs(p.y-28)-45):max(abs(p.x-28)-28,abs(p.y-18)-18);
                half3 n = normalize(i.n);
                half3 color = i.color.rgb;
                half bakedShade = 0;
                UNITY_BRANCH if (_Ground > .5)
                {
                    color = Earth(p,outside,bakedShade);
                    if(_MuongThanh>.5)
                    {
                        half leafy=Brush(p*.009).g;
                        half slope=smoothstep(.09,.44,1-n.y);
                        half hill=smoothstep(.25,4.8,i.world.y);
                        half3 hillside=lerp(half3(.52,.70,.63),half3(.96,.98,.73),leafy);
                        color *= lerp(half3(1,1,1),hillside,half(.45)*hill+half(.14)*slope);
                    }
                }
                else
                {
                    // Faceted surfaces have different grain as they turn away from camera.
                    half4 g = Brush((p + i.world.y * float2(.81,.47))*float2(.098,.34));
                    color *= .90 + g.x*.12 + g.a*.08;
                }

                float4 sc = TransformWorldToShadowCoord(i.world,false);
                Light sun = GetMainLight(sc,i.world,half4(1,1,1,1),true,false);
                half lambert = saturate(.26+.86*dot(n,sun.direction));
                half visible = min(sun.shadowAttenuation,1-.84*bakedShade);
                half light = lambert * (.12+.88*visible);
                color *= lerp(half3(.48,.587,.679),half3(1.142,1.052,.932),light);
                half mist = smoothstep(4,29,outside);
                if(_MuongThanh>.5)
                {
                    half d=smoothstep(26,90,distance(_WorldSpaceCameraPos.xyz,i.world));
                    half blue=smoothstep(4,26,i.world.y);
                    half3 haze=lerp(half3(.325,.386,.388),half3(.302,.36,.404),blue);
                    float valleyCenter=28+1.55*sin((p.y-1)*.163)+.64*sin(p.y*.31);
                    half lowMist=(1-smoothstep(.2,2.4,i.world.y))*(1-smoothstep(1.0,9.5,abs(p.x-valleyCenter)));
                    half depth=smoothstep(12,61,distance(_WorldSpaceCameraPos.xyz,i.world));
                    color=lerp(color,haze,saturate(mist*.58+d*.28+lowMist*depth*.23));
                }
                else color = lerp(color,half3(.314,.477,.478),mist*.71);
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




