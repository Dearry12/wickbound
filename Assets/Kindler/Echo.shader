// Echo: bayangan lilin. Gambarnya dibuat abu dingin dan tembus pandang, tanpa terpengaruh cahaya.
// Dipakai SpriteRenderer di dunia dan Image di menu.
Shader "Wickbound/Echo"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Dark ("Bagian gelap", Color) = (0.12, 0.15, 0.20, 1)
        _Light ("Bagian terang", Color) = (0.50, 0.58, 0.68, 1)
        [Toggle] _IsBody ("Musuh: warnanya dicampur, tidak tembus pandang", Float) = 0
        [Toggle] _IsWorld ("Dipakai SpriteRenderer", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Dark;
                half4 _Light;
                half _IsWorld;
                half _IsBody;
            CBUFFER_END

            struct Input { float3 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varying Vert(Input input)
            {
                Varying output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv;
                // Warna SpriteRenderer dikirim terpisah. Image di menu menyimpannya langsung di sudut gambarnya.
                output.color = input.color * lerp(half4(1, 1, 1, 1), unity_SpriteColor, _IsWorld);
                return output;
            }

            half4 Frag(Varying input) : SV_Target
            {
                half4 pixel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half brightness = dot(pixel.rgb, half3(0.3, 0.5, 0.2));
                half3 wax = lerp(_Dark.rgb, _Light.rgb, brightness);
                half3 body = lerp(wax, input.color.rgb, input.color.a);
                return half4(lerp(wax, body, _IsBody), pixel.a * lerp(input.color.a, 1, _IsBody));
            }
            ENDHLSL
        }
    }
}
