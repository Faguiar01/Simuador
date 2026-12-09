import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { clone as cloneSkinned } from 'three/addons/utils/SkeletonUtils.js';

const gltfLoader = new GLTFLoader();
const glbCache = new Map();

function loadCachedGLB(url) {
  if (!glbCache.has(url)) {
    glbCache.set(url, new Promise((resolve, reject) => gltfLoader.load(url, resolve, undefined, reject)));
  }
  return glbCache.get(url);
}

/**
 * 6 presets de avatar selecionáveis pelo aprendiz no login (LGPD, diversidade real + opção Mixamo GLB)
 */
export const AVATAR_PRESETS = [
  {
    id: 'ana_fem',
    nome: 'Ana',
    rotulo: 'Operadora · Rabo de Cavalo',
    gender: 'female',
    skin: '#c6865c',
    hairColor: '#1f1612',
    hairStyle: 'ponytail',
    shirt: '#1e3a5f',
    pants: '#1e293b',
    vest: '#bef264',
    helmet: '#facc15',
    glasses: false,
    alturaM: 1.66,
    badge: '👩🏽'
  },
  {
    id: 'carla_fem',
    nome: 'Carla',
    rotulo: 'Técnica · Coque & Óculos',
    gender: 'female',
    skin: '#e8be9e',
    hairColor: '#5c3a21',
    hairStyle: 'bun',
    shirt: '#155e75',
    pants: '#1f2937',
    vest: '#bef264',
    helmet: '#facc15',
    glasses: true,
    alturaM: 1.65,
    badge: '👩🏻‍🔧'
  },
  {
    id: 'juliana_fem',
    nome: 'Juliana',
    rotulo: 'Logística · Cacheado',
    gender: 'female',
    skin: '#8d5534',
    hairColor: '#14110f',
    hairStyle: 'curly',
    shirt: '#0f4c5c',
    pants: '#1e293b',
    vest: '#bef264',
    helmet: '#facc15',
    glasses: false,
    alturaM: 1.68,
    badge: '👩🏾‍🏭'
  },
  {
    id: 'lucas_masc',
    nome: 'Lucas',
    rotulo: 'Operador · Corte Curto',
    gender: 'male',
    skin: '#d9a482',
    hairColor: '#1e1b18',
    hairStyle: 'short',
    shirt: '#1e3a8a',
    pants: '#1e293b',
    vest: '#bef264',
    helmet: '#facc15',
    beard: false,
    alturaM: 1.76,
    badge: '👨🏻‍🏭'
  },
  {
    id: 'mateus_masc',
    nome: 'Mateus',
    rotulo: 'Manutenção · Barba',
    gender: 'male',
    skin: '#9f6845',
    hairColor: '#181412',
    hairStyle: 'short',
    shirt: '#334155',
    pants: '#111827',
    vest: '#bef264',
    helmet: '#facc15',
    beard: true,
    alturaM: 1.78,
    badge: '👨🏽‍🔧'
  },
  {
    id: 'mixamo_glb',
    nome: 'Mixamo 3D',
    rotulo: 'Avatar Realista (.glb)',
    useGLB: true,
    gender: 'male',
    vest: '#bef264',
    helmet: '#facc15',
    alturaM: 1.75,
    badge: '🧍'
  }
];

/**
 * Perfis visuais exclusivos das 4 Chefias da Planta PraxisVirtual Pro
 */
export const CHEFIA_STYLES = {
  NPC_Fernanda: {
    gender: 'female',
    skin: '#d9a37e',
    hairColor: '#261812',
    hairStyle: 'ponytail',
    shirt: '#064e3b',
    pants: '#1e293b',
    vest: '#10b981',
    helmet: '#f8fafc',
    glasses: false,
    prop: 'clipboard',
    alturaM: 1.66
  },
  NPC_Helena: {
    gender: 'female',
    skin: '#ebc5a9',
    hairColor: '#4b2e1b',
    hairStyle: 'bun',
    shirt: '#312e81',
    pants: '#1f2937',
    vest: '#7c3aed',
    helmet: '#38bdf8',
    glasses: true,
    prop: 'tablet',
    alturaM: 1.65
  },
  NPC_Carlos: {
    gender: 'male',
    skin: '#c48a64',
    hairColor: '#1c1917',
    hairStyle: 'short',
    shirt: '#1e3a8a',
    pants: '#1e293b',
    vest: '#2563eb',
    helmet: '#facc15',
    beard: false,
    prop: 'radio',
    alturaM: 1.78
  },
  NPC_Roberto: {
    gender: 'male',
    skin: '#9f6948',
    hairColor: '#272320',
    hairStyle: 'short',
    shirt: '#451a03',
    pants: '#1f2937',
    vest: '#d97706',
    helmet: '#f97316',
    beard: true,
    prop: 'clipboard',
    alturaM: 1.75
  }
};

