#import <UIKit/UIKit.h>

// Стиль совпадает с HapticStrength в Haptics.cs: 0 — лёгкий, 1 — средний, 2 — сильный.
extern "C" void BottleSortImpact(int style)
{
    UIImpactFeedbackStyle feedbackStyle = UIImpactFeedbackStyleLight;
    if (style == 1)
        feedbackStyle = UIImpactFeedbackStyleMedium;
    else if (style >= 2)
        feedbackStyle = UIImpactFeedbackStyleHeavy;

    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:feedbackStyle];
    [generator prepare];
    [generator impactOccurred];
}

// Мягкий отклик для бутылок (iOS 13+): стиль Soft с силой 0…1. Генератор держим один, чтобы не было задержки.
static UIImpactFeedbackGenerator *softGenerator;

extern "C" void BottleSortSoft(float intensity)
{
    if (softGenerator == nil)
    {
        if (@available(iOS 13.0, *))
            softGenerator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleSoft];
        else
            softGenerator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    }
    if (@available(iOS 13.0, *))
        [softGenerator impactOccurredWithIntensity:MAX(0.0f, MIN(1.0f, intensity))];
    else
        [softGenerator impactOccurred];
    [softGenerator prepare];
}

// Жёсткий короткий щелчок (iOS 13+), на старых — средний удар.
static UIImpactFeedbackGenerator *rigidGenerator;

extern "C" void BottleSortRigid(float intensity)
{
    if (rigidGenerator == nil)
    {
        if (@available(iOS 13.0, *))
            rigidGenerator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleRigid];
        else
            rigidGenerator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
    }
    if (@available(iOS 13.0, *))
        [rigidGenerator impactOccurredWithIntensity:MAX(0.0f, MIN(1.0f, intensity))];
    else
        [rigidGenerator impactOccurred];
    [rigidGenerator prepare];
}

// 0 — успех, 1 — предупреждение, 2 — ошибка.
extern "C" void BottleSortNotify(int type)
{
    UINotificationFeedbackType feedbackType = UINotificationFeedbackTypeSuccess;
    if (type == 1)
        feedbackType = UINotificationFeedbackTypeWarning;
    else if (type >= 2)
        feedbackType = UINotificationFeedbackTypeError;

    UINotificationFeedbackGenerator *generator = [[UINotificationFeedbackGenerator alloc] init];
    [generator prepare];
    [generator notificationOccurred:feedbackType];
}
