using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// `format.ts` n'avait pas de test dédié : ses cas clés sont fixés ici, avec les
    /// valeurs que le TypeScript rendait. Ce sont les chiffres que le joueur lit — un
    /// arrondi qui change se voit à l'écran avant de se voir dans une assertion.
    /// </summary>
    public class FormatTests
    {
        [SetUp, TearDown]
        public void RemettreLaNotation() => Format.Notation = Notation.Suffixes;

        [Test, Description("en notation scientifique, dès 1000, mantisse à deux décimales")]
        public void La_notation_scientifique()
        {
            Format.Notation = Notation.Scientifique;
            Assert.That(Format.Montant(new Decimal(999)), Is.EqualTo("999"));
            Assert.That(Format.Montant(new Decimal(1000)), Is.EqualTo("1,00e+3"));
            Assert.That(Format.Montant(new Decimal(12345)), Is.EqualTo("1,23e+4"));
            Assert.That(Format.Montant(new Decimal(1.5e6)), Is.EqualTo("1,50e+6"));
            Assert.That(Format.Cout(new Decimal(1.5e6)), Is.EqualTo("1,50e+6"));
        }

        [Test, Description("en notation ingénieur, l'exposant est un multiple de 3, trois chiffres significatifs")]
        public void La_notation_ingenieur()
        {
            Format.Notation = Notation.Ingenieur;
            Assert.That(Format.Montant(new Decimal(999)), Is.EqualTo("999"));
            Assert.That(Format.Montant(new Decimal(12345)), Is.EqualTo("12,3e+3"));
            Assert.That(Format.Montant(new Decimal(1.25e6)), Is.EqualTo("1,25e+6"));
            Assert.That(Format.Montant(new Decimal(1.25e7)), Is.EqualTo("12,5e+6"));
            Assert.That(Format.Montant(new Decimal(1.25e8)), Is.EqualTo("125e+6"));
            Assert.That(Format.Montant(Decimal.Pow10(400)), Is.EqualTo("10,0e+399"));
        }

        [Test, Description("en notation ingénieur, la retenue de l'arrondi passe au multiple de 3 suivant")]
        public void La_retenue_en_notation_ingenieur()
        {
            Format.Notation = Notation.Ingenieur;
            Assert.That(Format.Montant(new Decimal(9.996e8)), Is.EqualTo("1,00e+9"));
            Assert.That(Format.Montant(new Decimal(99.96e3)), Is.EqualTo("100e+3"));
        }

        [Test, Description("un montant tient en peu de caractères, avec son suffixe")]
        public void Un_montant_tient_en_peu_de_caracteres()
        {
            foreach (var (v, attendu) in new[]
            {
                (0.0, "0"),
                (5.0, "5"),
                (5.43, "5,4"),
                (12.7, "12"),
                (999.0, "999"),
                (1000.0, "1,00 k"),
                (12345.0, "12,3 k"),
                (1.5e6, "1,50 M"),
                (2.5e9, "2,50 G"),
            })
                Assert.That(Format.Montant(new Decimal(v)), Is.EqualTo(attendu), $"{v}");
        }

        [Test, Description("au-delà du dernier suffixe, un montant passe en écriture exponentielle")]
        public void Au_dela_du_dernier_suffixe_un_montant_passe_en_exponentielle()
        {
            Assert.That(Format.Montant(Decimal.Pow10(21)), Is.EqualTo("1,00 Z"));
            Assert.That(Format.Montant(new Decimal(2.22e25)), Is.EqualTo("22,2 Y"));
            Assert.That(Format.Montant(Decimal.Pow10(30)), Is.EqualTo("1,00 Q"));
            Assert.That(Format.Montant(Decimal.Pow10(33)), Is.EqualTo("1,00e+33"));
            Assert.That(Format.Montant(Decimal.Pow10(400)), Is.EqualTo("1,00e+400"));
            // 9,996e400 s'arrondit à 10,00 : la retenue passe dans l'exposant.
            Assert.That(Format.Montant(new Decimal(9.996).Mul(Decimal.Pow10(400))), Is.EqualTo("1,00e+401"));
        }

        [Test, Description("un coût s'arrondit vers le haut : jamais un bouton grisé sans raison visible")]
        public void Un_cout_s_arrondit_vers_le_haut()
        {
            foreach (var (v, attendu) in new[]
            {
                (58.8, "59"),
                (58.0, "58"),
                (5.04, "5,0"),
                (999.1, "1000"),
                (1500.0, "1,50 k"),
            })
                Assert.That(Format.Cout(new Decimal(v)), Is.EqualTo(attendu), $"{v}");
        }

        [Test, Description("une durée choisit son unité : secondes, minutes, heures, jours")]
        public void Une_duree_choisit_son_unite()
        {
            foreach (var (v, attendu) in new[]
            {
                (0.0, "0 s"),
                (45.0, "45 s"),
                (89.4, "89 s"),
                (90.0, "2 min"),
                (3600.0, "60 min"),
                (5400.0, "1,5 h"),
                (43200.0, "12,0 h"),
                (86400.0, "1 j"),
                (-1.0, "—"),
                (double.NaN, "—"),
            })
                Assert.That(Format.Duree(v), Is.EqualTo(attendu), $"{v}");
        }

        [Test, Description("le premier creux est à fleur d'eau, puis une brasse par creusement")]
        public void La_profondeur_se_mesure_en_brasses()
        {
            Assert.That(Format.Profondeur(0), Is.EqualTo("à fleur d’eau"));
            Assert.That(Format.Profondeur(1), Is.EqualTo("1 brasse"));
            Assert.That(Format.Profondeur(3), Is.EqualTo("3 brasses"));
        }

        [Test, Description("« à fleur d'eau » porte déjà sa préposition : jamais « à à » ni « jusqu'à à »")]
        public void La_fleur_d_eau_ne_double_pas_sa_preposition()
        {
            Assert.That(Format.ALaProfondeur(0), Is.EqualTo("à fleur d’eau"));
            Assert.That(Format.ALaProfondeur(1), Is.EqualTo("à 1 brasse"));
            Assert.That(Format.ALaProfondeur(3), Is.EqualTo("à 3 brasses"));
            Assert.That(Format.JusquA(0), Is.EqualTo("à fleur d’eau"));
            Assert.That(Format.JusquA(1), Is.EqualTo("jusqu’à 1 brasse"));
            Assert.That(Format.JusquA(4), Is.EqualTo("jusqu’à 4 brasses"));
        }

        [Test, Description("l'écran nomme le lieu et les espèces, jamais la couche")]
        public void L_ecran_nomme_le_lieu_et_les_especes()
        {
            Assert.That(Format.NomDeLAssise("noue"), Is.EqualTo("la Noue"));
            Assert.That(Format.NomDeLAssiseCapitale("noue"), Is.EqualTo("La Noue"));
            Assert.That(Format.NomDeLAssise("inconnue"), Is.EqualTo("plus bas"));
            Assert.That(Format.NomDeLEspece("vairon"), Is.EqualTo("le vairon"));
            Assert.That(Format.NomDeLEspece("inconnue"), Is.EqualTo("un banc sans nom"));
        }

        [Test, Description("un entier se lit par tranches de trois chiffres")]
        public void Un_entier_se_lit_par_tranches()
        {
            Assert.That(Format.Entier(999), Is.EqualTo("999"));
            Assert.That(Format.Entier(1234567.9), Is.EqualTo("1 234 567"));
        }

        [Test, Description("l'envol d'un toucher : mare pleine la place faite, sinon le mana ; jamais un zéro affiché")]
        public void L_envol_d_un_toucher_ne_dit_jamais_zero()
        {
            Assert.That(CoucheDuToucher.TexteDeLEnvol(new GainDuToucher(new Decimal(0.1), new Decimal(10), plein: false)), Is.EqualTo("+0,1"));
            Assert.That(CoucheDuToucher.TexteDeLEnvol(new GainDuToucher(new Decimal(0.1), new Decimal(10), plein: true)), Is.EqualTo("+10 à porter"));
            // Acquis presque saturé : la place faite s'écrirait « 0.0 ».
            Assert.That(CoucheDuToucher.TexteDeLEnvol(new GainDuToucher(new Decimal(0.001), new Decimal(0.001), plein: true)), Is.Null);
            Assert.That(CoucheDuToucher.TexteDeLEnvol(new GainDuToucher(new Decimal(0.001), new Decimal(0), plein: false)), Is.Null);
            Assert.That(CoucheDuToucher.TexteDeLEnvol(GainDuToucher.Rien), Is.Null);
        }

        [Test, Description("des secondes courtes, deux décimales au plus")]
        public void Des_secondes_courtes()
        {
            Assert.That(Format.Secondes(0.25), Is.EqualTo("0,25"));
            Assert.That(Format.Secondes(0.5), Is.EqualTo("0,5"));
            Assert.That(Format.Secondes(0.325), Is.EqualTo("0,33"));
        }

        [Test, Description("une carte d'espèce dit son niveau")]
        public void Les_crans_d_une_carte_s_accordent()
        {
            Assert.That(Format.CransDeLaCarte(1), Is.EqualTo("Niveau 1 · "));
            Assert.That(Format.CransDeLaCarte(12), Is.EqualTo("Niveau 12 · "));
        }

        [Test, Description("la source d'un terme se met en mots ici, pas dans le noyau")]
        public void La_source_d_un_terme_se_met_en_mots()
        {
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Niveau, 0)), Is.EqualTo("personne encore"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Niveau, 7)), Is.EqualTo("7 niveaux tenus"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Niveau, 1)), Is.EqualTo("1 niveau tenu"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Palier, 2)), Is.EqualTo("2 brasses"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.DrapeauxPermanents, 0)), Is.EqualTo("aucune espèce au complet"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.DrapeauxPermanents, 1)), Is.EqualTo("1 espèce déjà au complet"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.DrapeauxPermanents, 2)), Is.EqualTo("2 espèces déjà au complet"));
            // `paliersOuverts` compte les creux ; la profondeur est celle du dernier.
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Profondeur, 1)), Is.EqualTo("à fleur d’eau"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Densite, 0)), Is.EqualTo("eau neutre"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Densite, 1.26)), Is.EqualTo("eau à 1,3 de densité"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Heros, 1)), Is.EqualTo("toi, qui captes seul"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.Heros, 4)), Is.EqualTo("toi, grandi 3 fois"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.AmeliorationDeRenaissance, 0)), Is.EqualTo("aucune amélioration"));
            Assert.That(Format.SourceDuTerme(new SourceDeTerme(QuoiSource.AmeliorationDeRenaissance, 2)), Is.EqualTo("amélioré 2 fois"));
        }

        [Test, Description("sans « Compter les siens », la part d'une espèce se dit en pente, sans chiffre")]
        public void La_part_d_une_espece_se_dit_en_pente()
        {
            Assert.That(Format.PenteDeLEspece(0), Is.EqualTo("rien encore"));
            Assert.That(Format.PenteDeLEspece(0.01), Is.EqualTo("presque rien"));
            Assert.That(Format.PenteDeLEspece(0.1), Is.EqualTo("un peu"));
            Assert.That(Format.PenteDeLEspece(0.3), Is.EqualTo("une bonne part"));
            Assert.That(Format.PenteDeLEspece(0.7), Is.EqualTo("l’essentiel"));
            Assert.That(Format.PenteDeLEspece(0.7), Does.Not.Match("[0-9]"));
        }

        [Test, Description("le héros est un alevin tant qu'il n'a pas grandi")]
        public void Le_heros_est_un_alevin_tant_qu_il_n_a_pas_grandi()
        {
            Assert.That(Format.LibelleDuHeros(1), Is.EqualTo("alevin"));
            Assert.That(Format.LibelleDuHeros(5), Is.EqualTo("grandi 4 fois"));
        }

        [Test, Description("ticket #55 : la virgule décimale, quelle que soit la culture de la machine")]
        public void Le_separateur_decimal_ne_depend_pas_de_la_culture()
        {
            var avant = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                foreach (var culture in new[] { "fr-FR", "en-US" })
                {
                    System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo(culture);
                    Assert.That(Format.Montant(new Decimal(5.43)), Is.EqualTo("5,4"), culture);
                    Assert.That(Format.Terme(1.5), Is.EqualTo("1,500"), culture);
                    Assert.That(Format.Montant(new Decimal(1.25e6)), Is.EqualTo("1,25 M"), culture);
                    Assert.That(Format.Remplir("{0}", 0.5), Is.EqualTo("0,5"), culture);
                }
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = avant; }
        }

        [Test, Description("recette du 2026-12-11 : « mana/s » ne se coupe pas au « / »")]
        public void L_unite_de_debit_ne_se_coupe_pas()
        {
            Assert.That(Format.UniteInsecable("niveau 2 · production 0 » 0,2 mana/s"),
                Is.EqualTo("niveau 2 · production 0 » 0,2\u00A0mana/\u2060s"));
            Assert.That(Format.UniteInsecable("niveau 6 · production 4,36 k » 5,23 k mana/s"),
                Is.EqualTo("niveau 6 · production 4,36 k » 5,23\u00A0k\u00A0mana/\u2060s"));
            Assert.That(Format.UniteInsecable("sans unité"), Is.EqualTo("sans unité"));
            Assert.That(Format.UniteInsecable(null), Is.Null);
        }
    }
}
