using Lutra.Core.Localization;

namespace Lutra.Features.Consent
{
    /// <summary>
    /// Textos del consentimiento de datos de salud (tabla, consent.*), versión ConsentGate.CurrentVersion.
    /// Si se cambian en cualquiera de los idiomas, subir ConsentGate.CurrentVersion para volver a pedirlo.
    /// </summary>
    public static class ConsentTexts
    {
        public static string Title                      => Loc.T("consent.title");
        public static string Body                       => Loc.T("consent.body");
        public static string RequiredCheck              => Loc.T("consent.required");
        public static string DiaryAnalysisCheck         => Loc.T("consent.diary_analysis");
        public static string DeclinedToast              => Loc.T("consent.declined");
        public static string RegistrationCancelledToast => Loc.T("consent.registration_cancelled");
    }
}
