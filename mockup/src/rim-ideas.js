// The walls and the rim of the canyon (a proposal, Patso, 04.12.2026: "дали да сложим някакви неща да се билдват над
// каньона … да е балансирано"). The colony stays on the floor; up the walls and on the rim stand only the things that
// need wind, height or room, shared out evenly:
//   left   the mine by its wall (there now) and the wind turbines on the rim (chapter 5: down here it is calm, up there
//          the wind blows; in a storm they give more)
//   right  the cargo lift up the wall to the rim (chapter 5) and the shipyard on the rim (chapter 8, with the ship of idea A)
//   top    above the head of the canyon the Upper Plateau (chapter 6): the square for the holidays and the events, the
//          city, and a lift up from the head (the funfair is left out until Patso and Joro decide when it comes)
// States of map.html: #lvl10-rim the canyon from far, #lvl10-rim-all with the plateau, #lvl10-rim-left, #lvl10-rim-right
// and #lvl10-rim-top each part closer, #lvl10-rim-near the usual view (nothing up there gets in the way). Plain shapes in the style of art/3d/buildings, not finished models.
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { canyonShape, P } from './map-details.js';

const R2 = Math.SQRT1_2;
const mat = (color, o = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.6, metalness: 0, ...o });
const CREAM = mat(0xf3e8d6), ORANGE = mat(0xff8b3d), DARK = mat(0x3a3540), STEEL = mat(0x9aa3ad), SLAB = mat(0x7b7378);
const GLASS = mat(0x9fdcff, { transparent: true, opacity: 0.55, roughness: 0.15 });
const shade = m => { m.castShadow = m.receiveShadow = true; return m; };
const rbox = (w, h, d, m, r = 0.4) => shade(new THREE.Mesh(new RoundedBoxGeometry(w, h, d, 3, Math.min(r, w / 2.05, h / 2.05, d / 2.05)), m));
const cyl = (r1, r2, h, m, seg = 20) => shade(new THREE.Mesh(new THREE.CylinderGeometry(r1, r2, h, seg), m));
const put = (o, x, y, z) => { o.position.set(x, y, z); return o; };

// a wind turbine: dark foot, cream tower with the orange band, the nacelle and three blades facing the camera
function turbine() {
  const g = new THREE.Group();
  g.add(put(cyl(2.4, 2.8, 1.4, DARK), 0, 0.7, 0));
  g.add(put(cyl(0.75, 1.35, 27, CREAM), 0, 14.4, 0));
  g.add(put(cyl(0.8, 0.8, 1.2, ORANGE), 0, 24.5, 0));
  g.add(put(rbox(2.2, 2.2, 5.2, CREAM, 0.9), 0, 28.6, -0.6));
  const hub = new THREE.Group(); hub.position.set(0, 28.6, 2.3); g.add(hub);
  hub.add(put(rbox(1.6, 1.6, 1.4, ORANGE, 0.7), 0, 0, 0));
  for (let k = 0; k < 3; k++) {
    const arm = new THREE.Group(); arm.rotation.z = k * 2 * Math.PI / 3 + 0.4; hub.add(arm);
    arm.add(put(rbox(0.9, 15, 0.35, CREAM, 0.16), 0, 8.2, 0));
  }
  g.rotation.y = Math.PI / 4;   // the rotor faces the camera, which looks from +x +z
  return g;
}

