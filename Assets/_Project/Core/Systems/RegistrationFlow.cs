using System;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Persistence;

namespace Lutra.Core.Systems
{
    /// <summary>
    /// Registro a medias. La cuenta de Firebase se crea en la pantalla de Registro (hace falta el
    /// UID para el perfil), pero el registro solo termina al aceptar el consentimiento. Si el
    /// usuario lo abandona (atrás en el primer paso del onboarding o "No acepto" en el
    /// consentimiento) se borra la cuenta entera, para que no quede una cuenta sin terminar que
    /// ocupa el email.
    ///
    /// Solo se borra la cuenta creada en esta ejecución de la app (AuthManager guarda sus
    /// credenciales en memoria). Una cuenta sin perfil que llega por el login o al abrir la app
    /// podría tener datos en Firestore que no se han podido leer (sin conexión): con esa solo se
    /// cierra la sesión, y al volver a entrar se retoma el onboarding.
    /// </summary>
    public static class RegistrationFlow
    {
        private static AuthManager Auth => ServiceLocator.Get<AuthManager>();

        /// <summary>true si la cuenta con sesión iniciada se acaba de crear y aún no ha terminado el registro.</summary>
        public static bool IsPending => Auth != null && Auth.HasRegistrationCredentials;

        /// <summary>Al aceptar el consentimiento: el registro ha terminado.</summary>
        public static void Complete() => Auth?.ForgetRegistrationCredentials();

        /// <summary>
        /// Abandona el registro. Cuenta recién creada: borra los datos locales, el perfil en
        /// Firestore y el usuario de Firebase Auth. Si no, o si Firebase no deja borrarla, cierra la sesión.
        /// </summary>
        public static async Task CancelAsync()
        {
            var auth = Auth;
            if (auth == null) return;

            if (!auth.HasRegistrationCredentials)
            {
                auth.Logout();
                return;
            }

            string uid = auth.CurrentUserId;

            try { await ServiceLocator.Get<DataRepository>().DeleteAllData(); }
            catch (Exception ex) { Debug.LogError($"[RegistrationFlow] Datos locales: {ex.Message}"); }

            if (!string.IsNullOrEmpty(uid))
            {
                try { await ServiceLocator.Get<FirestoreManager>().DeleteUserData(uid); }
                catch (Exception ex) { Debug.LogWarning($"[RegistrationFlow] Firestore: {ex.Message}"); }
            }

            try
            {
                await auth.DeleteAccount();
                Debug.Log("[RegistrationFlow] Registro cancelado: cuenta borrada.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RegistrationFlow] No se pudo borrar la cuenta: {ex.Message}");
                auth.Logout();
            }
        }
    }
}
