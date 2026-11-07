Shader "CoreBrawl/UI/PaperTear"
{
    Properties
    {
        [PerRendererData] _MainTex ("Captured title", 2D) = "white" {}
        _Progress ("Progress", Range(0,1)) = 0
        _Aspect ("Screen aspect", Float) = 1.777778
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Progress, _Aspect;
            v2f vert(appdata v) { v2f o; o.vertex = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            float2 edges(float y)
            {
                float drift = -.25 / _Aspect * (y - .35);
                float grain = sin(floor(y * 180) * 13.7) * .002;
                return float2(.405 + drift + .005*sin(y*20) + grain,
                              .595 + drift + .006*sin(y*17+1.4) - grain);
            }
            fixed4 paper(float2 p)
            {
                fixed4 color = tex2D(_MainTex, float2(p.x, 1-p.y));
                // ScreenCapture stores display-space pixels even in a linear-color project.
                #ifndef UNITY_COLORSPACE_GAMMA
                color.rgb = GammaToLinearSpace(color.rgb);
                #endif
                return color;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = float2(i.uv.x, 1-i.uv.y);
                if (_Progress <= 0) return paper(p);
                if (_Progress >= 1) return 0;
                float tip = smoothstep(0, .72, _Progress) * 1.25;
                float opening = smoothstep(.65, 1, _Progress);
                float radius = lerp(.016, .057, smoothstep(0, .16, _Progress));
                float2 edge = edges(p.y);
                float cutY = p.y - .25*_Aspect*(p.x-.5);
                fixed4 result = 0;
                // Remaining left and right sheets move only after most of the center ribbon has peeled away.
                float2 source = p + float2(.7*opening, -.045*opening*opening);
                if (source.x >= 0 && source.x <= edges(source.y).x && source.y >= 0 && source.y <= 1)
                {
                    result = paper(source);
                    if (source.y < tip && abs(source.x-edges(source.y).x) < .0025) result.rgb = float3(.95,.88,.76);
                    result.a = 1;
                }
                source = p + float2(-.7*opening, -.045*opening*opening);
                if (source.x <= 1 && source.x >= edges(source.y).y && source.y >= 0 && source.y <= 1)
                {
                    result = paper(source);
                    if (source.y < tip && abs(source.x-edges(source.y).y) < .0025) result.rgb = float3(.95,.88,.76);
                    result.a = 1;
                }
                if (p.x >= edge.x && p.x <= edge.y && cutY >= tip)
                {
                    result = paper(p);
                    result.a = 1;
                }
                // A shaded cylindrical reverse face follows the diagonal tear front.
                float cy = tip-radius*.75;
                float n = (cutY-cy)/radius;
                float bulge = .004*sqrt(saturate(1-n*n));
                if (p.x >= edge.x-.006 && p.x <= edge.y+.006 && abs(n-.18) < 1.25 && result.a == 0)
                    result = fixed4(0,0,0,.22*saturate((1.25-abs(n-.18))*3));
                if (abs(n) < 1 && p.x >= edge.x-bulge && p.x <= edge.y+bulge)
                {
                    float light = .66+.32*sqrt(saturate(1-n*n))-.12*n;
                    float grain = frac(sin(dot(floor(p/_MainTex_TexelSize.xy),float2(12.9898,78.233)))*43758.5453);
                    float3 back = float3(.95,.88,.76)*light + (grain-.5)*.015;
                    if (abs(n) > .95) back *= .85;
                    result = fixed4(back,1);
                }
                return result;
            }
            ENDCG
        }
    }
}
