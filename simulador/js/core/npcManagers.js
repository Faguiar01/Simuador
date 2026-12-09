import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { clone as cloneSkinned } from 'three/addons/utils/SkeletonUtils.js';

const loader = new GLTFLoader();
const glbCache = new Map();

function loadGLB(url) {
  if (!glbCache.has(url)) {
    glbCache.set(url, new Promise((resolve, reject) => loader.load(url, resolve, undefined, reject)));
  }
  return glbCache.get(url);
}

function createNpcBillboard(nome, cargo, accentHex = '#38bdf8') {
  const c = document.createElement('canvas');
  c.width = 512;
  c.height = 148;
  const ctx = c.getContext('2d');
  ctx.fillStyle = 'rgba(15, 23, 42, 0.92)';
  ctx.beginPath();
  ctx.roundRect(10, 10, 492, 128, 20);
  ctx.fill();
  ctx.strokeStyle = accentHex;
  ctx.lineWidth = 6;
  ctx.stroke();
  ctx.fillStyle = accentHex;
  ctx.font = 'bold 34px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText(nome.toUpperCase(), 256, 54, 460);
  ctx.fillStyle = '#e2e8f0';
  ctx.font = '600 22px Segoe UI, sans-serif';
  ctx.fillText(cargo, 256, 92, 460);
  ctx.fillStyle = '#facc15';
  ctx.font = 'bold 18px Segoe UI, sans-serif';
  ctx.fillText('[E] CONVERSAR', 256, 122, 460);

  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  const mat = new THREE.SpriteMaterial({ map: tex, transparent: true, depthTest: true, opacity: 0 });
  const sprite = new THREE.Sprite(mat);
  sprite.scale.set(1.7, 0.49, 1);
  sprite.visible = false;
  return sprite;
}

// Kit EPI (colete anatômico na cor da chefia + capacete) acoplado aos ossos do esqueleto Mixamo
function buildEpiKit(vestHex, helmetHex) {
  const vestMat = new THREE.MeshStandardMaterial({ color: vestHex, roughness: 0.65, side: THREE.DoubleSide });
  const trimMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.75, side: THREE.DoubleSide });
  const reflMat = new THREE.MeshStandardMaterial({ color: 0xe2e8f0, emissive: 0x94a3b8, emissiveIntensity: 0.35, roughness: 0.25, metalness: 0.45, side: THREE.DoubleSide });
  const helmetMat = new THREE.MeshStandardMaterial({ color: helmetHex, roughness: 0.24, metalness: 0.12 });

  const torso = new THREE.Group();
  const shell = new THREE.Mesh(new THREE.CylinderGeometry(0.214, 0.194, 0.36, 30, 1, true), vestMat);
  shell.scale.set(1.04, 1.0, 0.88);
  shell.position.set(0, 1.14, 0.002);
  torso.add(shell);

  [
    { y: 1.32, r: 0.215 },
    { y: 0.96, r: 0.195 }
  ].forEach(({ y, r }) => {
    const trim = new THREE.Mesh(new THREE.CylinderGeometry(r, r, 0.014, 30, 1, true), trimMat);
    trim.scale.set(1.04, 1.0, 0.88);
    trim.position.set(0, y, 0.002);
    torso.add(trim);
  });

  [
    { y: 1.04, rTop: 0.204, rBot: 0.201 },
    { y: 1.18, rTop: 0.212, rBot: 0.209 }
  ].forEach(({ y, rTop, rBot }) => {
    const band = new THREE.Mesh(new THREE.CylinderGeometry(rTop, rBot, 0.032, 30, 1, true), reflMat);
    band.scale.set(1.04, 1.0, 0.88);
    band.position.set(0, y, 0.002);
    torso.add(band);
  });

  const head = new THREE.Group();
  const dome = new THREE.Mesh(new THREE.SphereGeometry(0.124, 22, 16, 0, Math.PI * 2, 0, Math.PI * 0.56), helmetMat);
  dome.scale.set(1.02, 0.96, 1.16);
  dome.position.set(0, 1.665, 0.006);
  const brim = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.134, 0.014, 22, 1, false, -Math.PI * 0.36, Math.PI * 0.72), helmetMat);
  brim.scale.set(1.02, 1, 1.24);
  brim.position.set(0, 1.662, 0.038);
  head.add(dome, brim);
  return { torso, head };
}

// Encontra o instante do clipe de caminhada em que os pés estão mais juntos (postura em pé natural)
function findStandingTime(model, mixer, action, clip) {
  let leftFoot = null;
  let rightFoot = null;
  model.traverse((n) => {
    if (!n.isBone) return;
    const bn = n.name.toLowerCase();
    if (!leftFoot && /leftfoot/.test(bn)) leftFoot = n;
    if (!rightFoot && /rightfoot/.test(bn)) rightFoot = n;
  });
  if (!leftFoot || !rightFoot) return 0;
  const a = new THREE.Vector3();
  const b = new THREE.Vector3();
  let bestT = 0;
  let bestD = Infinity;
  action.play();
  for (let t = 0; t <= clip.duration; t += clip.duration / 40) {
    mixer.setTime(t);
    model.updateMatrixWorld(true);
    leftFoot.getWorldPosition(a);
    rightFoot.getWorldPosition(b);
    const d = Math.abs(a.z - b.z);
    if (d < bestD) { bestD = d; bestT = t; }
  }
  return bestT;
}

