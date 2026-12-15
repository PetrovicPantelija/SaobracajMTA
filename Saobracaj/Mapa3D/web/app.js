// 3D mapa polja: scena u WebView2. Podatke šalje forma Mapa3DFRM (poruka „scena“), a klik se vraća formi.
// Poruke: specifikacija, 5.3. Mapa samo čita stanje (M3D-07).
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/OrbitControls.js';
import { napraviElement, natpis, obojElement, okvirIzbora, postaviProvidnost, SIVA_NEAKTIVNO, CIJAN } from './elementi.js';
import { napraviSadrzaj, napraviPozicije, istakni, stanjePalete, NAZIV_STANJA } from './sadrzaj.js';

const host = window.chrome && window.chrome.webview;
const posalji = o => { if (host) host.postMessage(o); else console.log('→', o); };
window.addEventListener('error', e => posalji({ tip: 'greska', poruka: String(e.message || e) }));
window.addEventListener('unhandledrejection', e => posalji({ tip: 'greska', poruka: String(e.reason) }));

const $ = id => document.getElementById(id);
const kontejner = $('scena');

// ---------------------------------------------------------------- osnova scene
const renderer = new THREE.WebGLRenderer({ antialias: true });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.outputColorSpace = THREE.SRGBColorSpace;
kontejner.appendChild(renderer.domElement);

const scena = new THREE.Scene();
scena.background = new THREE.Color('#E8EEF3');
const kamera = new THREE.PerspectiveCamera(45, 1, 0.5, 5000);
const kontrole = new OrbitControls(kamera, renderer.domElement);
kontrole.enableDamping = true;
kontrole.dampingFactor = 0.12;
kontrole.maxPolarAngle = Math.PI / 2 - 0.03;
kontrole.screenSpacePanning = false;

scena.add(new THREE.HemisphereLight(0xffffff, 0x8899AA, 1.6));
const sunce = new THREE.DirectionalLight(0xffffff, 1.6);
sunce.position.set(-200, 400, 250);
scena.add(sunce);

const pod = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), new THREE.MeshStandardMaterial({ color: '#DDE4EA', roughness: 1 }));
pod.rotation.x = -Math.PI / 2;
pod.position.y = -0.02;
scena.add(pod);

const grpElementi = new THREE.Group();
const grpNatpisi = new THREE.Group();
scena.add(grpElementi, grpNatpisi);

// ---------------------------------------------------------------- stanje
const opcije = {
  krovovi: true, oznake: true, pozadina: true, odozgo: false,
  samoCarinsko: false, prikazRobe: true, prikazKontejnera: true, bojaElementa: 'tip', bojaKontejnera: 'brodar', bojaPaleta: 'mb'
};
let plan = null, rezim = 'Pregled';
let grupe = new Map();          // elementId → Group
let natpisi = new Map();        // elementId → Sprite
let kontejneriPoEl = new Map(), paletePoEl = new Map(), robaPoEl = new Map(), pozicijePoEl = new Map();
let dozvoljena = null;          // režim IzborPolja: polja koja se smeju izabrati (null = sva aktivna)
let linijePozicija = null;      // faza 5: obrisi raspoređenih pozicija
let sadrzaj = null;
let izabran = null;
let pozadinaTex = null;
let istaknuto = null;           // uslov za isticanje jedinica (pretraga)
let trebaCrtati = true;
const crtaj = () => { trebaCrtati = true; };

function poruka(tekst) {
  $('poruka').textContent = tekst || '';
  $('poruka').style.display = tekst ? 'flex' : 'none';
}

function oslobodi(obj) {
  obj.traverse(o => {
    if (o.geometry) o.geometry.dispose();
    if (o.material) {
      const m = Array.isArray(o.material) ? o.material : [o.material];
      m.forEach(x => { if (x.map && x.map !== pozadinaTex) x.map.dispose(); x.dispose(); });
    }
  });
}

