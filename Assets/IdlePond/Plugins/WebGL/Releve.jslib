// IdlePond — envoyer le relevé (2026-12-02). Le jeu est servi par le PC (outils/servir.py) :
// on POSTe le paquet sur la même adresse, `releve`. Pas de réponse en 10 s, ou un refus : le
// paquet se télécharge sur l'appareil. L'issue revient au C# par SendMessage sur l'objet
// « EnvoiDuReleve » : "envoye", "telecharge" ou "echec".
mergeInto(LibraryManager.library, {
  IdlePondEnvoyerReleve: function (paquetPtr, nomPtr) {
    var paquet = UTF8ToString(paquetPtr);
    var nom = UTF8ToString(nomPtr);
    function dire(issue) {
      try { SendMessage("EnvoiDuReleve", "Recu", issue); } catch (e) {}
    }
    function telecharger() {
      try {
        var blob = new Blob([paquet], { type: "application/json" });
        var url = URL.createObjectURL(blob);
        var lien = document.createElement("a");
        lien.href = url;
        lien.download = nom;
        document.body.appendChild(lien);
        lien.click();
        document.body.removeChild(lien);
        setTimeout(function () { URL.revokeObjectURL(url); }, 10000);
        dire("telecharge");
      } catch (e) {
        dire("echec");
      }
    }
    try {
      var controle = typeof AbortController !== "undefined" ? new AbortController() : null;
      var fini = false;
      // Sans AbortController (vieux Safari), le délai ne peut pas couper le fetch : il
      // télécharge lui-même, et la réponse tardive est ignorée.
      var delai = setTimeout(function () {
        if (controle) controle.abort();
        else if (!fini) { fini = true; telecharger(); }
      }, 10000);
      fetch("releve", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: paquet,
        signal: controle ? controle.signal : undefined,
      }).then(function (reponse) {
        clearTimeout(delai);
        if (fini) return;
        fini = true;
        if (reponse.ok) dire("envoye"); else telecharger();
      }, function () {
        clearTimeout(delai);
        if (fini) return;
        fini = true;
        telecharger();
      });
    } catch (e) {
      telecharger();
    }
  },
});