function createHardHat(helmetHex, includeEarMuffs = false, includeGlasses = false) {
  const group = new THREE.Group();
  const helmetMat = new THREE.MeshStandardMaterial({ color: helmetHex, roughness: 0.22, metalness: 0.14 });
  const trimMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.6 });

  const dome = new THREE.Mesh(
    new THREE.SphereGeometry(0.128, 22, 16, 0, Math.PI * 2, 0, Math.PI * 0.56),
    helmetMat
  );
  dome.scale.set(1.03, 0.96, 1.15);
  dome.position.set(0, 0.048, 0.004);
  dome.castShadow = true;
  group.add(dome);

  const ridge = new THREE.Mesh(new THREE.TorusGeometry(0.126, 0.011, 8, 20, Math.PI * 0.72), helmetMat);
  ridge.rotation.set(0, Math.PI / 2, Math.PI * 0.14);
  ridge.scale.set(1.15, 0.96, 1.0);
  ridge.position.set(0, 0.052, 0.004);
  group.add(ridge);

  const brim = new THREE.Mesh(
    new THREE.CylinderGeometry(0.124, 0.142, 0.014, 24, 1, false, -Math.PI * 0.40, Math.PI * 0.80),
    helmetMat
  );
  brim.scale.set(1.03, 1.0, 1.24);
  brim.position.set(0, 0.042, 0.036);
  group.add(brim);

  // Selo frontal SENAI no capacete
  const badge = new THREE.Mesh(new THREE.BoxGeometry(0.042, 0.022, 0.008), new THREE.MeshStandardMaterial({ color: 0x0284c7, roughness: 0.3 }));
  badge.position.set(0, 0.088, 0.142);
  badge.rotation.x = -0.3;
  group.add(badge);

  if (includeEarMuffs) {
    const earMat = new THREE.MeshStandardMaterial({ color: 0xef4444, roughness: 0.32 });
    const arch = new THREE.Mesh(new THREE.TorusGeometry(0.112, 0.006, 8, 20, Math.PI), trimMat);
    arch.position.set(0, -0.01, 0.0);
    group.add(arch);
    for (const sx of [-0.11, 0.11]) {
      const cup = new THREE.Mesh(new THREE.CylinderGeometry(0.029, 0.033, 0.024, 14), earMat);
      cup.rotation.z = Math.PI / 2;
      cup.position.set(sx, -0.012, 0.0);
      group.add(cup);
    }
  }

  if (includeGlasses) {
    const lensMat = new THREE.MeshStandardMaterial({
      color: 0xbae6fd, transparent: true, opacity: 0.42, roughness: 0.06, metalness: 0.25, side: THREE.DoubleSide
    });
    const visor = new THREE.Mesh(new THREE.CylinderGeometry(0.092, 0.092, 0.036, 20, 1, true, -0.95, 1.9), lensMat);
    visor.position.set(0, 0.004, 0.042);
    const frame = new THREE.Mesh(new THREE.CylinderGeometry(0.094, 0.094, 0.007, 20, 1, true, -0.98, 1.96), trimMat);
    frame.position.set(0, 0.021, 0.042);
    group.add(visor, frame);
  }

  return group;
}

/**
 * Kit EPI recalibrado especificamente para a malha Mixamo (operador_nortemetais-v1.glb)
 * com folga anatômica dianteira/traseira para ZERO clipping nas costas.
 */
