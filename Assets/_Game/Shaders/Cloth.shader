// Атласная накидка поверх бутылки: облегает её силуэт (берём размытую маску формы), поэтому видно горлышко,
// плечи и бока; внизу расходится волнистым подолом, по ткани идут мягкие складки и блеск; посередине счётчик.
// _Pull от 0 до 1 — её сдёргивают: сначала чуть приседает, потом вытягивается вверх, собирается к верху,
// трепещет и тает. Координаты — единицы макета (viewBox 100x240, y вниз), _Area — что покрывает квад.
Shader "BottleSort/Cloth"
{
    Properties
    {
        [NoScaleOffset] _GlyphTex ("Glyphs 0-9 and ?", 2D) = "black" {}
        [NoScaleOffset] _MaskTex ("Bottle mask, g = soft silhouette", 2D) = "black" {}
        _MaskArea ("Mask area in units (x, y, w, h)", Vector) = (-30, -30, 160, 300)
        _Area ("Quad area in units (x, y, w, h)", Vector) = (-40, -300, 180, 560)
        _Shape ("Tip y, shoulder y, hem y, half width", Vector) = (-16, 66, 228, 40)
        _Badge ("Counter centre y", Float) = 150
        _Count ("Bottles left", Float) = 1
        _Pull ("Pulled off", Range(0, 1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Satin ("Satin", Color) = (0.88, 0.85, 0.97, 1)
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
            TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Area, _Shape, _MaskArea;
                float _Badge, _Count, _Pull, _Alpha;
                half4 _Satin;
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

            float Silhouette(float2 u)
            {
                float2 uv = float2((u.x - _MaskArea.x) / _MaskArea.z, 1.0 - (u.y - _MaskArea.y) / _MaskArea.w);
                return SAMPLE_TEXTURE2D_LOD(_MaskTex, sampler_MaskTex, uv, 0).g;
            }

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

                // Ткань облегает бутылку: силуэт формы чуть шире стекла, к низу подол расходится,
                // а ниже дна ткань продолжается до подола с тем же контуром, что у дна
                float flare = smoothstep(hemY - 46.0, hemY, sy);
                float2 m = float2(50.0 + (sx - 50.0) / (1.0 + 0.16 * flare), min(sy, hemY - 6.0));
                float g = Silhouette(m);
                float gw = max(fwidth(g), 1e-3);
                float hemEdge = hemY + sin((sx - 50.0) * 0.3) * 3.0 + sin((sx - 50.0) * 0.11 + 1.3) * 2.0;
                float inside = saturate((g - 0.34) / gw + 0.5) * saturate((hemEdge - sy) / fw + 0.5);

                // Объём: у краёв силуэта ткань уходит в тень, по ширине — как обтянутый цилиндр
                float rim = sqrt(saturate((g - 0.34) / 0.6));
                float s = clamp((sx - 50.0) / max(width, 1.0), -1.0, 1.0);
                float roundness = 0.72 + 0.28 * sqrt(saturate(1.0 - s * s));
                // Складки: внизу вертикальные и глубже, у плеч косые и мягкие
                float vertical = sin(s * 9.0 + sin(sy * 0.045) * 1.1) * lerp(0.35, 1.0, smoothstep(shoulderY, hemY, sy));
                float diagonal = sin((sx - 50.0) * 0.21 + sy * 0.13) * (1.0 - smoothstep(shoulderY - 20.0, shoulderY + 50.0, sy)) * 0.6;
                float folds = vertical + diagonal;
                half3 deep = _Satin.rgb * half3(0.5, 0.46, 0.72);
                half3 cloth = lerp(deep, _Satin.rgb, rim * roundness * (0.72 + 0.28 * folds));
                // Атласный блеск на гребнях складок и широкий блик слева
                cloth = lerp(cloth, 1.0, 0.6 * pow(saturate(folds), 4.0) * rim);
                cloth = lerp(cloth, 1.0, 0.38 * exp(-pow((s + 0.4) / 0.14, 2.0)) * rim);
                // Подол чуть темнее и с тонкой светлой кромкой
                float hemShade = saturate(1.0 - (hemEdge - sy) / 10.0);
                cloth *= 1.0 - 0.18 * hemShade;
                cloth = lerp(cloth, 1.0, 0.35 * saturate(1.0 - abs(hemEdge - sy - 1.2) / 1.2));
                half4 col = half4(cloth * inside, inside);

                // Тень под краем, пока накидка на месте
                float shadow = (1.0 - q) * 0.3 * saturate(1.0 - abs(p.x - 50.0) / (width + 10.0))
                    * saturate(1.0 - abs(p.y - (hemY + 5.0)) / 6.0);
                col = Over(col, half4(0, 0, 0, shadow));

                // Счётчик: сколько бутылок собрать, чтобы ткань слетела
                float2 badgeCenter = float2(50.0, _Badge);
                float2 local = float2(sx, sy) - badgeCenter;
                float br = length(local);
                float disc = saturate((17.0 - br) / fw + 0.5) * inside;
                float inner = saturate((14.0 - br) / fw + 0.5);
                half3 badge = lerp(half3(0.55, 0.42, 0.85), half3(1.0, 1.0, 1.0), inner);
                float digit = GlyphAlpha(clamp(round(_Count), 0.0, 9.0), local / 27.0 + 0.5);
                badge = lerp(badge, half3(0.42, 0.28, 0.72), digit * inner);
                col = Over(half4(badge * disc, disc), col);

                float fade = 1.0 - smoothstep(0.65, 1.0, q);
                return col * fade * _Alpha;
            }
            ENDHLSL
        }
    }
}
