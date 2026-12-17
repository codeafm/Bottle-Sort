// Бутылка целиком за один проход: свечение, стекло сзади, жидкость по маске, стекло спереди, лёд.
// Координаты внутри — единицы макета (viewBox 100x240), _Area — какой кусок их покрывают текстуры.
// У фигурки спасения стекло спереди рисует отдельный спрайт поверх котика, поэтому здесь его можно выключить.
Shader "BottleSort/Bottle"
{
    Properties
    {
        [NoScaleOffset] _BackTex ("Glass behind liquid", 2D) = "black" {}
        [NoScaleOffset] _FrontTex ("Glass in front", 2D) = "black" {}
        [NoScaleOffset] _MaskTex ("R liquid, G glow, B body, A ice lines", 2D) = "black" {}
        [NoScaleOffset] _GlyphTex ("Glyphs 0-9 and ?", 2D) = "black" {}
        _Color0 ("Layer 0", Color) = (1,1,1,1)
        _Color1 ("Layer 1", Color) = (1,1,1,1)
        _Color2 ("Layer 2", Color) = (1,1,1,1)
        _Color3 ("Layer 3", Color) = (1,1,1,1)
        _Color4 ("Layer 4", Color) = (1,1,1,1)
        _Color5 ("Layer 5", Color) = (1,1,1,1)
        _Color6 ("Layer 6", Color) = (1,1,1,1)
        _Color7 ("Layer 7", Color) = (1,1,1,1)
        _Color8 ("Layer 8", Color) = (1,1,1,1)
        _Color9 ("Layer 9", Color) = (1,1,1,1)
        _Fill ("Fill in layers", Float) = 0
        _Capacity ("Capacity", Float) = 4
        _Hidden ("Hidden layers", Float) = 0
        _LiquidTop ("Liquid top", Float) = 66
        _LiquidBottom ("Liquid bottom", Float) = 226
        _GlowColor ("Glow (a = strength)", Color) = (0,0,0,0)
        _Tint ("Glass tint (a = strength)", Color) = (0,0,0,0)
        _Ice ("Ice", Range(0, 1)) = 0
        _IceTurns ("Ice turns", Float) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Area ("Texture area in units (x, y, w, h)", Vector) = (-30, -30, 160, 300)
        _ToneX ("Liquid shading from x to x", Vector) = (16, 84, 0, 0)
        _ToneNeck ("Neck shading x0, x1 above y = z, blends to _ToneX by y = w", Vector) = (0, 0, 0, 0)
        _Ghost ("Recipe layers shown pale", Float) = 0
        _FrontAlpha ("Front glass in this pass", Range(0, 1)) = 1
        _Edges0 ("Layer tops 1-4, from liquid bottom", Vector) = (40, 80, 120, 160)
        _Edges1 ("Layer tops 5-8", Vector) = (160, 160, 160, 160)
        _Edges2 ("Layer tops 9-10", Vector) = (160, 160, 160, 160)
        _Up ("World up in bottle units xy, bottom plane z, tilted w", Vector) = (0, -1, 0, 0)
        _LevelPlane ("Liquid surface plane", Float) = 0
        _Wave ("Surface wave, units", Float) = 0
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

            TEXTURE2D(_BackTex); SAMPLER(sampler_BackTex);
            TEXTURE2D(_FrontTex);
            TEXTURE2D(_MaskTex);
            TEXTURE2D(_GlyphTex); SAMPLER(sampler_GlyphTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color0, _Color1, _Color2, _Color3, _Color4, _Color5, _Color6, _Color7, _Color8, _Color9;
                float _Fill, _Capacity, _Hidden, _LiquidTop, _LiquidBottom;
                half4 _GlowColor, _Tint;
                float _Ice, _IceTurns, _Alpha;
                float4 _Area, _ToneX, _ToneNeck;
                float _Ghost, _FrontAlpha;
                float4 _Edges0, _Edges1, _Edges2;
                float4 _Up;
                float _LevelPlane, _Wave;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 units : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.units = float2(_Area.x + v.uv.x * _Area.z, _Area.y + (1.0 - v.uv.y) * _Area.w);
                return o;
            }

            half3 LayerColor(float k)
            {
                half3 c = _Color0.rgb;
                c = k >= 1 ? _Color1.rgb : c;
                c = k >= 2 ? _Color2.rgb : c;
                c = k >= 3 ? _Color3.rgb : c;
                c = k >= 4 ? _Color4.rgb : c;
                c = k >= 5 ? _Color5.rgb : c;
                c = k >= 6 ? _Color6.rgb : c;
                c = k >= 7 ? _Color7.rgb : c;
                c = k >= 8 ? _Color8.rgb : c;
                c = k >= 9 ? _Color9.rgb : c;
                return c;
            }

            float2 ToneSpan(float y)
            {
                float2 span = _ToneX.xy;
                if (_ToneNeck.w > _ToneNeck.z)
                    span = lerp(_ToneNeck.xy, _ToneX.xy, saturate((y - _ToneNeck.z) / (_ToneNeck.w - _ToneNeck.z)));
                return span;
            }

            // -1 у левой стенки, 1 у правой
            float Across(float x, float y)
            {
                float2 span = ToneSpan(y);
                return saturate((x - span.x) / (span.y - span.x)) * 2.0 - 1.0;
            }

            // Жидкость объёмная, как на видео заказчика: цилиндр, свет слева, к правой стенке темнее,
            // слева мягкая светлая полоса и узкий блик
            half3 Tone(half3 c, float x, float y)
            {
                float nx = Across(x, y);
                float nz = sqrt(saturate(1.0 - nx * nx));
                half3 col = c * (0.66 + 0.34 * nz) * (1.0 - 0.16 * saturate(nx));
                float sheen = exp(-pow((nx + 0.4) / 0.26, 2.0));
                float spec = exp(-pow((nx + 0.62) / 0.07, 2.0));
                return lerp(col, lerp(c, 1.0, 0.55), 0.3 * sheen + 0.35 * spec);
            }

            // Насколько уходит вниз передний край круглой поверхности в этой точке: вид чуть сверху
            float EllipseDrop(float x, float y)
            {
                float2 span = ToneSpan(y);
                float nx = Across(x, y);
                return 0.2 * 0.5 * (span.y - span.x) * sqrt(saturate(1.0 - nx * nx));
            }

            half3 HiddenTone(float x)
            {
                float t = saturate((x - _ToneX.x + 8.0) / (_ToneX.y - _ToneX.x + 16.0));
                return lerp(half3(0.055, 0.063, 0.098), half3(0.176, 0.192, 0.255), 1.0 - abs(t * 2.0 - 1.0));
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

            // Слои не обязательно равной высоты: у круглой колбы в шаре они ниже, в горле выше.
            // Высоты верхних краёв слоёв считает BottleView, k-й слой лежит между EdgeAt(k) и EdgeAt(k + 1).
            float EdgeAt(float k)
            {
                float e = _Up.z;
                e = k >= 1 ? _Edges0.x : e;
                e = k >= 2 ? _Edges0.y : e;
                e = k >= 3 ? _Edges0.z : e;
                e = k >= 4 ? _Edges0.w : e;
                e = k >= 5 ? _Edges1.x : e;
                e = k >= 6 ? _Edges1.y : e;
                e = k >= 7 ? _Edges1.z : e;
                e = k >= 8 ? _Edges1.w : e;
                e = k >= 9 ? _Edges2.x : e;
                e = k >= 10 ? _Edges2.y : e;
                return e;
            }

            float LayerOf(float d)
            {
                float k = step(_Edges0.x, d) * step(1.5, _Capacity) + step(_Edges0.y, d) * step(2.5, _Capacity)
                        + step(_Edges0.z, d) * step(3.5, _Capacity) + step(_Edges0.w, d) * step(4.5, _Capacity)
                        + step(_Edges1.x, d) * step(5.5, _Capacity) + step(_Edges1.y, d) * step(6.5, _Capacity)
                        + step(_Edges1.z, d) * step(7.5, _Capacity) + step(_Edges1.w, d) * step(8.5, _Capacity)
                        + step(_Edges2.x, d) * step(9.5, _Capacity);
                return k;
            }

            float LevelHeight(float fill)
            {
                float k = floor(fill);
                return lerp(EdgeAt(k), EdgeAt(k + 1.0), fill - k);
            }

            // Соседние слои одного цвета сливаются в один, как на видео заказчика: между ними ни линии, ни света
            float SameAs(float k, float other)
            {
                if (other < 0.0 || other > ceil(_Fill) - 1.0 || (k < _Hidden) != (other < _Hidden))
                    return 0.0;
                half3 diff = abs(LayerColor(k) - LayerColor(other));
                return step(max(diff.r, max(diff.g, diff.b)), 0.002);
            }

            half3 LayerShaded(float k, float d, float x, float level)
            {
                half3 c = Tone(LayerColor(k), x, _LiquidBottom - d);
                float bottom = EdgeAt(k);
                float lh = max(EdgeAt(k + 1.0) - bottom, 0.5);
                // Тонкий свет у верхней кромки слоя и едва заметная тень у нижней — слои читаются, но вода не темнеет ко дну
                float layerTop = min(bottom + lh, level);
                float t = saturate((layerTop - d) / lh);
                float light = t < 0.14 ? lerp(0.12, 0.02, t / 0.14) : lerp(0.02, 0.0, saturate((t - 0.14) / 0.66));
                c = lerp(c, 1.0, light * (1.0 - SameAs(k, k + 1.0)));
                c *= 1.0 - saturate((t - 0.8) / 0.2) * 0.07 * (1.0 - SameAs(k, k - 1.0));

                float hidden = saturate(_Hidden - k);
                if (hidden > 0.0)
                {
                    half3 veil = HiddenTone(x);
                    float2 center = float2(50.0, _LiquidBottom - bottom - 0.5 * lh);
                    float cell = 0.95 * min(lh, 34.0);
                    veil = lerp(veil, 1.0, GlyphAlpha(10.0, (float2(x, _LiquidBottom - d) - center) / cell + 0.5));
                    c = lerp(c, veil, hidden);
                }
                return c;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 u = i.units;
                half4 back = SAMPLE_TEXTURE2D(_BackTex, sampler_BackTex, i.uv);
                half4 front = SAMPLE_TEXTURE2D(_FrontTex, sampler_BackTex, i.uv);
                half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_BackTex, i.uv);

                half4 col = back;
                half tintA = _Tint.a * mask.b;
                col = half4(_Tint.rgb * tintA, tintA) + col * (1.0 - tintA);

                // d — высота точки над дном по «верху» мира: у стоящей бутылки это просто _LiquidBottom - y,
                // у наклонённой вода стекает к нижней стенке, а уровень и границы слоёв посчитаны в BottleView с тем же объёмом
                float level = _LevelPlane;
                float d = dot(u - float2(50.0, _LiquidBottom), _Up.xy);
                float fw = max(fwidth(d), 1e-4);
                float toneWidth = (_ToneX.y - _ToneX.x) / 68.0;

                // Рецепт фигурки: будущие слои бледным цветом и тонкой линией по верху каждого
                float ghostTop = LevelHeight(_Ghost);
                if (mask.r > 0.002 && d > level - 1.0 && d < ghostTop + 1.0)
                {
                    float k = LayerOf(d);
                    float inside = saturate((d - level) / fw + 0.5) * saturate((ghostTop - d) / fw + 0.5);
                    float edge = EdgeAt(k + 1.0) - d;
                    float lineA = saturate((0.7 - abs(edge - 0.35)) / fw + 0.5) * 0.2;
                    half ghostA = mask.r * inside * (0.25 + lineA);
                    col = half4(LayerColor(k) * ghostA, ghostA) + col * (1.0 - ghostA);
                }

                if (mask.r > 0.002 && _Fill > 0.001 && d > -12.0 - 1e4 * _Up.w && d < level + 12.0 + abs(_Wave))
                {
                    // Границы слоёв — эллипсы: передний край ниже на drop, задний выше
                    float drop = EllipseDrop(u.x, u.y) * _Up.y * _Up.y;
                    // Волна на поверхности: горб или ямка посередине, у стенок наоборот
                    float surface = level + _Wave * cos(3.14159 * Across(u.x, u.y));
                    float dl = d + drop;
                    float k = min(LayerOf(dl), max(ceil(_Fill) - 1.0, 0.0));
                    half3 liquid = LayerShaded(k, dl, u.x, level);

                    // Сглаживаем границу соседних слоёв, иначе при наклоне она идёт лесенкой
                    float below = dl - EdgeAt(k);
                    float above = EdgeAt(k + 1.0) - dl;
                    if (above < fw && k + 1.0 < _Fill)
                        liquid = lerp(liquid, LayerShaded(k + 1.0, dl, u.x, level), saturate(0.5 - above / fw));
                    else if (below < fw && k > 0.0)
                        liquid = lerp(liquid, LayerShaded(k - 1.0, dl, u.x, level), saturate(0.5 - below / fw));

                    // Тонкая тёмная линия по переднему краю границы слоёв
                    float seam = EdgeAt(k);
                    if (k > 0.0 && SameAs(k, k - 1.0) < 0.5)
                        liquid *= 1.0 - 0.12 * saturate((1.0 - abs(dl - seam)) / fw + 0.5) * step(seam + 0.5, level);

                    float depth = saturate((level - d) / max(level, 1.0));
                    liquid = lerp(liquid, half3(0.0, 0.0, 0.08), 0.05 * saturate((depth - 0.3) / 0.7));

                    float caustic = saturate((1.0 - length((u - float2(50.0, _LiquidBottom - 7.0)) / float2(22.0 * toneWidth, 3.0))) * 3.0);
                    liquid = lerp(liquid, 1.0, 0.1 * caustic * step(10.0, level) * (1.0 - _Up.w));

                    // Верх налитой жидкости — светлый эллипс цвета верхнего слоя
                    float topK = ceil(_Fill) - 1.0;
                    half3 topColor = topK < _Hidden ? HiddenTone(u.x) : LayerColor(topK);
                    float nx = Across(u.x, u.y);
                    float capT = saturate((dl - surface) / max(2.0 * drop, 1e-3));
                    half3 cap = lerp(topColor * 1.08, 1.0, 0.1 + 0.04 * capT);
                    cap = lerp(cap, 1.0, 0.12 * exp(-pow((nx + 0.4) / 0.22, 2.0)) * (1.0 - capT));
                    float capA = saturate((dl - surface) / fw + 0.5);
                    liquid = lerp(liquid, cap, capA);
                    float lip = saturate((0.8 - abs(dl - surface)) / fw + 0.5);
                    liquid = lerp(liquid, lerp(topColor, 1.0, 0.35), 0.4 * lip);
                    float backRim = saturate((0.8 - abs(d - drop - surface)) / fw + 0.5);
                    liquid = lerp(liquid, lerp(topColor, 1.0, 0.3), 0.25 * backRim);

                    float body = mask.r * saturate((surface + drop - d) / fw + 0.5) * max(saturate((d + drop + 0.8) / fw + 0.5), _Up.w);
                    col = half4(liquid * body, body) + col * (1.0 - body);
                }

                col = front * _FrontAlpha + col * (1.0 - front.a * _FrontAlpha);

                if (_Ice > 0.0)
                {
                    half iceA = 0.55 * mask.b * _Ice;
                    col = half4(half3(0.847, 0.957, 1.0) * iceA, iceA) + col * (1.0 - iceA);
                    half lines = 0.9 * mask.a * _Ice;
                    col = half4(half3(0.92, 0.98, 1.0) * lines, lines) + col * (1.0 - lines);

                    float2 center = float2(50.0, (_LiquidTop + _LiquidBottom) * 0.5);
                    float r = length(u - center);
                    float rw = max(fwidth(r), 1e-4);
                    float disc = saturate((18.5 - r) / rw + 0.5) * _Ice;
                    float fill = saturate((15.5 - r) / rw + 0.5);
                    half3 badge = lerp(half3(1.0, 1.0, 1.0), half3(0.184, 0.659, 0.910), fill);

                    float turns = clamp(round(_IceTurns), 0.0, 99.0);
                    float2 local = u - center;
                    float digits;
                    if (turns < 10.0)
                        digits = GlyphAlpha(turns, local / 29.0 + 0.5);
                    else
                        digits = max(GlyphAlpha(floor(turns / 10.0), (local + float2(7.0, 0.0)) / 24.0 + 0.5),
                                     GlyphAlpha(fmod(turns, 10.0), (local - float2(7.0, 0.0)) / 24.0 + 0.5));
                    badge = lerp(badge, 1.0, digits * fill);
                    col = half4(badge * disc, disc) + col * (1.0 - disc);
                }

                // Свечение только снаружи, иначе пустое стекло выглядит налитым цветом подсветки
                half glowA = mask.g * _GlowColor.a * (1.0 - 0.96 * mask.b);
                col = col + half4(_GlowColor.rgb * glowA, glowA) * (1.0 - col.a);

                return col * _Alpha;
            }
            ENDHLSL
        }
    }
}
