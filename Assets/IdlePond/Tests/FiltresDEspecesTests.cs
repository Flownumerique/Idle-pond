using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// La mémoire de défilement des tiroirs. Les filtres des tribus (ticket #35) sont partis
    /// avec le panneau Mare refait (2026-12-21) : une seule liste, tous lieux.
    public class FiltresDEspecesTests
    {
        [Test]
        public void Chaque_tiroir_retrouve_sa_position_sauf_par_un_lien()
        {
            var memoire = new MemoireDeDefilement();
            Assert.That(memoire.Retrouver(Tiroir.Especes), Is.EqualTo(Vector2.zero));
            memoire.Garder(Tiroir.Especes, new Vector2(0, 420));
            memoire.Garder(Tiroir.Oeuf, new Vector2(0, 90));
            Assert.That(memoire.Retrouver(Tiroir.Especes), Is.EqualTo(new Vector2(0, 420)));
            Assert.That(memoire.Retrouver(Tiroir.Oeuf), Is.EqualTo(new Vector2(0, 90)));
            memoire.ParUnLien();
            Assert.That(memoire.Retrouver(Tiroir.Especes), Is.EqualTo(Vector2.zero), "un lien montre le haut");
            Assert.That(memoire.Retrouver(Tiroir.Especes), Is.EqualTo(Vector2.zero), "et la position est oubliée");
            Assert.That(memoire.Retrouver(Tiroir.Oeuf), Is.EqualTo(new Vector2(0, 90)), "le lien ne vaut qu'une fois");
        }
    }
}