export function buildMixamoEpiKit(vestHex = '#bef264', helmetHex = '#facc15', includeAccessories = true) {
  const vestMat = new THREE.MeshStandardMaterial({ color: vestHex, roughness: 0.58, side: THREE.DoubleSide });
  const trimMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.72, side: THREE.DoubleSide });
  const reflMat = new THREE.MeshStandardMaterial({
    color: 0xf1f5f9, emissive: 0x94a3b8, emissiveIntensity: 0.36, roughness: 0.24, metalness: 0.48, side: THREE.DoubleSide
  });

  const torso = new THREE.Group();
  torso.name = 'EPI_Tronco_Mixamo';

  // Folga radial aumentada + leve offset traseiro eliminando o vazamento da camisa preta nas costas
  const shell = new THREE.Mesh(new THREE.CylinderGeometry(0.228, 0.208, 0.38, 32, 1, true), vestMat);
  shell.scale.set(1.08, 1.0, 0.94);
  shell.position.set(0, 1.15, -0.006);
  shell.castShadow = true;
  torso.add(shell);

  // Alças de ombro (yoke) cobrindo a linha superior das escápulas
  for (const sx of [-0.125, 0.125]) {
    const strap = new THREE.Mesh(new THREE.BoxGeometry(0.085, 0.14, 0.22), vestMat);
    strap.position.set(sx, 1.35, -0.006);
    torso.add(strap);
  }

  [
    { y: 1.34, r: 0.229 },
    { y: 0.96, r: 0.209 }
  ].forEach(({ y, r }) => {
    const trim = new THREE.Mesh(new THREE.CylinderGeometry(r, r, 0.015, 32, 1, true), trimMat);
    trim.scale.set(1.08, 1.0, 0.94);
    trim.position.set(0, y, -0.006);
    torso.add(trim);
  });

  [
    { y: 1.05, rTop: 0.220, rBot: 0.217 },
    { y: 1.19, rTop: 0.227, rBot: 0.224 }
  ].forEach(({ y, rTop, rBot }) => {
    const band = new THREE.Mesh(new THREE.CylinderGeometry(rTop, rBot, 0.034, 32, 1, true), reflMat);
    band.scale.set(1.08, 1.0, 0.94);
    band.position.set(0, y, -0.006);
    torso.add(band);
  });

  // Faixas refletivas verticais e fecho central
  [
    { start: 0.34, len: 0.16, mat: reflMat },
    { start: -0.50, len: 0.16, mat: reflMat },
    { start: Math.PI + 0.34, len: 0.16, mat: reflMat },
    { start: Math.PI - 0.50, len: 0.16, mat: reflMat },
    { start: -0.04, len: 0.08, mat: trimMat }
  ].forEach(({ start, len, mat }) => {
    const strip = new THREE.Mesh(new THREE.CylinderGeometry(0.232, 0.212, 0.372, 10, 1, true, start, len), mat);
    strip.scale.set(1.08, 1.0, 0.94);
    strip.position.set(0, 1.15, -0.006);
    torso.add(strip);
  });

  const head = new THREE.Group();
  head.name = 'EPI_Cabeca_Mixamo';
  const hat = createHardHat(helmetHex, includeAccessories, includeAccessories);
  hat.position.set(0, 1.622, 0.004);
  head.add(hat);

  return { torso, head };
}

/**
 * Constrói um personagem humanoide 3D articulado, anatômico e não-blocado,
 * com silhueta masculina ou feminina, cabelo/óculos/barba, bota biqueira de aço,
 * colete NR-06 perfeitamente ajustado (0% clipping) e acessórios de chefia.
 */
