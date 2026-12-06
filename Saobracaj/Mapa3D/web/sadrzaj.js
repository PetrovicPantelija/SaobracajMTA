// Sadržaj elemenata: kontejneri i palete kao dve InstancedMesh (specifikacija, 6.3).
// Slika je šema, a ne plan u razmeri: jedinice se slažu u mrežu polja (redova × mesta × nivoa).
import * as THREE from 'three';

export const KONTEJNER_VISINA = 2.59;
export const PALETA_VISINA = 1.3;

// mreža za n jedinica; redova/mesta/maxNivo iz elementa, inače automatski po odnosu stranica
export function mreza(e, n, w, d) {
  const maxN = e.maxNivo || 3;
  let kol = e.mesta, red = e.redova;
  if (!kol || !red) {
    const tlo = Math.max(1, Math.ceil(n / maxN));
    kol = Math.max(1, Math.round(Math.sqrt(tlo * w / d)));
    red = Math.max(1, Math.ceil(tlo / kol));
  }
  return { kol, red, maxN, mesta: kol * red * maxN, rucno: !!(e.mesta && e.redova) };
}

// mesto i-te jedinice u odnosu na centar elementa: prvo ceo pod, pa sledeći nivo
export function mesto(i, m, w, d, visinaNivoa) {
  const tlo = m.kol * m.red;
  const cw = w / m.kol, cd = d / m.red;
  return {
    x: -w / 2 + cw * (i % m.kol + 0.5),
    z: -d / 2 + cd * (Math.floor(i / m.kol) % m.red + 0.5),
    nivo: Math.floor(i / tlo),
    cw, cd, visinaNivoa
  };
}

// dužina kontejnera iz tipa: prvi znak ISO oznake (2 = 20', 4 = 40', L = 45') – M3D-OP-09
export function duzinaKontejnera(tip) {
  const t = String(tip || '').trim().toUpperCase();
  if (t.startsWith('L') || t.startsWith('45')) return 13.72;
  if (t.startsWith('4')) return 12.19;
  return 6.06;
}

// kategorijska paleta (stabilna po redosledu pojavljivanja vrednosti)
const PALETA_BOJA = ['#0A66B8', '#E08A00', '#2E8B57', '#8E44AD', '#C0392B', '#16A085',
  '#D35400', '#2C3E50', '#7F8C8D', '#B7950B', '#1ABC9C', '#A93226'];

export function napraviBojenje() {
  const mapa = new Map();
  return {
    boja(vrednost) {
      const k = vrednost == null || vrednost === '' ? '(bez podatka)' : String(vrednost);
      if (!mapa.has(k)) mapa.set(k, { boja: PALETA_BOJA[mapa.size % PALETA_BOJA.length], broj: 0 });
      const x = mapa.get(k);
      x.broj++;
      return x.boja;
    },
    stavke() { return [...mapa.entries()].map(([k, v]) => ({ naziv: k, boja: v.boja, broj: v.broj })); }
  };
}

const BOJA_PALETE_STANJE = { prijem: '#E0A800', stanje: '#2E8B57', rezervisano: '#D35400' };

export function stanjePalete(p) {
  if (p.uPrijemu) return 'prijem';
  if (p.rezervisano > 0) return 'rezervisano';
  return 'stanje';
}
export const NAZIV_STANJA = { prijem: 'U prijemu', stanje: 'Na stanju', rezervisano: 'Rezervisano' };

function vrednostKontejnera(k, bojaPo) {
  switch (bojaPo) {
    case 'status': return k.status;
    case 'kvalitet': return k.kvalitet;
    case 'tip': return k.tip;
    default: return k.brodar;
  }
}
function vrednostPalete(p, bojaPo) {
  switch (bojaPo) {
    case 'prijemnica': return p.prijemnicaId != null ? 'Prijemnica ' + p.prijemnicaId : null;
    case 'stanje': return NAZIV_STANJA[stanjePalete(p)];
    default: return p.mb != null ? 'MB ' + p.mb : null;
  }
}

