using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Lutra.Core.Data.Models;
using Lutra.Core.Localization;
using Lutra.Features.SafeZone;

namespace Lutra.Tests
{
    /// <summary>Carga la tabla real una vez para todos los tests (sin Resources).</summary>
    [SetUpFixture]
    public class LocalizationSetup
    {
        public static string TablePath
            => Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Resources", "Localization", "Strings.csv");

        [OneTimeSetUp]
        public void LoadTable() => Loc.UseTable(LocalizationTable.Parse(File.ReadAllText(TablePath)));
    }

    public class LocalizationTests
    {
        private const string Sample =
            "key;es;en;context\n" +
            "hello;Hola, {name};Hi, {name};\n" +
            "only_es;Solo español;;\n" +
            "quoted;\"Uno; \"\"dos\"\"\";\"One; \"\"two\"\"\";\n" +
            "lines;A\\nB;A\\nB;\n" +
            "mood;Media {m:0.0} el {d:d MMMM};Average {m:0.0} on {d:d MMMM};\n" +
            "days.one;{n} día;{n} day;\n" +
            "days.other;{n} días de {total};{n} days of {total};\n";

        private static Localizer _localizer(string language) => new Localizer(LocalizationTable.Parse(Sample), language);

        // ── Lectura del CSV ────────────────────────────────────────────

        [Test]
        public void Csv_ComillasSeparadoresYSaltos()
        {
            Assert.AreEqual("Uno; \"dos\"", _localizer("es").T("quoted"));
            Assert.AreEqual("A\nB", _localizer("en").T("lines"));
        }

        [Test]
        public void Csv_AceptaComasBomYFinDeLineaDeWindows()
        {
            var table = LocalizationTable.Parse("\uFEFFkey,es,en\r\na,\"Sí, claro\",Sure\r\n\r\nb,Bien,Fine");
            Assert.AreEqual("Sí, claro", table.Get("a", "es"));
            Assert.AreEqual("Fine", table.Get("b", "en"));
            Assert.AreEqual(2, table.Keys.Count);
        }

        [Test]
        public void Csv_ErroresClaros()
        {
            Assert.Throws<FormatException>(() => LocalizationTable.Parse("clave;es\na;b"));
            Assert.Throws<FormatException>(() => LocalizationTable.Parse("key;es\na;\"b"));
            Assert.AreEqual(1, LocalizationTable.Parse("key;es\na;1\na;2").DuplicateKeys.Count);
        }

        // ── Textos ─────────────────────────────────────────────────────

        [Test]
        public void Texto_SustituyeDatosYUsaElFormatoDelIdioma()
        {
            var day = new DateTime(2026, 3, 5);
            Assert.AreEqual("Hi, Ana", _localizer("en").T("hello", ("name", "Ana")));
            Assert.AreEqual("Media 3,5 el 5 marzo", _localizer("es").T("mood", ("m", 3.5f), ("d", day)));
            Assert.AreEqual("Average 3.5 on 5 March", _localizer("en").T("mood", ("m", 3.5f), ("d", day)));
        }

        [Test]
        public void Texto_ElDatoDelUsuarioNoSeInterpreta()
            => Assert.AreEqual("Hola, {name}", _localizer("es").T("hello", ("name", "{name}")));

        [Test]
        public void Texto_SinTraduccionUsaElEspanolYSinClaveLaMuestra()
        {
            Assert.AreEqual("Solo español", _localizer("en").T("only_es"));
            Assert.AreEqual("no.existe", _localizer("en").T("no.existe"));
        }

        [Test]
        public void Plural_SoloElUnoEsSingular()
        {
            Assert.AreEqual("1 day", _localizer("en").Plural("days", 1));
            Assert.AreEqual("0 días de 9", _localizer("es").Plural("days", 0, ("total", 9)));
            Assert.AreEqual("5 days of 9", _localizer("en").Plural("days", 5, ("total", 9)));
        }

        [Test]
        public void Pseudo_AlargaSinRomperLosDatos()
        {
            string text = _localizer(Languages.Pseudo).T("hello", ("name", "Ana"));
            StringAssert.StartsWith("[Hola, Ana", text);
            StringAssert.EndsWith("~]", text);
        }

        // ── Elección de idioma ─────────────────────────────────────────

        [Test]
        public void Idioma_ElegidoODelMovil()
        {
            Assert.AreEqual("es", Languages.Resolve("es", "en", Languages.All));
            Assert.AreEqual("en", Languages.Resolve("",   "en", Languages.All));
            Assert.AreEqual("es", Languages.Resolve(null, "es", Languages.All));
            Assert.AreEqual("en", Languages.Resolve("",   "fr", Languages.All));
        }

        [Test]
        public void Idioma_SinPublicarNoSeMuestra()
            => Assert.AreEqual("es", Languages.Resolve("en", "en", new[] { "es" }));

