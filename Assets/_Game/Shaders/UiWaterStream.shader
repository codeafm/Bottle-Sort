// Струя воды из крана в меню-мастерской: прозрачная вода со светлой серединкой, бегущими вниз бликами
// и лёгким покачиванием у нижнего конца. Рисуется на Image, верх картинки — у крана.
Shader "BottleSort/UI/WaterStream"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Water ("Water", Color) = (0.55, 0.82, 1, 1)
        _Speed ("Flow speed", Float) = 1.4
        _Top ("Width at the tap, share of the quad", Float) = 0.4
        _Bottom ("Width at the surface, share of the quad", Float) = 0.3

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Water;
            float _Speed, _Top, _Bottom;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float v = 1.0 - i.uv.y;
                // Ширина гуляет: вода собирается в жгуты, внизу сильнее
                float lumps = sin(v * 13.0 - t * 7.0) * 0.6 + sin(v * 31.0 - t * 12.0 + 1.7) * 0.4;
                float halfW = 0.5 * lerp(_Top, _Bottom, v) * (1.0 + 0.07 * lumps * (0.3 + v));
                float x = i.uv.x - 0.5 + sin(v * 9.0 - t * 5.0) * 0.012 * v;
                float edge = abs(x) - halfW;
                float aa = max(fwidth(i.uv.x), 1e-4);
                float body = saturate(0.5 - edge / aa);

                // Прозрачная вода: середина почти бесцветная, к краям толща воды светлеет и густеет
                float s = clamp(x / halfW, -1.0, 1.0);
                float rim = pow(abs(s), 3.0);
                fixed3 c = _Water.rgb;
                fixed3 tone = lerp(c, 1.0, 0.22 + 0.5 * rim);
                tone = lerp(tone, 1.0, 0.75 * exp(-pow((s + 0.42) / 0.12, 2.0)));
                tone = lerp(tone, 1.0, 0.3 * exp(-pow((s - 0.55) / 0.08, 2.0)));

                // Бегущие вниз струйки двух частот
                float flow = sin(v * 26.0 - t * _Speed * 10.0 + s * 2.0) * 0.5 + 0.5;
                float flow2 = sin(v * 47.0 - t * _Speed * 15.0 - s * 3.0) * 0.5 + 0.5;
                tone = lerp(tone, 1.0, 0.18 * flow * flow2);

                float glowFalloff = saturate(1.0 - max(edge, 0.0) / max(0.5 - halfW, 1e-3));
                float glow = 0.16 * glowFalloff * glowFalloff * (1.0 - body);

                float ends = saturate(v / 0.03) * saturate((1.0 - v) / 0.02);
                float a = lerp(0.5, 0.92, rim) * body;
                fixed4 col = fixed4(tone * a + c * glow, a + glow);
                return col * ends * i.color.a;
            }
            ENDCG
        }
    }
}
