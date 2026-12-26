using System.IO;
using NUnit.Framework;
using Lutra.Core.Localization;
using Lutra.Features.Charts;

namespace Lutra.Tests
{
    public class DiaryLanguageTests
    {
        private static readonly DiaryLexicon Lexicon = DiaryLexicon.Parse(
            "# prueba\n[negativo]\ntrist*\nmal\npreocup*\n[positivo]\nfeliz\nalegr*\n");

        [Test]
        public void CuentaPalabrasPrimeraPersonaYEmociones()
        {
            var c = DiaryLanguageAnalyzer.Analyze("Hoy me sentí MUY triste, pero mi hermana me alegró.", Lexicon);
            Assert.AreEqual(10, c.Words);
            Assert.AreEqual(3, c.FirstPerson);   // me, mi, me
            Assert.AreEqual(1, c.Negative);      // triste
            Assert.AreEqual(1, c.Positive);      // alegró
        }

        [Test]
        public void IgnoraTildesYMayusculas()
        {
            var c = DiaryLanguageAnalyzer.Analyze("PREOCUPACIÓN preocupacion Mío", Lexicon);
            Assert.AreEqual(2, c.Negative);
            Assert.AreEqual(1, c.FirstPerson);
        }

        [Test]
        public void PalabraExactaNoCapturaOtras()
        {
            var c = DiaryLanguageAnalyzer.Analyze("Hice la maleta", Lexicon);   // "mal" es exacta
            Assert.AreEqual(0, c.Negative);
        }

        [Test]
        public void SinDiccionario_SoloCuentaPalabras()
        {
            var c = DiaryLanguageAnalyzer.Analyze("Estoy triste", null);
            Assert.AreEqual(2, c.Words);
            Assert.AreEqual(0, c.Negative);
        }

        [Test]
        public void Ingles_PrimeraPersonaYContracciones()
        {
            var lexicon = DiaryLexicon.Parse("[negativo]\nsad\n[positivo]\nhappy\n");
            var c = DiaryLanguageAnalyzer.Analyze("I'm sad, but my sister didn't leave me.", lexicon, Languages.English);
            Assert.AreEqual(8, c.Words);         // I, sad, but, my, sister, didn, leave, me
            Assert.AreEqual(3, c.FirstPerson);   // I, my, me
            Assert.AreEqual(1, c.Negative);
        }

        [Test]
        public void DetectaElIdiomaDeCadaEntrada()
        {
            Assert.AreEqual(Languages.English, DiaryLanguageDetector.Detect("Today I felt really tired but the evening was nice"));
            Assert.AreEqual(Languages.Spanish, DiaryLanguageDetector.Detect("Hoy me he sentido cansada pero la tarde ha ido bien"));
            Assert.AreEqual(Languages.Spanish, DiaryLanguageDetector.Detect("Hoy he visto The Crown con mi hermana y me ha gustado"));
            Assert.AreEqual(Languages.Spanish, DiaryLanguageDetector.Detect(""));
        }

        [Test]
        public void DiccionarioIngles_SeCargaYEvitaFalsosPositivos()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Resources", "DiaryLexicon_en.txt");
            var lexicon = DiaryLexicon.Parse(File.ReadAllText(path));
            Assert.Greater(lexicon.EntryCount, 150);

            var c = DiaryLanguageAnalyzer.Analyze(
                "I put the saddle on and hoped for content weather. I feel hopeless and anxious, but grateful.", lexicon, Languages.English);
            Assert.AreEqual(2, c.Negative);   // hopeless, anxious (no "saddle")
            Assert.AreEqual(1, c.Positive);   // grateful
        }

        [Test]
        public void Porcentajes()
        {
            var c = new DiaryLanguageCounts { Words = 50, FirstPerson = 5, Negative = 2, Positive = 1 };
            Assert.AreEqual(10f, c.PctFirstPerson, 0.001f);
            Assert.AreEqual(4f,  c.PctNegative,    0.001f);
            Assert.AreEqual(2f,  c.PctPositive,    0.001f);
        }

        [Test]
        public void DiccionarioReal_SeCargaYEvitaFalsosPositivos()
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Resources", "DiaryLexicon_es.txt");
            if (!File.Exists(path)) Assert.Ignore("Diccionario no accesible desde este directorio de trabajo.");

            var lexicon = DiaryLexicon.Parse(File.ReadAllText(path));
            Assert.Greater(lexicon.EntryCount, 150);

            var c = DiaryLanguageAnalyzer.Analyze(
                "Solo quiero aterrizar, ver el contenido y los precios. Estoy agobiada y aterrada, pero contenta.", lexicon);
            Assert.AreEqual(2, c.Negative);   // agobiada, aterrada (no "solo", "aterrizar")
            Assert.AreEqual(1, c.Positive);   // contenta (no "contenido", "precios")
        }
    }
}