        [Test]
        public void Idioma_UsuarioNuevoNoTieneIdiomaElegido()
            => Assert.IsEmpty(new AppSettings().Language);

        // ── Tabla real ─────────────────────────────────────────────────

        private static LocalizationTable _realTable()
            => LocalizationTable.Parse(File.ReadAllText(LocalizationSetup.TablePath));

        [Test]
        public void Tabla_SinRepetidasNiCaracteresRotos()
        {
            CollectionAssert.IsEmpty(_realTable().DuplicateKeys);
            // Excel guardado sin UTF-8 rompe las tildes
            Assert.IsFalse(File.ReadAllText(LocalizationSetup.TablePath).Contains("\uFFFD"),
                "Guarda la tabla como \"CSV UTF-8\"");
        }

        [Test]
        public void Tabla_TodoTraducidoConLosMismosDatosYEtiquetas()
        {
            var table  = _realTable();
            var errors = (from key in table.Keys
                          from language in Languages.All
                          let text = table.Get(key, language)
                          where text == null || _tokens(text) != _tokens(table.Get(key, Languages.Source))
                          select $"{key} [{language}]: {text ?? "sin traducir"}").ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        /// <summary>Datos {x} y etiquetas de texto enriquecido, sin importar el orden ni el formato.</summary>
        private static string _tokens(string text)
        {
            if (text == null) return string.Empty;
            var data = Localizer.Placeholder.Matches(text).Cast<Match>().Select(m => m.Groups[1].Value);
            var tags = Regex.Matches(text, @"</?\w+").Cast<Match>().Select(m => m.Value);
            return string.Join("|", data.Concat(tags).OrderBy(x => x, StringComparer.Ordinal));
        }

        [Test]
        public void Tabla_CadaPluralTieneSusDosFormas()
        {
            var table  = _realTable();
            var errors = table.Keys.Where(k => k.EndsWith(".one")   && !table.Contains(k.Substring(0, k.Length - 4) + ".other")
                                            || k.EndsWith(".other") && !table.Contains(k.Substring(0, k.Length - 6) + ".one"));
            CollectionAssert.IsEmpty(errors);
        }

        [Test]
        public void Tabla_ExistenLasClavesUsadasEnElCodigoYEnLasEscenas()
        {
            var    table   = _realTable();
            string assets  = Path.Combine(Directory.GetCurrentDirectory(), "Assets");
            string project = Path.Combine(assets, "_Project");
            var    missing = new System.Collections.Generic.List<string>();
            var    prefixes = new System.Collections.Generic.HashSet<string>(table.Keys.Select(k => k.Split('.')[0]));

            foreach (string file in Directory.GetFiles(project, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains("EditMode")) continue;
                // Todo literal con forma de clave ("pantalla.elemento") cuyo primer tramo exista en la tabla
                foreach (string line in File.ReadLines(file).Where(l => !l.TrimStart().StartsWith("//")))
                    foreach (Match m in Regex.Matches(line, @"(?<![$\w])""([a-z0-9_]+(?:\.[a-z0-9_]+)+)"""))
                    {
                        string key = m.Groups[1].Value;
                        if (!key.EndsWith(".csv") && prefixes.Contains(key.Split('.')[0]) && !table.Contains(key) && !table.Contains(key + ".other"))
                            missing.Add($"{Path.GetFileName(file)}: {key}");
                    }
            }

            string guid = _localizedTextGuid(project);
            if (guid != null)
                foreach (string file in Directory.GetFiles(Path.Combine(assets, "Scenes"), "*.unity")
                             .Concat(Directory.GetFiles(project, "*.prefab", SearchOption.AllDirectories)))
                    foreach (string block in Regex.Split(File.ReadAllText(file), @"^--- ", RegexOptions.Multiline))
                    {
                        if (!block.Contains(guid)) continue;
                        string key = Regex.Match(block, @"^  _key: ?(.*?)\r?$", RegexOptions.Multiline).Groups[1].Value;
                        if (!table.Contains(key)) missing.Add($"{Path.GetFileName(file)}: \"{key}\"");
                    }

            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void ListaDeEscenas_SusClavesEstanEnLaTabla()
        {
            var    table = _realTable();
            string path  = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "_Project", "Core",
                                        "Localization", "Editor", "SceneTexts.csv");
            var    map   = LocalizationTable.Parse(File.ReadAllText(path));

            CollectionAssert.IsEmpty(map.DuplicateKeys);
            CollectionAssert.IsEmpty(map.Keys.Select(k => map.Get(k, "text_key")).Where(k => !table.Contains(k)));
        }

        private static string _localizedTextGuid(string project)
        {
            string meta = Path.Combine(project, "UI", "Components", "LocalizedText.cs.meta");
            return File.Exists(meta) ? Regex.Match(File.ReadAllText(meta), @"guid: (\w+)").Groups[1].Value : null;
        }

        [Test]
        public void Tabla_ExistenLasClavesQueSeComponenEnElCodigo()
        {
            var emotions = Enum.GetValues(typeof(EmotionType)).Cast<EmotionType>().ToList();
            var keys = emotions.Select(e => e.LocKey())
                .Concat(emotions.SelectMany(e => new[] { 1, 2 }.Select(i => $"postgame.message.{e.ToString().ToLowerInvariant()}.{i}")))
                .Concat(Enum.GetValues(typeof(AffectQuadrant)).Cast<AffectQuadrant>().Select(q => q.LocKey()))
                .Concat(Enum.GetValues(typeof(HobbyType)).Cast<HobbyType>().Select(h => h.LocKey()))
                .Concat(Enum.GetValues(typeof(MinigameType)).Cast<MinigameType>().Select(g => g.LocKey()))
                .Concat(Enum.GetValues(typeof(MinigameTag)).Cast<MinigameTag>().Select(t => t.LocKey()))
                .Concat(Enum.GetValues(typeof(StarRarity)).Cast<StarRarity>().Select(r => r.LocKey()))
                .Concat(Enum.GetValues(typeof(ItemSize)).Cast<ItemSize>().Where(x => x != ItemSize.None).Select(x => x.LocKey()))
                .Concat(new[] { "week", "month" }.SelectMany(p =>
                    new[] { "none", "better", "lower", "similar" }.Select(t => $"stats.summary.{p}.{t}")
                        .Concat(new[] { "more", "less", "same" }.Select(c => $"stats.stability.{p}.{c}"))))
                .Concat(Enumerable.Range(1, 5).Select(i => $"who5.item.{i}"))
                .Concat(Enumerable.Range(0, 6).Select(i => $"who5.option.{i}"))
                .Concat(new[] { "ema", "checkin", "mssd", "inertia", "emodiversity", "who5", "valid" }
                    .SelectMany(g => new[] { $"report.glossary.{g}.term", $"report.glossary.{g}.text" }))
                .Append("stats.summary.alltime.none");

            var table = _realTable();
            CollectionAssert.IsEmpty(keys.Where(k => !table.Contains(k)).Distinct());
        }

        [Test]
        public void Tabla_TieneLosTextosDeEstrellasObjetosYMinijuegos()
        {
            var    table   = _realTable();
            string folder  = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "_Project", "Core", "Data", "ScriptableObjects");
            var    wrong   = new System.Collections.Generic.List<string>();
            int    checkedTexts = 0;

            foreach (string file in Directory.GetFiles(folder, "*.asset", SearchOption.AllDirectories))
            {
                string yaml   = File.ReadAllText(file).Replace("\r\n", "\n");
                string starId = _assetField(yaml, "starId"), itemId = _assetField(yaml, "itemId"), game = _assetField(yaml, "minigameType");
                var    texts  = new System.Collections.Generic.Dictionary<string, string>();

                if (starId != null)
                {
                    texts[$"star.{starId}.name"] = _assetField(yaml, "displayName");
                    foreach (string field in new[] { "weight", "age", "description", "phrase" })
                        texts[$"star.{starId}.{field}"] = _assetField(yaml, field);
                }
                else if (itemId != null) texts[$"item.{itemId}.name"] = _assetField(yaml, "displayName");
                else if (game != null && _assetField(yaml, "displayName") != null)
                {
                    string key = ((MinigameType)int.Parse(game)).LocKey();
                    texts[key]                  = _assetField(yaml, "displayName");
                    texts[key + ".description"] = _assetField(yaml, "description");
                }

                foreach (var text in texts)
                {
                    checkedTexts++;
                    if (table.Get(text.Key, Languages.Spanish) != text.Value)
                        wrong.Add($"{Path.GetFileName(file)} → {text.Key}: \"{text.Value}\"");
                }
            }

            Assert.Greater(checkedTexts, 150);
            CollectionAssert.IsEmpty(wrong, "El texto del asset no coincide con la tabla (en la app se ve el de la tabla)");
        }

