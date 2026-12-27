Shader "Puffle Wild/Effect"
{
    Properties
    {
        [MainTexture] _MainTex ("Texture", 2D) = "white" {}
        _ToonTex ("Toon Ramp", 2D) = "white" {}
        [MainColor] _Color ("Color", Color) = (1,1,1,1)
        _Specular ("Shine Color (A = Sharpness)", Vector) = (0,0,0,8)
        _LightFrom ("Light Comes From", Vector) = (0.4,0.1,-0.9,0)
        [HideInInspector] _Cull ("Cull", Float) = 0
        [Toggle] _ZWrite ("Solid (Writes Depth)", Float) = 0
        [Toggle] _Lit ("Use Toon Ramp", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_ToonTex); SAMPLER(sampler_ToonTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _ToonTex_ST;
            float4 _Color;
            float4 _Specular;
            float4 _LightFrom;
            float _Cull;
            float _Lit;
            float _ZWrite;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = TransformObjectToHClip(i.position.xyz);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.uv = i.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float d = saturate(dot(normalize(_LightFrom.xyz), normalize(i.normal)));
                half3 ramp = SAMPLE_TEXTURE2D(_ToonTex, sampler_ToonTex, float2(d, 0.5)).rgb;
                c.rgb *= _Color.rgb * lerp(half3(1, 1, 1), ramp, _Lit);
                c.a *= _Color.a;
                return c;
            }
            ENDHLSL
        }
    }
}
