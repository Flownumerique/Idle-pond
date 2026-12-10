// IdlePond — la partie en fichier dans un navigateur (#137, décision Q24 du 2026-12-09).
// Enregistrer : le texte de la partie se télécharge sous le nom donné.
// Ouvrir : un sélecteur de fichier ; le texte lu revient au C# par SendMessage sur l'objet
// « FichierDePartie » (`Recu`), précédé de « ok: », ou « echec » / « annule ».
mergeInto(LibraryManager.library, {
  IdlePondTelechargerFichier: function (textePtr, nomPtr) {
    try {
      var texte = UTF8ToString(textePtr);
      var nom = UTF8ToString(nomPtr);
      var blob = new Blob([texte], { type: "application/json" });
      var url = URL.createObjectURL(blob);
      var lien = document.createElement("a");
      lien.href = url;
      lien.download = nom;
      document.body.appendChild(lien);
      lien.click();
      document.body.removeChild(lien);
      setTimeout(function () { URL.revokeObjectURL(url); }, 10000);
      return 1;
    } catch (e) {
      console.error("[IdlePond] fichier de partie :", e);
      return 0;
    }
  },
  IdlePondChoisirFichier: function () {
    function dire(issue) {
      try { SendMessage("FichierDePartie", "Recu", issue); } catch (e) {}
    }
    try {
      var entree = document.createElement("input");
      entree.type = "file";
      entree.accept = ".json,.txt,application/json,text/plain";
      entree.style.display = "none";
      var fini = false;
      entree.addEventListener("change", function () {
        fini = true;
        var fichier = entree.files && entree.files[0];
        document.body.removeChild(entree);
        if (!fichier) { dire("annule"); return; }
        if (fichier.size > 4 * 1024 * 1024) { dire("ok:"); return; }
        var lecteur = new FileReader();
        lecteur.onload = function () { dire("ok:" + lecteur.result); };
        lecteur.onerror = function () { dire("echec"); };
        lecteur.readAsText(fichier);
      });
      // Annuler le sélecteur ne déclenche pas toujours d'événement : au retour du focus, on le dit.
      window.addEventListener("focus", function retour() {
        window.removeEventListener("focus", retour);
        setTimeout(function () {
          if (!fini) { fini = true; if (entree.parentNode) document.body.removeChild(entree); dire("annule"); }
        }, 1500);
      });
      document.body.appendChild(entree);
      entree.click();
    } catch (e) {
      console.error("[IdlePond] fichier de partie :", e);
      dire("echec");
    }
  },
});
