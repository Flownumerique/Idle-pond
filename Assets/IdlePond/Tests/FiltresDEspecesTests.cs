using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #35 (complément UI/UX V2) : filtres de la liste des espèces, et mémoire du
    /// défilement par tiroir (#26).
    /// </summary>
    public class FiltresDEspecesTests
    {
        static EtatJeu Avec(double mana, int paliers)
        {
            var e = Reducteur.EtatInitial(1);
            return e with
            {
                Cycle = e.Cycle with { ManaCourant = new Decimal(mana), PaliersOuverts = paliers },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e30) },
            };
        }

        [Test]
        public void Toutes_retient_tout()
        {
            var etat = Avec(0, 1);
            Assert.That(Especes.Toutes.All(e => Mare.Retenue(FiltreDEspeces.Toutes, etat, e)), Is.True);
        }

        [Test]
        public void Le_lieu_actuel_est_celui_du_fond()
        {
            var etat = Avec(0, 1);
            var premiere = Especes.Toutes.First(e => e.Palier == 0);
            Assert.That(Mare.Retenue(FiltreDEspeces.LieuActuel, etat, premiere), Is.True);
            var ailleurs = Especes.Toutes.First(e => Assises.DuPalier(e.Palier).Id != Assises.DuPalier(0).Id);
            Assert.That(Mare.Retenue(FiltreDEspeces.LieuActuel, etat, ailleurs), Is.False);
        }

        [Test]
        public void Disponible_veut_dire_atteinte_et_payable()
        {
            var premiere = Especes.Toutes.First(e => e.Palier == 0);
            Assert.That(Mare.Retenue(FiltreDEspeces.Disponibles, Avec(1e20, 1), premiere), Is.True);
            Assert.That(Mare.Retenue(FiltreDEspeces.Disponibles, Avec(0, 1), premiere), Is.False, "rien en poche");
            var plusBas = Especes.Toutes.First(e => e.Palier >= 1);
            Assert.That(Mare.Retenue(FiltreDEspeces.Disponibles, Avec(1e20, 1), plusBas), Is.False, "hors d'atteinte");
        }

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

        [Test]
        public void Les_filtres_restent_dans_le_territoire_gere()
        {
            var etat = Avec(1e20, 10);
            foreach (var filtre in new[] { FiltreDEspeces.Toutes, FiltreDEspeces.LieuActuel, FiltreDEspeces.Disponibles })
            {
                Assert.That(Especes.Toutes.Where(e => Mare.Retenue(filtre, etat, e, "noue")).All(e => e.Assise == "noue"), Is.True);
                Assert.That(Especes.Toutes.Any(e => Mare.Retenue(filtre, etat, e, "saumure")), Is.False);
            }
        }
    }
}
