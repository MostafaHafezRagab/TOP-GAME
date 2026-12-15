Shader "TOP/ActLava"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float2 world : TEXCOORD0; };
            Varyings vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(p);
                o.world = p.xz;
                return o;
            }
            float hash(float2 p)
            {
                float3 h = frac(p.xyx * .1031);
                h += dot(h,h.yzx + 33.33);
                return frac((h.x+h.y)*h.z);
            }
            float noise2D(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1.),f.x),f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float t=_Time.y*.12;
                float2 p=i.world*.85;
                p += noise2D(p*.7+t)*1.3;
                float heat=abs(noise2D(p-t)+.27*noise2D(3.*p+t)+.1*noise2D(9.*p)-.69);
                half3 c=lerp(half3(.065,.006,.004),half3(1.,.105,.003),1.-smoothstep(.03,.32,heat));
                return half4(lerp(c,half3(1.6,.68,.055),1.-smoothstep(.0,.085,heat)),1.);
            }
            ENDHLSL
        }
    }
}