const vidljiv = e => !opcije.samoCarinsko || e.carinsko === 1;
// koliko čega ima na elementu, po uključenim prekidačima (Roba = stanje lagera, Kontejneri = Kontejner tekuće)
function zbir(id) {
  const k = opcije.prikazKontejnera ? (kontejneriPoEl.get(id) || []).length : 0;
  const roba = opcije.prikazRobe ? (robaPoEl.get(id) || []) : [];
  const pl = opcije.prikazRobe ? (paletePoEl.get(id) || []).length : 0;
  return { kontejnera: k, paleta: pl, stavki: roba.length, koleta: roba.reduce((s, r) => s + (Number(r.koleta) || 0), 0) };
}
const brojJedinica = id => { const z = zbir(id); return z.kontejnera + Math.max(z.paleta, z.stavki); };
const broj = n => Number(n).toLocaleString("sr-RS", { maximumFractionDigits: 2 });
function opisZbira(z) {
  const delovi = [];
  if (z.kontejnera) delovi.push(z.kontejnera + " kont.");
  if (z.koleta) delovi.push(broj(z.koleta) + " kol.");
  return delovi.join(" · ");
}

// ---------------------------------------------------------------- scena iz poruke
function ucitajScenu(m) {
  const noviPlan = (m.plan || [])[0] || null;
  const istiPlan = plan && noviPlan && plan.id === noviPlan.id;
  rezim = m.rezim || 'Pregled';
  for (const g of [...grpElementi.children]) { grpElementi.remove(g); oslobodi(g); }
  for (const s of [...grpNatpisi.children]) { grpNatpisi.remove(s); oslobodi(s); }
  if (sadrzaj) { scena.remove(sadrzaj.kontejneri, sadrzaj.palete); oslobodi(sadrzaj.kontejneri); oslobodi(sadrzaj.palete); sadrzaj = null; }
  grupe = new Map(); natpisi = new Map();
  if (!istiPlan) { izabran = null; istaknuto = null; }

  plan = noviPlan;
  if (!plan) { poruka('Nema plana. Na traci izaberite „Početni uvoz“.'); crtaj(); return; }
  plan.metaraPoPx = Number(plan.metaraPoPx) || 0.3;

  kontejneriPoEl = grupisi(m.kontejneri || []);
  paletePoEl = grupisi(m.palete || []);
  robaPoEl = grupisi(m.roba || []);
  pozicijePoEl = grupisi(m.pozicije || []);
  dozvoljena = Array.isArray(m.dozvoljena) ? new Set(m.dozvoljena) : null;

  for (const e of m.elementi || []) {
    for (const k of ['x', 'y', 'w', 'h', 'visina', 'rotacija']) e[k] = Number(e[k]) || 0;
    const g = napraviElement(plan, e);
    grupe.set(e.id, g);
    grpElementi.add(g);
  }

  const W = plan.sirinaPx * plan.metaraPoPx, D = plan.visinaPx * plan.metaraPoPx;
  pod.scale.set(W, D, 1);
  if (!plan.imaPozadinu && pozadinaTex) postaviPozadinu(null);

  gradiSadrzaj();
  if (!istiPlan) pogledCeo(false);
  primeniKrovove();
  if (izabran && grupe.has(izabran)) izaberi(izabran); else izabran = null;
  poruka(grupe.size ? '' : 'Plan nema elemenata. Na traci izaberite „Početni uvoz“.');
  crtaj();
}

function grupisi(lista) {
  const mapa = new Map();
  for (const z of lista) {
    if (!mapa.has(z.elementId)) mapa.set(z.elementId, []);
    mapa.get(z.elementId).push(z);
  }
  return mapa;
}

// sadržaj, boje elemenata, natpisi i legenda (posle promene opcija se gradi iznova)
function gradiSadrzaj() {
  if (sadrzaj) { scena.remove(sadrzaj.kontejneri, sadrzaj.palete); oslobodi(sadrzaj.kontejneri); oslobodi(sadrzaj.palete); }
  sadrzaj = napraviSadrzaj(grupe, kontejneriPoEl, paletePoEl, opcije, vidljiv, pozicijePoEl);
  scena.add(sadrzaj.kontejneri, sadrzaj.palete);
  if (linijePozicija) { scena.remove(linijePozicija); oslobodi(linijePozicija); }
  linijePozicija = napraviPozicije(grupe, pozicijePoEl, vidljiv);
  scena.add(linijePozicija);
  if (istaknuto) istakni(sadrzaj, istaknuto, CIJAN);
  obojiElemente();
  gradiNatpise();
  legenda();
}

