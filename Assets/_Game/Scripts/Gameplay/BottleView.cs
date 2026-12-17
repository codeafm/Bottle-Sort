using System.Collections.Generic;
using BottleSort.Core;
using UnityEngine;

namespace BottleSort.Gameplay
{
    public enum BottleVisualState
    {
        Normal,
        Selected,
        Hint,
        Completed
    }

    // Вид одной бутылки. Позиция объекта — точка, где дно стоит на полке; масштаб задаёт раскладка.
    // Всё рисуется одним квадом с шейдером BottleSort/Bottle, замок — отдельным спрайтом поверх.
    // У фигурки спасения внутри ещё котик (RescueCat), а стекло спереди — отдельный спрайт над ним.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed partial class BottleView : MonoBehaviour
    {
        public const int MaxLayers = 10;
        public const float LayerStepSeconds = 0.3f;
        const float SelectedLift = 0.63f;

        static readonly Color SelectedGlow = new Color(53 / 255f, 244 / 255f, 1f, 1f);
        static readonly Color HintGlow = new Color(1f, 200 / 255f, 61 / 255f, 1f);
        // Собранную бутылку отмечает пробка, свечение вокруг уже не нужно
        static readonly Color CompletedGlow = new Color(1f, 236 / 255f, 150 / 255f, 0f);
        // Пробка падает, когда водяной салют BottleBurst разлетелся над горлышком
        public const float CorkDelaySeconds = 0.9f;
        const float CorkFallSeconds = 0.22f;
        const float CorkSettleSeconds = 0.2f;
        const float CorkDropHeight = 40f;

        static readonly int BackTexId = Shader.PropertyToID("_BackTex");
        static readonly int FrontTexId = Shader.PropertyToID("_FrontTex");
        static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
        static readonly int GlyphTexId = Shader.PropertyToID("_GlyphTex");
        static readonly int FillId = Shader.PropertyToID("_Fill");
        static readonly int CapacityId = Shader.PropertyToID("_Capacity");
        static readonly int HiddenId = Shader.PropertyToID("_Hidden");
        static readonly int LiquidTopId = Shader.PropertyToID("_LiquidTop");
        static readonly int LiquidBottomId = Shader.PropertyToID("_LiquidBottom");
        static readonly int GlowId = Shader.PropertyToID("_GlowColor");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int IceId = Shader.PropertyToID("_Ice");
        static readonly int IceTurnsId = Shader.PropertyToID("_IceTurns");
        static readonly int ClothPullId = Shader.PropertyToID("_Pull");
        static readonly int ClothCountId = Shader.PropertyToID("_Count");
        static readonly int ClothShapeId = Shader.PropertyToID("_Shape");
        static readonly int ClothBadgeId = Shader.PropertyToID("_Badge");
        static readonly int ClothMaskAreaId = Shader.PropertyToID("_MaskArea");
        // Квад накидки выше бутылки: её сдёргивают вверх, и она улетает далеко за горлышко
        static readonly Rect ClothArea = new Rect(-40f, -320f, 180f, 580f);
        const float ClothPullSeconds = 0.95f;
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int AreaId = Shader.PropertyToID("_Area");
        static readonly int ToneXId = Shader.PropertyToID("_ToneX");
        static readonly int ToneNeckId = Shader.PropertyToID("_ToneNeck");
        static readonly int[] EdgesIds = { Shader.PropertyToID("_Edges0"), Shader.PropertyToID("_Edges1"), Shader.PropertyToID("_Edges2") };
        static readonly int GhostId = Shader.PropertyToID("_Ghost");
        static readonly int FrontAlphaId = Shader.PropertyToID("_FrontAlpha");
        static readonly int UpId = Shader.PropertyToID("_Up");
        static readonly int LevelPlaneId = Shader.PropertyToID("_LevelPlane");
        static readonly int WaveId = Shader.PropertyToID("_Wave");
        static readonly int[] ColorIds =
        {
            Shader.PropertyToID("_Color0"), Shader.PropertyToID("_Color1"), Shader.PropertyToID("_Color2"),
            Shader.PropertyToID("_Color3"), Shader.PropertyToID("_Color4"), Shader.PropertyToID("_Color5"),
            Shader.PropertyToID("_Color6"), Shader.PropertyToID("_Color7"), Shader.PropertyToID("_Color8"),
            Shader.PropertyToID("_Color9")
        };

        static readonly Dictionary<Rect, Mesh> Quads = new Dictionary<Rect, Mesh>();

        [SerializeField] VfxArt art;
        [SerializeField] string shape = BottleShapeIds.Classic;
        [SerializeField] int capacity = 4;
        readonly float[] layerEdges = new float[MaxLayers + 1];
        readonly float[] planeEdges = new float[MaxLayers + 1];
        BottleShapeArt edgesShape;
        int edgesCapacity;
        [SerializeField] List<int> colors = new List<int>();
        [SerializeField] int hidden;
        [SerializeField] int frozen;
        [SerializeField] int cloth;
        [SerializeField] bool locked;
        [SerializeField] int lockColor = Palette.AnyColor;
        [SerializeField] int tint = Palette.AnyColor;
        // Рецепт фигурки снизу вверх: ещё не налитые слои видны бледными полосами
        [SerializeField] List<int> recipe = new List<int>();
        [SerializeField] BottleVisualState state;
        [SerializeField] int sortingOrder;

        Transform body;
        MeshFilter glassFilter;
        MeshRenderer glassRenderer;
        SpriteRenderer frontRenderer;
        Sprite frontSprite;
        RescueCat rescue;
        SpriteRenderer lockRenderer;
        SpriteRenderer iceRenderer;
        SpriteRenderer gemRenderer;
        SpriteRenderer corkRenderer;
        float corkTime = -1f;
        Material material;
        BottleShapeArt shapeArt;

        float fill;
        readonly Queue<float> fillSteps = new Queue<float>();
        float stepFrom, stepTo, stepTime = -1f;
        float stepSeconds = LayerStepSeconds;
        List<int> pendingColors;

        float hiddenShown;
        float iceShown;
        // 0 — накидка на бутылке, 1 — её уже сдёрнули
        float clothPull = 1f;
        int clothCountShown = 1;
        MeshRenderer clothRenderer;
        Material clothMaterial;
        float lockShown;
        Color glowShown;
        float lift;
        float liftFrom, liftTime = -1f;
        float shakeTime = -1f;
        float alpha = 1f;
        bool externalMotion;

        // Вода плещется от разгона и торможения бутылки и успокаивается за пару секунд; в покое неподвижна.
        // surfaceAngle — наклон нормали поверхности в мире (вправо — плюс), wave — горб/ямка посередине, в единицах макета.
        const float SloshStiffness = 158f;
        const float SloshDamping = 3.2f;
        const float SloshGravity = 1500f;
        const float WaveStiffness = 230f;
        const float WaveDamping = 4.6f;
        const float WavePerAcceleration = 6f;
        float surfaceAngle, surfaceSpin;
        float wave, waveSpeed;
        Vector3 lastCenter, lastVelocity;
        bool hasLastCenter;

        public Transform Body
        {
            get
            {
                EnsureBuilt();
                return body;
            }
        }

        public string Shape => shape;
        public int Capacity => capacity;
        public int LayerCount => colors.Count;
        public IReadOnlyList<int> Colors => colors;
        public BottleVisualState State => state;
        public int HiddenCount => hidden;
        public int FrozenTurns => frozen;
        public bool IsLocked => locked;
        public int LockColor => lockColor;
        public bool IsAnimating => stepTime >= 0f || fillSteps.Count > 0 || liftTime >= 0f || shakeTime >= 0f;
        public IReadOnlyList<int> Recipe => recipe;
        public float FillShown => fill;

        // Толчок воде: струя бьёт в поверхность или бутылку подняли
        public void Disturb(float waveKick, float spinKick = 0f)
        {
            if (!Application.isPlaying)
                return;
            waveSpeed += waveKick;
            surfaceSpin += spinKick;
        }

        // Наклон (градусы по модулю), при котором вода сейчас доходит до горлышка
        public float PourAngle(bool tiltRight, float minDegrees, float maxDegrees)
        {
            EnsureBuilt();
            return LiquidTilt.AngleToMouth(shapeArt, LevelHeight(fill), tiltRight, minDegrees, maxDegrees);
        }

        public bool IsFigure
        {
            get
            {
                EnsureBuilt();
                return shapeArt != null && shapeArt.isFigure;
            }
        }

        // Ширина коробки viewBox, которую раскладка отводит под форму: 100 у бутылок, 200 у фигурок
        public float BoxWidth
        {
            get
            {
                EnsureBuilt();
                return shapeArt != null && shapeArt.boxWidth > 0f ? shapeArt.boxWidth : 100f;
            }
        }

        public bool IsRescuing => rescue != null && rescue.IsJumping;
        public bool IsCatInside => rescue != null && rescue.gameObject.activeSelf && rescue.IsSitting;
        public float RescueTimeLeft => rescue != null ? rescue.JumpTimeLeft : 0f;

        // Контур стекла с ручками и носиками, в локальных координатах при масштабе 1 — для раскладки
        public Rect LocalOutline
        {
            get
            {
                EnsureBuilt();
                return BottleGeometry.ToLocal(shapeArt.outline);
            }
        }

        public Vector2 Size
        {
            get
            {
                var outline = LocalOutline;
                var scale = transform.lossyScale;
                return new Vector2(outline.width * Mathf.Abs(scale.x), outline.height * Mathf.Abs(scale.y));
            }
        }

        public float LayerHeight
        {
            get
            {
                EnsureBuilt();
                // Самый тонкий слой: у круглой колбы слои в шаре ниже, чем в горле
                RebuildEdges();
                float thinnest = float.MaxValue;
                for (int k = 0; k < capacity; k++)
                    thinnest = Mathf.Min(thinnest, layerEdges[k + 1] - layerEdges[k]);
                return thinnest * BottleGeometry.UnitSize * Mathf.Abs(transform.lossyScale.y);
            }
        }

        // Откуда течёт струя: верх горлышка, следует за наклоном
        public Vector3 MouthPosition
        {
            get
            {
                EnsureBuilt();
                return body.TransformPoint(BottleGeometry.ToLocal(shapeArt.mouth));
            }
        }

        // Центр текущей поверхности жидкости — куда бьёт струя
        public Vector3 SurfacePosition
        {
            get
            {
                EnsureBuilt();
                return body.TransformPoint(new Vector2(0f, BottleGeometry.ToLocalY(shapeArt.liquidBottom - LevelHeight(fill))));
            }
        }

        // Точка вращения при наклоне: середина бутылки
        public Vector3 LocalPivot
        {
            get
            {
                EnsureBuilt();
                return BottleGeometry.ToLocal(shapeArt.outline.center);
            }
        }

        public int SortingOrder
        {
            get => sortingOrder;
            set
            {
                sortingOrder = value;
                if (glassRenderer == null)
                    return;
                glassRenderer.sortingOrder = value;
                lockRenderer.sortingOrder = value + 1;
                iceRenderer.sortingOrder = value + 1;
                gemRenderer.sortingOrder = value + 2;
                corkRenderer.sortingOrder = value + 3;
                if (frontRenderer != null)
                    frontRenderer.sortingOrder = value + 6;
                if (clothRenderer != null)
                    clothRenderer.sortingOrder = value + 5;
                if (rescue != null)
                    rescue.SortingOrder = value;
            }
        }

        public float Alpha
        {
            get => alpha;
            set
            {
                alpha = Mathf.Clamp01(value);
                ApplyLook();
            }
        }

        void OnEnable()
        {
            EnsureBuilt();
            SnapAll();
        }

        void OnDisable()
        {
            if (!Application.isPlaying && body != null)
            {
                DestroyImmediate(body.gameObject);
                body = null;
                frontRenderer = null;
                rescue = null;
                shapeArt = null;
            }
        }

        void OnDestroy()
        {
            Discard(material);
            Discard(clothMaterial);
            Discard(frontSprite);
        }

        static void Discard(Object target)
        {
            if (target == null)
                return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }

        void OnValidate()
        {
            capacity = Mathf.Clamp(capacity, 1, MaxLayers);
            if (body != null)
            {
                ApplyShape();
                SnapAll();
            }
        }

        public void SetShape(string shapeId)
        {
            shape = string.IsNullOrEmpty(shapeId) ? BottleShapeIds.Classic : shapeId;
            EnsureBuilt();
            ApplyShape();
            ApplyLook();
        }

        // Цвета — индексы Palette снизу вверх. Без анимации: для начала уровня, отмены, «Заново».
        public void SetLayers(IReadOnlyList<int> layerColors, int layerCapacity, int hiddenCount = 0)
        {
            capacity = Mathf.Clamp(layerCapacity, 1, MaxLayers);
            CopyColors(layerColors, colors);
            hidden = Mathf.Clamp(hiddenCount, 0, colors.Count);
            fillSteps.Clear();
            stepTime = -1f;
            pendingColors = null;
            fill = colors.Count;
            hiddenShown = hidden;
            EnsureBuilt();
            ApplyShape();
            if (rescue != null)
                rescue.SetFull(colors.Count >= capacity);
            ApplyLook();
        }

        // null или пусто — обычная бутылка без рецепта
        public void SetRecipe(IReadOnlyList<int> recipeColors)
        {
            CopyColors(recipeColors, recipe);
            ApplyLook();
        }

        // Плавно доводит уровень до нового набора слоёв, по слою за LayerStepSeconds, как в макете.
        // Возвращает длительность. Скрытые слои, которые открылись, проявляются в конце.
        public float AnimateLevelChange(IReadOnlyList<int> layerColors, int hiddenCount, float secondsPerLayer = LayerStepSeconds)
        {
            EnsureBuilt();
            if (pipette && Application.isPlaying && pipetteRenderer != null && layerColors.Count < colors.Count && colors.Count > 0)
                PlaySqueeze(colors[colors.Count - 1]);
            var next = new List<int>();
            CopyColors(layerColors, next);
            float target = next.Count;
            float from = stepTime >= 0f ? stepTo : fill;
            fillSteps.Clear();

            if (next.Count >= colors.Count)
            {
                colors.Clear();
                colors.AddRange(next);
                pendingColors = null;
            }
            else
                pendingColors = next;

            int steps = Mathf.CeilToInt(Mathf.Abs(target - from) - 0.001f);
            float direction = Mathf.Sign(target - from);
            for (int i = 1; i <= steps; i++)
                fillSteps.Enqueue(i == steps ? target : from + direction * i);

            stepSeconds = Mathf.Max(0.05f, secondsPerLayer);
            hidden = Mathf.Clamp(hiddenCount, 0, next.Count);
            if (hidden > hiddenShown)
                hiddenShown = hidden;

            if (!Application.isPlaying)
            {
                SnapAll();
                return 0f;
            }
            return steps * stepSeconds;
        }

        public void SetHidden(int hiddenCount)
        {
            hidden = Mathf.Clamp(hiddenCount, 0, colors.Count);
            if (hidden > hiddenShown || !Application.isPlaying)
                hiddenShown = hidden;
            ApplyLook();
        }

        // 0 — льда нет. Уменьшение до нуля тает плавно.
        public void SetFrozen(int turns)
        {
            bool thawed = frozen > 0 && turns <= 0 && Application.isPlaying && iceRenderer != null;
            // Каждый ход гипс и камень вздрагивают и осыпаются крошкой, лёд просто трескается.
            if (turns > 0 && turns < frozen && Application.isPlaying && iceRenderer != null && (sealedLook || TrapArt.StoneMode))
            {
                Shake();
                var chips = sealedLook ? TrapArt.IceBurst : TrapArt.StoneBurst;
                if (chips != null)
                    StartCoroutine(Burst(chips, iceRenderer.transform.localPosition, TrapArt.IceWidth * 0.8f, 0.4f, false));
            }
            frozen = Mathf.Max(0, turns);
            if (thawed)
            {
                var burst = TrapArt.StoneMode && !sealedLook ? TrapArt.StoneBurst : TrapArt.IceBurst;
                if (burst != null)
                    StartCoroutine(Burst(burst, iceRenderer.transform.localPosition, TrapArt.IceWidth * 1.3f, 0.6f));
            }
            if (frozen > 0 || !Application.isPlaying)
                iceShown = frozen > 0 ? 1f : 0f;
            ApplyLook();
        }

        // 0 — ткани нет. Когда счётчик доходит до нуля, ткань съезжает вверх и исчезает.
        public void SetCloth(int bottlesLeft)
        {
            bool wasCovered = cloth > 0;
            int before = cloth;
            cloth = Mathf.Max(0, bottlesLeft);
            bool crate = TrapArt.CrateMode && TrapArt.Crate != null && shapeArt != null && Application.isPlaying && body != null;
            if (crate && cloth > 0 && cloth < before && crateRenderer != null && TrapArt.CrateBurst != null)
            {
                Shake();
                StartCoroutine(Burst(TrapArt.CrateBurst, crateRenderer.transform.localPosition, shapeArt.outline.width * 1.2f * BottleGeometry.UnitSize, 0.45f, false));
            }
            if (crate && cloth == 0 && wasCovered && crateRenderer != null && TrapArt.CrateBurst != null)
                StartCoroutine(Burst(TrapArt.CrateBurst, crateRenderer.transform.localPosition, shapeArt.outline.width * 2.4f * BottleGeometry.UnitSize, 0.7f));
            if (cloth > 0)
            {
                clothPull = 0f;
                clothCountShown = cloth;
            }
            else if (wasCovered && Application.isPlaying && body != null)
            {
                clothPull = 0.001f;
                BottleBurst.Play(this, new Color(0.96f, 0.75f, 0.32f));
            }
            else if (!wasCovered || !Application.isPlaying)
                clothPull = 1f;
            ApplyLook();
        }

        // Кадр из середины «сдёргивания» для превью и скриншотов
        public void PoseClothForPreview(int bottlesLeft, float pull)
        {
            cloth = 0;
            clothCountShown = Mathf.Max(1, bottlesLeft);
            clothPull = Mathf.Clamp01(pull);
            ApplyLook();
        }

        public void SetLocked(bool isLocked, int color = Palette.AnyColor)
        {
            if (locked && !isLocked && Application.isPlaying && lockRenderer != null)
            {
                if (sealedLook && lockColor >= 0 && TrapArt.CocoonBurst != null)
                    StartCoroutine(Burst(TrapArt.CocoonBurst, lockRenderer.transform.localPosition, TrapArt.IceWidth * 1.4f, 0.6f));
                else if (TrapArt.SparkleRing != null)
                    StartCoroutine(UnlockBurst());
            }
            locked = isLocked;
            lockColor = color;
            if (locked || !Application.isPlaying)
                lockShown = locked ? 1f : 0f;
            ApplyLook();
        }

        // Замок слетел: золотое кольцо искр расходится и гаснет.
        System.Collections.IEnumerator UnlockBurst()
        {
            var ring = CreateSprite("UnlockRing", TrapArt.SparkleRing, HideFlags.DontSave);
            ring.transform.localPosition = lockRenderer.transform.localPosition;
            ring.sortingOrder = sortingOrder + 4;
            ring.enabled = true;
            float baseScale = TrapArt.LockWidth / Mathf.Max(0.01f, ring.sprite.bounds.size.x);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
            {
                float k = 1f - (1f - t) * (1f - t);
                ring.transform.localScale = Vector3.one * baseScale * Mathf.Lerp(0.5f, 1.5f, k);
                ring.color = new Color(1f, 1f, 1f, 1f - t);
                yield return null;
            }
            Destroy(ring.gameObject);
        }

        // Тонированная бутылка: стекло цвета, который она принимает. Palette.AnyColor — обычное стекло.
        public void SetTint(int acceptColor)
        {
            tint = acceptColor;
            ApplyLook();
        }

        public void SetState(BottleVisualState visualState, bool instant = false)
        {
            if (state == visualState && !instant)
                return;
            state = visualState;
            liftFrom = lift;
            liftTime = instant || !Application.isPlaying ? -1f : 0f;
            // Подняли или поставили — вода чуть качнётся в случайную сторону, чтобы движение было живым
            if (liftTime >= 0f && (visualState == BottleVisualState.Selected || liftFrom > 0.01f))
            {
                surfaceSpin += Random.Range(1.7f, 2.3f) * (Random.value < 0.5f ? -1f : 1f);
                // Подняли — вода проседает посередине, поставили — подскакивает
                waveSpeed += visualState == BottleVisualState.Selected ? -45f : 40f;
            }
            if (liftTime < 0f)
            {
                lift = TargetLift;
                glowShown = TargetGlow;
            }
            ApplyLook();
            ApplyBodyPose();
        }

        public void Show(Bottle bottle)
        {
            shape = bottle.Shape;
            var layerColors = new int[bottle.Count];
            for (int i = 0; i < bottle.Count; i++)
                layerColors[i] = bottle[i];
            recipe.Clear();
            if (bottle.Recipe != null)
                foreach (byte color in bottle.Recipe)
                    recipe.Add(color);
            sealedLook = bottle.IsSealed;
            SetLayers(layerColors, bottle.Capacity, bottle.HiddenCount);
            SetFrozen(bottle.FrozenTurns);
            SetCloth(bottle.ClothLeft);
            SetLocked(bottle.IsLocked, bottle.LockColor);
            SetTint(bottle.AcceptColor);
            SetPipette(bottle.PourLimit > 0);
            SetStones(bottle.Stones);
            SetFuse(bottle.Exploded ? 0 : bottle.Fuse);
        }

        // Пипетка на горлышке: из такой бутылки льётся один слой за ход. Когда бутылка льёт,
        // груша сжимается и брызгает каплями того цвета, что вылился.
        bool pipette;
        SpriteRenderer pipetteRenderer;
        SpriteRenderer pipetteBadge;
        TMPro.TextMeshPro pipetteCount;
        float squeezeTime = -1f;

        public void SetPipette(bool on)
        {
            pipette = on;
            ApplyPipette();
        }

        void ApplyPipette()
        {
            var cap = TrapArt.PipetteCap;
            bool show = pipette && cap != null && shapeArt != null && !shapeArt.isFigure && state != BottleVisualState.Completed && body != null;
            if (!show)
            {
                if (pipetteRenderer != null)
                {
                    pipetteRenderer.enabled = false;
                    pipetteBadge.enabled = false;
                    pipetteCount.enabled = false;
                }
                return;
            }
            if (pipetteRenderer == null)
            {
                var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
                pipetteRenderer = CreateSprite("Pipette", cap, hide);
                pipetteBadge = CreateSprite("PipetteBadge", TrapArt.Badge, hide);
                var label = new GameObject("PipetteCount") { hideFlags = hide };
                label.transform.SetParent(pipetteBadge.transform, false);
                pipetteCount = label.AddComponent<TMPro.TextMeshPro>();
                pipetteCount.alignment = TMPro.TextAlignmentOptions.Center;
                pipetteCount.fontStyle = TMPro.FontStyles.Bold;
                pipetteCount.color = Color.white;
                pipetteCount.outlineColor = new Color32(120, 60, 0, 255);
                pipetteCount.outlineWidth = 0.3f;
                pipetteCount.rectTransform.sizeDelta = new Vector2(2f, 1f);
                pipetteCount.text = "1";
            }

            bool squeezed = squeezeTime >= 0f && squeezeTime < 0.32f && TrapArt.PipetteSqueezed != null;
            var sprite = squeezed ? TrapArt.PipetteSqueezed : cap;
            float width = BottleCork.WidthFor(shapeArt) * 1.7f * BottleGeometry.UnitSize;
            float scale = width / Mathf.Max(0.01f, cap.bounds.size.x);
            // Носик уходит в горлышко, кольцо ложится на край. У сжатой груши низ тот же, поэтому ровняем по низу.
            float bottom = BottleGeometry.ToLocalY(shapeArt.mouth.y) - cap.bounds.size.y * scale * 0.6f;
            float puff = squeezeTime >= 0.32f && squeezeTime < 0.6f ? Mathf.Sin((squeezeTime - 0.32f) / 0.28f * Mathf.PI) * 0.08f : 0f;
            pipetteRenderer.sprite = sprite;
            pipetteRenderer.transform.localScale = new Vector3(scale * (1f + (squeezed ? 0.06f : 0f) - puff * 0.5f), scale * (1f + puff), 1f);
            pipetteRenderer.transform.localPosition = new Vector3(0f, bottom + sprite.bounds.size.y * scale * 0.5f, 0f);
            pipetteRenderer.sortingOrder = sortingOrder + 7;
            pipetteRenderer.color = new Color(1f, 1f, 1f, alpha);
            pipetteRenderer.enabled = true;

            pipetteBadge.enabled = pipetteCount.enabled = TrapArt.Badge != null;
            if (!pipetteBadge.enabled)
                return;
            float badgeWidth = width * 0.75f;
            float badgeScale = badgeWidth / Mathf.Max(0.01f, TrapArt.Badge.bounds.size.x);
            pipetteBadge.transform.localScale = Vector3.one * badgeScale;
            pipetteBadge.transform.localPosition = new Vector3(width * 0.7f, bottom + cap.bounds.size.y * scale * 0.82f, 0f);
            pipetteBadge.sortingOrder = sortingOrder + 8;
            pipetteBadge.color = new Color(1f, 1f, 1f, alpha);
            pipetteCount.fontSize = 6f * badgeWidth / 1.4f;
            pipetteCount.sortingOrder = sortingOrder + 9;
            pipetteCount.transform.localScale = Vector3.one / Mathf.Max(0.0001f, badgeScale);
            pipetteCount.color = new Color(1f, 1f, 1f, alpha);
        }

        void PlaySqueeze(int color)
        {
            squeezeTime = 0f;
            ApplyPipette();
            var tip = new Vector3(0f, BottleGeometry.ToLocalY(shapeArt.mouth.y) + 0.1f, 0f);
            var tint = LiquidPalette.Get(color);
            float width = BottleCork.WidthFor(shapeArt) * BottleGeometry.UnitSize;
            if (TrapArt.DropSplash != null)
                StartCoroutine(Burst(TrapArt.DropSplash, tip, width * 3f, 0.5f, false, tint));
            if (TrapArt.Drop != null)
                StartCoroutine(Burst(TrapArt.Drop, tip, width * 0.7f, 0.45f, false, tint));
        }

        // Короткое покачивание при ошибочном ходе. Резкая тряска из макета выглядела как дрожание.
        public void Shake()
        {
            shakeTime = Application.isPlaying ? 0f : -1f;
        }

        // У фигурки вместо вспышки котик выпрыгивает из горлышка
        public void PlayCompleted()
        {
            SetState(BottleVisualState.Completed);
            corkTime = Application.isPlaying ? 0f : -1f;
            ApplyCork();
            if (rescue != null && rescue.gameObject.activeSelf)
                rescue.Jump();
            else if (Application.isPlaying && colors.Count > 0)
                BottleBurst.Play(this, LiquidPalette.Get(colors[colors.Count - 1]));
        }

        // Пока идёт переливание, телом бутылки управляет PourAnimator
        public void BeginExternalMotion()
        {
            externalMotion = true;
            shakeTime = -1f;
        }

        public void EndExternalMotion()
        {
            externalMotion = false;
            ApplyBodyPose();
        }

        void Update()
        {
            if (body == null)
                return;
            if (!Application.isPlaying)
            {
                SnapAll();
                return;
            }

            float dt = Time.deltaTime;
            UpdateLevel(dt);

            if (hiddenShown > hidden && stepTime < 0f && fillSteps.Count == 0)
                hiddenShown = Mathf.MoveTowards(hiddenShown, hidden, dt / 0.3f);

            UpdateSlosh(dt);
            iceShown = Mathf.MoveTowards(iceShown, frozen > 0 ? 1f : 0f, dt / 0.35f);
            if (cloth == 0 && clothPull < 1f)
                clothPull = Mathf.MoveTowards(clothPull, 1f, dt / ClothPullSeconds);
            lockShown = Mathf.MoveTowards(lockShown, locked ? 1f : 0f, dt / 0.3f);
            glowShown = Color.Lerp(glowShown, TargetGlow, 1f - Mathf.Exp(-dt * 18f));

            if (squeezeTime >= 0f)
            {
                squeezeTime += dt;
                if (squeezeTime > 0.6f)
                    squeezeTime = -1f;
                ApplyPipette();
            }

            if (corkTime >= 0f)
            {
                float landAt = CorkDelaySeconds + CorkFallSeconds;
                if (corkTime < landAt && corkTime + dt >= landAt && BottleCork.Fits(shapeArt))
                    GameEvents.RaiseCorkLanded();
                corkTime += dt;
                if (corkTime >= CorkDelaySeconds + CorkFallSeconds + CorkSettleSeconds)
                    corkTime = -1f;
                ApplyCork();
            }

            if (liftTime >= 0f)
            {
                liftTime += dt;
                float t = Mathf.Clamp01(liftTime / 0.22f);
                lift = Mathf.LerpUnclamped(liftFrom, TargetLift, Ease.Overshoot.Evaluate(t));
                if (t >= 1f)
                    liftTime = -1f;
            }

            if (shakeTime >= 0f)
            {
                shakeTime += dt;
                if (shakeTime >= ShakeSeconds)
                    shakeTime = -1f;
            }

            ApplyLook();
            ApplyBodyPose();
        }

        void UpdateLevel(float dt)
        {
            if (stepTime < 0f && fillSteps.Count > 0)
            {
                stepFrom = fill;
                stepTo = fillSteps.Dequeue();
                stepTime = 0f;
            }
            if (stepTime < 0f)
                return;

            stepTime += dt;
            // Струя льёт ровно, поэтому и уровень идёт равномерно, без рывка на каждом слое
            fill = Mathf.Lerp(stepFrom, stepTo, Mathf.Clamp01(stepTime / stepSeconds));
            if (stepTime >= stepSeconds)
            {
                fill = stepTo;
                stepTime = -1f;
                if (fillSteps.Count == 0 && pendingColors != null)
                {
                    colors.Clear();
                    colors.AddRange(pendingColors);
                    pendingColors = null;
                }
                // Над полной фигуркой котику уже негде сидеть, он выпрыгивает сразу, не дожидаясь конца налива
                if (fillSteps.Count == 0 && fill >= capacity && rescue != null && rescue.gameObject.activeSelf)
                    rescue.Jump();
            }
        }

        // Пробка падает сверху с ускорением и, ударившись о горлышко, чуть сплющивается
        void ApplyCork()
        {
            if (corkRenderer == null || shapeArt == null)
                return;
            bool show = state == BottleVisualState.Completed && BottleCork.Fits(shapeArt) && (corkTime < 0f || corkTime >= CorkDelaySeconds);
            corkRenderer.enabled = show;
            if (!show)
                return;

            float drop = 0f, squash = 0f;
            if (corkTime >= 0f)
            {
                float t = corkTime - CorkDelaySeconds;
                if (t < CorkFallSeconds)
                {
                    float k = t / CorkFallSeconds;
                    drop = CorkDropHeight * (1f - k * k);
                }
                else
                    squash = Mathf.Sin(Mathf.Clamp01((t - CorkFallSeconds) / CorkSettleSeconds) * Mathf.PI) * (1f - (t - CorkFallSeconds) / CorkSettleSeconds);
            }
            float width = BottleCork.WidthFor(shapeArt) * BottleGeometry.UnitSize;
            var mouth = BottleGeometry.ToLocal(shapeArt.mouth + new Vector2(0f, 2f - drop));
            corkRenderer.transform.localPosition = new Vector3(mouth.x, mouth.y, 0f);
            corkRenderer.transform.localScale = new Vector3(width * (1f + 0.14f * squash), width * (1f - 0.2f * squash), 1f);
            float fadeIn = corkTime >= 0f ? Mathf.Clamp01((corkTime - CorkDelaySeconds) / 0.06f) : 1f;
            corkRenderer.color = new Color(1f, 1f, 1f, alpha * fadeIn * (1f - CoveredByTrap()));
        }

        float TargetLift => state == BottleVisualState.Selected ? SelectedLift : 0f;

        Color TargetGlow
        {
            get
            {
                switch (state)
                {
                    // Выбранную бутылку видно по подъёму, свечение заказчик попросил убрать
                    case BottleVisualState.Selected: return new Color(SelectedGlow.r, SelectedGlow.g, SelectedGlow.b, 0f);
                    case BottleVisualState.Hint: return HintGlow;
                    case BottleVisualState.Completed: return CompletedGlow;
                    default: return fuse > 0 ? BombGlow() : new Color(SelectedGlow.r, SelectedGlow.g, SelectedGlow.b, 0f);
                }
            }
        }

        void SnapAll()
        {
            if (pendingColors != null)
            {
                colors.Clear();
                colors.AddRange(pendingColors);
                pendingColors = null;
            }
            fillSteps.Clear();
            stepTime = -1f;
            corkTime = -1f;
            capacity = Mathf.Clamp(capacity, 1, MaxLayers);
            fill = Mathf.Min(colors.Count, capacity);
            hidden = Mathf.Clamp(hidden, 0, colors.Count);
            hiddenShown = hidden;
            iceShown = frozen > 0 ? 1f : 0f;
            clothPull = cloth > 0 ? 0f : 1f;
            lockShown = locked ? 1f : 0f;
            glowShown = TargetGlow;
            lift = TargetLift;
            liftTime = -1f;
            shakeTime = -1f;
            surfaceAngle = surfaceSpin = wave = waveSpeed = 0f;
            hasLastCenter = false;
            if (body != null)
            {
                ApplyShape();
                ApplyLook();
                ApplyBodyPose();
            }
        }

        void ApplyBodyPose()
        {
            if (body == null || externalMotion)
                return;
            float shake = 0f;
            if (shakeTime >= 0f)
                shake = ShakeOffset(shakeTime / ShakeSeconds);
            body.localPosition = new Vector3(shake, lift, 0f);
            body.localRotation = Quaternion.identity;
        }

        const float ShakeSeconds = 0.3f;

        // 0, -3.5, 2.5, -1, 0 px при ширине бутылки 70
        static float ShakeOffset(float t)
        {
            float[] keys = { 0f, -0.1f, 0.07f, -0.03f, 0f };
            float scaled = Mathf.Clamp01(t) * (keys.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(scaled), keys.Length - 2);
            float local = scaled - i;
            return Mathf.Lerp(keys[i], keys[i + 1], local * local * (3f - 2f * local));
        }

        void EnsureBuilt()
        {
            if (body != null)
                return;
            if (art == null)
                art = VfxArt.Default;
            if (art == null)
            {
                Debug.LogError("[BottleView] VfxArt not found, run BottleSort/VFX/Generate Art", this);
                enabled = false;
                return;
            }

            var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
            var bodyObject = new GameObject("Body") { hideFlags = hide };
            body = bodyObject.transform;
            body.SetParent(transform, false);

            var glassObject = new GameObject("Glass") { hideFlags = hide };
            glassObject.transform.SetParent(body, false);
            glassFilter = glassObject.AddComponent<MeshFilter>();
            glassFilter.sharedMesh = QuadFor(BottleGeometry.TextureArea);
            glassRenderer = glassObject.AddComponent<MeshRenderer>();
            glassRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glassRenderer.receiveShadows = false;

            if (material == null)
                material = new Material(art.bottleShader) { name = "Bottle (instance)", hideFlags = HideFlags.DontSave };
            material.SetTexture(GlyphTexId, art.glyphs);
            glassRenderer.sharedMaterial = material;

            lockRenderer = CreateSprite("Lock", TrapArt.Chains != null ? TrapArt.Chains : art.lockSprite, hide);
            iceRenderer = CreateSprite("Ice", TrapArt.Ice, hide);
            gemRenderer = CreateSprite("Gem", art.gemSprite, hide);
            gemRenderer.transform.SetParent(lockRenderer.transform, false);
            gemRenderer.transform.localPosition = BottleGeometry.ToLocal(new Vector2(50f, 155f)) - BottleGeometry.ToLocal(new Vector2(50f, 150f));
            corkRenderer = CreateSprite("Cork", BottleCork.Sprite, hide);

            SortingOrder = sortingOrder;
            ApplyShape();
        }

        // Ледяная глыба вокруг бутылки: целая, потом в трещинах, на последнем ходу — осколки у дна.
        void ApplyIceBlock()
        {
            int turns = Mathf.Max(frozen, 1);
            if (sealedLook && TrapArt.Plaster != null && shapeArt != null)
            {
                // Гипс закрывает бутылку целиком и трескается по ходам.
                var plaster = turns >= 3 ? TrapArt.Plaster : turns == 2 ? TrapArt.PlasterCracked : TrapArt.PlasterBroken;
                if (stoneBack != null)
                    stoneBack.enabled = false;
                CoverWhole(iceRenderer, plaster, TrapArt.Plaster, iceShown, 1.6f);
                ShowPlasterCount(frozen > 0 && iceShown > 0.5f, iceRenderer.transform.localPosition, false);
                return;
            }
            bool stone = TrapArt.StoneMode && TrapArt.Stone != null;
            if (!stone && stoneBack != null)
                stoneBack.enabled = false;
            if (!stone)
                ShowPlasterCount(false, Vector3.zero, false);
            var sprite = stone
                ? (turns >= 3 ? TrapArt.Stone : turns == 2 ? TrapArt.StoneCracked : TrapArt.StoneCrumbled)
                : (turns >= 3 ? TrapArt.Ice : turns == 2 ? TrapArt.IceCracked : TrapArt.IceShards);
            if (sprite == null)
            {
                iceRenderer.enabled = false;
                if (stoneBack != null)
                    stoneBack.enabled = false;
                return;
            }
            iceRenderer.sprite = sprite;
            iceRenderer.enabled = iceShown > 0.001f;
            iceRenderer.color = new Color(1f, 1f, 1f, iceShown * alpha);
            if (stone && shapeArt != null)
            {
                // Каменное кольцо обнимает нижнюю половину бутылки, осыпавшееся лежит у самого дна.
                var outline = shapeArt.outline;
                float width = outline.width * 1.85f * BottleGeometry.UnitSize;
                float scale = width / Mathf.Max(0.01f, TrapArt.Stone.bounds.size.x);
                float height = sprite.bounds.size.y * scale;
                float bottom = BottleGeometry.ToLocalY(outline.yMax) - 0.12f;
                var halves = TrapArt.Halves(sprite, 0.42f);
                if (stoneBack == null)
                    stoneBack = CreateSprite("StoneBack", halves.back, Application.isPlaying ? HideFlags.None : HideFlags.DontSave);
                iceRenderer.sprite = halves.front;
                stoneBack.sprite = halves.back;
                stoneBack.sortingOrder = sortingOrder - 1;
                stoneBack.enabled = iceRenderer.enabled;
                stoneBack.color = iceRenderer.color;
                var position = new Vector3(0f, bottom + height * 0.5f, 0f);
                var size = Vector3.one * scale * Mathf.Lerp(1.12f, 1f, iceShown);
                iceRenderer.transform.localPosition = stoneBack.transform.localPosition = position;
                iceRenderer.transform.localScale = stoneBack.transform.localScale = size;
                // Число ходов — на передних камнях.
                ShowPlasterCount(frozen > 0 && iceShown > 0.5f, position + new Vector3(0f, -height * 0.27f, 0f), true);
                return;
            }
            float fit = TrapArt.IceWidth / Mathf.Max(0.01f, sprite.bounds.size.x);
            iceRenderer.transform.localScale = Vector3.one * fit * Mathf.Lerp(1.15f, 1f, iceShown);
        }

        // Ящик — те же правила, что у ткани (ломается после N собранных бутылок), другой вид: деревянный ящик
        // с числом, при открытии разлетается досками. Ткань и ящик чередуются по уровням (TrapArt.CrateMode).
        SpriteRenderer crateRenderer;
        TMPro.TextMeshPro crateCount;

        void ApplyCrate(bool visible)
        {
            if (!visible)
            {
                if (crateRenderer != null)
                {
                    crateRenderer.enabled = false;
                    crateCount.enabled = false;
                }
                return;
            }
            if (crateRenderer == null)
            {
                var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
                crateRenderer = CreateSprite("Crate", TrapArt.Crate, hide);
                var label = new GameObject("CrateCount") { hideFlags = hide };
                label.transform.SetParent(crateRenderer.transform, false);
                crateCount = label.AddComponent<TMPro.TextMeshPro>();
                crateCount.alignment = TMPro.TextAlignmentOptions.Center;
                crateCount.fontStyle = TMPro.FontStyles.Bold;
                crateCount.color = Color.white;
                crateCount.outlineColor = new Color32(40, 20, 6, 255);
                crateCount.outlineWidth = 0.3f;
                crateCount.rectTransform.sizeDelta = new Vector2(2f, 1f);
            }

            // Ящик закрывает бутылку целиком; на последней бутылке он уже в трещинах, при открытии разлетается.
            var outline = shapeArt.outline;
            float pull = Mathf.Clamp01(clothPull);
            bool breaking = pull > 0.001f;
            var resting = clothCountShown <= 1 && TrapArt.CrateCracked != null ? TrapArt.CrateCracked : TrapArt.Crate;
            crateRenderer.sprite = breaking && TrapArt.CrateBreak != null ? TrapArt.CrateBreak : resting;
            float width = outline.width * 1.4f * BottleGeometry.UnitSize;
            float bottleHeight = BottleGeometry.ToLocalY(outline.yMin) - BottleGeometry.ToLocalY(outline.yMax);
            var size = TrapArt.Crate.bounds.size;
            var scale = new Vector3(width / Mathf.Max(0.01f, size.x), bottleHeight * 1.04f / Mathf.Max(0.01f, size.y), 1f);
            float bottom = BottleGeometry.ToLocalY(outline.yMax) - 0.08f;
            if (breaking)
            {
                // Кадр разлёта шире ящика: держим тот же масштаб по ширине, чтобы доски не сжимались.
                float uniform = Mathf.Max(scale.x, scale.y * 0.85f);
                crateRenderer.transform.localScale = Vector3.one * uniform * (1f + 0.45f * pull);
            }
            else
                crateRenderer.transform.localScale = scale;
            crateRenderer.transform.localPosition = new Vector3(0f, bottom + size.y * scale.y * 0.5f + pull * 0.5f, 0f);
            crateRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, breaking ? pull * 8f : 0f);
            crateRenderer.color = new Color(1f, 1f, 1f, alpha * (breaking ? 1f - pull * pull : 1f));
            crateRenderer.sortingOrder = sortingOrder + 7;
            crateRenderer.enabled = true;

            crateCount.enabled = !breaking;
            crateCount.text = clothCountShown.ToString();
            crateCount.fontSize = 7f;
            crateCount.sortingOrder = sortingOrder + 8;
            // Число держим одного размера, как бы ни растянули картинку ящика.
            crateCount.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);
            crateCount.color = new Color(1f, 1f, 1f, alpha);
        }

        // Бархатная накидка: лежит на бутылке с медальоном-счётчиком, при открытии приподнимается,
        // закручивается и улетает вверх, бутылку осыпают искры.
        SpriteRenderer velvetRenderer;
        SpriteRenderer velvetMedal;
        TMPro.TextMeshPro velvetCount;
        bool velvetBurstPlayed;

        void ApplyVelvet(bool visible)
        {
            if (!visible)
            {
                if (velvetRenderer != null)
                {
                    velvetRenderer.enabled = false;
                    velvetMedal.enabled = false;
                    velvetCount.enabled = false;
                }
                velvetBurstPlayed = false;
                return;
            }
            if (velvetRenderer == null)
            {
                var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
                velvetRenderer = CreateSprite("Velvet", TrapArt.Velvet, hide);
                velvetMedal = CreateSprite("VelvetMedal", TrapArt.VelvetMedal, hide);
                var label = new GameObject("VelvetCount") { hideFlags = hide };
                label.transform.SetParent(velvetMedal.transform, false);
                velvetCount = label.AddComponent<TMPro.TextMeshPro>();
                velvetCount.alignment = TMPro.TextAlignmentOptions.Center;
                velvetCount.fontStyle = TMPro.FontStyles.Bold;
                velvetCount.color = Color.white;
                velvetCount.outlineColor = new Color32(40, 10, 60, 255);
                velvetCount.outlineWidth = 0.25f;
                velvetCount.rectTransform.sizeDelta = new Vector2(2f, 1f);
            }

            var outline = shapeArt.outline;
            float pull = Mathf.Clamp01(clothPull);
            float width = outline.width * 1.75f * BottleGeometry.UnitSize;
            float scale = width / Mathf.Max(0.01f, TrapArt.Velvet.bounds.size.x);
            // Ткань накрывает бутылку до самого горлышка, даже если картинка ниже бутылки.
            float bottleHeight = BottleGeometry.ToLocalY(outline.yMin) - BottleGeometry.ToLocalY(outline.yMax);
            float scaleY = Mathf.Max(scale, bottleHeight * 1.06f / Mathf.Max(0.01f, TrapArt.Velvet.bounds.size.y));
            float baseY = BottleGeometry.ToLocalY(outline.yMax) + TrapArt.Velvet.bounds.size.y * scaleY * 0.5f - 0.05f;

            // Кадры: лежит → край приподнят → закрутилась в воздухе → улетела.
            Sprite frame = pull <= 0.001f ? TrapArt.Velvet : pull < 0.25f ? TrapArt.VelvetLift : pull < 0.6f ? TrapArt.VelvetFly : TrapArt.VelvetAway;
            if (frame == null)
                frame = TrapArt.Velvet;
            velvetRenderer.sprite = frame;
            float rise = pull < 0.25f ? pull * 0.6f : 0.15f + (pull - 0.25f) * 4.2f;
            float tilt = pull < 0.25f ? 0f : Mathf.Sin((pull - 0.25f) * 6f) * 14f;
            velvetRenderer.transform.localPosition = new Vector3(Mathf.Sin(pull * 5f) * 0.25f * pull, baseY + rise, 0f);
            velvetRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            float shrink = pull < 0.6f ? 1f : Mathf.Lerp(1f, 0.6f, (pull - 0.6f) / 0.4f);
            velvetRenderer.transform.localScale = new Vector3(scale, scaleY, 1f) * shrink;
            velvetRenderer.color = new Color(1f, 1f, 1f, alpha * (pull < 0.7f ? 1f : 1f - (pull - 0.7f) / 0.3f));
            velvetRenderer.sortingOrder = sortingOrder + 7;
            velvetRenderer.enabled = true;

            bool resting = pull <= 0.001f;
            velvetMedal.enabled = resting && TrapArt.VelvetMedal != null;
            velvetCount.enabled = velvetMedal.enabled;
            if (velvetMedal.enabled)
            {
                float medalWidth = outline.width * 0.75f * BottleGeometry.UnitSize;
                float medalScale = medalWidth / Mathf.Max(0.01f, TrapArt.VelvetMedal.bounds.size.x);
                velvetMedal.transform.localScale = Vector3.one * medalScale;
                velvetMedal.transform.localPosition = new Vector3(0f, BottleGeometry.ToLocalY((shapeArt.liquidTop + shapeArt.liquidBottom) * 0.5f), 0f);
                velvetMedal.sortingOrder = sortingOrder + 8;
                velvetMedal.color = new Color(1f, 1f, 1f, alpha);
                velvetCount.text = clothCountShown.ToString();
                velvetCount.fontSize = 6f;
                velvetCount.sortingOrder = sortingOrder + 9;
                velvetCount.transform.localScale = Vector3.one / Mathf.Max(0.0001f, medalScale);
                velvetCount.transform.localPosition = new Vector3(0f, -TrapArt.VelvetMedal.bounds.size.y * 0.08f, 0f);
            }

            if (!resting && !velvetBurstPlayed && Application.isPlaying && TrapArt.VelvetSparkles != null)
            {
                velvetBurstPlayed = true;
                StartCoroutine(Burst(TrapArt.VelvetSparkles, new Vector3(0f, baseY, 0f), width * 1.3f, 0.7f));
            }
        }

        bool sealedLook;
        SpriteRenderer stoneBack;

        // Гипс, кокон и бархат прячут бутылку целиком: стекло и горлышко под ними не должны проступать.
        float CoveredByTrap()
        {
            if (shapeArt == null || shapeArt.isFigure)
                return 0f;
            float covered = 0f;
            if (sealedLook && TrapArt.Plaster != null)
                covered = iceShown;
            if (sealedLook && lockColor >= 0 && TrapArt.Cocoon != null)
                covered = Mathf.Max(covered, lockShown);
            if (clothPull < 0.999f && (TrapArt.CrateMode ? TrapArt.Crate != null : TrapArt.Velvet != null))
                covered = Mathf.Max(covered, 1f - Mathf.Clamp01(clothPull * 2.5f));
            return covered;
        }

        // Покрытие на всю бутылку (гипс, кокон): по ширине силуэта, низом к дну, по центру бутылки.
        void CoverWhole(SpriteRenderer target, Sprite sprite, Sprite reference, float shown, float widthOfBottle)
        {
            var outline = shapeArt.outline;
            float width = outline.width * widthOfBottle * BottleGeometry.UnitSize;
            float scale = width / Mathf.Max(0.01f, reference.bounds.size.x);
            // По высоте — от дна до горлышка: бутылка закрыта вся, а не наполовину.
            float bottleHeight = BottleGeometry.ToLocalY(outline.yMin) - BottleGeometry.ToLocalY(outline.yMax);
            float scaleY = Mathf.Max(scale, bottleHeight * 1.02f / Mathf.Max(0.01f, reference.bounds.size.y));
            float height = reference.bounds.size.y * scaleY;
            target.sprite = sprite;
            target.transform.localRotation = Quaternion.identity;
            target.transform.localPosition = new Vector3(0f, BottleGeometry.ToLocalY(outline.yMax) - 0.1f + height * 0.5f, 0f);
            target.transform.localScale = new Vector3(scale, scaleY, 1f) * Mathf.Lerp(1.1f, 1f, shown);
            target.enabled = shown > 0.001f;
            target.color = new Color(1f, 1f, 1f, shown * alpha);
        }

        // Раскол: бутылку встряхивает, осколки разлетаются с поворотом и падают, расходится кольцо искр.
        // big = false — маленькое облачко крошки на каждом ходу.
        System.Collections.IEnumerator Burst(Sprite sprite, Vector3 position, float width, float seconds, bool big = true, Color? tint = null)
        {
            var burst = CreateSprite("Burst", sprite, HideFlags.DontSave);
            burst.transform.localPosition = position;
            burst.sortingOrder = sortingOrder + 10;
            burst.enabled = true;
            SpriteRenderer ring = null;
            if (big)
            {
                Shake();
                if (TrapArt.SparkleRing != null)
                {
                    ring = CreateSprite("BurstRing", TrapArt.SparkleRing, HideFlags.DontSave);
                    ring.transform.localPosition = position;
                    ring.sortingOrder = sortingOrder + 11;
                    ring.enabled = true;
                }
            }
            float baseScale = width / Mathf.Max(0.01f, sprite.bounds.size.x);
            float ringScale = ring != null ? width / Mathf.Max(0.01f, ring.sprite.bounds.size.x) : 0f;
            float spin = Random.Range(-25f, 25f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = 1f - (1f - t) * (1f - t);
                // Осколки вылетают, потом проседают вниз под тяжестью.
                burst.transform.localPosition = position + new Vector3(0f, (big ? 0.6f : 0.2f) * k - (big ? 1.2f : 0.4f) * t * t, 0f);
                burst.transform.localScale = Vector3.one * baseScale * Mathf.Lerp(big ? 0.5f : 0.7f, big ? 1.45f : 1.1f, k);
                burst.transform.localRotation = Quaternion.Euler(0f, 0f, spin * t);
                var paint = tint ?? Color.white;
                burst.color = new Color(paint.r, paint.g, paint.b, 1f - t * t);
                if (ring != null)
                {
                    ring.transform.localScale = Vector3.one * ringScale * Mathf.Lerp(0.4f, 1.7f, k);
                    ring.color = new Color(1f, 1f, 1f, 1f - t);
                }
                yield return null;
            }
            Destroy(burst.gameObject);
            if (ring != null)
                Destroy(ring.gameObject);
        }

        TMPro.TextMeshPro plasterCount;

        // Сколько ходов осталось до раскола гипса или камня. Гипс и камень сами прячут число льда, поэтому своё.
        void ShowPlasterCount(bool visible, Vector3 position, bool onStone)
        {
            if (!visible)
            {
                if (plasterCount != null)
                    plasterCount.enabled = false;
                return;
            }
            if (plasterCount == null)
            {
                var label = new GameObject("PlasterCount") { hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave };
                label.transform.SetParent(body, false);
                plasterCount = label.AddComponent<TMPro.TextMeshPro>();
                plasterCount.alignment = TMPro.TextAlignmentOptions.Center;
                plasterCount.fontStyle = TMPro.FontStyles.Bold;
                plasterCount.color = new Color(0.36f, 0.3f, 0.24f);
                plasterCount.outlineColor = new Color32(255, 250, 235, 255);
                plasterCount.outlineWidth = 0.2f;
                plasterCount.rectTransform.sizeDelta = new Vector2(2f, 1.2f);
                plasterCount.fontSize = 9f;
            }
            plasterCount.enabled = true;
            plasterCount.text = frozen.ToString();
            plasterCount.color = onStone ? Color.white : new Color(0.36f, 0.3f, 0.24f);
            plasterCount.outlineColor = onStone ? new Color32(30, 40, 60, 255) : new Color32(255, 250, 235, 255);
            plasterCount.fontSize = onStone ? 7f : 9f;
            plasterCount.sortingOrder = sortingOrder + 3;
            plasterCount.transform.localPosition = position;
        }

        SpriteRenderer CreateSprite(string objectName, Sprite sprite, HideFlags hide)
        {
            var go = new GameObject(objectName) { hideFlags = hide };
            go.transform.SetParent(body, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = art.spriteMaterial;
            renderer.enabled = false;
            return renderer;
        }

        void ApplyShape()
        {
            if (art == null || material == null)
                return;
            var previous = shapeArt;
            shapeArt = art.GetShape(shape);
            var area = shapeArt.textureArea.width > 0f ? shapeArt.textureArea : BottleGeometry.TextureArea;
            glassFilter.sharedMesh = QuadFor(area);
            material.SetTexture(BackTexId, shapeArt.back);
            material.SetTexture(FrontTexId, shapeArt.front);
            material.SetTexture(MaskTexId, shapeArt.mask);
            material.SetFloat(LiquidTopId, shapeArt.liquidTop);
            material.SetFloat(LiquidBottomId, shapeArt.liquidBottom);
            material.SetVector(AreaId, new Vector4(area.x, area.y, area.width, area.height));
            var span = shapeArt.liquidSpan.y > shapeArt.liquidSpan.x ? shapeArt.liquidSpan : new Vector2(16f, 84f);
            material.SetVector(ToneXId, new Vector4(span.x, span.y, 0f, 0f));
            material.SetVector(ToneNeckId, shapeArt.neckTone);
            material.SetFloat(FrontAlphaId, shapeArt.isFigure ? 0f : 1f);

            // Замок и лёд — по центру жидкости, а не на фиксированной высоте (BOTTLE_MODELS §1.5)
            float centerY = (shapeArt.liquidTop + shapeArt.liquidBottom) * 0.5f;
            lockRenderer.transform.localPosition = new Vector3(0f, BottleGeometry.ToLocalY(centerY), 0f);
            iceRenderer.transform.localPosition = new Vector3(0f, BottleGeometry.ToLocalY(centerY), 0f);
            ApplyCork();

            if (shapeArt != previous)
                ApplyFigureParts(area);
        }

        void ApplyFigureParts(Rect area)
        {
            if (!shapeArt.isFigure)
            {
                if (frontRenderer != null)
                    frontRenderer.gameObject.SetActive(false);
                if (rescue != null)
                    rescue.gameObject.SetActive(false);
                return;
            }

            var hide = Application.isPlaying ? HideFlags.None : HideFlags.DontSave;
            if (frontRenderer == null)
            {
                var go = new GameObject("Front Glass") { hideFlags = hide };
                go.transform.SetParent(body, false);
                frontRenderer = go.AddComponent<SpriteRenderer>();
                frontRenderer.sharedMaterial = art.spriteMaterial;
            }
            frontRenderer.gameObject.SetActive(true);
            Discard(frontSprite);
            var texture = shapeArt.front;
            if (texture != null)
            {
                var pivot = new Vector2((BottleGeometry.Base.x - area.x) / area.width, (area.yMax - BottleGeometry.Base.y) / area.height);
                frontSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), pivot,
                    texture.width / (area.width * BottleGeometry.UnitSize), 0, SpriteMeshType.FullRect);
                frontSprite.name = shapeArt.id + " front";
                frontSprite.hideFlags = HideFlags.DontSave;
                // Текстура при импорте растянута до степени двойки: возвращаем спрайту пропорции области формы
                float stretch = area.height / area.width * texture.width / texture.height;
                frontRenderer.transform.localScale = new Vector3(1f, stretch, 1f);
            }
            frontRenderer.sprite = frontSprite;

            if (rescue == null)
                rescue = RescueCat.Create(body, art, hide);
            rescue.gameObject.SetActive(true);
            rescue.SetFull(colors.Count >= capacity);
            SortingOrder = sortingOrder;
        }

        void ApplyLook()
        {
            if (material == null)
                return;

            for (int i = 0; i < MaxLayers; i++)
            {
                int color = i < colors.Count ? colors[i]
                    : i < recipe.Count ? recipe[i]
                    : colors.Count > 0 ? colors[colors.Count - 1] : 0;
                material.SetColor(ColorIds[i], LiquidPalette.Get(color));
            }
            material.SetFloat(GhostId, Mathf.Min(recipe.Count, capacity));
            material.SetFloat(FillId, fill);
            material.SetFloat(CapacityId, capacity);
            ApplySurface();
            material.SetFloat(HiddenId, hiddenShown);
            material.SetColor(GlowId, glowShown);
            material.SetFloat(IceId, TrapArt.StoneMode && !sealedLook ? 0f : iceShown * 0.5f);
            ApplyIceBlock();
            material.SetFloat(IceTurnsId, Mathf.Max(frozen, 1));
            ApplyCloth();
            float shown = 1f - CoveredByTrap();
            material.SetFloat(AlphaId, alpha * shown);
            ApplyHardTraps(shown);

            if (tint >= 0)
            {
                // Светлее самого цвета, чтобы тонированное стекло не путали с жидкостью
                var c = Color.Lerp(LiquidPalette.Get(tint), Color.white, 0.35f);
                c.a = 0.2f;
                material.SetColor(TintId, c);
            }
            else
                material.SetColor(TintId, Color.clear);

            bool cocoon = sealedLook && lockColor >= 0 && TrapArt.Cocoon != null && shapeArt != null;
            if (cocoon)
            {
                // Кокон закрывает бутылку целиком, в гнезде — значок бутылки цвета, который его открывает.
                CoverWhole(lockRenderer, TrapArt.Cocoon, TrapArt.Cocoon, lockShown, 1.25f);
                lockRenderer.sortingOrder = sortingOrder + 1;
                gemRenderer.sortingOrder = sortingOrder + 2;
                if (TrapArt.CocoonEmblem != null)
                    gemRenderer.sprite = TrapArt.CocoonEmblem;
                gemRenderer.transform.localPosition = Vector3.zero;
                // Кокон растянут по высоте, значок внутри — нет.
                var parent = lockRenderer.transform.localScale;
                float emblem = 0.32f * (TrapArt.Cocoon.bounds.size.x / Mathf.Max(0.01f, TrapArt.CocoonEmblem.bounds.size.x));
                gemRenderer.transform.localScale = new Vector3(emblem, emblem * parent.x / Mathf.Max(0.0001f, parent.y), 1f);
            }
            else if (TrapArt.Padlock != null && shapeArt != null)
            {
                // Навесной замок спереди, цепи вокруг бутылки рисует ApplyLockChains; у цветного замка на корпусе камень
                lockRenderer.sprite = TrapArt.Padlock;
                lockRenderer.sortingOrder = sortingOrder + 8;
                gemRenderer.sortingOrder = sortingOrder + 9;
                float fit = TrapArt.LockWidth * 0.36f / Mathf.Max(0.01f, lockRenderer.sprite.bounds.size.x);
                lockRenderer.transform.localScale = Vector3.one * fit * Mathf.Lerp(1.25f, 1f, lockShown);
                if (TrapArt.Gem != null)
                    gemRenderer.sprite = TrapArt.Gem;
                gemRenderer.transform.localPosition = new Vector3(0f, -lockRenderer.sprite.bounds.size.y * 0.24f, 0f);
                gemRenderer.transform.localScale = Vector3.one * (TrapArt.GemWidth * 0.5f / fit / Mathf.Max(0.01f, gemRenderer.sprite.bounds.size.x));
            }
            else
                lockRenderer.transform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, lockShown);
            lockRenderer.enabled = lockShown > 0.001f;
            lockRenderer.color = new Color(1f, 1f, 1f, (cocoon ? 1f : lockShown) * alpha);
            ApplyLockChains(!cocoon && lockRenderer.enabled && TrapArt.Padlock != null, lockShown * alpha);
            gemRenderer.enabled = lockRenderer.enabled && lockColor >= 0;
            if (lockColor >= 0)
            {
                var gem = LiquidPalette.Get(lockColor);
                gem.a = lockShown * alpha;
                gemRenderer.color = gem;
            }

            ApplyCork();
            ApplyPipette();
            if (frontRenderer != null && frontRenderer.gameObject.activeSelf)
                frontRenderer.color = new Color(1f, 1f, 1f, alpha * shown);
            if (rescue != null && rescue.gameObject.activeSelf && shapeArt != null)
            {
                rescue.SetLevel(shapeArt.liquidBottom - LevelHeight(fill), shapeArt.mouth.y);
                rescue.SetAlpha(alpha);
            }
        }

        void UpdateSlosh(float dt)
        {
            if (dt <= 0f || shapeArt == null)
                return;
            Vector3 center = body.TransformPoint(LocalPivot);
            if (hasLastCenter)
            {
                Vector3 velocity = (center - lastCenter) / dt;
                // Скачок при пересборке поля — не движение, воду не трогаем
                if (velocity.magnitude > 80f * Mathf.Max(0.1f, transform.lossyScale.y))
                    velocity = lastVelocity = Vector3.zero;
                Vector3 acceleration = Vector3.ClampMagnitude((velocity - lastVelocity) / dt, 3000f);
                lastVelocity = velocity;

                // Поверхность встаёт поперёк кажущейся силы тяжести: при разгоне вправо вода уходит влево.
                // Вертикальный разгон наклон не меняет, он идёт в волну.
                float target = Mathf.Clamp(Mathf.Atan(acceleration.x / SloshGravity), -0.32f, 0.32f);
                // Мелкими шагами, иначе на редких кадрах пружина раскачивается сильнее, чем на 60 FPS
                int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240f), 1, 24);
                float h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    surfaceSpin += (SloshStiffness * (target - surfaceAngle) - SloshDamping * surfaceSpin) * h;
                    surfaceAngle = Mathf.Clamp(surfaceAngle + surfaceSpin * h, -0.4f, 0.4f);
                    waveSpeed += (-WaveStiffness * wave - WaveDamping * waveSpeed - WavePerAcceleration * acceleration.y) * h;
                    wave = Mathf.Clamp(wave + waveSpeed * h, -6f, 6f);
                }
            }
            lastCenter = center;
            hasLastCenter = true;

            if (Mathf.Abs(surfaceAngle) < 0.002f && Mathf.Abs(surfaceSpin) < 0.01f)
                surfaceAngle = surfaceSpin = 0f;
            if (Mathf.Abs(wave) < 0.05f && Mathf.Abs(waveSpeed) < 0.3f)
                wave = waveSpeed = 0f;
        }

        // Плоскости слоёв: у стоящей спокойной бутылки это просто высоты, иначе считаем наклон с тем же объёмом
        void ApplySurface()
        {
            RebuildEdges();
            Vector2 up = LiquidTilt.Upright;
            if (body != null && LiquidTilt.CanTilt(shapeArt))
            {
                var normal = new Vector3(Mathf.Sin(surfaceAngle), Mathf.Cos(surfaceAngle), 0f);
                Vector3 local = Quaternion.Inverse(body.rotation) * normal;
                var candidate = new Vector2(local.x, -local.y).normalized;
                if (Mathf.Abs(candidate.x) > 0.0015f)
                    up = candidate;
            }

            bool tilted = up != LiquidTilt.Upright;
            float level = LevelHeight(fill);
            if (tilted)
            {
                for (int k = 0; k <= capacity; k++)
                    planeEdges[k] = LiquidTilt.PlaneFor(shapeArt, up, layerEdges[k]);
                for (int k = capacity + 1; k <= MaxLayers; k++)
                    planeEdges[k] = planeEdges[capacity];
                level = LiquidTilt.PlaneFor(shapeArt, up, level);
            }
            else
                System.Array.Copy(layerEdges, planeEdges, planeEdges.Length);

            for (int i = 0; i < EdgesIds.Length; i++)
                material.SetVector(EdgesIds[i], new Vector4(planeEdges[i * 4 + 1], planeEdges[i * 4 + 2],
                    planeEdges[Mathf.Min(i * 4 + 3, MaxLayers)], planeEdges[Mathf.Min(i * 4 + 4, MaxLayers)]));
            material.SetVector(UpId, new Vector4(up.x, up.y, tilted ? planeEdges[0] : 0f, tilted ? 1f : 0f));
            material.SetFloat(LevelPlaneId, level);
            material.SetFloat(WaveId, fill > 0.01f ? wave : 0f);
        }

        void RebuildEdges()
        {
            if (shapeArt == null || (edgesShape == shapeArt && edgesCapacity == capacity))
                return;
            edgesShape = shapeArt;
            edgesCapacity = capacity;
            BottleShapeArt.ComputeEdges(shapeArt.layerWidths, shapeArt.layerWidthPower,
                shapeArt.liquidBottom - shapeArt.liquidTop, capacity, layerEdges);
        }

        float LevelHeight(float fillLayers)
        {
            RebuildEdges();
            int k = Mathf.Clamp(Mathf.FloorToInt(fillLayers), 0, MaxLayers);
            float next = layerEdges[Mathf.Min(k + 1, MaxLayers)];
            return Mathf.Lerp(layerEdges[k], next, fillLayers - k);
        }

        static void CopyColors(IReadOnlyList<int> source, List<int> target)
        {
            target.Clear();
            if (source == null)
                return;
            for (int i = 0; i < source.Count && i < MaxLayers; i++)
                target.Add(source[i]);
        }

        // Накидка — отдельный квад над бутылкой со своим шейдером, создаётся, только когда понадобилась
        void ApplyCloth()
        {
            bool visible = clothPull < 0.999f && shapeArt != null && !shapeArt.isFigure;
            bool crate = visible && TrapArt.CrateMode && TrapArt.Crate != null;
            bool velvet = visible && !crate && TrapArt.Velvet != null;
            ApplyCrate(crate);
            ApplyVelvet(velvet);
            if (!visible || crate || velvet)
            {
                if (clothRenderer != null)
                    clothRenderer.enabled = false;
                return;
            }
            if (clothRenderer == null)
            {
                if (art.clothShader == null)
                    return;
                var go = new GameObject("Cloth") { hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave };
                go.transform.SetParent(body, false);
                go.AddComponent<MeshFilter>().sharedMesh = QuadFor(ClothArea);
                clothRenderer = go.AddComponent<MeshRenderer>();
                clothRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                clothRenderer.receiveShadows = false;
                clothMaterial = new Material(art.clothShader) { name = "Cloth (instance)", hideFlags = HideFlags.DontSave };
                clothMaterial.SetTexture(GlyphTexId, art.glyphs);
                clothMaterial.SetVector(AreaId, new Vector4(ClothArea.x, ClothArea.y, ClothArea.width, ClothArea.height));
                clothRenderer.sharedMaterial = clothMaterial;
                SortingOrder = sortingOrder;
            }

            var outline = shapeArt.outline;
            var area = shapeArt.textureArea.width > 0f ? shapeArt.textureArea : BottleGeometry.TextureArea;
            clothMaterial.SetTexture(MaskTexId, shapeArt.mask);
            clothMaterial.SetVector(ClothMaskAreaId, new Vector4(area.x, area.y, area.width, area.height));
            // Ткань облегает горлышко сверху, плечи считаем от верха жидкости
            float tip = outline.yMin - 4f;
            float shoulder = Mathf.Clamp(shapeArt.liquidTop, tip + 30f, tip + 60f);
            clothMaterial.SetVector(ClothShapeId, new Vector4(tip, shoulder, outline.yMax + 2f, outline.width * 0.5f + 2f));
            clothMaterial.SetFloat(ClothBadgeId, (shapeArt.liquidTop + shapeArt.liquidBottom) * 0.5f);
            clothMaterial.SetFloat(ClothCountId, clothCountShown);
            clothMaterial.SetFloat(ClothPullId, clothPull);
            clothMaterial.SetFloat(AlphaId, alpha);
            clothRenderer.enabled = true;
        }

        // Квад на всю площадь текстур формы: у бутылок она одна, у фигурок шире
        static Mesh QuadFor(Rect area)
        {
            if (Quads.TryGetValue(area, out var quad) && quad != null)
                return quad;
            var min = BottleGeometry.ToLocal(new Vector2(area.xMin, area.yMax));
            var max = BottleGeometry.ToLocal(new Vector2(area.xMax, area.yMin));
            quad = new Mesh { name = "Bottle quad", hideFlags = HideFlags.DontSave };
            quad.vertices = new[]
            {
                new Vector3(min.x, min.y), new Vector3(max.x, min.y), new Vector3(min.x, max.y), new Vector3(max.x, max.y)
            };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quad.RecalculateBounds();
            Quads[area] = quad;
            return quad;
        }
    }
}
