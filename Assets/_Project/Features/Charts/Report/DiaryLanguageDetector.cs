using System.Collections.Generic;
using Lutra.Core.Localization;

namespace Lutra.Features.Charts
{
    /// <summary>
    /// Idioma de una entrada del diario (español o inglés), por sus palabras más corrientes: el usuario
    /// puede escribir en un idioma distinto al de la app o cambiar con el tiempo. Clase pura, con tests.
    /// </summary>
    public static class DiaryLanguageDetector
    {
        // Sin las que existen en los dos idiomas ("a", "me", "no", "he")
        private static readonly HashSet<string> _spanish = new HashSet<string>
        {
            "el", "la", "los", "las", "un", "una", "de", "del", "al", "que", "y", "en", "es", "mi", "con", "por",
            "para", "se", "lo", "pero", "muy", "yo", "estoy", "esta", "ha", "como", "porque", "mas", "hoy", "ser",
            "fue", "todo", "si", "cuando", "tengo", "nada", "bien", "mal", "dia", "sentido", "siento"
        };

        private static readonly HashSet<string> _english = new HashSet<string>
        {
            "the", "and", "to", "of", "i", "my", "it", "is", "was", "were", "that", "with", "for", "but", "have",
            "had", "am", "so", "this", "in", "on", "at", "be", "been", "not", "you", "we", "they", "she", "about",
            "because", "today", "feel", "felt", "feeling", "very", "all", "when", "day", "good", "bad"
        };

        /// <summary>En caso de empate (textos muy cortos), español.</summary>
        public static string Detect(string text)
        {
            if (string.IsNullOrEmpty(text)) return Languages.Spanish;

            int spanish = 0, english = 0;
            foreach (string word in DiaryLanguageAnalyzer.Tokenize(text))
            {
                if (_spanish.Contains(word)) spanish++;
                if (_english.Contains(word)) english++;
            }
            return english > spanish ? Languages.English : Languages.Spanish;
        }
    }
}
