// IdlePond — confirmer l'enregistrement de la sauvegarde dans le navigateur (ticket #50).
// `FS.syncfs(false, …)` écrit le système de fichiers d'Emscripten (persistentDataPath, monté
// sur IDBFS) dans IndexedDB ; la réponse revient au C# par SendMessage sur l'objet
// « EnregistrementDuNavigateur » : « numéro:ok » ou « numéro:echec » (le numéro de l'écriture, pour ignorer une réponse tardive). Rien n'est jamais effacé ici.
mergeInto(LibraryManager.library, {
  IdlePondEnregistrerLaSauvegarde: function (numero) {
    function dire(issue) {
      try { SendMessage("EnregistrementDuNavigateur", "Recu", numero + ":" + issue); } catch (e) {}
    }
    try {
      FS.syncfs(false, function (erreur) {
        if (erreur) console.error("[IdlePond] enregistrement de la sauvegarde :", erreur);
        dire(erreur ? "echec" : "ok");
      });
    } catch (e) {
      console.error("[IdlePond] enregistrement de la sauvegarde :", e);
      dire("echec");
    }
  },
});
