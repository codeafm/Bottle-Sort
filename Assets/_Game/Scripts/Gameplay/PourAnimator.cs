using System;
using System.Collections;
using System.Collections.Generic;
using BottleSort.Core;
using UnityEngine;

namespace BottleSort.Gameplay
{
    // Переливание как на видео заказчика: подъём → перелёт с наклоном одним движением → струя по слою →
    // назад с выпрямлением тоже одним движением. Бутылка ложится почти горизонтально, горлышко над самым
    // горлышком цели; по мере опустошения она клонится дальше, вращаясь вокруг горлышка.
    // Правила хода сюда не входят: вызывающий код уже применил ход и передаёт, какими бутылки стали после него.
    public sealed class PourAnimator : MonoBehaviour
    {
        public const float TiltDegrees = 80f;
        const float MinTiltDegrees = 74f;
        const float MaxTiltDegrees = 112f;
        const float TiltFollowDegreesPerSecond = 240f;
        const float CssToWorld = 2f / 70f;
        const int SortingBoost = 30;

        const float LiftSeconds = 0.1f;
        const float FlySeconds = 0.3f;
        const float StreamLeadSeconds = 0.1f;
        const float LevelTailSeconds = 0.08f;
        const float HoldAfterStreamSeconds = 0.06f;
        const float ReturnSeconds = 0.3f;
        // Зазор между горлышками: струя видна, но бутылка почти касается цели
        const float MouthGap = 24f;

        sealed class Run
        {
            public BottleView Source;
            public BottleView Target;
            public int BaseOrder;
            public IReadOnlyList<int> SourceAfter;
            public int SourceHiddenAfter;
            public IReadOnlyList<int> TargetAfter;
            public int TargetHiddenAfter;
            public PourStream Stream;
            public Coroutine Routine;
            // Бутылка висит над целью: следующая в эту же цель ждёт, пока она отойдёт
            public bool AtTarget;
            public bool StreamDone;
        }

        readonly List<Run> runs = new List<Run>();
        PourStream stream;

        public bool IsPlaying => runs.Count > 0;

        // Струя пошла — момент для звука переливания (в макете он стартует не сразу, а после перелёта)
        public event Action<BottleView, BottleView> StreamStarted;

        public bool IsPouring(BottleView view)
        {
            foreach (var run in runs)
                if (run.Source == view || run.Target == view)
                    return true;
            return false;
        }

        // Бутылка летит, наклоняется или возвращается — трогать её нельзя
        public bool IsMoving(BottleView view)
        {
            foreach (var run in runs)
                if (run.Source == view)
                    return true;
            return false;
        }

        // В бутылку ещё льётся струя: доливать в неё можно, а выливать из неё — после
        public bool IsReceiving(BottleView view)
        {
            foreach (var run in runs)
                if (run.Target == view && !run.StreamDone)
                    return true;
            return false;
        }

        bool TargetTaken(Run run)
        {
            foreach (var other in runs)
                if (other != run && other.Target == run.Target && other.AtTarget)
                    return true;
            return false;
        }

        public static float DurationFor(int layers) =>
            LiftSeconds + FlySeconds + StreamLeadSeconds + layers * BottleView.LayerStepSeconds + LevelTailSeconds
            + HoldAfterStreamSeconds + ReturnSeconds;

        public static float SecondsUntilLevelsMove => LiftSeconds + FlySeconds + StreamLeadSeconds;

        public Coroutine Play(BottleView source, BottleView target, Bottle sourceAfter, Bottle targetAfter, Action onFinished = null)
        {
            return Play(source, target, LayersOf(sourceAfter), sourceAfter.HiddenCount, LayersOf(targetAfter), targetAfter.HiddenCount, onFinished);
        }

        public Coroutine Play(BottleView source, BottleView target, IReadOnlyList<int> sourceAfter, int sourceHiddenAfter,
            IReadOnlyList<int> targetAfter, int targetHiddenAfter, Action onFinished = null)
        {
            var run = new Run
            {
                Source = source,
                Target = target,
                BaseOrder = source.SortingOrder,
                SourceAfter = sourceAfter,
                SourceHiddenAfter = sourceHiddenAfter,
                TargetAfter = targetAfter,
                TargetHiddenAfter = targetHiddenAfter
            };
            runs.Add(run);
            run.Routine = StartCoroutine(Animate(run, onFinished));
            return run.Routine;
        }