// režim IzborPolja: aktivno dozvoljeno polje, ili hala (objekat) u kojoj se bira polje
const izborni = e => !!e.aktivan && ((e.skladistaId && (!dozvoljena || dozvoljena.has(e.skladistaId))) || !!e.objekatId);

const POPUNJENOST = [new THREE.Color('#7CC576'), new THREE.Color('#F2C94C'), new THREE.Color('#D9534F')];

function bojaElementa(e) {
  if (e.aktivan === 0) return SIVA_NEAKTIVNO;
  if (!vidljiv(e)) return '#C9CED3';
  if (rezim === 'IzborPolja' && !izborni(e)) return '#C9CED3';
  if (e.tip === 'DEKOR' || e.oblik === 'ZONA') return e.boja;
  if (opcije.bojaElementa === 'status') {
    if (e.puniSe) return '#F2C94C';
    if (e.prazno) return '#BFE3F2';
    return '#7CC576';
  }
  if (opcije.bojaElementa === 'popunjenost') {
    const n = brojJedinica(e.id);
    if (!n) return '#E9EDF0';
    const kap = Number(e.kapacitet) || 0;
    const t = kap > 0 ? Math.min(1, n / kap) : 0.5;
    const c = t < 0.5 ? POPUNJENOST[0].clone().lerp(POPUNJENOST[1], t * 2)
                      : POPUNJENOST[1].clone().lerp(POPUNJENOST[2], (t - 0.5) * 2);
    return '#' + c.getHexString();
  }
  return e.boja;
}

function obojiElemente() {
  for (const g of grupe.values()) obojElement(g, bojaElementa(g.userData.element));
}

function gradiNatpise() {
  for (const s of [...grpNatpisi.children]) { grpNatpisi.remove(s); oslobodi(s); }
  natpisi = new Map();
  for (const [id, g] of grupe) {
    const e = g.userData.element;
    const preko = sadrzaj && sadrzaj.preko.get(id);
    const z = opisZbira(zbir(id));
    const s = natpis(e.oznaka + (preko ? '  +' + preko : ''), !!preko, z);
    const vis = Math.min(Math.max(Math.min(g.userData.w, g.userData.d) * 0.25, 1.4), 4);
    const hv = vis * s.userData.visina;
    s.scale.set(hv * s.userData.odnos, hv, 1);
    const krov = e.oblik === 'HALA' ? Math.min(e.visina * 0.25, g.userData.w * 0.3) : 0;
    s.position.set(g.position.x, Math.max(e.visina, 0.2) + krov + vis * 0.2 + hv / 2, g.position.z);
    // oznake polja se vide tek iz blizine, a hale, šatori i zone i iz pregleda celog plana
    s.userData.granica = vis * (e.oblik === 'PLOCA' ? 70 : 140) * (z ? 1.6 : 1);
    s.userData.elementId = id;
    natpisi.set(id, s);
    grpNatpisi.add(s);
  }
  azurirajNatpise();
}

const _v = new THREE.Vector3();
function azurirajNatpise() {
  grpNatpisi.visible = opcije.oznake;
  if (!opcije.oznake) return;
  for (const s of natpisi.values())
    s.visible = s.userData.elementId === izabran || kamera.position.distanceTo(_v.copy(s.position)) < s.userData.granica;
}

function legenda() {
  const el = $('legenda');
  const deo = (naslov, stavke) => {
    if (!stavke.length) return '';
    const vidi = stavke.sort((a, b) => b.broj - a.broj).slice(0, 8);
    const ostali = stavke.slice(8).reduce((s, x) => s + x.broj, 0);
    return `<div class="naslov">${naslov}</div>` +
      vidi.map(s => `<div class="stavka"><span class="boja" style="background:${s.boja}"></span>${esc(s.naziv)} (${s.broj})</div>`).join('') +
      (ostali ? `<div class="stavka"><span class="boja" style="background:#fff"></span>ostali (${ostali})</div>` : '');
  };
  const nazivK = { brodar: 'Brodar', status: 'Status', kvalitet: 'Kvalitet', tip: 'Tip' }[opcije.bojaKontejnera];
  const nazivP = { mb: 'Magacinski broj', prijemnica: 'Prijemnica', stanje: 'Stanje' }[opcije.bojaPaleta];
  const html = sadrzaj ? deo('Kontejneri: ' + nazivK, sadrzaj.legenda.kontejneri) + deo('Palete: ' + nazivP, sadrzaj.legenda.palete) : '';
  el.innerHTML = html;
  el.style.display = html ? 'block' : 'none';
}

