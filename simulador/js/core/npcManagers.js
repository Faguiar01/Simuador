import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { clone as cloneSkinned } from 'three/addons/utils/SkeletonUtils.js';
import { CHEFIA_STYLES, buildStylizedHumanoid, buildMixamoEpiKit } from './avatarFactory.js';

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

function buildNpc(scene, cfg) {
  const root = new THREE.Group();
  root.name = cfg.id;
  root.position.set(cfg.x, 0, cfg.z);
  root.rotation.y = cfg.rotY || 0;
  scene.add(root);

  const accent = cfg.corCapacete === '#ffffff' ? '#34d399' : (cfg.corCapacete || '#38bdf8');
  const tag = createNpcBillboard(cfg.nome, cfg.cargo, accent);
  tag.position.set(0, 2.18, 0);
  tag.userData.hideIn2D = true;
  root.add(tag);

  const phase = Math.random() * Math.PI * 2;
  const ctrl = {
    cfg, root, tag,
    mixer: null,
    spine: null,
    rig: null,
    phase,
    update(dt, elapsed, playerPos) {
      if (this.animated && this.mixer) this.mixer.update(dt);
      if (this.spine && !this.animated) {
        this.spine.rotation.x = this.spineBaseX + Math.sin(elapsed * 1.9 + this.phase) * 0.018;
      }
      if (this.rig) {
        this.rig.updateIdle(dt, elapsed, this.phase);
      }

      // Nome aparece apenas quando o jogador está próximo (mesmo setor / campo de conversa)
      const dist = playerPos ? Math.hypot(playerPos.x - cfg.x, playerPos.z - cfg.z) : Infinity;
      const target = dist < 7 ? 1 : 0;
      const m = tag.material;
      m.opacity = THREE.MathUtils.lerp(m.opacity, target, Math.min(1, dt * 6));
      tag.visible = m.opacity > 0.02;

      // NPC vira suavemente para o aprendiz quando ele se aproxima
      if (playerPos && dist < 4.8) {
        const want = Math.atan2(playerPos.x - cfg.x, playerPos.z - cfg.z);
        let diff = want - root.rotation.y;
        while (diff > Math.PI) diff -= Math.PI * 2;
        while (diff < -Math.PI) diff += Math.PI * 2;
        root.rotation.y += diff * Math.min(1, dt * 2.8);
      }
    }
  };

  // Se o docente configurar um glbUrl exclusivo para este NPC em plant.json, carrega o GLB customizado;
  // caso contrário, instancia o personagem 3D articulado exclusivo de cada chefia (avatarFactory.js)!
  if (cfg.glbUrl) {
    loadGLB(cfg.glbUrl).then((gltf) => {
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

      root.updateMatrixWorld(true);
      const kit = buildMixamoEpiKit(cfg.corUniforme || '#1d4ed8', cfg.corCapacete || '#facc15', false);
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
    }).catch((err) => {
      console.warn(`[PraxisVirtual] NPC ${cfg.id}: falha ao carregar GLB customizado; usando avatar nativo:`, err);
      const style = CHEFIA_STYLES[cfg.id] || {
        vest: cfg.corUniforme || '#1d4ed8',
        helmet: cfg.corCapacete || '#facc15',
        alturaM: cfg.alturaM || 1.72
      };
      const rig = buildStylizedHumanoid({ ...style, epiDefaultVisible: true, includeEarMuffs: false });
      root.add(rig.visual);
      ctrl.rig = rig;
    });
  } else {
    const baseStyle = CHEFIA_STYLES[cfg.id] || {
      gender: 'male',
      vest: cfg.corUniforme || '#1d4ed8',
      helmet: cfg.corCapacete || '#facc15',
      alturaM: cfg.alturaM || 1.72
    };
    const rig = buildStylizedHumanoid({
      ...baseStyle,
      vest: cfg.corUniforme || baseStyle.vest,
      helmet: cfg.corCapacete || baseStyle.helmet,
      alturaM: cfg.alturaM || baseStyle.alturaM,
      epiDefaultVisible: true,
      includeEarMuffs: false
    });
    root.add(rig.visual);
    ctrl.rig = rig;
  }

  return ctrl;
}

/**
 * Instancia as 4 chefias com avatares 3D distintos (Fernanda, Helena, Carlos, Roberto)
 * ou carrega um GLB exclusivo caso `glbUrl` esteja preenchido em `plant.json`.
 */
export function buildChefiaNPCs(scene, npcsCfg = [], addCollider, createInteractPad, state, onTalkNPC) {
  return npcsCfg.map((cfg) => {
    const ctrl = buildNpc(scene, cfg);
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
