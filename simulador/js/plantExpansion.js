import * as THREE from 'three';

function makeSignTexture(title, subtitle, accent = '#38bdf8', bg = '#0f172a') {
  const c = document.createElement('canvas');
  c.width = 512;
  c.height = 160;
  const ctx = c.getContext('2d');
  ctx.fillStyle = bg;
  ctx.fillRect(0, 0, 512, 160);
  ctx.strokeStyle = accent;
  ctx.lineWidth = 8;
  ctx.strokeRect(6, 6, 500, 148);
  ctx.fillStyle = accent;
  ctx.fillRect(14, 14, 484, 52);
  ctx.fillStyle = '#0f172a';
  ctx.font = 'bold 25px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText(title, 256, 48);
  ctx.fillStyle = '#f8fafc';
  ctx.font = 'bold 21px Segoe UI, sans-serif';
  ctx.fillText(subtitle, 256, 114);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeQuarantineFloorTexture() {
  const c = document.createElement('canvas');
  c.width = 512;
  c.height = 512;
  const ctx = c.getContext('2d');
  ctx.fillStyle = 'rgba(185, 28, 28, 0.32)';
  ctx.fillRect(0, 0, 512, 512);
  ctx.strokeStyle = '#ef4444';
  ctx.lineWidth = 18;
  ctx.strokeRect(12, 12, 488, 488);
  ctx.fillStyle = 'rgba(254, 226, 226, 0.85)';
  ctx.font = 'bold 34px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText('QUARENTENA (PNC)', 256, 468);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeKanbanBoardTexture() {
  const c = document.createElement('canvas');
  c.width = 512;
  c.height = 320;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#0f172a';
  ctx.fillRect(0, 0, 512, 320);
  ctx.strokeStyle = '#22c55e';
  ctx.lineWidth = 8;
  ctx.strokeRect(6, 6, 500, 308);

  ctx.fillStyle = '#f8fafc';
  ctx.font = 'bold 24px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText('QUADRO KANBAN / e-KANBAN QR CODE', 256, 44);

  const cols = [
    { x: 24,  col: '#22c55e', lbl: 'NORMAL' },
    { x: 146, col: '#eab308', lbl: 'PEDIR' },
    { x: 268, col: '#ef4444', lbl: 'URGENTE' }
  ];
  cols.forEach(({ x, col, lbl }) => {
    ctx.fillStyle = col;
    ctx.fillRect(x, 66, 108, 34);
    ctx.fillStyle = '#0f172a';
    ctx.font = 'bold 16px Segoe UI, sans-serif';
    ctx.fillText(lbl, x + 54, 89);
    ctx.fillStyle = '#1e293b';
    ctx.fillRect(x, 104, 108, 186);
    for (let r = 0; r < 3; r++) {
      ctx.fillStyle = '#e2e8f0';
      ctx.fillRect(x + 12, 118 + r * 54, 84, 38);
      ctx.fillStyle = col;
      ctx.fillRect(x + 12, 118 + r * 54, 14, 38);
    }
  });

  // Mini bloco visual de QR Code
  ctx.fillStyle = '#ffffff';
  ctx.fillRect(392, 82, 96, 96);
  ctx.fillStyle = '#0f172a';
  for (let i = 0; i < 6; i++) {
    for (let j = 0; j < 6; j++) {
      if ((i + j) % 2 === 0 || (i < 2 && j < 2) || (i > 3 && j < 2)) {
        ctx.fillRect(400 + i * 13, 90 + j * 13, 10, 10);
      }
    }
  }
  ctx.fillStyle = '#38bdf8';
  ctx.font = 'bold 15px Segoe UI, sans-serif';
  ctx.fillText('SCAN QR', 440, 204);
  ctx.fillStyle = '#cbd5e1';
  ctx.font = '14px Segoe UI, sans-serif';
  ctx.fillText('MILK RUN', 440, 232);
  ctx.fillText('A · B · C', 440, 254);

  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeAndon40Texture() {
  const c = document.createElement('canvas');
  c.width = 1024;
  c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#020617';
  ctx.fillRect(0, 0, 1024, 256);
  ctx.strokeStyle = '#38bdf8';
  ctx.lineWidth = 8;
  ctx.strokeRect(8, 8, 1008, 240);

  ctx.fillStyle = '#38bdf8';
  ctx.font = 'bold 30px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText('PAINEL ANDON 4.0 — PLANTA INDUSTRIAL PRAXISVIRTUAL', 512, 56);

  const cards = [
    { x: 44,  title: 'LINHA A', value: 'OPERANDO', col: '#22c55e' },
    { x: 288, title: 'LINHA B', value: 'SMED / QUAL.', col: '#f59e0b' },
    { x: 532, title: 'LINHA C', value: 'OPERANDO', col: '#22c55e' },
    { x: 776, title: 'META B1–B5', value: 'PARADAS -30%', col: '#38bdf8' }
  ];
  cards.forEach(({ x, title, value, col }) => {
    ctx.fillStyle = '#0f172a';
    ctx.fillRect(x, 82, 208, 138);
    ctx.strokeStyle = col;
    ctx.lineWidth = 4;
    ctx.strokeRect(x, 82, 208, 138);
    ctx.fillStyle = '#94a3b8';
    ctx.font = 'bold 20px Segoe UI, sans-serif';
    ctx.fillText(title, x + 104, 122);
    ctx.fillStyle = col;
    ctx.font = 'bold 26px Segoe UI, sans-serif';
    ctx.fillText(value, x + 104, 182);
  });

  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeSimplePallet(woodMat) {
  const g = new THREE.Group();
  const base = new THREE.Mesh(new THREE.BoxGeometry(1.2, 0.14, 1.0), woodMat);
  base.position.y = 0.07;
  base.castShadow = true;
  base.receiveShadow = true;
  g.add(base);
  return g;
}

export function buildPlantExpansion(scene, addCollider, animRegistry) {
  const steelDark = new THREE.MeshStandardMaterial({ color: 0x1e293b, roughness: 0.4, metalness: 0.78 });
  const steelGray = new THREE.MeshStandardMaterial({ color: 0x94a3b8, roughness: 0.35, metalness: 0.72 });
  const rackBlue = new THREE.MeshStandardMaterial({ color: 0x1d4ed8, roughness: 0.42, metalness: 0.55 });
  const rackOrange = new THREE.MeshStandardMaterial({ color: 0xea580c, roughness: 0.38, metalness: 0.42 });
  const woodMat = new THREE.MeshStandardMaterial({ color: 0x9a6b39, roughness: 0.86 });
  const cartonMat = new THREE.MeshStandardMaterial({ color: 0xb08456, roughness: 0.85 });
  const benchTopMat = new THREE.MeshStandardMaterial({ color: 0xe2e8f0, roughness: 0.32, metalness: 0.25 });
  const redMat = new THREE.MeshStandardMaterial({ color: 0xdc2626, roughness: 0.35 });
  const greenMat = new THREE.MeshStandardMaterial({ color: 0x16a34a, roughness: 0.35 });
  const yellowMat = new THREE.MeshStandardMaterial({ color: 0xeab308, roughness: 0.35 });

  // =========================================================================
  // 1. SALA B2 — RECEBIMENTO (OP), INSPEÇÃO VISUAL / POKA-YOKE E QUARENTENA
  //    Área interna: X [-7.8 a +5.8], Z [-12.3 a -5.5]
  // =========================================================================

  // 1A. Estação de Conferência Documental (OP x Etiqueta/Lote)
  const opGroup = new THREE.Group();
  opGroup.name = 'Setor_B2_Recebimento_OP';
  opGroup.position.set(-5.6, 0, -10.8);

  const opPallet = makeSimplePallet(woodMat);
  opPallet.position.set(-0.65, 0, 0);
  opGroup.add(opPallet);
  [[-0.9, 0.38, -0.2], [-0.4, 0.38, 0.18], [-0.65, 0.82, -0.02]].forEach(([bx, by, bz]) => {
    const box = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.44, 0.46), cartonMat);
    box.position.set(bx, by, bz);
    box.castShadow = true;
    opGroup.add(box);
    const label = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.14, 0.02), benchTopMat);
    label.position.set(bx, by + 0.04, bz + 0.24);
    opGroup.add(label);
  });

  const opDesk = new THREE.Mesh(new THREE.BoxGeometry(1.15, 0.08, 0.78), benchTopMat);
  opDesk.position.set(0.65, 0.92, 0);
  opDesk.castShadow = true;
  opGroup.add(opDesk);
  for (const [lx, lz] of [[0.14, -0.32], [1.16, -0.32], [0.14, 0.32], [1.16, 0.32]]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.9, 0.06), steelDark);
    leg.position.set(lx, 0.45, lz);
    opGroup.add(leg);
  }
  const opScreen = new THREE.Mesh(
    new THREE.BoxGeometry(0.54, 0.34, 0.05),
    new THREE.MeshStandardMaterial({ color: 0x0ea5e9, emissive: 0x0284c7, emissiveIntensity: 0.75 })
  );
  opScreen.position.set(0.65, 1.24, -0.18);
  opGroup.add(opScreen);

  const opSign = new THREE.Mesh(
    new THREE.BoxGeometry(2.3, 0.65, 0.06),
    new THREE.MeshStandardMaterial({ map: makeSignTexture('RECEBIMENTO · OP x LOTE', 'CONFERÊNCIA DOCUMENTAL B2', '#38bdf8') })
  );
  opSign.position.set(0, 2.35, -1.45);
  opGroup.add(opSign);

  scene.add(opGroup);
  addCollider('B2_Recebimento_OP', -5.6, -10.8, 2.75, 1.35);

  // 1B. Bancada de Inspeção Visual por Atributos & Dispositivo Poka-Yoke
  const pkGroup = new THREE.Group();
  pkGroup.name = 'Setor_B2_PokaYoke';
  pkGroup.position.set(-1.0, 0, -11.1);

  const pkTop = new THREE.Mesh(new THREE.BoxGeometry(2.55, 0.08, 0.9), benchTopMat);
  pkTop.position.y = 0.92;
  pkTop.castShadow = true;
  pkGroup.add(pkTop);
  for (const [lx, lz] of [[-1.18, -0.38], [1.18, -0.38], [-1.18, 0.38], [1.18, 0.38]]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.9, 0.06), steelGray);
    leg.position.set(lx, 0.45, lz);
    pkGroup.add(leg);
  }
  // Pórtico superior com barra de luz de inspeção
  for (const ux of [-1.18, 1.18]) {
    const up = new THREE.Mesh(new THREE.BoxGeometry(0.06, 1.15, 0.06), steelGray);
    up.position.set(ux, 1.5, -0.38);
    pkGroup.add(up);
  }
  const lightBar = new THREE.Mesh(
    new THREE.BoxGeometry(2.36, 0.08, 0.14),
    new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xf8fafc, emissiveIntensity: 1.8 })
  );
  lightBar.position.set(0, 2.02, -0.1);
  pkGroup.add(lightBar);

  // Amostra-Padrão (Golden Sample), Gabarito Poka-Yoke e Caixas OK/NOK
  const goldenPad = new THREE.Mesh(new THREE.BoxGeometry(0.42, 0.03, 0.36), greenMat);
  goldenPad.position.set(-0.78, 0.975, 0.08);
  const goldenPart = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.09, 0.14, 16), yellowMat);
  goldenPart.position.set(-0.78, 1.06, 0.08);
  const jigBase = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.09, 0.42), rackBlue);
  jigBase.position.set(0, 1.0, 0.05);
  const jigPin1 = new THREE.Mesh(new THREE.CylinderGeometry(0.028, 0.028, 0.14, 12), yellowMat);
  jigPin1.position.set(-0.15, 1.10, 0.05);
  const jigPin2 = jigPin1.clone();
  jigPin2.position.set(0.18, 1.10, -0.04);
  const kltOk = new THREE.Mesh(new THREE.BoxGeometry(0.38, 0.22, 0.34), greenMat);
  kltOk.position.set(0.68, 1.07, 0.12);
  const kltNok = new THREE.Mesh(new THREE.BoxGeometry(0.38, 0.22, 0.34), redMat);
  kltNok.position.set(1.08, 1.07, 0.12);
  pkGroup.add(goldenPad, goldenPart, jigBase, jigPin1, jigPin2, kltOk, kltNok);

  const pkSign = new THREE.Mesh(
    new THREE.BoxGeometry(2.5, 0.65, 0.06),
    new THREE.MeshStandardMaterial({ map: makeSignTexture('INSPEÇÃO VISUAL · POKA-YOKE', 'AMOSTRA-PADRÃO & GESTÃO VISUAL', '#818cf8') })
  );
  pkSign.position.set(0, 2.55, -1.15);
  pkGroup.add(pkSign);

  scene.add(pkGroup);
  addCollider('B2_Bancada_PokaYoke', -1.0, -11.1, 2.65, 1.05);

  // 1C. Baia de Quarentena (Produto Não Conforme — Etiqueta Vermelha)
  const quarFloor = new THREE.Mesh(
    new THREE.PlaneGeometry(3.0, 2.7),
    new THREE.MeshBasicMaterial({ map: makeQuarantineFloorTexture(), transparent: true, depthWrite: false })
  );
  quarFloor.rotation.x = -Math.PI / 2;
  quarFloor.position.set(3.8, 0.018, -10.5);
  scene.add(quarFloor);

  const quarGroup = new THREE.Group();
  quarGroup.name = 'Setor_B2_Quarentena';
  quarGroup.position.set(3.8, 0, -10.7);

  const qPallet = makeSimplePallet(woodMat);
  quarGroup.add(qPallet);
  [[-0.26, 0.36, -0.14], [0.26, 0.36, 0.14]].forEach(([bx, by, bz]) => {
    const qBox = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.44, 0.46), cartonMat);
    qBox.position.set(bx, by, bz);
    qBox.castShadow = true;
    const redTag = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.16, 0.02), redMat);
    redTag.position.set(bx, by + 0.03, bz + 0.24);
    quarGroup.add(qBox, redTag);
  });

  // Balizadores de isolamento na entrada da Quarentena
  for (const sx of [-1.15, 1.15]) {
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 0.92, 10), redMat);
    post.position.set(sx, 0.46, 0.85);
    quarGroup.add(post);
  }
  const quarSign = new THREE.Mesh(
    new THREE.BoxGeometry(2.3, 0.65, 0.06),
    new THREE.MeshStandardMaterial({ map: makeSignTexture('ÁREA DE QUARENTENA', 'PNC · ETIQUETA VERMELHA', '#ef4444') })
  );
  quarSign.position.set(0, 2.35, -1.55);
  quarGroup.add(quarSign);

  scene.add(quarGroup);
  addCollider('B2_Baia_Quarentena', 3.8, -10.7, 2.35, 1.7);

  // =========================================================================
  // 2. SALA B4 — ALMOXARIFADO, SUPERMERCADO FIFO, KANBAN E MILK RUN
  //    Área interna: X [+6.2 a +19.8], Z [-12.3 a -5.5]
  // =========================================================================

  const kltPalette = [rackBlue, greenMat, yellowMat, new THREE.MeshStandardMaterial({ color: 0x0284c7, roughness: 0.38 })];
  const racks = [
    { id: 'B4_Rack_A01', x: 9.0,  code: 'FIFO RUA A-01' },
    { id: 'B4_Rack_A02', x: 13.0, code: 'FIFO RUA A-02' },
    { id: 'B4_Rack_A03', x: 17.0, code: 'FIFO RUA A-03' }
  ];

  racks.forEach((rk, rIdx) => {
    const g = new THREE.Group();
    g.name = rk.id;
    g.position.set(rk.x, 0, -11.3);

    // Montantes verticais azuis
    for (const [ux, uz] of [[-1.32, -0.48], [1.32, -0.48], [-1.32, 0.48], [1.32, 0.48]]) {
      const col = new THREE.Mesh(new THREE.BoxGeometry(0.09, 3.1, 0.09), rackBlue);
      col.position.set(ux, 1.55, uz);
      col.castShadow = true;
      g.add(col);
    }

    // 3 Níveis de longarinas laranjas + caixas KLT FIFO
    [0.52, 1.42, 2.32].forEach((ly, lvl) => {
      for (const bz of [-0.46, 0.46]) {
        const beam = new THREE.Mesh(new THREE.BoxGeometry(2.68, 0.1, 0.06), rackOrange);
        beam.position.set(0, ly, bz);
        g.add(beam);
      }
      const shelf = new THREE.Mesh(new THREE.BoxGeometry(2.58, 0.04, 0.92), steelGray);
      shelf.position.set(0, ly + 0.04, 0);
      g.add(shelf);

      for (let i = 0; i < 4; i++) {
        const tote = new THREE.Mesh(
          new THREE.BoxGeometry(0.48, 0.28, 0.62),
          kltPalette[(rIdx + lvl + i) % kltPalette.length]
        );
        tote.position.set(-0.96 + i * 0.64, ly + 0.21, 0.04);
        tote.castShadow = true;
        g.add(tote);
      }
    });

    const plate = new THREE.Mesh(
      new THREE.BoxGeometry(1.9, 0.48, 0.06),
      new THREE.MeshStandardMaterial({ map: makeSignTexture(rk.code, 'SUPERMERCADO FIFO (PEPS)', '#4ade80') })
    );
    plate.position.set(0, 3.25, 0.48);
    g.add(plate);

    scene.add(g);
    addCollider(rk.id, rk.x, -11.3, 2.75, 1.1);
  });

  // 2B. Quadro Kanban / e-Kanban QR Code (próximo à divisória oeste da Sala B4)
  const kanbanGroup = new THREE.Group();
  kanbanGroup.name = 'Setor_B4_Quadro_Kanban';
  kanbanGroup.position.set(6.55, 0, -8.8);

  const kbBoard = new THREE.Mesh(
    new THREE.BoxGeometry(0.1, 1.35, 2.05),
    new THREE.MeshStandardMaterial({ map: makeKanbanBoardTexture(), roughness: 0.35 })
  );
  kbBoard.position.y = 1.52;
  kbBoard.castShadow = true;
  kanbanGroup.add(kbBoard);
  for (const dz of [-0.9, 0.9]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(0.08, 2.2, 0.08), steelDark);
    leg.position.set(0, 1.1, dz);
    kanbanGroup.add(leg);
  }
  scene.add(kanbanGroup);
  addCollider('B4_Quadro_Kanban', 6.55, -8.8, 0.45, 2.1);

  // 2C. Carrinho Milk Run (Abastecimento Cíclico)
  const mrGroup = new THREE.Group();
  mrGroup.name = 'Setor_B4_MilkRun';
  mrGroup.position.set(17.4, 0, -7.6);

  const mrBase = new THREE.Mesh(new THREE.BoxGeometry(1.42, 0.08, 0.78), yellowMat);
  mrBase.position.y = 0.26;
  mrBase.castShadow = true;
  const mrTop = new THREE.Mesh(new THREE.BoxGeometry(1.42, 0.06, 0.78), steelDark);
  mrTop.position.y = 0.86;
  mrGroup.add(mrBase, mrTop);

  for (const [wx, wz] of [[-0.58, -0.32], [0.58, -0.32], [-0.58, 0.32], [0.58, 0.32]]) {
    const wheel = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.1, 0.06, 12), steelDark);
    wheel.rotation.x = Math.PI / 2;
    wheel.position.set(wx, 0.1, wz);
    const post = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.65, 0.05), steelDark);
    post.position.set(wx, 0.56, wz);
    mrGroup.add(wheel, post);
  }
  const mrHandle = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.88, 0.72), steelGray);
  mrHandle.position.set(-0.7, 0.72, 0);
  mrGroup.add(mrHandle);

  [[-0.32, 0.44], [0.32, 0.44], [-0.32, 1.04], [0.32, 1.04]].forEach(([tx, ty]) => {
    const tote = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.28, 0.54), rackBlue);
    tote.position.set(tx, ty, 0);
    tote.castShadow = true;
    mrGroup.add(tote);
  });

  scene.add(mrGroup);
  addCollider('B4_Carrinho_MilkRun', 17.4, -7.6, 1.55, 0.9);

  // =========================================================================
  // 3. PAREDE LESTE — ECOPONTO CONAMA 275 + NR-25 (LOGÍSTICA REVERSA)
  // =========================================================================
  const ecoGroup = new THREE.Group();
  ecoGroup.name = 'Setor_B4_Ecoponto_CONAMA';
  ecoGroup.position.set(19.25, 0, 3.5);

  const ecoMat = new THREE.Mesh(
    new THREE.PlaneGeometry(1.8, 5.2),
    new THREE.MeshBasicMaterial({ color: 0x064e3b, transparent: true, opacity: 0.45, depthWrite: false })
  );
  ecoMat.rotation.x = -Math.PI / 2;
  ecoMat.position.set(-0.35, 0.018, 0);
  ecoGroup.add(ecoMat);

  const conamaBins = [
    { dz: -1.8, hex: 0x2563eb }, // Azul: Papel
    { dz: -0.9, hex: 0xdc2626 }, // Vermelho: Plástico
    { dz:  0.0, hex: 0xeab308 }, // Amarelo: Metal
    { dz:  0.9, hex: 0x16a34a }, // Verde: Vidro
    { dz:  1.8, hex: 0xf97316 }  // Laranja: Perigoso (NR-25)
  ];
  conamaBins.forEach(({ dz, hex }) => {
    const binMat = new THREE.MeshStandardMaterial({ color: hex, roughness: 0.36 });
    const body = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.88, 0.56), binMat);
    body.position.set(0, 0.44, dz);
    body.castShadow = true;
    const lid = new THREE.Mesh(new THREE.BoxGeometry(0.6, 0.1, 0.6), steelDark);
    lid.position.set(0, 0.93, dz);
    ecoGroup.add(body, lid);
  });

  const ecoSign = new THREE.Mesh(
    new THREE.BoxGeometry(0.08, 0.72, 4.4),
    new THREE.MeshStandardMaterial({ map: makeSignTexture('ECOPONTO CONAMA 275 · NR-25', 'PAPEL · PLÁSTICO · METAL · VIDRO · PERIGOSO', '#22c55e') })
  );
  ecoSign.position.set(0.52, 2.05, 0);
  ecoGroup.add(ecoSign);

  scene.add(ecoGroup);
  addCollider('B4_Ecoponto_CONAMA', 19.25, 3.5, 0.85, 4.5);

  // =========================================================================
  // 4. PAINEL ANDON 4.0 DIGITAL SUSPENSO (CENTRAL — BLOCO 5)
  // =========================================================================
  const andonGroup = new THREE.Group();
  andonGroup.name = 'Painel_Andon_40';
  andonGroup.position.set(0, 4.45, -5.35);
  andonGroup.userData.hideIn2D = true;

  const andonFrame = new THREE.Mesh(new THREE.BoxGeometry(5.0, 1.25, 0.16), steelDark);
  const andonFace = new THREE.Mesh(
    new THREE.PlaneGeometry(4.84, 1.12),
    new THREE.MeshStandardMaterial({
      map: makeAndon40Texture(),
      emissive: 0x0c4a6e,
      emissiveIntensity: 0.35,
      roughness: 0.2
    })
  );
  andonFace.position.z = 0.09;
  andonGroup.add(andonFrame, andonFace);

  // Tirantes de fixação no teto
  for (const tx of [-1.9, 1.9]) {
    const rod = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.03, 2.2, 8), steelGray);
    rod.position.set(tx, 1.7, 0);
    andonGroup.add(rod);
  }
  scene.add(andonGroup);
  if (animRegistry) animRegistry.andonBoard = andonGroup;
  // =========================================================================
  // 5. PAREDE NORTE DO VESTIÁRIO — PORTA DO ESCRITÓRIO DA FÁBRICA & PONTO
  //    Centro da parede livre entre o pilar (X=-16) e divisória B2 (X=-8)
  // =========================================================================
  const officeGroup = new THREE.Group();
  officeGroup.name = 'Entrada_Escritorio_Fabrica';
  officeGroup.position.set(-12.0, 0, -12.32);

  const glassWarmMat = new THREE.MeshStandardMaterial({
    color: 0xfef3c7,
    emissive: 0xfde68a,
    emissiveIntensity: 0.35,
    roughness: 0.15,
    metalness: 0.2
  });
  const doorLeafMat = new THREE.MeshStandardMaterial({ color: 0x334155, roughness: 0.38, metalness: 0.65 });

  // Moldura estrutural (porta + visor lateral do escritório)
  const topFrame = new THREE.Mesh(new THREE.BoxGeometry(2.45, 0.14, 0.18), steelDark);
  topFrame.position.set(0, 2.52, 0);
  officeGroup.add(topFrame);
  [-1.18, 0.12, 1.18].forEach((fx) => {
    const jamb = new THREE.Mesh(new THREE.BoxGeometry(0.1, 2.52, 0.18), steelDark);
    jamb.position.set(fx, 1.26, 0);
    officeGroup.add(jamb);
  });

  // Folha da porta industrial com visor superior iluminado e barra antipânico
  const doorBase = new THREE.Mesh(new THREE.BoxGeometry(1.2, 1.18, 0.09), doorLeafMat);
  doorBase.position.set(-0.53, 0.59, 0.02);
  const doorGlass = new THREE.Mesh(new THREE.BoxGeometry(1.06, 1.16, 0.06), glassWarmMat);
  doorGlass.position.set(-0.53, 1.82, 0.02);
  const pushBar = new THREE.Mesh(new THREE.BoxGeometry(0.86, 0.06, 0.08), steelGray);
  pushBar.position.set(-0.53, 1.04, 0.09);
  officeGroup.add(doorBase, doorGlass, pushBar);

  // Janela panorâmica do escritório ao lado da porta
  const sill = new THREE.Mesh(new THREE.BoxGeometry(1.02, 0.96, 0.12), steelDark);
  sill.position.set(0.65, 0.48, 0.01);
  const sideGlass = new THREE.Mesh(new THREE.BoxGeometry(0.96, 1.44, 0.06), glassWarmMat);
  sideGlass.position.set(0.65, 1.70, 0.01);
  officeGroup.add(sill, sideGlass);

  // Relógio de Ponto Eletrônico (crachá / encerramento de turno)
  const clockBody = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.46, 0.12), steelDark);
  clockBody.position.set(1.52, 1.42, 0.06);
  const clockScreen = new THREE.Mesh(
    new THREE.BoxGeometry(0.22, 0.16, 0.02),
    new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x0284c7, emissiveIntensity: 1.0 })
  );
  clockScreen.position.set(1.52, 1.50, 0.13);
  const clockLed = new THREE.Mesh(
    new THREE.BoxGeometry(0.18, 0.05, 0.02),
    new THREE.MeshStandardMaterial({ color: 0x22c55e, emissive: 0x22c55e, emissiveIntensity: 1.8 })
  );
  clockLed.position.set(1.52, 1.32, 0.13);
  officeGroup.add(clockBody, clockScreen, clockLed);

  // Placa luminosa acima da porta
  const officeSign = new THREE.Mesh(
    new THREE.BoxGeometry(2.8, 0.68, 0.08),
    new THREE.MeshStandardMaterial({
      map: makeSignTexture('ESCRITÓRIO DA FÁBRICA · PONTO', 'INÍCIO E ENCERRAMENTO DE TURNO [ E ]', '#38bdf8')
    })
  );
  officeSign.position.set(0, 3.05, 0.05);
  officeGroup.add(officeSign);

  // Tapete de entrada/saída
  const matMesh = new THREE.Mesh(
    new THREE.PlaneGeometry(1.75, 0.9),
    new THREE.MeshBasicMaterial({ color: 0x0f172a, transparent: true, opacity: 0.72, depthWrite: false })
  );
  matMesh.rotation.x = -Math.PI / 2;
  matMesh.position.set(-0.45, 0.016, 0.62);
  officeGroup.add(matMesh);

  scene.add(officeGroup);
}