export async function setup({ scene, renderer, camera, aim, gltf, blocks, W, H }) {
  const shape = canyonShape(blocks);
  const at = (a, t) => { const [x, z] = P(a, t); return new THREE.Vector3(x, shape.land(a, t), z); };
  // where along a line across the canyon the floor ends (outside = 0) and where the plain above begins (outside = 26)
  const edge = (t, side, want) => { for (let a = 20; a < 140; a += 0.5) if (shape.outside(side * a, t) >= want) return side * a; return side * 100; };
  const labels = [];

  // ---------- left: the wind turbines on the rim (chapter 5) ----------
  for (const t of [-74, -44, -14]) {
    const a = edge(t, -1, 26) - 6, p = at(a, t), g = turbine();
    g.position.copy(p); scene.add(g);
    if (t === -44) labels.push(['Ветрогенератори', 'глава 5', p.clone().add(new THREE.Vector3(0, 45, 0))]);
  }
  // the mine stands by the left wall now (map.js: the plot d -2, s 0)
  const mine = blocks.find(b => b.d === -2 && b.s === 0);
  if (mine) labels.push(['Мината до стената', 'сега', new THREE.Vector3(mine.cx, 14, mine.cz)]);

  // ---------- right: the cargo lift up the wall (chapter 5) ----------
  {
    const t = -30, a0 = edge(t, 1, -3), a1 = edge(t, 1, 27) + 3, top = 27.5;
    const foot = at(a0, t), g = new THREE.Group();
    g.position.set(foot.x, 0, foot.z); g.rotation.y = Math.PI / 4;   // local +x runs across the canyon, to the right
    const tall = top - foot.y;
    g.add(put(rbox(5.6, 1.2, 5.6, DARK, 0.3), 0, foot.y + 0.6, 0));
    g.add(put(rbox(4.4, tall, 4.4, CREAM, 0.6), 0, foot.y + tall / 2, 0));
    g.add(put(rbox(4.6, 1, 4.6, ORANGE, 0.3), 0, top - 1.8, 0));
    g.add(put(rbox(3.4, 3.8, 1.2, GLASS, 0.3), 0, foot.y + tall * 0.45, 2.7));          // the cabin, on its way up
    g.add(put(rbox(3.6, 0.4, 1.4, ORANGE, 0.15), 0, foot.y + tall * 0.45 - 2.1, 2.7));
    const L = a1 - a0;
    g.add(put(rbox(L, 1.1, 2.8, STEEL, 0.25), L / 2, top, 0));                          // the bridge to the rim
    for (const z of [-1.3, 1.3]) g.add(put(rbox(L, 0.25, 0.2, ORANGE, 0.1), L / 2, top + 1.2, z));
    const rim = at(a1 + 4, t);
    g.add(put(rbox(7, 4.5, 7, CREAM, 0.8), L + 4, rim.y + 2.25, 0));                    // the station on the rim
    g.add(put(rbox(7.2, 0.9, 7.2, ORANGE, 0.3), L + 4, rim.y + 3.4, 0));
    scene.add(g);
    labels.push(['Товарен лифт', 'глава 5', new THREE.Vector3(foot.x, top + 8, foot.z)]);
  }

  // ---------- right: the shipyard on the rim (chapter 8), with the ship of idea A (Patso, 04.12.2026) ----------
  {
    const t = -62, a = edge(t, 1, 26) + 17, p = at(a, t), g = new THREE.Group();
    g.position.copy(p); g.rotation.y = -Math.PI / 4;   // local +x runs along the canyon
    g.add(put(rbox(62, 1.4, 28, SLAB, 0.5), 0, 0.7, 0));
    for (const x of [-26, 26]) for (const z of [-12, 12]) g.add(put(rbox(1.6, 1.2, 1.6, ORANGE, 0.3), x, 1.6, z));
    for (const x of [-16, 16]) {                     // two gantry cranes across the slipway
      for (const z of [-14, 14]) g.add(put(rbox(1.8, 24, 1.8, CREAM, 0.5), x, 13.4, z));
      g.add(put(rbox(2.2, 2.2, 31, ORANGE, 0.6), x, 25.6, 0));
      g.add(put(rbox(2.4, 1.6, 2.6, DARK, 0.4), x, 24, 3));
    }
    try {
      const ship = (await gltf.loadAsync('models/kk/ideas/ship-a.glb')).scene;
      ship.traverse(o => { if (o.isMesh) { o.castShadow = o.receiveShadow = true; const ms = Array.isArray(o.material) ? o.material : [o.material]; for (const m of ms) { m.metalness = 0; if (m.transparent) m.depthWrite = false; } } });
      const b = new THREE.Box3().setFromObject(ship), s = b.getSize(new THREE.Vector3()), c = b.getCenter(new THREE.Vector3());
      const holder = new THREE.Group(); holder.add(ship);
      const long = Math.max(s.x, s.z), k = 44 / long;
      ship.scale.setScalar(k); ship.position.set(-c.x * k, -b.min.y * k, -c.z * k);
      if (s.z > s.x) holder.rotation.y = Math.PI / 2;
      holder.position.set(0, 1.4, 0); g.add(holder);
    } catch (e) { console.warn('ship-a.glb is not in mockup/models/kk/ideas', e); }
    scene.add(g);
    labels.push(['Корабостроителница', 'глава 8', p.clone().add(new THREE.Vector3(0, 40, 0))]);
  }

  // ---------- above the head of the canyon: the Upper Plateau (chapter 6; Patso, 04.12.2026) ----------
  // To the left the square for the holidays and the events, to the right the city; a lift comes up from the head.
  // The funfair with the mini games is not drawn: when it comes Patso and Joro will decide (Patso, 04.12.2026).
  const plateauT = (() => { for (let t = -150; t > -320; t -= 0.5) if (shape.outside(0, t) >= 27) return t; return -200; })();
  const pl = (a, dt) => at(a, plateauT - dt);
  {
    // the square for the holidays: paving, a stage with its arch, flags round it
    const p = pl(-78, 30), g = new THREE.Group(); g.position.copy(p); g.rotation.y = Math.PI / 4;
    g.add(put(rbox(34, 0.8, 30, mat(0xd9d2c8), 0.3), 0, 0.4, 0));
    g.add(put(rbox(14, 1.6, 7, DARK, 0.4), 0, 1.6, -10));
    g.add(put(rbox(1, 9, 1, CREAM, 0.3), -6.5, 5.5, -12)); g.add(put(rbox(1, 9, 1, CREAM, 0.3), 6.5, 5.5, -12));
    g.add(put(rbox(15, 1.4, 5, ORANGE, 0.5), 0, 10.4, -11));
    for (let k = 0; k < 4; k++) { const x = -15 + k * 10, z = 14;
      g.add(put(cyl(0.18, 0.18, 9, CREAM, 6), x, 5.3, z)); g.add(put(rbox(0.1, 2.2, 3.4, k % 2 ? ORANGE : mat(0x22c19b), 0.05), x, 8.4, z + 1.8)); }
    scene.add(g);
    labels.push(['Площад за празниците', 'и събитията', p.clone().add(new THREE.Vector3(0, 18, 0))]);
  }
  {
    // the city (chapter 6; what homes it has is still to decide): the homes we have, on their own streets
    const p = pl(80, 34), g = new THREE.Group(); g.position.copy(p); g.rotation.y = Math.PI / 4;
    g.add(put(rbox(46, 0.6, 46, mat(0xe4d9c8), 0.2), 0, 0.3, 0));
    const names = ['brickhome-20', 'home-20', 'canteen-20', 'brickhome-10', 'greenhouse-20', 'home-10'];
    await Promise.all(names.map(async (n, k) => {
      try {
        const m = (await gltf.loadAsync(`models/kk/${n}.glb`)).scene;
        m.traverse(o => { if (o.isMesh) { o.castShadow = o.receiveShadow = true; const ms = Array.isArray(o.material) ? o.material : [o.material]; for (const q of ms) { q.metalness = 0; if (q.transparent) q.depthWrite = false; } } });
        const b = new THREE.Box3().setFromObject(m), s = b.getSize(new THREE.Vector3()), c = b.getCenter(new THREE.Vector3()), sc = 12 / Math.max(s.x, s.z);
        m.scale.setScalar(sc); m.position.set(-c.x * sc + (k % 3 - 1) * 15, 0.6 - b.min.y * sc, -c.z * sc + (k < 3 ? -8 : 8));
        g.add(m);
      } catch (e) { console.warn(n, e); }
    }));
    scene.add(g);
    labels.push(['Градът', 'глава 6', p.clone().add(new THREE.Vector3(0, 26, 0))]);
  }
  {
    // the lift from the head of the canyon up to the plateau
    let t0 = -150; for (let t = -120; t > -260; t -= 0.5) if (shape.outside(0, t) >= -3) { t0 = t; break; }
    const foot = at(0, t0), top = 27.5, L = t0 - plateauT + 3, g = new THREE.Group();
    g.position.set(foot.x, 0, foot.z); g.rotation.y = 3 * Math.PI / 4;   // local +x runs back, up the canyon
    const tall = top - foot.y;
    g.add(put(rbox(5.6, 1.2, 5.6, DARK, 0.3), 0, foot.y + 0.6, 0));
    g.add(put(rbox(4.4, tall, 4.4, CREAM, 0.6), 0, foot.y + tall / 2, 0));
    g.add(put(rbox(4.6, 1, 4.6, ORANGE, 0.3), 0, top - 1.8, 0));
    g.add(put(rbox(L, 1.1, 2.8, STEEL, 0.25), L / 2, top, 0));
    for (const z of [-1.3, 1.3]) g.add(put(rbox(L, 0.25, 0.2, ORANGE, 0.1), L / 2, top + 1.2, z));
    scene.add(g);
    labels.push(['Лифт до платото', 'глава 6', new THREE.Vector3(foot.x, top + 8, foot.z)]);
  }

  // ---------- the camera and the tags ----------
  const h = location.hash;
  const [cx, cz] = P(0, -26), [rx, rz] = P(62, -46), [lx, lz] = P(-62, -40), [tx, tz] = P(0, plateauT + 40), [fx, fz] = P(0, -92);   // the ground ends a little past the plateau
  if (h.includes('rim-near')) aim(68, 0, 0);
  else if (h.includes('rim-right')) aim(124, rx, rz);
  else if (h.includes('rim-left')) aim(124, lx, lz);
  else if (h.includes('rim-top')) aim(190, tx, tz);
  else if (h.includes('rim-all')) aim(268, fx, fz);
  else aim(242, cx, cz);
  if (!h.includes('rim-near')) { const hud = document.getElementById('hud'); if (hud) hud.style.display = 'none'; }
  renderer.render(scene, camera);
  if (h.includes('rim-near')) return;
  const layer = document.createElement('div');
  layer.style.cssText = 'position:absolute;inset:0;pointer-events:none;font-family:system-ui,sans-serif';
  for (const [name, when, p] of labels) {
    const v = p.clone().project(camera), x = (v.x + 1) / 2 * W, y = (1 - v.y) / 2 * H;
    if (x < -20 || x > W + 20 || y < -20 || y > H + 20) continue;
    const el = document.createElement('div');
    el.style.cssText = `position:absolute;left:${Math.min(W - 70, Math.max(70, x))}px;top:${y}px;transform:translate(-50%,-100%);background:#fffaf2;border:2.5px solid #6b4226;border-radius:12px;padding:2px 9px 3px;font-size:12.5px;font-weight:800;color:#3b2618;text-align:center;white-space:nowrap;box-shadow:0 2px 0 rgba(107,66,38,.4)`;
    el.innerHTML = `${name}<div style="font-size:10.5px;color:#1c9e80">${when}</div>`;
    layer.appendChild(el);
  }
  document.body.appendChild(layer);
}
