package com.codeafm.bottlesort;

import android.app.Activity;
import android.os.CancellationSignal;

import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;

import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import com.unity3d.player.UnityPlayer;

import java.util.concurrent.Executors;

// Вход через аккаунт Google: системное окно выбора аккаунта, в ответ — ID-токен Google.
// Токен уходит в Unity (CloudSave.OnGoogleToken), там его меняют на вход в Firebase.
public final class BSGoogleSignIn {
    private BSGoogleSignIn() {}

    public static void signIn(final Activity activity, final String webClientId) {
        GetCredentialRequest request = new GetCredentialRequest.Builder()
                .addCredentialOption(new GetSignInWithGoogleOption.Builder(webClientId).build())
                .build();
        CredentialManager.create(activity).getCredentialAsync(activity, request, new CancellationSignal(),
                Executors.newSingleThreadExecutor(),
                new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                    @Override
                    public void onResult(GetCredentialResponse response) {
                        Credential credential = response.getCredential();
                        if (credential instanceof CustomCredential
                                && GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
                            GoogleIdTokenCredential google = GoogleIdTokenCredential.createFrom(((CustomCredential) credential).getData());
                            UnityPlayer.UnitySendMessage("CloudSave", "OnGoogleToken", google.getIdToken());
                        } else {
                            UnityPlayer.UnitySendMessage("CloudSave", "OnAuthFailed", "unexpected credential");
                        }
                    }

                    @Override
                    public void onError(GetCredentialException error) {
                        String reason = error instanceof GetCredentialCancellationException
                                ? "cancel" : error.getClass().getSimpleName() + ": " + error.getMessage();
                        UnityPlayer.UnitySendMessage("CloudSave", "OnAuthFailed", reason);
                    }
                });
    }
}
