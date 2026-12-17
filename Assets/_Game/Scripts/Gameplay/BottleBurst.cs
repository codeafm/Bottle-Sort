using System.Collections.Generic;
using UnityEngine;

namespace BottleSort.Gameplay
{
    // Собранная бутылка: две светящиеся ленты обвивают её снизу вверх, из горлышка бьёт водяной салют —
    // капли цвета жидкости взлетают и разрываются брызгами, потом над горлышком вспыхивает искра и падает пробка
    // (её рисует BottleView). Вокруг остаётся искристая пыль, внутри поднимаются пузырьки.
    // Экземпляры переиспользуются, одновременно их нужно не больше пары.
    public sealed class BottleBurst : MonoBehaviour
    {
        const float RiseSeconds = 0.6f;
        const float CloseSeconds = 0.16f;
        const float Seconds = 2.6f;
        const float TrailShare = 0.42f;
        const float Turns = 1.35f;
        const int Samples = 36;
        const float RibbonWidth = 20f;
        const float CorkGlowHeight = 40f;
        const float SaluteGravity = 9f;
        const float BurstAfter = 0.36f;
        const int RocketCount = 3;
        const int BurstDrops = 20;

        struct Rocket
        {
            public float At;
            public Vector3 Velocity;
            public bool Burst;
        }

        static readonly List<BottleBurst> Pool = new List<BottleBurst>();

        Mesh ribbonMesh;
        MeshRenderer ribbonRenderer;
        SpriteRenderer glow;
        ParticleSystem sparks;
        ParticleSystem bubbles;
        ParticleSystem droplets;
        readonly Rocket[] rockets = new Rocket[RocketCount];
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> vertexColors = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        readonly List<(float at, ParticleSystem.EmitParams emit)> pendingBubbles = new List<(float, ParticleSystem.EmitParams)>();

        Vector3 bottom, top, side, up, corkPoint;
        float radius, scale = 1f, time = -1f, sparkDebt;
        Color tint, liquidColor;
        bool corked;

        public static BottleBurst Play(BottleView bottle, Color liquid)
        {
            var burst = Take();
            burst.Fire(bottle, liquid);
            return burst;
        }

        static BottleBurst Take()
        {
            Pool.RemoveAll(b => b == null);
            foreach (var b in Pool)
                if (b.time < 0f)
                    return b;
            var go = new GameObject("Bottle Burst");
            var burst = go.AddComponent<BottleBurst>();
            burst.Build();
            Pool.Add(burst);
            return burst;
        }

        void Fire(BottleView bottle, Color liquid)
        {
            var shape = VfxArt.Default.GetShape(bottle.Shape);
            var body = bottle.Body;
            scale = Mathf.Abs(body.lossyScale.x);
            bottom = body.TransformPoint(BottleGeometry.ToLocal(new Vector2(50f, shape.liquidBottom + 4f)));
            top = body.TransformPoint(BottleGeometry.ToLocal(shape.mouth));
            corkPoint = body.TransformPoint(BottleGeometry.ToLocal(shape.mouth - new Vector2(0f, CorkGlowHeight)));
            up = (top - bottom).normalized;
            side = new Vector3(up.y, -up.x, 0f);
            radius = (shape.outline.width * 0.5f + 3f) * BottleGeometry.UnitSize * scale;
            tint = Color.Lerp(liquid, Color.white, 0.3f);
            liquidColor = liquid;
            for (int i = 0; i < rockets.Length; i++)
                rockets[i] = new Rocket
                {
                    At = i * 0.09f,
                    Velocity = (up * Random.Range(5f, 5.8f) + side * Random.Range(-1f, 1f) * (i == 0 ? 0.2f : 1f)) * scale
                };
            corked = BottleCork.Fits(shape);
            time = 0f;
            sparkDebt = 0f;
            gameObject.SetActive(true);

            int order = bottle.SortingOrder;
            ribbonRenderer.sortingOrder = order + 8;
            glow.sortingOrder = order + 9;
            sparks.GetComponent<ParticleSystemRenderer>().sortingOrder = order + 9;
            bubbles.GetComponent<ParticleSystemRenderer>().sortingOrder = order + 1;
            droplets.GetComponent<ParticleSystemRenderer>().sortingOrder = order + 7;
            var dropletMain = droplets.main;
            dropletMain.gravityModifier = SaluteGravity * scale / 9.81f;
            sparks.Clear();
            bubbles.Clear();
            droplets.Clear();
            sparks.Play();
            bubbles.Play();
            droplets.Play();
            Splash(top, 6, 1.1f, 1.1f);
            PlanBubbles(shape, body);
            Apply();
        }

