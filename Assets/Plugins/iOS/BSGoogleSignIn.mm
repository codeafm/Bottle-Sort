#import <Foundation/Foundation.h>
#import <AuthenticationServices/AuthenticationServices.h>
#import <CommonCrypto/CommonDigest.h>
#import <UIKit/UIKit.h>

// Вход через аккаунт Google на iPhone без SDK: системное окно ASWebAuthenticationSession, OAuth с PKCE.
// Возвращает в Unity код и verifier (CloudSave.OnGoogleCode), обмен на токены делает GoogleAccount.cs.
extern void UnitySendMessage(const char* obj, const char* method, const char* msg);

@interface BSGoogleWindow : NSObject <ASWebAuthenticationPresentationContextProviding>
@end

@implementation BSGoogleWindow
- (ASPresentationAnchor)presentationAnchorForWebAuthenticationSession:(ASWebAuthenticationSession*)session {
    for (UIScene* scene in [UIApplication sharedApplication].connectedScenes)
        if ([scene isKindOfClass:[UIWindowScene class]])
            for (UIWindow* window in ((UIWindowScene*)scene).windows)
                if (window.isKeyWindow)
                    return window;
    return [UIApplication sharedApplication].windows.firstObject;
}
@end

static ASWebAuthenticationSession* session;
static BSGoogleWindow* windowProvider;

static NSString* Base64Url(NSData* data) {
    NSString* text = [data base64EncodedStringWithOptions:0];
    text = [text stringByReplacingOccurrencesOfString:@"+" withString:@"-"];
    text = [text stringByReplacingOccurrencesOfString:@"/" withString:@"_"];
    return [text stringByReplacingOccurrencesOfString:@"=" withString:@""];
}

static void Send(const char* method, NSString* text) {
    UnitySendMessage("CloudSave", method, text != nil ? [text UTF8String] : "");
}

extern "C" {
    void BSGoogleSignIn(const char* clientIdText, const char* schemeText) {
        NSString* clientId = [NSString stringWithUTF8String:clientIdText];
        NSString* scheme = [NSString stringWithUTF8String:schemeText];
        NSString* redirect = [scheme stringByAppendingString:@":/oauth2redirect"];

        uint8_t random[32];
        (void)SecRandomCopyBytes(kSecRandomDefault, sizeof(random), random);
        NSString* verifier = Base64Url([NSData dataWithBytes:random length:sizeof(random)]);
        NSData* verifierData = [verifier dataUsingEncoding:NSUTF8StringEncoding];
        uint8_t hash[CC_SHA256_DIGEST_LENGTH];
        CC_SHA256(verifierData.bytes, (CC_LONG)verifierData.length, hash);
        NSString* challenge = Base64Url([NSData dataWithBytes:hash length:sizeof(hash)]);

        NSURLComponents* url = [NSURLComponents componentsWithString:@"https://accounts.google.com/o/oauth2/v2/auth"];
        url.queryItems = @[
            [NSURLQueryItem queryItemWithName:@"client_id" value:clientId],
            [NSURLQueryItem queryItemWithName:@"redirect_uri" value:redirect],
            [NSURLQueryItem queryItemWithName:@"response_type" value:@"code"],
            [NSURLQueryItem queryItemWithName:@"scope" value:@"openid email profile"],
            [NSURLQueryItem queryItemWithName:@"code_challenge" value:challenge],
            [NSURLQueryItem queryItemWithName:@"code_challenge_method" value:@"S256"],
            [NSURLQueryItem queryItemWithName:@"prompt" value:@"select_account"],
        ];

        dispatch_async(dispatch_get_main_queue(), ^{
            session = [[ASWebAuthenticationSession alloc] initWithURL:url.URL callbackURLScheme:scheme
                completionHandler:^(NSURL* callback, NSError* error) {
                    session = nil;
                    if (error != nil || callback == nil) {
                        BOOL cancelled = [error.domain isEqualToString:ASWebAuthenticationSessionErrorDomain]
                            && error.code == ASWebAuthenticationSessionErrorCodeCanceledLogin;
                        Send("OnAuthFailed", cancelled ? @"cancel" : (error.localizedDescription ?: @"google"));
                        return;
                    }
                    NSString* code = nil;
                    for (NSURLQueryItem* item in [NSURLComponents componentsWithURL:callback resolvingAgainstBaseURL:NO].queryItems)
                        if ([item.name isEqualToString:@"code"])
                            code = item.value;
                    if (code == nil) {
                        Send("OnAuthFailed", @"google: no code");
                        return;
                    }
                    Send("OnGoogleCode", [NSString stringWithFormat:@"%@\n%@\n%@", code, verifier, redirect]);
                }];
            windowProvider = [BSGoogleWindow new];
            session.presentationContextProvider = windowProvider;
            [session start];
        });
    }
}
