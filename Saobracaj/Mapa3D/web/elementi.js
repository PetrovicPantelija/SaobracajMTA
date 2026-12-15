// Fabrika 3D elemenata: jedan red iz Mapa3DElement postaje grupa (ploča, hala, šator, nadstrešnica, zona).
// Izgled dolazi iz tipa (oblik, visina, boja); nema koda po polju (specifikacija, 6.2).
import * as THREE from 'three';

export const SIVA_NEAKTIVNO = '#9AA0A6';
export const CIJAN = 0x3DB5E6;

// piksel plana → metri sveta; centar plana je (0, 0), y slike raste ka posmatraču (+z)
export function uSvet(plan, e) {
  const s = plan.metaraPoPx;
  return {
    x: (e.x + e.w / 2 - plan.sirinaPx / 2) * s,
    z: (e.y + e.h / 2 - plan.visinaPx / 2) * s,
    w: e.w * s,
    d: e.h * s
  };
}

const mat = (boja, o = 1) => new THREE.MeshStandardMaterial({
  color: boja, transparent: o < 1, opacity: o, side: THREE.DoubleSide, roughness: 0.85, metalness: 0.05,
  depthWrite: o >= 1
});

const ivicaMat = new THREE.LineBasicMaterial({ color: 0x2B3A48, transparent: true, opacity: 0.55 });

function kutija(w, h, d, boja, o) {
  const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat(boja, o));
  m.position.y = h / 2;
  m.add(new THREE.LineSegments(new THREE.EdgesGeometry(m.geometry), ivicaMat));
  m.userData.bojiSe = true;   // menja boju po izabranom „Boja po“
  return m;
}

const OBLICI = {
  PLOCA: (w, d, h, b) => [kutija(w, h, d, b)],
  ZONA: (w, d, h, b) => [kutija(w, h, d, b, 0.55)],
  HALA(w, d, h, b) {
    const zidovi = kutija(w, h, d, b, 0.32);
    const profil = new THREE.Shape()
      .moveTo(-w / 2, 0).lineTo(0, Math.min(h * 0.25, w * 0.3)).lineTo(w / 2, 0).closePath();
    const krov = new THREE.Mesh(
      new THREE.ExtrudeGeometry(profil, { depth: d, bevelEnabled: false }), mat(b, 0.8));
    krov.position.set(0, h, -d / 2);
    krov.name = 'krov';
    krov.add(new THREE.LineSegments(new THREE.EdgesGeometry(krov.geometry), ivicaMat));
    return [zidovi, krov];
  },
  SATOR(w, d, h, b) {
    const g = new THREE.CylinderGeometry(w / 2, w / 2, d, 24, 1, true, Math.PI / 2, Math.PI);
    g.rotateX(Math.PI / 2);
    g.scale(1, h / (w / 2), 1);
    const krov = new THREE.Mesh(g, mat(b, 0.5));
    krov.name = 'krov';
    return [kutija(w, 0.15, d, b), krov];
  },
  NADSTRESNICA(w, d, h, b) {
    const delovi = [kutija(w, 0.1, d, b, 0.5)];
    for (const x of [-1, 1]) for (const z of [-1, 1]) {
      const stub = new THREE.Mesh(new THREE.BoxGeometry(0.25, h, 0.25), mat(0x666666));
      stub.position.set(x * (w / 2 - 0.2), h / 2, z * (d / 2 - 0.2));
      delovi.push(stub);
    }
    const krov = kutija(w, 0.2, d, b, 0.5);
    krov.position.y = h;
    krov.name = 'krov';
    return [...delovi, krov];
  }
};

// natpis iznad elementa (sprite sa canvas teksturom); drugi red je zbir sadržaja („3 kont. · 507 kol.“)
export function natpis(tekst, crveno = false, red2 = '') {
  const c = document.createElement('canvas');
  const ctx = c.getContext('2d');
  const px = 44, px2 = 36;
  const f1 = `600 ${px}px "Segoe UI", sans-serif`, f2 = `400 ${px2}px "Segoe UI", sans-serif`;
  ctx.font = f1;
  let sirina = ctx.measureText(tekst).width;
  if (red2) { ctx.font = f2; sirina = Math.max(sirina, ctx.measureText(red2).width); }
  c.width = Math.ceil(sirina) + 24;
  c.height = px + 18 + (red2 ? px2 + 6 : 0);
  ctx.fillStyle = 'rgba(255,255,255,0.9)';
  ctx.beginPath();
  ctx.roundRect(0, 0, c.width, c.height, 10);
  ctx.fill();
  ctx.textBaseline = 'middle';
  ctx.font = f1;
  ctx.fillStyle = crveno ? '#B3261E' : '#172433';
  ctx.fillText(tekst, 12, (px + 18) / 2 + 2);
  if (red2) {
    ctx.font = f2;
    ctx.fillStyle = '#12304D';
    ctx.fillText(red2, 12, px + 18 + px2 / 2 - 2);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = 4;
  const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: tex, depthTest: false, transparent: true }));
  s.renderOrder = 10;
  s.userData.odnos = c.width / c.height;
  s.userData.visina = c.height / (px + 18);   // dvoredni natpis je viši, a prvi red ostaje iste veličine
  return s;
}

