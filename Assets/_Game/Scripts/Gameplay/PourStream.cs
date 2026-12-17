using UnityEngine;

namespace BottleSort.Gameplay
{
    // Струя от горлышка до поверхности и пена там, где она входит в воду, — как на видео заказчика:
    // ровная струя (7 px при бутылке 70 px) падает с ускорением и так же обрывается сверху,
    // у поверхности бурлит горка светлых пузырей и изредка подскакивает капля.
    public sealed class PourStream : MonoBehaviour
    {
        const float CssToWorld = 2f / 70f;
        const float StreamWidth = 7f * CssToWorld;
        const float StreamShareOfQuad = 0.8f;
        const float GrowSeconds = 0.12f;
        const float CutSeconds = 0.14f;
        const float DropGravity = 620f;
        const int DropCount = 2;
        const int FoamCount = 7;
        const float FoamGrowSeconds = 0.1f;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int LengthId = Shader.PropertyToID("_Length");
        static readonly int GrowId = Shader.PropertyToID("_Grow");
        static readonly int CutId = Shader.PropertyToID("_Cut");
        static readonly int WidthId = Shader.PropertyToID("_Width");
        static readonly int PeriodId = Shader.PropertyToID("_FlowPeriod");
        static readonly int SpeedId = Shader.PropertyToID("_FlowSpeed");
        static readonly int ThinId = Shader.PropertyToID("_Thin");

        VfxArt art;
        Transform streamQuad;
        MeshRenderer streamRenderer;
        Material material;
        SpriteRenderer[] drops;
        SpriteRenderer[] foam;
        Vector3 top, bottom;
        Color color, splashColor, foamColor;
        float scale = 1f;
        float time;
        float grow, cut;
        float growTime, cutTime;
        float foamShown;
        bool active, ending;
        int sortingOrder;

        public bool IsActive => active;
        public bool HasReachedSurface => active && grow >= 1f;

        public static PourStream Create(Transform parent = null)
        {
            var go = new GameObject("Pour Stream");
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go.AddComponent<PourStream>();
        }

        public int SortingOrder
        {
            get => sortingOrder;
            set
            {
                sortingOrder = value;
                if (streamRenderer == null)
                    return;
                streamRenderer.sortingOrder = value;
                foreach (var f in foam) f.sortingOrder = value + 1;
                foreach (var d in drops) d.sortingOrder = value + 2;
            }
        }

        void Awake() => Build();

        void OnDestroy()
        {
            if (material == null)
                return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }

        // scale — масштаб бутылки, из которой льём: струя и брызги масштабируются вместе с раскладкой
        public void Begin(Color liquid, float bottleScale = 1f)
        {
            Build();
            color = liquid;
            splashColor = Color.Lerp(liquid, Color.white, 0.28f);
            foamColor = Color.Lerp(liquid, Color.white, 0.16f);
            scale = Mathf.Max(0.1f, bottleScale);
            time = 0f;
            grow = Application.isPlaying ? 0f : 1f;
            cut = 0f;
            growTime = cutTime = 0f;
            foamShown = Application.isPlaying ? 0f : 1f;
            active = true;
            ending = false;
            gameObject.SetActive(true);
            material.SetColor(ColorId, color);
            Apply();
        }

        public void SetEndpoints(Vector3 mouth, Vector3 surface)
        {
            top = mouth;
            bottom = new Vector3(mouth.x, Mathf.Min(surface.y, mouth.y - 0.05f), mouth.z);
            if (active)
                Apply();
        }

        public void End()
        {
            if (!active)
                return;
            ending = true;
        }

        // Для статичного кадра (скриншоты, превью): положение анимации пены и капель
        public void SetTime(float seconds)
        {
            time = seconds;
            Apply();
        }

        void Update()
        {
            if (!active)
                return;
            float dt = Time.deltaTime;
            time += dt;
            // Падает с ускорением, как настоящая струя: путь растёт как квадрат времени
            growTime += dt;
            grow = Mathf.Min(1f, Sq(growTime / GrowSeconds));
            // Пена вырастает, пока льётся, и опадает, когда хвост струи ушёл в воду
            bool feeding = grow >= 1f && cut < 1f;
            foamShown = Mathf.MoveTowards(foamShown, feeding && !(ending && cut > 0.6f) ? 1f : 0f, dt / FoamGrowSeconds);
            if (ending)
            {
                cutTime += dt;
                cut = Mathf.Min(1f, Sq(cutTime / CutSeconds));
                if (cut >= 1f && foamShown <= 0f)
                {
                    active = false;
                    gameObject.SetActive(false);
                    return;
                }
            }
            Apply();
        }