        /// <summary>Campo de texto de un .asset (YAML de Unity), con los saltos de línea del archivo deshechos.</summary>
        private static string _assetField(string yaml, string field)
        {
            var match = Regex.Match(yaml, $@"\n  {field}: (.*?)(?=\n  \w+:|\s*\z)", RegexOptions.Singleline);
            if (!match.Success) return null;

            string value = Regex.Replace(match.Groups[1].Value, @"\n\s+", " ").Trim();
            if (value.StartsWith("\"")) value = Regex.Unescape(value.Substring(1, value.Length - 2));
            else if (value.StartsWith("'")) value = value.Substring(1, value.Length - 2).Replace("''", "'");
            value = value.Trim();
            return value.Length == 0 ? null : value;
        }

        [Test]
        public void Motivos_SeGuardanEnEspanolYSeMuestranTraducidos()
        {
            try
            {
                Loc.SetLanguage(Languages.English);
                Assert.AreEqual("Trabajo", MotiveTags.GroupKey("Trabajo"));
                Assert.AreEqual("Work",    MotiveTags.DisplayName("Trabajo"));
                Assert.AreEqual("Deporte", MotiveTags.GroupKey("Football"));
                Assert.AreEqual("Sport",   MotiveTags.DisplayName("Deporte"));
                Assert.AreEqual("Cinema",  MotiveTags.DisplayName("Cinema"));
                Assert.AreEqual("mi perro", MotiveTags.DisplayName("mi perro"));
            }
            finally { Loc.SetLanguage(Languages.Spanish); }
        }