        // Мгновенно доигрывает все переливания: бутылки на местах, слои конечные, onFinished не зовётся.
        // Нужно перед отменой, «Заново» и пересборкой поля.
        public void SkipAll()
        {
            foreach (var run in runs.ToArray())
            {
                if (run.Routine != null)
                    StopCoroutine(run.Routine);
                Finish(run);
                run.Source.SetLayers(run.SourceAfter, run.Source.Capacity, run.SourceHiddenAfter);
                run.Target.SetLayers(run.TargetAfter, run.Target.Capacity, run.TargetHiddenAfter);
            }
        }

        void Finish(Run run)
        {
            runs.Remove(run);
            if (run.Stream != null)
                run.Stream.End();
            if (run.Source == null)
                return;
            run.Source.SortingOrder = run.BaseOrder;
            run.Source.EndExternalMotion();
        }

        IEnumerator Animate(Run run, Action onFinished)
        {
            var source = run.Source;
            var target = run.Target;
            var sourceAfter = run.SourceAfter;
            var targetAfter = run.TargetAfter;
            int color = targetAfter.Count > 0 ? targetAfter[targetAfter.Count - 1] : 0;

            var body = source.Body;
            int baseOrder = run.BaseOrder;
            // Без instant: выбранная бутылка уже приподнята, летим из этой точки, а не прыгаем вниз.
            source.SetState(BottleVisualState.Normal);
            source.BeginExternalMotion();
            source.SortingOrder = baseOrder + SortingBoost;

            float scale = body.lossyScale.x;
            Vector3 startPos = body.position;
            Quaternion startRot = body.rotation;
            Vector3 restPos = source.transform.position;
            Vector3 liftedPos = restPos + Vector3.up * (40f * CssToWorld * scale);

            yield return Move(body, startPos, liftedPos, startRot, Quaternion.identity, LiftSeconds, Ease.Out);
            while (TargetTaken(run))
                yield return null;
            run.AtTarget = true;

            bool tiltRight = target.transform.position.x >= source.transform.position.x;
            float sign = tiltRight ? -1f : 1f;
            var pose = PourPose(source, target, source.PourAngle(tiltRight, MinTiltDegrees, MaxTiltDegrees));
            yield return Swing(body, liftedPos + pose.pivotOffset, pose.center, pose.pivotOffset, 0f, pose.angle, FlySeconds);
            Vector3 mouthAnchor = source.MouthPosition;
            float angle = pose.angle;

            // Слои считаем здесь, а не на старте: предыдущий налив в эту цель к этому моменту уже их добавил
            int layers = Mathf.Max(1, targetAfter.Count - target.LayerCount);
            var pourStream = Stream;
            run.Stream = pourStream;
            pourStream.SortingOrder = Mathf.Max(baseOrder, target.SortingOrder) + SortingBoost - 5;
            pourStream.SetEndpoints(source.MouthPosition, target.SurfacePosition);
            pourStream.Begin(LiquidPalette.Get(color), scale);
            StreamStarted?.Invoke(source, target);

            float pourTime = 0f;
            bool levelsStarted = false;
            bool splashed = false;
            float levelSeconds = layers * BottleView.LayerStepSeconds + LevelTailSeconds;
            while (pourTime < StreamLeadSeconds + levelSeconds)
            {
                pourTime += Time.deltaTime;
                if (!levelsStarted && pourTime >= StreamLeadSeconds)
                {
                    levelsStarted = true;
                    source.AnimateLevelChange(sourceAfter, run.SourceHiddenAfter);
                    target.AnimateLevelChange(targetAfter, run.TargetHiddenAfter);
                }
                float wanted = sign * source.PourAngle(tiltRight, MinTiltDegrees, MaxTiltDegrees);
                angle = Mathf.MoveTowards(angle, wanted, TiltFollowDegreesPerSecond * Time.deltaTime);
                body.rotation = Quaternion.Euler(0f, 0f, angle);
                body.position += mouthAnchor - source.MouthPosition;

                // Струя долетела — вода в цели чуть проседает и едва заметно дрожит, пока льётся
                if (!splashed && pourStream.HasReachedSurface)
                {
                    splashed = true;
                    target.Disturb(-14f);
                }
                else if (splashed)
                    target.Disturb(UnityEngine.Random.Range(-1f, 1f) * 50f * Time.deltaTime);

                pourStream.SetEndpoints(source.MouthPosition, target.SurfacePosition);
                yield return null;
            }

            pourStream.End();
            run.Stream = null;
            run.StreamDone = true;
            // Хвост струи ещё падает — бутылка задерживается на миг, как настоящая
            yield return new WaitForSeconds(HoldAfterStreamSeconds);
            Vector3 pivotOffset = pose.pivotOffset;
            Vector3 center = body.position + body.rotation * pivotOffset;
            run.AtTarget = false;
            yield return Swing(body, center, restPos + pivotOffset, pivotOffset, angle, 0f, ReturnSeconds);

            Finish(run);
            onFinished?.Invoke();
        }