        void Update()
        {
            if (time < 0f)
                return;
            float dt = Time.deltaTime;
            time += dt;
            EmitSparks(dt);
            UpdateSalute();
            for (int i = pendingBubbles.Count - 1; i >= 0; i--)
                if (pendingBubbles[i].at <= time)
                {
                    bubbles.Emit(pendingBubbles[i].emit, 1);
                    pendingBubbles.RemoveAt(i);
                }
            Apply();
            if (time >= Seconds)
            {
                time = -1f;
                gameObject.SetActive(false);
            }
        }

        // Голова лент идёт снизу вверх, хвост догоняет; у горлышка ленты сходятся к оси
        float Head => Mathf.Clamp01(Ease.InOut.Evaluate(Mathf.Clamp01(time / RiseSeconds)));
        float Tail => Mathf.Max(0f, Head - TrailShare) + Mathf.Clamp01((time - RiseSeconds) / CloseSeconds) * TrailShare;

        Vector3 Point(float s, float phase, out float depth)
        {
            float angle = (s * Turns * 2f + phase) * Mathf.PI;
            depth = Mathf.Cos(angle);
            float r = radius * (1f - SmoothStep(0.82f, 1.04f, s));
            return Vector3.Lerp(bottom, top, s) + side * (Mathf.Sin(angle) * r);
        }

        void Apply()
        {
            vertices.Clear();
            vertexColors.Clear();
            uvs.Clear();
            triangles.Clear();
            float head = Head, tail = Tail;
            if (head - tail > 0.005f)
            {
                AddStrand(tail, head, 0f);
                AddStrand(tail, head, 1f);
            }
            ribbonMesh.Clear();
            ribbonMesh.SetVertices(vertices);
            ribbonMesh.SetColors(vertexColors);
            ribbonMesh.SetUVs(0, uvs);
            ribbonMesh.SetTriangles(triangles, 0);
            ribbonMesh.RecalculateBounds();

            // Над горлышком вспыхивает искра, из неё выпадает пробка
            float g = Mathf.Clamp01((time - BottleView.CorkDelaySeconds + 0.16f) / 0.3f);
            glow.enabled = corked && g > 0f && g < 1f;
            if (glow.enabled)
            {
                glow.transform.position = Vector3.Lerp(top, corkPoint, Mathf.Clamp01(g * 3f));
                glow.transform.localScale = Vector3.one * scale * Mathf.Lerp(0.35f, 0.7f, g);
                float a = Mathf.Sin(g * Mathf.PI);
                glow.color = new Color(tint.r, tint.g, tint.b, a);
            }
        }

        void AddStrand(float from, float to, float phase)
        {
            float halfWidth = RibbonWidth * 0.5f * BottleGeometry.UnitSize * scale;
            int start = vertices.Count;
            for (int i = 0; i <= Samples; i++)
            {
                float k = i / (float)Samples;
                float s = Mathf.Lerp(from, to, k);
                var p = Point(s, phase, out float depth);
                var next = Point(s + 0.01f, phase, out _);
                var along = (next - p).normalized;
                var normal = new Vector3(-along.y, along.x, 0f);
                // Хвост тонкий и прозрачный, за бутылкой лента бледнее
                float width = halfWidth * Mathf.Lerp(0.4f, 1f, k);
                float a = Mathf.Sqrt(k) * Mathf.Lerp(0.45f, 1f, depth * 0.5f + 0.5f);
                var c = Color.Lerp(tint, Color.white, 0.15f + 0.55f * k);
                c.a = a;
                vertices.Add(p - normal * width);
                vertices.Add(p + normal * width);
                vertexColors.Add(c);
                vertexColors.Add(c);
                uvs.Add(new Vector2(k, 0f));
                uvs.Add(new Vector2(k, 1f));
                if (i > 0)
                {
                    int v = start + i * 2;
                    triangles.Add(v - 2); triangles.Add(v); triangles.Add(v - 1);
                    triangles.Add(v - 1); triangles.Add(v); triangles.Add(v + 1);
                }
            }
        }

