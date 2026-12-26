using System;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.Persistence;
using Lutra.UI.Theme;

namespace Lutra.Core.Systems
{
    /// <summary>
    /// Entrada a la app con la sesión de Firebase ya iniciada. Es el mismo recorrido al abrir la app
    /// (GameManager) y tras el login (LoginController):
    ///   1. Perfil local de otra cuenta → se borran los datos locales.
    ///   2. Sin perfil local → se restaura desde Firestore.
    ///   3. Sin perfil en ningún lado → OnboardingProfile.
    ///   4. Con perfil → paleta cultural, sincronización y MainMenu o EmotionCheck (vía ConsentGate).
    /// </summary>
    public static class SessionFlow
    {
        /// <summary>
        /// Decide la pantalla de entrada y navega a ella.
        /// </summary>
        /// <param name="alwaysWaitForSync">
        /// true (login): espera siempre a la sincronización. false (arranque): si ya hay check-in local
        /// de hoy se sincroniza en segundo plano para no retrasar la entrada.
        /// </param>
        /// <returns>
        /// false si no hay perfil local y no se pudo consultar Firestore. En ese caso no navega: NO se
        /// puede abrir el onboarding, porque la cuenta podría tener ya un perfil y se sobrescribiría.
        /// </returns>
        public static async Task<bool> EnterAsync(bool alwaysWaitForSync)
        {
            var repo = ServiceLocator.Get<DataRepository>();
            string uid = ServiceLocator.Get<AuthManager>().CurrentUserId;

            UserProfile profile = await repo.GetUserProfile();
            bool restored = false;

            if (profile != null && !string.IsNullOrEmpty(profile.FirebaseUserId) && profile.FirebaseUserId != uid)
            {
                Debug.Log("[SessionFlow] Perfil local de otra cuenta → limpiando datos locales.");
                await repo.DeleteAllData();
                profile = null;
            }

            if (profile == null)
            {
                try
                {
                    profile = await ServiceLocator.Get<FirestoreManager>().GetUserProfile(uid);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SessionFlow] No se pudo consultar Firestore: {ex.Message}");
                    return false;
                }

                if (profile == null)
                {
                    Debug.Log("[SessionFlow] Sin perfil → OnboardingProfile.");
                    AppStateMachine.Instance.TransitionTo(AppState.OnboardingProfile);
                    return true;
                }

                await repo.SaveUserProfile(profile, sync: false);
                restored = true;
                Debug.Log("[SessionFlow] Perfil restaurado desde Firestore.");
            }

            ServiceLocator.Get<ThemeManager>().SetActiveCulture(profile.Culture);

            // Si hay que decidir con datos remotos (perfil recién restaurado o sin check-in local hoy,
            // que pudo hacerse en otro dispositivo) se espera a la sincronización
            var streaks = ServiceLocator.Get<StreakManager>();
            bool checkedInToday = await streaks.HasCheckedInToday();

            if (alwaysWaitForSync || restored || !checkedInToday)
            {
                await CloudSync.SyncAllAsync(repo);
                checkedInToday = await streaks.HasCheckedInToday();
            }
            else
            {
                _ = CloudSync.SyncAllAsync(repo);
            }

            await ServiceLocator.Get<SettingsManager>().ApplyUserLanguageAsync();

            // Sin consentimiento de datos de salud pasa antes por la pantalla de consentimiento
            await ConsentGate.ContinueTo(checkedInToday ? AppState.MainMenu : AppState.EmotionCheck);
            return true;
        }
    }
}
