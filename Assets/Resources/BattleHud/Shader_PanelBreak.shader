Shader "Hidden/CoreBrawl/PanelBreak"
{
    Properties { _MainTex ("Panel", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZTest Always ZWrite Off Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Accent;
            float _Progress;

            struct fragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 edge : TEXCOORD1;
            };

            fragmentInput vert(appdata_full v)
            {
                fragmentInput o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.edge = v.color.rgb;
                return o;
            }

            half4 frag(fragmentInput i) : SV_Target
            {
                half4 paper = tex2D(_MainTex, i.uv);
                clip(paper.a - .04);
                // A one-pixel ink edge and a brief coloured glint along each tear.
                float3 dist = i.edge / max(fwidth(i.edge), .0001);
                float d = min(dist.x, min(dist.y, dist.z));
                half3 rim = lerp(_Accent.rgb, half3(1,.91,.70), saturate(1 - _Progress * 4));
                paper.rgb = lerp(paper.rgb, rim, .52 * saturate(1 - _Progress * 8));
                paper.rgb = lerp(paper.rgb, rim, (1 - smoothstep(.6, 2.6, d)) * saturate(1 - _Progress * 1.7));
                paper.rgb *= smoothstep(.15, .95, d);
                paper.a *= 1 - smoothstep(.55, 1, _Progress);
                return paper;
            }
            ENDCG
        }
    }
}