const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

// ---------------------------------------------------------------- izbor, krovovi, pozadina
function izaberi(id) {
  for (const g of grupe.values()) {
    const stari = g.getObjectByName('izbor');
    if (stari) { g.remove(stari); oslobodi(stari); }
  }
  izabran = id && grupe.has(id) ? id : null;
  if (izabran) grupe.get(izabran).add(okvirIzbora(grupe.get(izabran)));
  azurirajNatpise();
  crtaj();
}

function primeniKrovove() {
  for (const g of grupe.values()) g.traverse(o => { if (o.name === 'krov') o.visible = opcije.krovovi; });
  crtaj();
}

function postaviPozadinu(dataUrl) {
  if (pozadinaTex) { pozadinaTex.dispose(); pozadinaTex = null; }
  pod.material.map = null;
  pod.material.color.set('#DDE4EA');
  pod.material.needsUpdate = true;
  if (!dataUrl) { crtaj(); return; }
  new THREE.TextureLoader().load(dataUrl, t => {
    t.colorSpace = THREE.SRGBColorSpace;
    t.anisotropy = renderer.capabilities.getMaxAnisotropy();
    pozadinaTex = t;
    primeniPozadinu();
  });
}

function primeniPozadinu() {
  pod.material.map = opcije.pozadina ? pozadinaTex : null;
  pod.material.color.set(opcije.pozadina && pozadinaTex ? '#FFFFFF' : '#DDE4EA');
  pod.material.needsUpdate = true;
  crtaj();
}

// ---------------------------------------------------------------- kamera
let let_ = null;   // { od: {p, t}, do: {p, t}, start, trajanje }
function letiDo(cilj, pozicija, trajanje = 650) {
  let_ = { odP: kamera.position.clone(), odT: kontrole.target.clone(), doP: pozicija, doT: cilj,
           start: performance.now(), trajanje };
  crtaj();
}

function velicinaPlana() {
  return plan ? { W: plan.sirinaPx * plan.metaraPoPx, D: plan.visinaPx * plan.metaraPoPx } : { W: 400, D: 200 };
}

function pogledCeo(animirano = true) {
  const { W, D } = velicinaPlana();
  const fov = THREE.MathUtils.degToRad(kamera.fov);
  // kosi pogled vidi bližu ivicu plana šire nego dalju, pa mu treba više prostora
  const dist = Math.max(D, W / Math.max(kamera.aspect, 0.5)) / 2 / Math.tan(fov / 2) * (opcije.odozgo ? 1.08 : 1.3);
  const cilj = new THREE.Vector3(0, 0, 0);
  const poz = opcije.odozgo ? new THREE.Vector3(0, dist, 0.01) : new THREE.Vector3(0, dist * 0.78, dist * 0.62);
  if (animirano) letiDo(cilj, poz);
  else { kamera.position.copy(poz); kontrole.target.copy(cilj); kontrole.update(); crtaj(); }
}

function pogledNa(id) {
  const g = grupe.get(id);
  if (!g) return;
  const r = Math.max(g.userData.w, g.userData.d, 8);
  const cilj = g.position.clone();
  const dist = r * 2.2 + 25;
  const poz = opcije.odozgo ? cilj.clone().add(new THREE.Vector3(0, dist, 0.01))
                            : cilj.clone().add(new THREE.Vector3(0, dist * 0.75, dist * 0.7));
  letiDo(cilj, poz);
}

function pogledOdozgo() {
  const t = kontrole.target.clone();
  const dist = kamera.position.distanceTo(t);
  letiDo(t, opcije.odozgo ? t.clone().add(new THREE.Vector3(0, dist, 0.01))
                          : t.clone().add(new THREE.Vector3(0, dist * 0.78, dist * 0.62)));
}

// ---------------------------------------------------------------- klik i opis
const raycaster = new THREE.Raycaster();
const mis = new THREE.Vector2();

function vidljivLanac(o) {
  for (let x = o; x; x = x.parent) if (!x.visible) return false;
  return true;
}

