// Ticket #49 : le gabarit WebGL (Assets/WebGLTemplates/IdlePond/index.html) face aux pannes.
// Lance Chromium (Playwright) sur le gabarit, rempli comme Unity le remplit, avec un faux loader.
//
//   node outils/test_gabarit_webgl.js
//
// Sans Playwright, le test se déclare sauté (code 0) : il demande `require('playwright')`.
const fs = require("fs");
const os = require("os");
const path = require("path");
const http = require("http");

let playwright;
try { playwright = require("playwright"); } catch (e) {
  console.log("SAUTÉ : Playwright n'est pas installé (npm i -D playwright).");
  process.exit(0);
}

const RACINE = path.resolve(__dirname, "..");
const GABARIT = fs.readFileSync(path.join(RACINE, "Assets/WebGLTemplates/IdlePond/index.html"), "utf8");

/** Remplit le gabarit comme Unity : variables {{{ }}} et blocs #if. */
function remplir(gabarit) {
  const valeurs = {
    PRODUCT_NAME: "IdlePond", PRODUCT_VERSION: "1.0", COMPANY_NAME: "Flownumerique",
    DATA_FILENAME: "j.data", FRAMEWORK_FILENAME: "j.framework.js", CODE_FILENAME: "j.wasm",
    LOADER_FILENAME: "j.loader.js",
  };
  return gabarit
    .replace(/^#if [A-Z_]+\n[\s\S]*?^#endif\n/gm, "")
    .replace(/\{\{\{ JSON\.stringify\(([A-Z_]+)\) \}\}\}/g, (_, k) => JSON.stringify(valeurs[k]))
    .replace(/\{\{\{ ([A-Z_]+) \}\}\}/g, (_, k) => valeurs[k]);
}

const LOADERS = {
  ok: `window.createUnityInstance = function (c, conf, p) {
         p(0.3); return new Promise(function (r) { setTimeout(function () { p(1); r({}); }, 200); }); };`,
  rejet: `window.createUnityInstance = function () { return Promise.reject("Error: wasm trace at 0x1234 /secret/path"); };`,
  attente: `window.createUnityInstance = function (c, conf, p) { p(0.3); return new Promise(function () {}); };`,
  banniere: `window.createUnityInstance = function (c, conf) {
               conf.showBanner("Unable to parse Build/j.framework.js.gz!", "error"); return new Promise(function () {}); };`,
  // Données absentes (404) : Unity rejette ensuite avec une erreur sans rapport (vu en ligne le 2026-12-11).
  donneesAbsentes: `window.createUnityInstance = function (c, conf, p) { p(0.1);
               return fetch("Build/j.data").then(function (r) { return r.ok ? r.arrayBuffer() : undefined; })
                 .then(function (d) { return d.subarray(0); }); };`,
  // Connexion coupée en plein téléchargement du moteur : la promesse rejette avec un texte générique.
  moteurCoupe: `window.createUnityInstance = function () {
               return fetch("http://127.0.0.1:1/Build/j.wasm").catch(function () {
                 return Promise.reject("Error: wasm trace at 0x1234 /secret/path"); }); };`,
};

async function servir(cas, versionJson) {
  const dossier = fs.mkdtempSync(path.join(os.tmpdir(), "gabarit-"));
  fs.writeFileSync(path.join(dossier, "index.html"), remplir(GABARIT));
  if (versionJson) fs.writeFileSync(path.join(dossier, "version.json"), JSON.stringify(versionJson));
  fs.mkdirSync(path.join(dossier, "Build"));
  if (LOADERS[cas]) fs.writeFileSync(path.join(dossier, "Build", "j.loader.js"), LOADERS[cas]);
  const serveur = http.createServer((req, res) => {
    const fichier = path.join(dossier, decodeURIComponent(req.url.split("?")[0]).replace(/^\/$/, "/index.html"));
    if (!fichier.startsWith(dossier) || !fs.existsSync(fichier)) { res.writeHead(404); res.end(); return; }
    const type = fichier.endsWith(".html") ? "text/html; charset=utf-8" : fichier.endsWith(".json") ? "application/json" : "application/javascript";
    res.writeHead(200, { "Content-Type": type });
    res.end(fs.readFileSync(fichier));
  });
  await new Promise((r) => serveur.listen(0, "127.0.0.1", r));
  return { url: `http://127.0.0.1:${serveur.address().port}/`, fermer: () => serveur.close() };
}

async function lire(page) {
  return page.evaluate(() => ({
    chargement: getComputedStyle(document.getElementById("chargement")).display,
    erreur: document.getElementById("erreur").textContent,
    erreurVisible: getComputedStyle(document.getElementById("erreur")).display !== "none",
    reessayer: getComputedStyle(document.getElementById("reessayer")).display !== "none",
    etat: document.getElementById("etat").textContent,
    version: document.getElementById("version").textContent,
  }));
}

const echecs = [];
function verifier(nom, condition) { if (!condition) echecs.push(nom); console.log((condition ? "ok   " : "ÉCHEC ") + nom); }

(async () => {
  const navigateur = await playwright.chromium.launch();
  try {
    for (const cas of ["ok", "absent", "rejet", "banniere", "sansWebgl", "attente", "contexte", "versionConnue", "donneesAbsentes", "moteurCoupe"]) {
      const loader = cas === "sansWebgl" || cas === "contexte" ? "ok" : cas === "versionConnue" ? "rejet" : cas;
      const site = await servir(loader, cas === "versionConnue"
        ? { version: "1.0", commit: "4a8efc3d0123456789abcdef0123456789abcdef", date_utc: "2026-12-08T14:03:27Z" } : null);
      const page = await navigateur.newPage();
      if (cas === "sansWebgl")
        await page.addInitScript(() => { HTMLCanvasElement.prototype.getContext = function () { return null; }; });
      await page.goto(site.url);
      await page.waitForTimeout(600);
      const l = await lire(page);
      if (cas === "ok") {
        verifier("chargement normal : l'écran de chargement s'efface", l.chargement === "none");
        verifier("chargement normal : ni erreur ni Réessayer", !l.erreurVisible && !l.reessayer);
        const molette = await page.evaluate(() => {
          const toile = document.getElementById("toile");
          const normale = new WheelEvent("wheel", { deltaY: 10, bubbles: true, cancelable: true });
          const zoom = new WheelEvent("wheel", { deltaY: 10, ctrlKey: true, bubbles: true, cancelable: true });
          let propage = false;
          document.addEventListener("wheel", () => { propage = true; }, { once: true });
          toile.dispatchEvent(zoom);
          toile.dispatchEvent(normale);
          return { zoom: zoom.defaultPrevented, normale: normale.defaultPrevented, propage };
        });
        verifier("Ctrl + molette réserve le zoom à Unity et conserve la propagation", molette.zoom && molette.propage);
        verifier("la molette simple conserve son événement normal", !molette.normale);
      } else if (cas === "absent") {
        verifier("loader introuvable : un message", l.erreurVisible && /télécharg/.test(l.erreur));
        verifier("loader introuvable : Réessayer", l.reessayer);
        verifier("loader introuvable : aucune promesse de sauvegarde intacte", !/gardée|intacte/.test(l.erreur));
        verifier("loader introuvable : version inconnue sans version.json", l.version === "version inconnue");
        // Réessayer recharge la page, et l'IndexedDB reste intacte.
        await page.evaluate(() => new Promise((r) => {
          const o = indexedDB.open("/idbfs", 1);
          o.onupgradeneeded = () => o.result.createObjectStore("FILE_DATA");
          o.onsuccess = () => { const t = o.result.transaction("FILE_DATA", "readwrite");
            t.objectStore("FILE_DATA").put("partie", "save"); t.oncomplete = () => { o.result.close(); r(); }; };
        }));
        await Promise.all([page.waitForNavigation(), page.click("#reessayer")]);
        await page.waitForTimeout(300);
        const garde = await page.evaluate(() => new Promise((r) => {
          const o = indexedDB.open("/idbfs");
          o.onsuccess = () => { const q = o.result.transaction("FILE_DATA").objectStore("FILE_DATA").get("save");
            q.onsuccess = () => r(q.result); };
        }));
        verifier("Réessayer recharge sans toucher à la sauvegarde", garde === "partie");
      } else if (cas === "rejet") {
        verifier("démarrage raté : un message français", l.erreurVisible && /pas pu démarrer/.test(l.erreur));
        verifier("démarrage raté : pas de trace à l'écran", !/0x1234|secret/.test(l.erreur));
        verifier("démarrage raté : Réessayer", l.reessayer);
      } else if (cas === "banniere") {
        verifier("bannière d'erreur Unity : un message français", l.erreurVisible && /pas pu démarrer/.test(l.erreur));
        verifier("bannière d'erreur Unity : Réessayer", l.reessayer);
      } else if (cas === "attente") {
        verifier("chargement en cours : la mare s'éveille", /s'éveille doucement/.test(l.etat) && !l.erreurVisible);
      } else if (cas === "contexte") {
        await page.evaluate(() => document.getElementById("toile").dispatchEvent(new Event("webglcontextlost")));
        await page.waitForTimeout(100);
        const c = await lire(page);
        verifier("contexte perdu en jeu : le dire", c.chargement !== "none" && c.erreurVisible && /interrompu/.test(c.erreur));
        verifier("contexte perdu en jeu : Réessayer", c.reessayer);
      } else if (cas === "versionConnue") {
        await page.waitForTimeout(200);
        const v = await lire(page);
        verifier("échec : l'identité du build pour le signalement", /version 1\.0 · 4a8efc3/.test(v.version));
      } else if (cas === "donneesAbsentes" || cas === "moteurCoupe") {
        const nom = cas === "donneesAbsentes" ? "données absentes" : "moteur coupé";
        verifier(nom + " : le message du réseau, pas celui du démarrage", l.erreurVisible && /télécharg/.test(l.erreur));
        verifier(nom + " : pas de trace à l'écran", !/0x1234|secret|subarray/.test(l.erreur));
        verifier(nom + " : Réessayer", l.reessayer);
      } else if (cas === "sansWebgl") {
        verifier("sans WebGL : le dire", l.erreurVisible && /WebGL/.test(l.erreur));
        verifier("sans WebGL : pas de Réessayer inutile", !l.reessayer);
      }
      await page.close();
      site.fermer();
    }
  } finally {
    await navigateur.close();
  }
  if (echecs.length) { console.log(`${echecs.length} échec(s)`); process.exit(1); }
  console.log("tout passe");
})();