function buildNpc(scene, cfg, defaultGlbUrl) {
  const root = new THREE.Group();
  root.name = cfg.id;
  root.position.set(cfg.x, 0, cfg.z);
  root.rotation.y = cfg.rotY || 0;
  scene.add(root);

  const accent = cfg.corCapacete === '#ffffff' ? '#34d399' : (cfg.corCapacete || '#38bdf8');
  const tag = createNpcBillboard(cfg.nome, cfg.cargo, accent);
  tag.position.set(0, 2.15, 0);
  tag.userData.hideIn2D = true;
  root.add(tag);

  const ctrl = {
    cfg, root, tag,
    mixer: null,
    spine: null,
    phase: Math.random() * Math.PI * 2,
    update(dt, elapsed, playerPos) {
      if (this.animated && this.mixer) this.mixer.update(dt);
      if (this.spine && !this.animated) this.spine.rotation.x = this.spineBaseX + Math.sin(elapsed * 1.9 + this.phase) * 0.018;

      // Nome aparece apenas quando o jogador está próximo (mesmo setor / campo de conversa)
      const dist = playerPos ? Math.hypot(playerPos.x - cfg.x, playerPos.z - cfg.z) : Infinity;
      const target = dist < 7 ? 1 : 0;
      const m = tag.material;
      m.opacity = THREE.MathUtils.lerp(m.opacity, target, Math.min(1, dt * 6));
      tag.visible = m.opacity > 0.02;

      // NPC vira levemente o rosto para o jogador quando ele se aproxima
      if (playerPos && dist < 4.5) {
        const want = Math.atan2(playerPos.x - cfg.x, playerPos.z - cfg.z);
        let diff = want - root.rotation.y;
        while (diff > Math.PI) diff -= Math.PI * 2;
        while (diff < -Math.PI) diff += Math.PI * 2;
        root.rotation.y += diff * Math.min(1, dt * 2.5);
      }
    }
  };

  const url = cfg.glbUrl || defaultGlbUrl;
  loadGLB(url).then((gltf) => {
    const model = cloneSkinned(gltf.scene);
    let headBone = null;
    let spineBone = null;
    model.traverse((n) => {
      if (n.isMesh) {
        n.castShadow = true;
        n.receiveShadow = false;
        n.frustumCulled = false;
      }
      if (n.isBone) {
        const bn = n.name.toLowerCase();
        if (!headBone && /head(?!.*end)/.test(bn)) headBone = n;
        if (!spineBone && /spine1/.test(bn)) spineBone = n;
      }
    });

    const box = new THREE.Box3().setFromObject(model);
    const size = box.getSize(new THREE.Vector3());
    if (size.y > 0.01) {
      const s = (cfg.alturaM || 1.72) / size.y;
      model.scale.setScalar(s);
      model.position.y = -box.min.y * s;
    }
    root.add(model);

    // Kit EPI acoplado em T-Pose (mesmo método do jogador), antes de aplicar a postura
    root.updateMatrixWorld(true);
    const kit = buildEpiKit(cfg.corUniforme || '#1d4ed8', cfg.corCapacete || '#facc15');
    root.add(kit.torso, kit.head);
    root.updateMatrixWorld(true);
    if (spineBone) spineBone.attach(kit.torso);
    if (headBone) headBone.attach(kit.head);

    const clips = (gltf.animations || []).filter((c) => c.tracks?.length && c.duration > 0);
    const idleClip = clips.find((c) => /idle|stand|talk/i.test(c.name)) || clips[0];
    if (idleClip) {
      const mixer = new THREE.AnimationMixer(model);
      const action = mixer.clipAction(idleClip);
      if (/idle|stand|talk/i.test(idleClip.name)) {
        action.play();
        action.time = Math.random() * idleClip.duration;
        ctrl.animated = true;
      } else {
        // GLB só possui caminhada: congela na postura em pé mais natural
        const t = findStandingTime(model, mixer, action, idleClip);
        mixer.setTime(t);
        action.timeScale = 0;
      }
      ctrl.mixer = mixer;
    }
    if (spineBone) {
      ctrl.spine = spineBone;
      ctrl.spineBaseX = spineBone.rotation.x;
    }
  }).catch((err) => console.warn(`[PraxisVirtual] NPC ${cfg.id}: falha ao carregar GLB`, err));

  return ctrl;
}

/**
 * Instancia as 4 chefias usando o mesmo avatar Mixamo do jogador (ou glbUrl próprio de cada NPC em plant.json).
 */
export function buildChefiaNPCs(scene, npcsCfg = [], addCollider, createInteractPad, state, onTalkNPC, defaultGlbUrl) {
  return npcsCfg.map((cfg) => {
    const ctrl = buildNpc(scene, cfg, defaultGlbUrl);
    addCollider(`Col_${cfg.id}`, cfg.x, cfg.z, 0.7, 0.7);

    const rot = cfg.rotY || 0;
    const padX = Number((cfg.x + Math.sin(rot) * 1.15).toFixed(2));
    const padZ = Number((cfg.z + Math.cos(rot) * 1.15).toFixed(2));
    const pad = createInteractPad(scene, padX, padZ, 'cyan');
    state.floorPads.push(pad);

    state.interactables.push({
      id: cfg.id,
      kind: 'npc',
      label: `Conversar com ${cfg.nome} (${cfg.cargo})`,
      x: padX,
      z: padZ,
      raio: 1.75,
      pad,
      onInteract: () => onTalkNPC(cfg)
    });

    ctrl.padX = padX;
    ctrl.padZ = padZ;
    return ctrl;
  });
}