export function buildStylizedHumanoid(style = {}) {
  const isFem = style.gender === 'female';
  const root = new THREE.Group();
  const visual = new THREE.Group();
  root.add(visual);

  const skinMat = new THREE.MeshStandardMaterial({ color: style.skin || '#d9a482', roughness: 0.62 });
  const hairMat = new THREE.MeshStandardMaterial({ color: style.hairColor || '#1e1b18', roughness: 0.72 });
  const shirtMat = new THREE.MeshStandardMaterial({ color: style.shirt || '#1e3a8a', roughness: 0.68 });
  const pantsMat = new THREE.MeshStandardMaterial({ color: style.pants || '#1e293b', roughness: 0.78 });
  const bootMat = new THREE.MeshStandardMaterial({ color: 0x111827, roughness: 0.52 });
  const toeMat = new THREE.MeshStandardMaterial({ color: 0x475569, roughness: 0.35, metalness: 0.45 });
  const vestMat = new THREE.MeshStandardMaterial({ color: style.vest || '#bef264', roughness: 0.52 });
  const reflMat = new THREE.MeshStandardMaterial({
    color: 0xf1f5f9, emissive: 0x94a3b8, emissiveIntensity: 0.35, roughness: 0.22, metalness: 0.52
  });
  const trimMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.72 });
  const eyeWhiteMat = new THREE.MeshStandardMaterial({ color: 0xf8fafc, roughness: 0.2 });
  const eyePupilMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.2 });

  // Pernas articuladas com bota de segurança (biqueira + solado)
  const hipHalf = isFem ? 0.105 : 0.112;
  const legRadius = isFem ? 0.068 : 0.076;
  const makeLeg = (x) => {
    const pivot = new THREE.Group();
    pivot.position.set(x, 0.86, 0);
    const thigh = new THREE.Mesh(new THREE.CapsuleGeometry(legRadius, 0.30, 8, 14), pantsMat);
    thigh.position.y = -0.21; thigh.castShadow = true; pivot.add(thigh);
    const shin = new THREE.Mesh(new THREE.CapsuleGeometry(legRadius * 0.86, 0.30, 8, 14), pantsMat);
    shin.position.y = -0.56; shin.castShadow = true; pivot.add(shin);

    // Bota NR-06
    const bootShaft = new THREE.Mesh(new THREE.CylinderGeometry(0.062, 0.066, 0.14, 14), bootMat);
    bootShaft.position.set(0, -0.76, 0.005); bootShaft.castShadow = true; pivot.add(bootShaft);
    const bootFoot = new THREE.Mesh(new THREE.CapsuleGeometry(0.056, 0.11, 6, 12), bootMat);
    bootFoot.rotation.x = Math.PI / 2;
    bootFoot.position.set(0, -0.81, 0.052); bootFoot.castShadow = true; pivot.add(bootFoot);
    const toeCap = new THREE.Mesh(new THREE.SphereGeometry(0.054, 12, 10), toeMat);
    toeCap.scale.set(1.0, 0.82, 1.0);
    toeCap.position.set(0, -0.815, 0.118); pivot.add(toeCap);
    return pivot;
  };

  const leftLeg = makeLeg(-hipHalf);
  const rightLeg = makeLeg(hipHalf);
  visual.add(leftLeg, rightLeg);

  // Quadril + cinto industrial
  const pelvis = new THREE.Mesh(
    new THREE.CapsuleGeometry(isFem ? 0.155 : 0.150, isFem ? 0.10 : 0.08, 8, 16),
    pantsMat
  );
  pelvis.rotation.z = Math.PI / 2;
  pelvis.scale.set(1.0, 1.0, 0.72);
  pelvis.position.y = 0.89; pelvis.castShadow = true;
  visual.add(pelvis);

  const belt = new THREE.Mesh(new THREE.CylinderGeometry(isFem ? 0.156 : 0.168, isFem ? 0.168 : 0.172, 0.04, 20), trimMat);
  belt.scale.set(1.16, 1.0, 0.74);
  belt.position.y = 0.96;
  visual.add(belt);

  // Tronco esculpido (cintura + peito anatômico com LatheGeometry suave)
  const torsoGroup = new THREE.Group();
  torsoGroup.position.y = 0.96;
  visual.add(torsoGroup);

  const torsoPts = isFem
    ? [
        new THREE.Vector2(0.148, 0.0),
        new THREE.Vector2(0.132, 0.12),
        new THREE.Vector2(0.164, 0.28),
        new THREE.Vector2(0.176, 0.42),
        new THREE.Vector2(0.112, 0.49),
        new THREE.Vector2(0.062, 0.51)
      ]
    : [
        new THREE.Vector2(0.165, 0.0),
        new THREE.Vector2(0.172, 0.15),
        new THREE.Vector2(0.194, 0.34),
        new THREE.Vector2(0.205, 0.45),
        new THREE.Vector2(0.124, 0.50),
        new THREE.Vector2(0.070, 0.52)
      ];
  const torsoMesh = new THREE.Mesh(new THREE.LatheGeometry(torsoPts, 24), shirtMat);
  torsoMesh.scale.set(1.06, 1.0, 0.68);
  torsoMesh.castShadow = true;
  torsoGroup.add(torsoMesh);

  // Gola da camisa
  const collar = new THREE.Mesh(new THREE.CylinderGeometry(0.072, 0.084, 0.045, 16), shirtMat);
  collar.position.y = 0.51;
  torsoGroup.add(collar);

  // Crachá corporativo SENAI
  const lanyard = new THREE.Mesh(new THREE.BoxGeometry(0.055, 0.078, 0.008), new THREE.MeshStandardMaterial({ color: 0xf8fafc, roughness: 0.3 }));
  lanyard.position.set(0.075, 0.30, isFem ? 0.118 : 0.136);
  const badgeTop = new THREE.Mesh(new THREE.BoxGeometry(0.055, 0.018, 0.01), new THREE.MeshStandardMaterial({ color: 0x0284c7 }));
  badgeTop.position.set(0.075, 0.33, isFem ? 0.120 : 0.138);
  torsoGroup.add(lanyard, badgeTop);

  // Colete refletivo NR-06 esculpido no mesmo perfil Lathe com folga limpa (+12 mm) => ZERO CLIPPING!
  const vestGroup = new THREE.Group();
  const vestPts = torsoPts.slice(0, 5).map((p) => new THREE.Vector2(p.x + 0.013, p.y));
  const vestShell = new THREE.Mesh(new THREE.LatheGeometry(vestPts, 24), vestMat);
  vestShell.scale.set(1.06, 0.96, 0.72);
  vestShell.position.y = 0.015;
  vestShell.castShadow = true;
  vestGroup.add(vestShell);

  // Faixas refletivas 360° perfeitamente aderentes ao colete
  for (const ry of [0.11, 0.25]) {
    const rBase = isFem ? (ry < 0.2 ? 0.148 : 0.178) : (ry < 0.2 ? 0.186 : 0.205);
    const band = new THREE.Mesh(new THREE.CylinderGeometry(rBase, rBase * 0.98, 0.036, 24), reflMat);
    band.scale.set(1.07, 1.0, 0.73);
    band.position.y = ry;
    vestGroup.add(band);
  }
  // Fecho zíper frontal
  const zip = new THREE.Mesh(new THREE.BoxGeometry(0.018, 0.41, 0.014), trimMat);
  zip.position.set(0, 0.22, isFem ? 0.126 : 0.148);
  vestGroup.add(zip);
  torsoGroup.add(vestGroup);

  // Braços articulados com ombros suaves e mãos
  const shoulderX = isFem ? 0.215 : 0.252;
  const armR = isFem ? 0.048 : 0.058;
  const makeArm = (sx) => {
    const pivot = new THREE.Group();
    pivot.position.set(sx, 0.44, 0);
    const shoulder = new THREE.Mesh(new THREE.SphereGeometry(armR * 1.15, 12, 10), shirtMat);
    pivot.add(shoulder);
    const upper = new THREE.Mesh(new THREE.CapsuleGeometry(armR, 0.22, 8, 12), shirtMat);
    upper.position.y = -0.15; upper.castShadow = true; pivot.add(upper);
    const fore = new THREE.Mesh(new THREE.CapsuleGeometry(armR * 0.86, 0.20, 8, 12), skinMat);
    fore.position.y = -0.37; fore.castShadow = true; pivot.add(fore);
    const hand = new THREE.Mesh(new THREE.SphereGeometry(armR * 0.88, 10, 10), skinMat);
    hand.position.y = -0.50; pivot.add(hand);
    return pivot;
  };
  const leftArm = makeArm(-shoulderX);
  const rightArm = makeArm(shoulderX);
  torsoGroup.add(leftArm, rightArm);

  // Acessório de mão da chefia (prancheta, tablet ou rádio)
  if (style.prop === 'clipboard') {
    const board = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.29, 0.016), new THREE.MeshStandardMaterial({ color: 0x78350f, roughness: 0.7 }));
    const paper = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.24, 0.008), new THREE.MeshStandardMaterial({ color: 0xf8fafc, roughness: 0.8 }));
    paper.position.z = 0.01;
    const clip = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.025, 0.02), new THREE.MeshStandardMaterial({ color: 0x94a3b8, metalness: 0.8 }));
    clip.position.set(0, 0.13, 0.012);
    const holder = new THREE.Group();
    holder.add(board, paper, clip);
    holder.position.set(0.05, -0.46, 0.14);
    holder.rotation.set(-0.95, 0.22, 0);
    rightArm.rotation.x = -0.55;
    rightArm.add(holder);
  } else if (style.prop === 'tablet') {
    const tab = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.18, 0.016), trimMat);
    const scr = new THREE.Mesh(new THREE.BoxGeometry(0.21, 0.15, 0.008), new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x0284c7, emissiveIntensity: 0.7 }));
    scr.position.z = 0.01;
    const holder = new THREE.Group();
    holder.add(tab, scr);
    holder.position.set(0.04, -0.46, 0.15);
    holder.rotation.set(-0.85, 0.25, 0);
    rightArm.rotation.x = -0.52;
    rightArm.add(holder);
  } else if (style.prop === 'radio') {
    const rad = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.12, 0.032), trimMat);
    rad.position.set(-0.13, 0.36, 0.13);
    const ant = new THREE.Mesh(new THREE.CylinderGeometry(0.004, 0.005, 0.12, 8), trimMat);
    ant.position.set(-0.145, 0.47, 0.13);
    torsoGroup.add(rad, ant);
  }

  // Pescoço e Cabeça expressiva
  const neck = new THREE.Mesh(new THREE.CylinderGeometry(0.052, 0.060, 0.11, 14), skinMat);
  neck.position.y = 0.56;
  torsoGroup.add(neck);

  const headGroup = new THREE.Group();
  headGroup.position.y = 0.69;
  torsoGroup.add(headGroup);

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.118, 22, 18), skinMat);
  head.scale.set(isFem ? 0.90 : 0.95, 1.07, 0.96);
  head.castShadow = true;
  headGroup.add(head);

  // Orelhas, olhos, sobrancelhas e nariz sutil
  for (const ex of [-0.106, 0.106]) {
    const ear = new THREE.Mesh(new THREE.SphereGeometry(0.022, 10, 8), skinMat);
    ear.scale.set(0.55, 1.2, 0.85);
    ear.position.set(ex, -0.005, 0);
    headGroup.add(ear);
  }
  for (const ox of [-0.038, 0.038]) {
    const eyeW = new THREE.Mesh(new THREE.SphereGeometry(0.015, 10, 8), eyeWhiteMat);
    eyeW.position.set(ox, 0.012, 0.102);
    const pupil = new THREE.Mesh(new THREE.SphereGeometry(0.0085, 8, 8), eyePupilMat);
    pupil.position.set(ox, 0.012, 0.112);
    const brow = new THREE.Mesh(new THREE.BoxGeometry(0.032, 0.007, 0.01), hairMat);
    brow.position.set(ox, 0.036, 0.106);
    headGroup.add(eyeW, pupil, brow);
  }
  const nose = new THREE.Mesh(new THREE.ConeGeometry(0.014, 0.032, 8), skinMat);
  nose.rotation.x = Math.PI * 0.42;
  nose.position.set(0, -0.008, 0.116);
  headGroup.add(nose);

  // Barba opcional (Roberto / Mateus)
  if (style.beard) {
    const beard = new THREE.Mesh(
      new THREE.SphereGeometry(0.112, 16, 12, 0, Math.PI * 2, Math.PI * 0.56, Math.PI * 0.42),
      hairMat
    );
    beard.scale.set(0.95, 1.04, 0.98);
    beard.position.set(0, -0.014, 0.006);
    headGroup.add(beard);
  }

  // Óculos de grau opcional (Helena / Carla)
  if (style.glasses) {
    const frameM = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.3, metalness: 0.5 });
    for (const gx of [-0.04, 0.04]) {
      const ring = new THREE.Mesh(new THREE.TorusGeometry(0.025, 0.004, 8, 16), frameM);
      ring.position.set(gx, 0.012, 0.114);
      headGroup.add(ring);
    }
    const bridge = new THREE.Mesh(new THREE.BoxGeometry(0.03, 0.005, 0.005), frameM);
    bridge.position.set(0, 0.015, 0.114);
    headGroup.add(bridge);
  }

  // Penteados diferenciados
  const hairCap = new THREE.Mesh(
    new THREE.SphereGeometry(0.123, 20, 14, 0, Math.PI * 2, 0, Math.PI * 0.58),
    hairMat
  );
  hairCap.scale.set(isFem ? 0.94 : 0.98, 1.05, 1.0);
  hairCap.position.set(0, 0.016, -0.012);
  headGroup.add(hairCap);

  if (style.hairStyle === 'ponytail') {
    const tie = new THREE.Mesh(new THREE.TorusGeometry(0.026, 0.008, 8, 12), new THREE.MeshStandardMaterial({ color: 0x38bdf8 }));
    tie.position.set(0, 0.02, -0.125);
    const tail = new THREE.Mesh(new THREE.CapsuleGeometry(0.032, 0.16, 8, 12), hairMat);
    tail.rotation.x = 0.35;
    tail.position.set(0, -0.06, -0.155);
    headGroup.add(tie, tail);
  } else if (style.hairStyle === 'bun') {
    const bun = new THREE.Mesh(new THREE.SphereGeometry(0.052, 14, 12), hairMat);
    bun.position.set(0, 0.01, -0.14);
    headGroup.add(bun);
  } else if (style.hairStyle === 'curly') {
    const offsets = [
      [-0.085, 0.02, -0.06], [0.085, 0.02, -0.06],
      [-0.095, -0.04, -0.04], [0.095, -0.04, -0.04],
      [0, -0.02, -0.115], [-0.055, -0.06, -0.10], [0.055, -0.06, -0.10]
    ];
    offsets.forEach(([cx, cy, cz]) => {
      const puff = new THREE.Mesh(new THREE.SphereGeometry(0.048, 10, 10), hairMat);
      puff.position.set(cx, cy, cz);
      headGroup.add(puff);
    });
  }

  // Capacete + Auricular + Óculos de segurança NR-06
  const headEpi = createHardHat(style.helmet || '#facc15', style.includeEarMuffs !== false, !!style.includeSafetyGlasses);
  headGroup.add(headEpi);

  // Controlador unificado epiGroup.visible
  const epiParts = [vestGroup, headEpi];
  let _epiVisible = style.epiDefaultVisible !== undefined ? Boolean(style.epiDefaultVisible) : false;
  epiParts.forEach((p) => { p.visible = _epiVisible; });
  const epiGroup = new THREE.Group();
  Object.defineProperty(epiGroup, 'visible', {
    get() { return _epiVisible; },
    set(v) {
      _epiVisible = Boolean(v);
      epiParts.forEach((p) => { p.visible = _epiVisible; });
    }
  });

  // Normaliza altura final exata
  const targetH = style.alturaM || (isFem ? 1.66 : 1.76);
  const scaleRatio = targetH / 1.75;
  visual.scale.setScalar(scaleRatio);

  return {
    root,
    visual,
    leftLeg,
    rightLeg,
    leftArm,
    rightArm,
    torsoGroup,
    headGroup,
    epiGroup,
    walkCycle: 0,
    usingGLB: false,
    mixer: null,
    setMoving() {},
    updateIdle(dt, elapsed, phase = 0) {
      torsoGroup.rotation.x = Math.sin(elapsed * 1.8 + phase) * 0.018;
      headGroup.rotation.y = Math.sin(elapsed * 0.9 + phase) * 0.08;
    }
  };
}