function pogodak(ev) {
  const r = renderer.domElement.getBoundingClientRect();
  mis.set(((ev.clientX - r.left) / r.width) * 2 - 1, -((ev.clientY - r.top) / r.height) * 2 + 1);
  raycaster.setFromCamera(mis, kamera);
  if (sadrzaj) {
    const h = raycaster.intersectObjects([sadrzaj.kontejneri, sadrzaj.palete], false)[0];
    if (h && h.instanceId != null) {
      const z = sadrzaj.zapisi[h.object.name][h.instanceId];
      if (z) return { jedinica: z, elementId: z.elementId };
    }
  }
  const pogoci = raycaster.intersectObjects(grpElementi.children, true)
    .filter(h => h.object.isMesh && vidljivLanac(h.object));
  let najbolji = null;
  for (const h of pogoci) {
    let g = h.object;
    while (g && !g.userData.element) g = g.parent;
    if (!g) continue;
    // viši sloj ima prednost (polja TER iznad zone terminala), pa bliži pogodak
    if (!najbolji || g.userData.element.sloj > najbolji.userData.element.sloj) najbolji = g;
  }
  return najbolji ? { elementId: najbolji.userData.element.id } : null;
}

let dole = null;
renderer.domElement.addEventListener('pointerdown', ev => { dole = { x: ev.clientX, y: ev.clientY }; });
renderer.domElement.addEventListener('pointerup', ev => {
  if (!dole || Math.hypot(ev.clientX - dole.x, ev.clientY - dole.y) > 5 || ev.button !== 0) return;
  const p = pogodak(ev);
  if (!p) { izaberi(null); posalji({ tip: 'prazanKlik' }); return; }
  const e = grupe.get(p.elementId).userData.element;
  if (rezim === 'IzborPolja' && izborni(e)) {
    // polje → izbor; hala sa planom unutrašnjosti → plan; hala bez plana → lista njenih polja
    if (e.skladistaId) posalji({ tip: 'poljeIzabrano', skladistaId: e.skladistaId });
    else if (e.detaljniPlanId) posalji({ tip: 'otvoriDetalj', planId: e.detaljniPlanId });
    else posalji({ tip: 'izborObjekta', objekatId: e.objekatId });
    return;
  }
  izaberi(p.elementId);
  const msg = { tip: 'klikElement', id: p.elementId };
  if (p.jedinica) msg.jedinica = { vrsta: p.jedinica.vrsta,
    kljuc: p.jedinica.vrsta === 'K' ? p.jedinica.zapis.kontejner : String(p.jedinica.zapis.paletaId) };
  posalji(msg);
});
renderer.domElement.addEventListener('dblclick', ev => {
  const p = pogodak(ev);
  if (!p) return;
  const e = grupe.get(p.elementId).userData.element;
  if (e.detaljniPlanId) posalji({ tip: 'otvoriDetalj', planId: e.detaljniPlanId });
  else pogledNa(p.elementId);
});

let misPomeren = null;
renderer.domElement.addEventListener('pointermove', ev => { misPomeren = ev; });
renderer.domElement.addEventListener('pointerleave', () => { misPomeren = null; $('opis').style.display = 'none'; });

function azurirajOpis() {
  const ev = misPomeren;
  misPomeren = null;
  const opis = $('opis');
  const p = ev && ev.buttons === 0 ? pogodak(ev) : null;
  if (!p) { opis.style.display = 'none'; renderer.domElement.style.cursor = ''; return; }
  let tekst;
  if (p.jedinica) {
    const z = p.jedinica.zapis;
    tekst = p.jedinica.vrsta === 'K'
      ? `${z.kontejner} · ${z.tip || ''}${z.brodar ? ' · ' + z.brodar : ''}${z.pozicija ? ' · pozicija ' + z.pozicija : ''}`
      : `Paleta ${z.brojPalete} · MB ${z.mb ?? ''} · ${z.koleta} kol. · ${NAZIV_STANJA[stanjePalete(z)]}`;
  } else {
    const e = grupe.get(p.elementId).userData.element;
    const z = zbir(e.id);
    const naziv = e.polje ? (e.poljeNaziv && e.poljeNaziv !== e.polje ? `${e.polje} – ${e.poljeNaziv}` : e.polje)
                : e.objekat ? (e.objekatNaziv || e.objekat) : e.tipNaziv;
    tekst = `${e.oznaka}${naziv && naziv !== e.oznaka ? ' · ' + naziv : ''}` +
            (z.kontejnera ? ` · kontejnera ${z.kontejnera}` : '') +
            (z.koleta ? ` · roba ${broj(z.koleta)} kol. (stavki ${z.stavki})` : '') + (z.paleta ? ` · paleta ${z.paleta}` : '') +
            (!e.skladistaId && !e.objekatId && e.tip !== 'DEKOR' && e.oblik !== 'ZONA' && e.oblik !== 'LINIJA' ? ' · nije povezano' : '');
  }
  opis.textContent = tekst;
  opis.style.display = 'block';
  const r = kontejner.getBoundingClientRect();
  const x = Math.min(ev.clientX - r.left + 14, r.width - opis.offsetWidth - 8);
  opis.style.left = Math.max(8, x) + 'px';
  opis.style.top = (ev.clientY - r.top + 16) + 'px';
  renderer.domElement.style.cursor = 'pointer';
}