        // Ставим бутылку так, чтобы после наклона горлышко оказалось прямо над горлышком цели
        public static (Vector3 uprightPosition, Vector3 center, Vector3 pivotOffset, float angle) PourPose(BottleView source, BottleView target,
            float tiltDegrees = TiltDegrees)
        {
            var body = source.Body;
            float scale = body.lossyScale.x;
            float angle = target.transform.position.x >= source.transform.position.x ? -tiltDegrees : tiltDegrees;
            var rotation = Quaternion.Euler(0f, 0f, angle);

            Vector3 mouthLocal = source.Body.InverseTransformPoint(source.MouthPosition);
            Vector3 pivotLocal = source.LocalPivot;
            Vector3 landing = target.MouthPosition + Vector3.up * (MouthGap * CssToWorld * target.transform.lossyScale.y);

            Vector3 bodyPosition = landing - rotation * (mouthLocal * scale);
            Vector3 pivotOffset = pivotLocal * scale;
            Vector3 center = bodyPosition + rotation * pivotOffset;
            Vector3 upright = center - pivotOffset;
            return (upright, center, pivotOffset, angle);
        }

        // Статичный кадр «льёт» для превью и скриншотов, без корутин
        public static void PoseForPreview(BottleView source, BottleView target, PourStream stream, Color color)
        {
            var pose = PourPose(source, target);
            source.BeginExternalMotion();
            var rotation = Quaternion.Euler(0f, 0f, pose.angle);
            source.Body.rotation = rotation;
            source.Body.position = pose.center - rotation * pose.pivotOffset;
            stream.SortingOrder = Mathf.Max(source.SortingOrder, target.SortingOrder) + 5;
            source.SortingOrder += 10;
            stream.Begin(color, source.Body.lossyScale.x);
            stream.SetEndpoints(source.MouthPosition, target.SurfacePosition);
        }

        PourStream Stream
        {
            get
            {
                if (stream == null || stream.IsActive)
                    stream = PourStream.Create(transform);
                return stream;
            }
        }

        static IEnumerator Move(Transform body, Vector3 from, Vector3 to, Quaternion rotFrom, Quaternion rotTo, float seconds, CubicBezier ease)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = ease.Evaluate(Mathf.Clamp01(t / seconds));
                body.SetPositionAndRotation(Vector3.LerpUnclamped(from, to, k), Quaternion.SlerpUnclamped(rotFrom, rotTo, k));
                yield return null;
            }
            body.SetPositionAndRotation(to, rotTo);
        }

        // Центр летит по плавной кривой, наклон идёт одновременно, чуть отставая в начале
        static IEnumerator Swing(Transform body, Vector3 fromCenter, Vector3 toCenter, Vector3 pivotOffset, float fromDeg, float toDeg, float seconds)
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / seconds);
                var center = Vector3.LerpUnclamped(fromCenter, toCenter, Ease.Standard.Evaluate(k));
                var rotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(fromDeg, toDeg, Ease.InOut.Evaluate(k)));
                body.SetPositionAndRotation(center - rotation * pivotOffset, rotation);
                if (t >= seconds)
                    yield break;
                yield return null;
            }
        }

        static int[] LayersOf(Bottle bottle)
        {
            var layers = new int[bottle.Count];
            for (int i = 0; i < bottle.Count; i++)
                layers[i] = bottle[i];
            return layers;
        }
    }
}