// Gradi obe InstancedMesh. grupe: Map elementId → THREE.Group elementa; jedinice po elementu iz poruke „scena“.
// Vraća { kontejneri, palete, zapisi, legenda, preko } – zapisi[mesh.name][instanceId] = { elementId, vrsta, zapis }.
export function napraviSadrzaj(grupe, kontejneriPoEl, paletePoEl, opcije, vidljiv) {
  const brojK = [...kontejneriPoEl.values()].reduce((s, a) => s + a.length, 0);
  const brojP = [...paletePoEl.values()].reduce((s, a) => s + a.length, 0);
  const geo = new THREE.BoxGeometry(1, 1, 1);
  const matK = new THREE.MeshStandardMaterial({ roughness: 0.7, metalness: 0.1 });
  const matP = new THREE.MeshStandardMaterial({ roughness: 0.9 });
  const meshK = new THREE.InstancedMesh(geo, matK, Math.max(1, brojK));
  const meshP = new THREE.InstancedMesh(geo, matP, Math.max(1, brojP));
  meshK.name = 'K'; meshP.name = 'P';
  const zapisi = { K: [], P: [] };
  const bojeK = napraviBojenje(), bojeP = napraviBojenje();
  const preko = new Map();    // elementId → broj jedinica koje nisu stale (samo ručna mreža)
  const m4 = new THREE.Matrix4(), poz = new THREE.Vector3(), rot = new THREE.Quaternion(), vel = new THREE.Vector3();
  const lokalno = new THREE.Matrix4(), boja = new THREE.Color();
  let iK = 0, iP = 0;

  for (const [elementId, grupa] of grupe) {
    if (!vidljiv(grupa.userData.element)) continue;
    // prekidači Kontejneri i Roba: isključeno se ne crta
    const ks = opcije.prikazKontejnera === false ? [] : kontejneriPoEl.get(elementId) || [];
    const ps = opcije.prikazRobe === false ? [] : paletePoEl.get(elementId) || [];
    if (!ks.length && !ps.length) continue;
    const { w, d, element: e } = grupa.userData;
    grupa.updateMatrixWorld(true);
    let visinaDosad = 0;
    let nisuStale = 0;

    const slozi = (lista, vrsta) => {
      if (!lista.length) return;
      const m = mreza(e, lista.length, w, d);
      const visNivoa = vrsta === 'K' ? KONTEJNER_VISINA + 0.05 : PALETA_VISINA + 0.05;
      const koliko = m.rucno ? Math.min(lista.length, m.mesta) : lista.length;
      nisuStale += lista.length - koliko;
      let najviseNivoa = 0;
      for (let i = 0; i < koliko; i++) {
        const z = lista[i];
        const mj = mesto(i, m, w, d, visNivoa);
        najviseNivoa = Math.max(najviseNivoa, mj.nivo + 1);
        const duzaX = mj.cw >= mj.cd;
        const dugo = duzaX ? mj.cw : mj.cd, krat = duzaX ? mj.cd : mj.cw;
        let sx, sz, sy;
        if (vrsta === 'K') {
          const l = Math.min(duzinaKontejnera(z.tip), dugo * 0.92);
          const s = Math.min(2.44, krat * 0.9);
          [sx, sz] = duzaX ? [l, s] : [s, l];
          sy = KONTEJNER_VISINA;
        } else {
          const l = Math.min(1.2, dugo * 0.9), s = Math.min(1.0, krat * 0.9);
          [sx, sz] = duzaX ? [l, s] : [s, l];
          sy = PALETA_VISINA;
        }
        const y = visinaDosad + mj.nivo * visNivoa + sy / 2 + 0.16;
        lokalno.compose(poz.set(mj.x, y, mj.z), rot.identity(), vel.set(sx, sy, sz));
        m4.multiplyMatrices(grupa.matrixWorld, lokalno);
        if (vrsta === 'K') {
          meshK.setMatrixAt(iK, m4);
          meshK.setColorAt(iK, boja.set(bojeK.boja(vrednostKontejnera(z, opcije.bojaKontejnera))));
          zapisi.K[iK++] = { elementId, vrsta: 'K', zapis: z };
        } else {
          const st = stanjePalete(z);
          const b = opcije.bojaPaleta === 'stanje'
            ? (bojeP.boja(NAZIV_STANJA[st]), BOJA_PALETE_STANJE[st])
            : bojeP.boja(vrednostPalete(z, opcije.bojaPaleta));
          meshP.setMatrixAt(iP, m4);
          meshP.setColorAt(iP, boja.set(b));
          zapisi.P[iP++] = { elementId, vrsta: 'P', zapis: z };
        }
      }
      visinaDosad += najviseNivoa * visNivoa;
    };
    slozi(ks, 'K');
    slozi(ps, 'P');
    if (nisuStale > 0) preko.set(elementId, nisuStale);
  }
  meshK.count = iK; meshP.count = iP;
  for (const m of [meshK, meshP]) {
    m.instanceMatrix.needsUpdate = true;
    if (m.instanceColor) m.instanceColor.needsUpdate = true;
    m.computeBoundingSphere();
  }
  const stanjeBoje = opcije.bojaPaleta === 'stanje'
    ? bojeP.stavke().map(s => ({ ...s, boja: BOJA_PALETE_STANJE[Object.keys(NAZIV_STANJA).find(k => NAZIV_STANJA[k] === s.naziv)] || s.boja }))
    : bojeP.stavke();
  return { kontejneri: meshK, palete: meshP, zapisi, preko, legenda: { kontejneri: bojeK.stavke(), palete: stanjeBoje } };
}

// istakne izabrane jedinice (cijan), ostale vrati na boju iz legende
export function istakni(sadrzaj, uslov, cijan) {
  const c = new THREE.Color(cijan);
  for (const mesh of [sadrzaj.kontejneri, sadrzaj.palete]) {
    const z = sadrzaj.zapisi[mesh.name];
    if (!mesh.userData.osnovne) {
      mesh.userData.osnovne = [];
      for (let i = 0; i < mesh.count; i++) {
        const b = new THREE.Color();
        mesh.getColorAt(i, b);
        mesh.userData.osnovne[i] = b;
      }
    }
    for (let i = 0; i < mesh.count; i++)
      mesh.setColorAt(i, uslov && uslov(z[i]) ? c : mesh.userData.osnovne[i]);
    if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
  }
}