// ---------------------------------------------------------------- alati na sceni
function prekidac(id, kljuc, posle) {
  const b = $(id);
  b.setAttribute('aria-pressed', String(opcije[kljuc]));
  b.addEventListener('click', () => {
    opcije[kljuc] = !opcije[kljuc];
    b.setAttribute('aria-pressed', String(opcije[kljuc]));
    posle();
  });
}
prekidac('btnKrovovi', 'krovovi', primeniKrovove);
prekidac('btnOznake', 'oznake', () => { azurirajNatpise(); crtaj(); });
prekidac('btnPozadina', 'pozadina', primeniPozadinu);
prekidac('btnOdozgo', 'odozgo', pogledOdozgo);
$('btnCeo').addEventListener('click', () => pogledCeo(true));

// ---------------------------------------------------------------- poruke iz programa
if (host) host.addEventListener('message', ev => {
  const m = ev.data;
  try {
    switch (m && m.tip) {
      case 'scena': ucitajScenu(m); break;
      case 'pozadina': postaviPozadinu(m.slika || null); break;
      case 'opcije':
        Object.assign(opcije, m.opcije || {});
        gradiSadrzaj();
        crtaj();
        break;
      case 'izaberi':
        izaberi(m.elementId || null);
        if (m.elementId && m.leti) pogledNa(m.elementId);
        break;
      case 'fokus': {
        const ks = new Set((m.kontejneri || []).map(String));
        const ps = new Set((m.palete || []).map(String));
        istaknuto = ks.size || ps.size
          ? z => z && ((z.vrsta === 'K' && ks.has(String(z.zapis.kontejner))) || (z.vrsta === 'P' && ps.has(String(z.zapis.paletaId))))
          : null;
        if (sadrzaj) istakni(sadrzaj, istaknuto, CIJAN);
        if (m.elementId) { izaberi(m.elementId); pogledNa(m.elementId); }
        crtaj();
        break;
      }
    }
  } catch (err) {
    posalji({ tip: 'greska', poruka: String(err && err.stack || err) });
  }
});

// ---------------------------------------------------------------- crtanje
function velicina() {
  const w = kontejner.clientWidth || 1, h = kontejner.clientHeight || 1;
  renderer.setSize(w, h, false);
  renderer.domElement.style.width = w + 'px';
  renderer.domElement.style.height = h + 'px';
  kamera.aspect = w / h;
  kamera.updateProjectionMatrix();
  crtaj();
}
new ResizeObserver(velicina).observe(kontejner);
velicina();
kontrole.addEventListener('change', () => { azurirajNatpise(); crtaj(); });

const glatko = t => t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2;
function petlja(sada) {
  requestAnimationFrame(petlja);
  if (let_) {
    const t = Math.min(1, (sada - let_.start) / let_.trajanje), k = glatko(t);
    kamera.position.lerpVectors(let_.odP, let_.doP, k);
    kontrole.target.lerpVectors(let_.odT, let_.doT, k);
    if (t >= 1) let_ = null;
    trebaCrtati = true;
  }
  if (kontrole.update()) trebaCrtati = true;
  if (misPomeren) azurirajOpis();
  if (!trebaCrtati) return;
  trebaCrtati = false;
  azurirajNatpise();
  renderer.render(scena, kamera);
}
pogledCeo(false);
requestAnimationFrame(petlja);
posalji({ tip: 'spremno' });
