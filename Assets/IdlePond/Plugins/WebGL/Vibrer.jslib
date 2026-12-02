// IdlePond — la vibration dans un navigateur (2026-12-01). `navigator.vibrate` existe sur
// Android (Chrome, Firefox) ; Safari ne l'a pas : rien ne se passe, sans erreur.
mergeInto(LibraryManager.library, {
  IdlePondVibrer: function (millisecondes) {
    try {
      if (typeof navigator !== "undefined" && navigator.vibrate) navigator.vibrate(millisecondes);
    } catch (e) {}
  },
});
