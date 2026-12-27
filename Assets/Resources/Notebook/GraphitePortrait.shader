Shader "Hidden/Factory/NotebookGraphitePortrait"
{
    Properties
    {
        _MainTex ("NPC portrait", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            float Luma(float3 rgb)
            {
                return dot(rgb, float3(0.299, 0.587, 0.114));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float4 source = tex2D(_MainTex, i.uv);
                float2 pixel = _MainTex_TexelSize.xy;
                float luma = Luma(source.rgb);
                float horizontal = Luma(tex2D(_MainTex, i.uv + float2(pixel.x, 0)).rgb) -
                    Luma(tex2D(_MainTex, i.uv - float2(pixel.x, 0)).rgb);
                float vertical = Luma(tex2D(_MainTex, i.uv + float2(0, pixel.y)).rgb) -
                    Luma(tex2D(_MainTex, i.uv - float2(0, pixel.y)).rgb);

                float edge = saturate(length(float2(horizontal, vertical)) * 1.4);
                float shade = saturate(0.22 + luma * 0.78 - edge * 0.28);
                float stripeA = smoothstep(0.57, 0.77, frac((i.uv.x + i.uv.y) * 175.0));
                float stripeB = smoothstep(0.65, 0.83, frac((i.uv.x - i.uv.y) * 143.0));
                shade -= (1.0 - shade) * stripeA * 0.18;
                shade -= saturate(0.6 - shade) * stripeB * 0.13;

                float3 graphite = lerp(float3(0.10, 0.12, 0.13), float3(0.89, 0.87, 0.84), saturate(shade));
                return float4(graphite, source.a);
            }
            ENDCG
        }
    }
}
