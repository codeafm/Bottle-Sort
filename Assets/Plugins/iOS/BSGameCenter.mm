#import <Foundation/Foundation.h>
#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

// Game Center: вход и сохранение прогресса в iCloud через GKSavedGame.
// Ответы уходят в Unity сообщениями объекту CloudSave (CloudSave.cs).
extern void UnitySendMessage(const char* obj, const char* method, const char* msg);
extern UIViewController* UnityGetGLViewController();

static NSString* const SaveName = @"progress";
// Разделитель между несколькими версиями сохранения с разных устройств.
static NSString* const Separator = @"\n<<<save>>>\n";
static UIViewController* pendingLogin;
static BOOL handlerSet;
static BOOL wantsLoginScreen;

static void Send(const char* method, NSString* text) {
    UnitySendMessage("CloudSave", method, text != nil ? [text UTF8String] : "");
}

static void ReportPlayer() {
    GKLocalPlayer* player = [GKLocalPlayer localPlayer];
    if (player.isAuthenticated)
        Send("OnAuthenticated", player.displayName);
}

static NSArray<GKSavedGame*>* Ours(NSArray<GKSavedGame*>* games) {
    NSMutableArray* list = [NSMutableArray array];
    for (GKSavedGame* game in games)
        if ([game.name isEqualToString:SaveName])
            [list addObject:game];
    return list;
}

extern "C" {
    // interactive = NO при запуске игры: экран входа не показываем, только тихо проверяем.
    void BSGCAuthenticate(bool interactive) {
        dispatch_async(dispatch_get_main_queue(), ^{
            GKLocalPlayer* player = [GKLocalPlayer localPlayer];
            if (player.isAuthenticated) {
                ReportPlayer();
                return;
            }
            if (interactive && pendingLogin != nil) {
                [UnityGetGLViewController() presentViewController:pendingLogin animated:YES completion:nil];
                pendingLogin = nil;
                return;
            }
            if (handlerSet) {
                // iOS даёт показать вход один раз за запуск; если игрок его закрыл — только через Настройки.
                if (interactive)
                    Send("OnAuthFailed", @"settings");
                return;
            }
            handlerSet = YES;
            wantsLoginScreen = interactive;
            player.authenticateHandler = ^(UIViewController* login, NSError* error) {
                if (login != nil) {
                    if (wantsLoginScreen) {
                        wantsLoginScreen = NO;
                        [UnityGetGLViewController() presentViewController:login animated:YES completion:nil];
                    } else {
                        pendingLogin = login;
                        Send("OnAuthFailed", @"silent");
                    }
                    return;
                }
                if ([GKLocalPlayer localPlayer].isAuthenticated)
                    ReportPlayer();
                else
                    Send("OnAuthFailed", error != nil ? error.localizedDescription : @"");
            };
        });
    }

    // Все версии сохранения (их может быть несколько, если играли на двух устройствах), склеенные через Separator.
    void BSGCLoad() {
        [[GKLocalPlayer localPlayer] fetchSavedGamesWithCompletionHandler:^(NSArray<GKSavedGame*>* games, NSError* error) {
            if (error != nil) {
                Send("OnLoadFailed", error.localizedDescription);
                return;
            }
            NSArray<GKSavedGame*>* ours = Ours(games);
            if (ours.count == 0) {
                Send("OnLoaded", @"");
                return;
            }
            NSMutableArray<NSString*>* texts = [NSMutableArray array];
            dispatch_group_t group = dispatch_group_create();
            NSObject* lock = [NSObject new];
            for (GKSavedGame* game in ours) {
                dispatch_group_enter(group);
                [game loadDataWithCompletionHandler:^(NSData* data, NSError* loadError) {
                    if (data != nil && loadError == nil) {
                        NSString* text = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
                        if (text != nil) {
                            @synchronized (lock) { [texts addObject:text]; }
                        }
                    }
                    dispatch_group_leave(group);
                }];
            }
            dispatch_group_notify(group, dispatch_get_main_queue(), ^{
                Send("OnLoaded", [texts componentsJoinedByString:Separator]);
            });
        }];
    }

    // Пишем слитый прогресс; если в облаке несколько версий, этой записью разрешаем конфликт.
    void BSGCSave(const char* json) {
        NSData* data = [[NSString stringWithUTF8String:json] dataUsingEncoding:NSUTF8StringEncoding];
        GKLocalPlayer* player = [GKLocalPlayer localPlayer];
        [player fetchSavedGamesWithCompletionHandler:^(NSArray<GKSavedGame*>* games, NSError* error) {
            NSArray<GKSavedGame*>* ours = error == nil ? Ours(games) : @[];
            if (ours.count > 1) {
                [player resolveConflictingSavedGames:ours withData:data completionHandler:^(NSArray<GKSavedGame*>* saved, NSError* resolveError) {
                    Send(resolveError != nil ? "OnSaveFailed" : "OnSaved", resolveError.localizedDescription);
                }];
                return;
            }
            [player saveGameData:data withName:SaveName completionHandler:^(GKSavedGame* saved, NSError* saveError) {
                Send(saveError != nil ? "OnSaveFailed" : "OnSaved", saveError.localizedDescription);
            }];
        }];
    }
}