/**
 * Constrói o avatar controlável do aprendiz suportando troca dinâmica de preset (6 opções, incluindo Mixamo .glb).
 */
export function createPlayerAvatarController(scene, avatarCfg = {}, initialPresetId = 'ana_fem') {
  const root = new THREE.Group();
  root.name = avatarCfg.id || 'Avatar_Player';
  root.position.set(avatarCfg.spawn?.x ?? -12.0, 0, avatarCfg.spawn?.z ?? -17.6);
  scene.add(root);

  const visual = new THREE.Group();
  root.add(visual);

  let _epiVisible = false;
  let activeRig = null;
  let activeGlbHolder = null;
  let activePresetId = initialPresetId;

  const api = {
    root,
    visual,
    get leftLeg() { return activeRig?.leftLeg || null; },
    get rightLeg() { return activeRig?.rightLeg || null; },
    get leftArm() { return activeRig?.leftArm || null; },
    get rightArm() { return activeRig?.rightArm || null; },
    get presetId() { return activePresetId; },
    walkCycle: 0,
    usingGLB: false,
    mixer: null,
    actions: {},
    currentAction: null,
    epiGroup: {},
    setMoving(isMoving) {
      if (!this.usingGLB || !this.mixer) return;
      const target = isMoving ? (this.actions.walk || this.actions.idle) : (this.actions.idle || this.actions.walk);
      if (target && target !== this.currentAction) {
        if (this.currentAction) this.currentAction.fadeOut(0.18);
        target.reset().fadeIn(0.18).play();
        this.currentAction = target;
      }
    },
    applyPreset(presetId) {
      const preset = AVATAR_PRESETS.find((p) => p.id === presetId) || AVATAR_PRESETS[0];
      activePresetId = preset.id;

      // Limpa rig anterior
      while (visual.children.length) visual.remove(visual.children[0]);
      this.mixer = null;
      this.actions = {};
      this.currentAction = null;
      this.usingGLB = false;
      activeRig = null;
      activeGlbHolder = null;

      if (preset.useGLB && avatarCfg.glbUrl) {
        // Fallback imediato enquanto o GLB carrega
        const fallback = buildStylizedHumanoid({ ...AVATAR_PRESETS[3], includeSafetyGlasses: true, epiDefaultVisible: _epiVisible });
        visual.add(fallback.visual);
        activeRig = fallback;

        loadCachedGLB(avatarCfg.glbUrl).then((gltf) => {
          if (activePresetId !== preset.id) return;
          const model = cloneSkinned(gltf.scene);
          let headBone = null;
          let spine1Bone = null;
          let spine2Bone = null;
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
              if (!spine1Bone && /spine1/.test(bn)) spine1Bone = n;
              if (!spine2Bone && /spine2/.test(bn)) spine2Bone = n;
              if (!spineBone && /spine(?!\d)/.test(bn)) spineBone = n;
            }
          });

          const box = new THREE.Box3().setFromObject(model);
          const size = box.getSize(new THREE.Vector3());
          if (size.y > 0.01) {
            const scale = (preset.alturaM || 1.75) / size.y;
            model.scale.setScalar(scale);
            model.position.y = -box.min.y * scale;
          }

          while (visual.children.length) visual.remove(visual.children[0]);
          const holder = new THREE.Group();
          holder.add(model);
          visual.add(holder);

          // Acopla o novo Kit EPI recalibrado (0% clipping) em T-Pose
          root.updateMatrixWorld(true);
          const kit = buildMixamoEpiKit(preset.vest || '#bef264', preset.helmet || '#facc15', true);
          holder.add(kit.torso, kit.head);
          root.updateMatrixWorld(true);
          const torsoBone = spine1Bone || spine2Bone || spineBone;
          if (torsoBone) torsoBone.attach(kit.torso);
          if (headBone) headBone.attach(kit.head);
          kit.torso.visible = _epiVisible;
          kit.head.visible = _epiVisible;
          activeGlbHolder = { kit };
          activeRig = null;
          this.usingGLB = true;

          const validClips = (gltf.animations || []).filter((c) => c.tracks?.length && c.duration > 0);
          if (validClips.length) {
            const mixer = new THREE.AnimationMixer(model);
            this.mixer = mixer;
            validClips.forEach((clip) => {
              const name = clip.name.toLowerCase();
              if (name.includes('walk') || name.includes('run')) this.actions.walk = mixer.clipAction(clip);
              if (name.includes('idle') || name.includes('stand')) this.actions.idle = mixer.clipAction(clip);
            });
            if (!this.actions.walk) this.actions.walk = mixer.clipAction(validClips[validClips.length - 1]);
            if (!this.actions.idle) {
              const idleClip = validClips[0].clone();
              idleClip.name = 'Idle_Pose';
              const idleAct = mixer.clipAction(idleClip);
              idleAct.timeScale = 0;
              this.actions.idle = idleAct;
            }
            this.currentAction = this.actions.idle;
            this.currentAction.play();
          }
        }).catch((err) => {
          console.warn('[PraxisVirtual] Falha ao carregar Mixamo GLB; mantendo avatar estilizado:', err);
        });
      } else {
        const rig = buildStylizedHumanoid({
          ...preset,
          includeEarMuffs: true,
          includeSafetyGlasses: true,
          epiDefaultVisible: _epiVisible
        });
        visual.add(rig.visual);
        activeRig = rig;
      }
    }
  };

  Object.defineProperty(api.epiGroup, 'visible', {
    get() { return _epiVisible; },
    set(v) {
      _epiVisible = Boolean(v);
      if (activeRig) activeRig.epiGroup.visible = _epiVisible;
      if (activeGlbHolder?.kit) {
        activeGlbHolder.kit.torso.visible = _epiVisible;
        activeGlbHolder.kit.head.visible = _epiVisible;
      }
    }
  });

  api.applyPreset(initialPresetId);
  return api;
}

