using NUnit.Framework;
using Lutra.Core.Data.Models;

namespace Lutra.Tests
{
    public class ModelHelpersTests
    {
        [TestCase(EmotionType.Anxiety,     AffectQuadrant.Tension)]
        [TestCase(EmotionType.Overwhelm,   AffectQuadrant.Tension)]
        [TestCase(EmotionType.Frustration, AffectQuadrant.Tension)]
        [TestCase(EmotionType.Sadness,     AffectQuadrant.LowMood)]
        [TestCase(EmotionType.Nostalgia,   AffectQuadrant.Mixed)]
        [TestCase(EmotionType.Calm,        AffectQuadrant.Calm)]
        [TestCase(EmotionType.Energy,      AffectQuadrant.Enthusiasm)]
        [TestCase(EmotionType.Joy,         AffectQuadrant.Enthusiasm)]
        [TestCase(EmotionType.Tiredness,   AffectQuadrant.LowMood)]
        public void Circumplejo(EmotionType emotion, AffectQuadrant expected)
        {
            Assert.AreEqual(expected, emotion.QuadrantOf());
        }

        [Test]
        public void Motivos_Agrupacion()
        {
            Assert.AreEqual("Trabajo",  MotiveTags.GroupKey("Trabajo"));
            Assert.AreEqual("Cinema",   MotiveTags.GroupKey("Cinema"));
            Assert.AreEqual(MotiveTags.OtherKey, MotiveTags.GroupKey("mi perro"));
            Assert.AreEqual(MotiveTags.OtherKey, MotiveTags.GroupKey("2"));
            Assert.AreEqual(MotiveTags.OtherKey, MotiveTags.GroupKey("Football, Tennis"));
            Assert.AreEqual("Cine",    MotiveTags.DisplayName("Cinema"));
            Assert.AreEqual("Trabajo", MotiveTags.DisplayName("Trabajo"));
        }

        [Test]
        public void Motivos_DeportesAntiguosSeAgrupanEnDeporte()
        {
            Assert.AreEqual("Deporte", MotiveTags.GroupKey("Football"));
            Assert.AreEqual("Deporte", MotiveTags.GroupKey("Fitness"));
            Assert.AreEqual("Deporte", MotiveTags.DisplayName("Tennis"));
        }

        [Test]
        public void Motivos_DelPerfilSinRepetir()
        {
            var motives = MotiveTags.ForProfile(new[] { HobbyType.Fitness, HobbyType.Football, HobbyType.Cinema, HobbyType.Languages });
            var keys    = motives.ConvertAll(m => m.key);

            CollectionAssert.AllItemsAreUnique(keys);
            Assert.AreEqual(MotiveTags.Fixed.Length + 2, keys.Count);   // + Cine e Idiomas; Deporte ya es fijo
            CollectionAssert.Contains(keys, "Cinema");
            Assert.AreEqual("Idiomas", motives[keys.IndexOf("Languages")].display);
        }

        [Test]
        public void Motivos_JsonInvalidoDaListaVacia()
        {
            Assert.IsEmpty(MotiveTags.Parse("no es json"));
            Assert.IsEmpty(MotiveTags.Parse(null));
            CollectionAssert.AreEqual(new[] { "Trabajo", "Salud" }, MotiveTags.Parse("[\"Trabajo\",\"Salud\"]"));
        }
    }
}
