// Бархатная накидка поверх бутылки: острый верх с золотой кисточкой, к плечам расходится шатром,
// дальше свисает складками до волнистого края с золотой каймой; посередине счётчик.
// _Pull от 0 до 1 — её сдёргивают: сначала чуть приседает, потом вытягивается вверх, собирается к верху,
// трепещет и тает. Координаты — единицы макета (viewBox 100x240, y вниз), _Area — что покрывает квад.
Shader "BottleSort/Cloth"
{
    Properties
    {
        [NoScaleOffset] _GlyphTex ("Glyphs 0-9 and ?", 2D) = "black" {}
        _Area ("Quad area in units (x, y, w, h)", Vector) = (-40, -300, 180, 560)
        _Shape ("Tip y, shoulder y, hem y, half width", Vector) = (-16, 66, 228, 40)
        _Badge ("Counter centre y", Float) = 150
        _Count ("Bottles left", Float) = 1
        _Pull ("Pulled off", Range(0, 1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Velvet ("Velvet", Color) = (0.42, 0.19, 0.62, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_GlyphTex); SAMPLER(sampler_GlyphTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Area, _Shape;
                float _Badge, _Count, _Pull, _Alpha;
                half4 _Velvet;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 units : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.units = float2(_Area.x + v.uv.x * _Area.z, _Area.y + (1.0 - v.uv.y) * _Area.w);
                return o;
            }

            float GlyphAlpha(float index, float2 local)
            {
                if (any(local < 0.0) || any(local > 1.0))
                    return 0.0;
                float col = fmod(index, 4.0);
                float row = floor(index / 4.0);
                float2 uv = float2((col + local.x) / 4.0, 1.0 - (row + local.y) / 3.0);
                return SAMPLE_TEXTURE2D_LOD(_GlyphTex, sampler_GlyphTex, uv, 0).a;
            }

            half4 Over(half4 top, half4 bottom) { return top + bottom * (1.0 - top.a); }

            half4 frag(Varyings i) : SV_Target
            {
                float tipY = _Shape.x, shoulderY = _Shape.y, hemY = _Shape.z, width = _Shape.w;

                // Как накидку сдёргивают: присела, потом её тянут за кисточку вверх. Верх улетает первым,
                // край догоняет его, поэтому ткань по пути вытягивается, но ниже своего места не опускается.
                float squat = _Pull < 0.12 ? sin(_Pull / 0.12 * 3.14159) : 0.0;
                float q = saturate((_Pull - 0.12) / 0.88);
                float liftTip = 330.0 * pow(q, 1.25) - 4.0 * squat;
                float liftHem = 330.0 * pow(q, 2.1);
                float stretch = ((hemY - liftHem) - (tipY - liftTip)) / (hemY - tipY);
                float narrow = (1.0 + 0.05 * squat) * (1.0 - 0.45 * q);
                float sway = sin(q * 9.0) * 0.12 * q;

                // Из точки экрана — в точку самой накидки
                float2 p = i.units;
                float sy = tipY + (p.y - tipY + liftTip) / stretch;
                float v = saturate((sy - tipY) / (hemY - tipY));
                float flutter = sin(sy * 0.11 - _Pull * 26.0) * 7.0 * q * v + (sy - tipY) * sway;
                float sx = 50.0 + (p.x - 50.0 - flutter) / narrow;
                float fw = max(fwidth(sy), 1e-3) + max(fwidth(sx), 1e-3) * 0.5;

                // Шатёр от кисточки к плечам, ниже почти отвесно, у края чуть расходится
                float t = saturate((sy - tipY) / max(shoulderY - tipY, 1.0));
                float spread = 1.0 - pow(1.0 - t, 3.0);
                float hang = saturate((sy - shoulderY) / max(hemY - shoulderY, 1.0));
                float halfW = lerp(8.0, width, spread) + hang * 4.0;
                float hemEdge = hemY + sin((sx - 50.0) * 0.24) * 3.5;
                float dx = abs(sx - 50.0);
                float inside = saturate((halfW - dx) / fw + 0.5) * saturate((hemEdge - sy) / fw + 0.5)
                    * saturate((sy - tipY) / fw + 0.5);

                float s = clamp((sx - 50.0) / max(halfW, 1.0), -1.0, 1.0);
                float folds = sin(s * 10.5 + sin(sy * 0.03) * 0.6) * smoothstep(0.05, 0.7, t);
                half3 cloth = _Velvet.rgb * (0.58 + 0.42 * sqrt(saturate(1.0 - s * s)));
                cloth *= (0.84 + 0.16 * folds) * (1.1 - 0.22 * v);
                cloth = lerp(cloth, half3(0.9, 0.8, 1.0), 0.22 * pow(saturate(folds), 8.0));
                cloth = lerp(cloth, half3(0.9, 0.8, 1.0), 0.18 * exp(-pow((s + 0.45) / 0.18, 2.0)) * (1.0 - v));
                cloth *= 0.97 + 0.03 * sin(sx * 2.3 + sy * 1.9);

                // Золотая кайма по низу
                float trim = saturate((6.0 - (hemEdge - sy)) / fw + 0.5) * inside;
                half3 gold = half3(0.96, 0.75, 0.32) * (0.75 + 0.25 * sin(sx * 1.3));
                cloth = lerp(cloth, gold * (0.85 + 0.15 * s), trim);
                half4 col = half4(cloth * inside, inside);

                // Тень под краем, пока накидка на месте
                float shadow = (1.0 - q) * 0.35 * saturate(1.0 - abs(p.x - 50.0) / (width + 8.0))
                    * saturate(1.0 - abs(p.y - (hemY + 5.0)) / 6.0);
                col = Over(col, half4(0, 0, 0, shadow));

                // Кисточка сверху: шарик и хвостик
                float2 knot = float2(sx - 50.0, sy - (tipY - 3.0));
                float knotR = length(knot);
                float ball = saturate((6.5 - knotR) / fw + 0.5);
                half3 ballColor = gold * (0.75 + 0.35 * saturate(-knot.y / 6.5 + 0.5) - 0.2 * saturate(knot.x / 6.5));
                col = Over(half4(ballColor * ball, ball), col);

                // Счётчик: сколько бутылок собрать, чтобы ткань слетела
                float2 badgeCenter = float2(50.0, _Badge);
                float2 local = float2(sx, sy) - badgeCenter;
                float br = length(local);
                float disc = saturate((17.0 - br) / fw + 0.5) * inside;
                float inner = saturate((14.0 - br) / fw + 0.5);
                half3 badge = lerp(gold, half3(0.22, 0.08, 0.34), inner);
                float digit = GlyphAlpha(clamp(round(_Count), 0.0, 9.0), local / 27.0 + 0.5);
                badge = lerp(badge, half3(1.0, 0.92, 0.66), digit * inner);
                col = Over(half4(badge * disc, disc), col);

                float fade = 1.0 - smoothstep(0.65, 1.0, q);
                return col * fade * _Alpha;
            }
            ENDHLSL
        }
    }
}