        // Пока ленты поднимаются, искры сыплются по всей их длине, гуще у головы; потом немного пыли вокруг бутылки
        void EmitSparks(float dt)
        {
            bool rising = time < RiseSeconds + CloseSeconds;
            float rate = rising ? 420f : time < 1.8f ? 70f : 0f;
            sparkDebt += rate * dt;
            var emit = new ParticleSystem.EmitParams();
            while (sparkDebt >= 1f)
            {
                sparkDebt -= 1f;
                float s = rising ? Mathf.Lerp(Tail, Head, Mathf.Sqrt(Random.value)) : Random.value;
                var p = Point(Mathf.Clamp01(s), Random.value < 0.5f ? 0f : 1f, out _);
                p += side * (Random.Range(-1f, 1f) * radius * (rising ? 0.15f : 0.35f));
                emit.position = p;
                emit.velocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.15f, 0.35f), 0f) * scale;
                emit.startSize = Random.Range(0.1f, 0.24f) * scale;
                emit.startLifetime = Random.Range(0.6f, 1.2f);
                emit.startColor = Random.value < 0.35f ? Color.white : tint;
                emit.rotation = Random.Range(0f, 360f);
                sparks.Emit(emit, 1);
            }
        }

        // Капли летят из горлышка вверх, оставляя след, и на вершине разрываются брызгами и искрами
        void UpdateSalute()
        {
            var gravity = Vector3.down * (SaluteGravity * scale);
            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < rockets.Length; i++)
            {
                float t = time - rockets[i].At;
                if (t < 0f || rockets[i].Burst)
                    continue;
                var position = top + rockets[i].Velocity * t + gravity * (0.5f * t * t);
                if (t >= BurstAfter)
                {
                    rockets[i].Burst = true;
                    Splash(position, BurstDrops, 2.8f, 1.7f);
                    for (int k = 0; k < 12; k++)
                    {
                        emit.position = position;
                        emit.velocity = Random.insideUnitCircle.normalized * (Random.Range(1.5f, 3f) * scale);
                        emit.startSize = Random.Range(0.12f, 0.22f) * scale;
                        emit.startLifetime = Random.Range(0.4f, 0.7f);
                        emit.startColor = Color.white;
                        emit.rotation = Random.Range(0f, 360f);
                        sparks.Emit(emit, 1);
                    }
                    continue;
                }
                emit.position = position;
                emit.velocity = Vector3.zero;
                emit.startSize = Random.Range(0.16f, 0.22f) * scale;
                emit.startLifetime = 0.25f;
                emit.startColor = Color.Lerp(liquidColor, Color.white, 0.15f);
                droplets.Emit(emit, 1);
            }
        }

        // Брызги по кругу; speed — разлёт в мировых единицах при масштабе 1
        void Splash(Vector3 at, int count, float speed, float size)
        {
            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value * 0.6f) / count * Mathf.PI * 2f;
                emit.position = at;
                emit.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.5f, 0f) * (speed * Random.Range(0.6f, 1.1f) * scale);
                emit.startSize = Random.Range(0.08f, 0.15f) * size * scale;
                emit.startLifetime = Random.Range(0.55f, 0.9f);
                emit.startColor = Random.value < 0.25f ? Color.Lerp(liquidColor, Color.white, 0.45f) : liquidColor;
                droplets.Emit(emit, 1);
            }
        }

        // Пузырьки поднимаются внутри воды от дна к поверхности
        void PlanBubbles(BottleShapeArt shape, Transform body)
        {
            pendingBubbles.Clear();
            float topY = shape.liquidTop + 6f;
            float bottomY = shape.liquidBottom - 4f;
            float rise = (bottomY - topY) * BottleGeometry.UnitSize * scale;
            for (int i = 0; i < 14; i++)
            {
                float y = Mathf.Lerp(bottomY, topY + 20f, Random.value * 0.5f);
                float x = 50f + Random.Range(-1f, 1f) * SafeHalfWidth(shape, y, topY);
                float lifetime = Random.Range(0.7f, 1.1f);
                var emit = new ParticleSystem.EmitParams();
                emit.position = body.TransformPoint(BottleGeometry.ToLocal(new Vector2(x, y)));
                emit.velocity = up * (rise * (y - topY) / (bottomY - topY) / lifetime);
                emit.startSize = Random.Range(3f, 7f) * BottleGeometry.UnitSize * scale;
                emit.startLifetime = lifetime;
                emit.startColor = new Color(1f, 1f, 1f, 0.55f);
                pendingBubbles.Add((Random.Range(0.15f, 1.1f), emit));
            }
        }

        // Полуширина, на которой пузырёк не вылезет из стекла на всём пути вверх
        static float SafeHalfWidth(BottleShapeArt shape, float fromY, float toY)
        {
            float half = 18f;
            if (shape.rowLeft == null)
                return half;
            for (float y = toY; y <= fromY; y += 4f)
            {
                int row = Mathf.Clamp(Mathf.RoundToInt(y - shape.rowsTop), 0, shape.rowLeft.Length - 1);
                half = Mathf.Min(half, Mathf.Min(50f - shape.rowLeft[row], shape.rowRight[row] - 50f) - 6f);
            }
            return Mathf.Max(0f, half);
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        void Build()
        {
            var art = VfxArt.Default;

            var ribbonObject = new GameObject("Ribbon");
            ribbonObject.transform.SetParent(transform, false);
            ribbonMesh = new Mesh { name = "Ribbon", hideFlags = HideFlags.DontSave };
            ribbonMesh.MarkDynamic();
            ribbonObject.AddComponent<MeshFilter>().sharedMesh = ribbonMesh;
            ribbonRenderer = ribbonObject.AddComponent<MeshRenderer>();
            ribbonRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ribbonRenderer.sharedMaterial = TexturedMaterial(art.additiveMaterial, RibbonTexture, "Ribbon");

            var glowObject = new GameObject("Glow");
            glowObject.transform.SetParent(transform, false);
            glow = glowObject.AddComponent<SpriteRenderer>();
            glow.sprite = art.flashSprite;
            glow.sharedMaterial = art.additiveMaterial;

            sparks = CreateParticles("Sparks", TexturedMaterial(art.additiveMaterial, art.sparkSprite.texture, "Sparks"), 160);
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
            var drag = sparks.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 1000f;
            drag.dampen = 0f;
            drag.multiplyDragByParticleVelocity = false;
            drag.drag = 1.5f;

            droplets = CreateParticles("Droplets", TexturedMaterial(art.spriteMaterial, art.dropSprite.texture, "Droplets"), 160);
            var dropletFade = droplets.colorOverLifetime;
            dropletFade.enabled = true;
            var dropletGradient = new Gradient();
            dropletGradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
            dropletFade.color = dropletGradient;
            var dropletSize = droplets.sizeOverLifetime;
            dropletSize.enabled = true;
            dropletSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.5f));

            bubbles = CreateParticles("Bubbles", TexturedMaterial(art.spriteMaterial, art.dropSprite.texture, "Bubbles"), 32);
            // Пузырёк проявляется у дна и тает у поверхности
            var fade = bubbles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            gameObject.SetActive(false);
        }

        ParticleSystem CreateParticles(string objectName, Material material, int max)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return system;
        }

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        static Material TexturedMaterial(Material source, Texture texture, string key)
        {
            if (!Materials.TryGetValue(key, out var material) || material == null)
            {
                material = new Material(source) { name = key + " (instance)", hideFlags = HideFlags.DontSave };
                material.mainTexture = texture;
                Materials[key] = material;
            }
            return material;
        }

        static Texture2D ribbonTexture;

        // Поперёк ленты: яркая середина и мягкий край, премультиплицированная альфа
        static Texture2D RibbonTexture
        {
            get
            {
                if (ribbonTexture != null)
                    return ribbonTexture;
                const int size = 32;
                ribbonTexture = new Texture2D(2, size, TextureFormat.RGBA32, false)
                {
                    name = "Ribbon", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp
                };
                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v)), 0.7f);
                    var c = new Color(a, a, a, a);
                    ribbonTexture.SetPixel(0, y, c);
                    ribbonTexture.SetPixel(1, y, c);
                }
                ribbonTexture.Apply(false, true);
                return ribbonTexture;
            }
        }
    }
}