// kolosek i druge linije: tačke [[x,y],…] u pikselima plana → niske trake po segmentima, u odnosu na centar elementa
function linija(plan, e, p) {
  let tacke = [];
  try { tacke = JSON.parse(e.tacke || '[]'); } catch { tacke = []; }
  const s = plan.metaraPoPx, delovi = [];
  const cx = p.x, cz = p.z, h = Math.max(Number(e.visina) || 0.2, 0.05);
  const svet = t => ({ x: (t[0] - plan.sirinaPx / 2) * s - cx, z: (t[1] - plan.visinaPx / 2) * s - cz });
  for (let i = 0; i + 1 < tacke.length; i++) {
    const a = svet(tacke[i]), b = svet(tacke[i + 1]);
    const duz = Math.hypot(b.x - a.x, b.z - a.z);
    if (duz < 0.01) continue;
    const m = new THREE.Mesh(new THREE.BoxGeometry(duz, h, 1.4), mat(new THREE.Color(e.boja)));
    m.position.set((a.x + b.x) / 2, h / 2, (a.z + b.z) / 2);
    m.rotation.y = -Math.atan2(b.z - a.z, b.x - a.x);
    delovi.push(m);
  }
  return delovi;
}

export function napraviElement(plan, e) {
  const p = uSvet(plan, e);
  const grupa = new THREE.Group();
  const oblik = OBLICI[e.oblik] || OBLICI.PLOCA;
  const delovi = e.oblik === 'LINIJA' && e.tacke ? linija(plan, e, p) : oblik(p.w, p.d, Number(e.visina) || 0.15, new THREE.Color(e.boja));
  if (!delovi.length) delovi.push(...OBLICI.ZONA(p.w, p.d, 0.05, new THREE.Color(e.boja)));
  grupa.add(...delovi);
  grupa.position.set(p.x, (e.sloj || 0) * 0.02, p.z);
  grupa.rotation.y = -THREE.MathUtils.degToRad(e.rotacija || 0);
  // element bez veze sa poljem ili objektom (osim dekora i zone) je providan: vidi se šta treba upariti
  const bezVeze = !e.skladistaId && !e.objekatId && e.tip !== 'DEKOR' && e.oblik !== 'ZONA' && e.oblik !== 'LINIJA';
  grupa.userData = { element: e, w: p.w, d: p.d, bezVeze };
  if (bezVeze) postaviProvidnost(grupa, 0.45);
  return grupa;
}

export function postaviProvidnost(grupa, o) {
  grupa.traverse(m => {
    if (m.isMesh && m.material && m.userData.bojiSe) {
      m.material.transparent = true;
      m.material.opacity = Math.min(m.material.opacity, o);
      m.material.depthWrite = false;
    }
  });
}

// boja tela elementa (ploča, zidovi); krov i stubovi zadržavaju svoju
export function obojElement(grupa, boja) {
  const c = new THREE.Color(boja);
  grupa.traverse(m => {
    if (m.isMesh && m.userData.bojiSe && m.name !== 'krov') m.material.color.copy(c);
  });
}

// cijan okvir oko izabranog elementa
export function okvirIzbora(grupa) {
  const { w, d } = grupa.userData;
  const h = Math.max(Number(grupa.userData.element.visina) || 0.15, 0.3) + 0.3;
  const g = new THREE.EdgesGeometry(new THREE.BoxGeometry(w + 0.6, h, d + 0.6));
  const l = new THREE.LineSegments(g, new THREE.LineBasicMaterial({ color: CIJAN, depthTest: false }));
  l.position.y = h / 2;
  l.renderOrder = 9;
  l.name = 'izbor';
  return l;
}
