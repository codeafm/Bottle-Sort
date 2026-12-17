#import <Foundation/Foundation.h>
#include <string.h>

// Страна для рейтинга. IL2CPP сам освобождает возвращённую строку через free, поэтому strdup.
extern "C" {
    // Часовой пояс телефон ставит сам по месту, где он находится, — по нему страна точнее, чем по настройкам.
    const char* BSTimeZoneName() {
        NSString *name = [[NSTimeZone localTimeZone] name];
        return name != nil ? strdup([name UTF8String]) : NULL;
    }

    const char* BSRegionCode() {
        NSString *code = [[NSLocale currentLocale] objectForKey:NSLocaleCountryCode];
        return code != nil ? strdup([code UTF8String]) : NULL;
    }
}