        void Apply()
        {
            float length = Mathf.Max(0.05f, top.y - bottom.y);
            float quadWidth = StreamWidth * scale / StreamShareOfQuad;
            streamQuad.position = top;
            streamQuad.rotation = Quaternion.identity;
            streamQuad.localScale = new Vector3(quadWidth, length, 1f);
            material.SetFloat(LengthId, length);
            material.SetFloat(GrowId, grow);
            material.SetFloat(CutId, cut);
            material.SetFloat(WidthId, StreamShareOfQuad);
            material.SetFloat(PeriodId, 24f * CssToWorld * scale);
            material.SetFloat(SpeedId, 24f * CssToWorld * scale / 0.28f);
            material.SetFloat(ThinId, ending ? Mathf.Clamp01(cutTime / CutSeconds) : 0f);

            // Горка пузырей: середина выше, края ниже, каждый пузырь дышит в своём ритме
            float foamEase = EaseOut(foamShown);
            for (int i = 0; i < foam.Length; i++)
            {
                var f = foam[i];
                f.enabled = foamShown > 0.01f;
                if (!f.enabled)
                    continue;
                float across = (i + 0.5f) / foam.Length * 2f - 1f;
                float wobble = Mathf.Sin(time * (9f + 5f * Hash(i, 3)) + 6.28f * Hash(i, 4));
                float x = across * 8.5f + wobble * 0.8f;
                float y = (1f - across * across) * 2.6f + 0.6f + wobble * 0.5f;
                float size = Mathf.Lerp(5f, 7.5f, Hash(i, 5)) * (1f - 0.35f * Mathf.Abs(across)) * (1f + 0.1f * wobble);
                f.transform.position = bottom + new Vector3(x, y, 0f) * (CssToWorld * scale) + new Vector3(0f, 0f, -0.01f);
                f.transform.localScale = Vector3.one * (size / 4f) * scale * foamEase;
                var c = i % 2 == 0 ? foamColor : Color.Lerp(foamColor, color, 0.5f);
                f.color = new Color(c.r, c.g, c.b, foamEase);
            }

            // Изредка из пены подскакивает капля и падает обратно
            bool splashing = grow >= 1f && cut <= 0f;
            for (int i = 0; i < drops.Length; i++)
            {
                float seconds = 0.4f + 0.15f * Hash(i, 0);
                float cycleTime = time + seconds * i / drops.Length;
                int cycle = Mathf.FloorToInt(cycleTime / seconds);
                float t = cycleTime - cycle * seconds;
                var velocity = new Vector2(Mathf.Lerp(-22f, 22f, Hash(i, cycle)), Mathf.Lerp(35f, 55f, Hash(i, cycle + 7)));
                float size = Mathf.Lerp(2.2f, 3f, Hash(i, cycle + 13));
                PlaceDrop(drops[i], splashing && Hash(i, cycle + 21) < 0.7f, velocity, t, t / seconds, size, false);
            }
        }

        // Капля по дуге: скорость в px/с при бутылке шириной 70 px, падает обратно в воду
        void PlaceDrop(SpriteRenderer drop, bool visible, Vector2 velocity, float t, float life, float size, bool white)
        {
            var offset = new Vector2(velocity.x * t, velocity.y * t - 0.5f * DropGravity * t * t);
            drop.enabled = visible && offset.y > -2f;
            if (!drop.enabled)
                return;
            drop.transform.position = bottom + (Vector3)(offset * CssToWorld * scale) + new Vector3(0f, 0.02f * scale, -0.02f);
            drop.transform.localScale = Vector3.one * (size / 4f) * scale * Mathf.Lerp(1f, 0.6f, life);
            float a = life < 0.12f ? life / 0.12f : Mathf.Clamp01(1f - (life - 0.55f) / 0.45f);
            var c = white ? Color.white : splashColor;
            drop.color = new Color(c.r, c.g, c.b, a);
        }

        static float Sq(float t) => Mathf.Clamp01(t) * Mathf.Clamp01(t);

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        static float Hash(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }

        void Build()
        {
            if (streamRenderer != null)
                return;
            art = VfxArt.Default;

            var quadObject = new GameObject("Stream");
            streamQuad = quadObject.transform;
            streamQuad.SetParent(transform, false);
            quadObject.AddComponent<MeshFilter>().sharedMesh = StreamMesh;
            streamRenderer = quadObject.AddComponent<MeshRenderer>();
            streamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            material = new Material(art.streamShader) { name = "Pour Stream (instance)", hideFlags = HideFlags.DontSave };
            streamRenderer.sharedMaterial = material;

            foam = new SpriteRenderer[FoamCount];
            for (int i = 0; i < foam.Length; i++)
                foam[i] = CreateSprite("Foam", art.dropSprite);
            drops = new SpriteRenderer[DropCount];
            for (int i = 0; i < drops.Length; i++)
                drops[i] = CreateSprite("Drop", art.dropSprite);

            SortingOrder = sortingOrder;
            gameObject.SetActive(active);
        }

        SpriteRenderer CreateSprite(string objectName, Sprite sprite)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = art.spriteMaterial;
            return r;
        }

        static Mesh streamMesh;

        // Квад от 0 вниз до -1: верх в позиции горлышка, длину задаёт масштаб по Y
        static Mesh StreamMesh
        {
            get
            {
                if (streamMesh != null)
                    return streamMesh;
                streamMesh = new Mesh { name = "Stream quad", hideFlags = HideFlags.DontSave };
                streamMesh.vertices = new[] { new Vector3(-0.5f, -1f), new Vector3(0.5f, -1f), new Vector3(-0.5f, 0f), new Vector3(0.5f, 0f) };
                streamMesh.uv = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
                streamMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                streamMesh.RecalculateBounds();
                return streamMesh;
            }
        }
    }
}