        // ── Textos guardados ───────────────────────────────────────────

        [Test]
        public void TextoGuardado_SeMuestraEnElIdiomaDeCadaMomento()
        {
            string stored = StoredText.Join(new[]
            {
                StoredText.Of("weekly.mood.better", ("from", new DateTime(2026, 9, 7)), ("to", new DateTime(2026, 9, 13)), ("mean", 3.8f)),
                StoredText.Of("weekly.emotion", ("emotion", StoredText.Ref(EmotionType.Anxiety.LocKey())))
            });

            Assert.AreEqual("Semana del 7 sep al 13 sep: tu ánimo medio fue 3,8 de 5, mejor que la semana anterior. " +
                            "La emoción que más registraste fue ansiedad.", StoredText.Render(stored, Loc.For("es")));
            Assert.AreEqual("Week from 7 Sep to 13 Sep: your average mood was 3.8 out of 5, better than the week before. " +
                            "The emotion you logged most was anxiety.", StoredText.Render(stored, Loc.For("en")));
        }

        [Test]
        public void TextoGuardado_PluralAntiguoYCorrupto()
        {
            Assert.AreEqual("+5 monedas", StoredText.Render(StoredText.Plural("units.coins_plus", 5), Loc.For("es")));
            Assert.AreEqual("+1 coin",    StoredText.Render(StoredText.Plural("units.coins_plus", 1), Loc.For("en")));
            Assert.AreEqual(string.Empty, StoredText.Render("loc:[{", Loc.For("es")));
            Assert.IsNull(StoredText.Render(null, Loc.For("es")));
        }

        [TestCase("¡Racha de 7 días!", "7-day streak!")]
        [TestCase("Check-in del día", "Daily check-in")]
        [TestCase("+5 monedas", "+5 coins")]
        [TestCase("+1 monedas", "+1 coin")]
        [TestCase("+20 monedas · ¡Nuevo récord!", "+20 coins · New record!")]
        [TestCase("Pompa va completado", "Bubble Pop completed")]
        [TestCase("Cuestionario de bienestar", "Well-being questionnaire")]
        [TestCase("Cuestionario de bienestar completado", "Well-being questionnaire completed")]
        [TestCase("Ya puedes responder tu cuestionario de bienestar: 5 preguntas, alrededor de 1 minuto.",
                  "You can now answer your well-being questionnaire: 5 questions, about 1 minute.")]
        [TestCase("Si lo necesitas, el 024 te atiende gratis y a cualquier hora. En emergencias, llama al 112.",
                  "If you need it, in Spain you can call 024 for free at any time. In an emergency, call 112.")]
        [TestCase("Semana del 7 sep al 13 sept.: tu ánimo medio fue 3,8 de 5, mejor que la semana anterior. " +
                  "La emoción que más registraste fue ansiedad. Lo que más te ayudó: Lutra Voladora.",
                  "Week from 7 Sep to 13 Sep: your average mood was 3.8 out of 5, better than the week before. " +
                  "The emotion you logged most was anxiety. What helped you most: Flying Lutra.")]
        [TestCase("Un texto cualquiera", "Un texto cualquiera")]
        public void NotificacionAntigua_SeTraduce(string saved, string english)
        {
            Assert.AreEqual(english, StoredText.Render(saved, Loc.For("en")));
            Assert.AreEqual(saved,   StoredText.Render(saved, Loc.For("es")));
        }

        [Test]
        public void Loc_CambiaDeIdioma()
        {
            try
            {
                Assert.AreEqual("1 día", Loc.Plural("units.days", 1));
                Loc.SetLanguage(Languages.English);
                Assert.AreEqual("3 days", Loc.Plural("units.days", 3));
                Assert.AreEqual("Cancelar", Loc.For(Languages.Spanish).T("common.cancel"));
            }
            finally { Loc.SetLanguage(Languages.Spanish); }
        }
    }
}