/**
 * Instancia 3 operadores animados trabalhando nas bancadas das Linhas A, B e C
 * para dar vida real ao chão de fábrica (reagem ao estado real do simEngine.js!).
 */
export function buildLineOperators(scene) {
  const specs = [
    {
      lineId: 'Linha_A',
      x: -13.15, z: 2.8, rotY: Math.PI / 2,
      style: { gender: 'female', skin: '#c6865c', hairColor: '#1f1612', hairStyle: 'ponytail', shirt: '#0f766e', pants: '#1e293b', vest: '#bef264', helmet: '#facc15', epiDefaultVisible: true, alturaM: 1.65 }
    },
    {
      lineId: 'Linha_B',
      x: -1.65, z: 3.4, rotY: Math.PI / 2,
      style: { gender: 'male', skin: '#e0b392', hairColor: '#27201c', hairStyle: 'short', shirt: '#1d4ed8', pants: '#1e293b', vest: '#bef264', helmet: '#facc15', beard: true, epiDefaultVisible: true, alturaM: 1.75 }
    },
    {
      lineId: 'Linha_C',
      x: 9.85, z: 4.1, rotY: Math.PI / 2,
      style: { gender: 'female', skin: '#8d5534', hairColor: '#14110f', hairStyle: 'curly', shirt: '#334155', pants: '#111827', vest: '#bef264', helmet: '#facc15', epiDefaultVisible: true, alturaM: 1.67 }
    }
  ];

  return specs.map((sp, idx) => {
    const op = buildStylizedHumanoid(sp.style);
    op.root.name = `Operador_${sp.lineId}`;
    op.root.position.set(sp.x, 0, sp.z);
    op.root.rotation.y = sp.rotY;
    scene.add(op.root);

    const phase = idx * 1.9;
    return {
      lineId: sp.lineId,
      root: op.root,
      update(dt, elapsed, lineStatus = 'normal') {
        if (lineStatus === 'normal') {
          // Movimento natural de montagem/inspeção sobre a esteira
          const work = Math.sin(elapsed * 3.1 + phase);
          op.leftArm.rotation.x = -0.68 + work * 0.24;
          op.rightArm.rotation.x = -0.72 - work * 0.28;
          op.torsoGroup.rotation.x = 0.08 + Math.sin(elapsed * 1.5 + phase) * 0.03;
          op.headGroup.rotation.x = 0.16;
          op.headGroup.rotation.y = Math.sin(elapsed * 1.4 + phase) * 0.22;
        } else if (lineStatus === 'alerta') {
          // Postura de ajuste / setup rápido
          const adj = Math.sin(elapsed * 4.5 + phase);
          op.leftArm.rotation.x = -0.85 + adj * 0.16;
          op.rightArm.rotation.x = -0.85 - adj * 0.16;
          op.headGroup.rotation.y = Math.sin(elapsed * 2.2 + phase) * 0.35;
        } else {
          // Linha parada / bloqueada / LOTO: braços abaixados olhando o Andon
          op.leftArm.rotation.x = THREE.MathUtils.lerp(op.leftArm.rotation.x, -0.1, Math.min(1, dt * 4));
          op.rightArm.rotation.x = THREE.MathUtils.lerp(op.rightArm.rotation.x, -0.1, Math.min(1, dt * 4));
          op.torsoGroup.rotation.x = THREE.MathUtils.lerp(op.torsoGroup.rotation.x, 0.0, Math.min(1, dt * 4));
          op.headGroup.rotation.x = -0.15;
          op.headGroup.rotation.y = Math.sin(elapsed * 1.2 + phase) * 0.35;
        }
      }
    };
  });
}
