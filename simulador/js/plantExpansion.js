import * as THREE from 'three';

function makeSignTexture(title, subtitle, accent = '#38bdf8', bg = '#0f172a') {
  const c = document.createElement('canvas');
  c.width = 1024;
  c.height = 280;
  const ctx = c.getContext('2d');
  ctx.fillStyle = bg;
  ctx.fillRect(0, 0, 1024, 280);
  ctx.strokeStyle = accent;
  ctx.lineWidth = 14;
  ctx.strokeRect(10, 10, 1004, 260);
  ctx.fillStyle = accent;
  ctx.fillRect(24, 24, 976, 94);
  ctx.fillStyle = '#0f172a';
  ctx.font = 'bold 42px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(title, 512, 72, 920);
  ctx.fillStyle = '#f8fafc';
  ctx.font = 'bold 32px Segoe UI, sans-serif';
  ctx.fillText(subtitle, 512, 194, 920);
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

function drawAndon40Canvas(canvas, summary = {}) {
  const ctx = canvas.getContext('2d');
  ctx.fillStyle = '#020617';
  ctx.fillRect(0, 0, 1024, 256);
  const crisis = (summary.activeFailures || 0) > 0;
  ctx.strokeStyle = crisis ? '#ef4444' : (summary.smart40 ? '#22c55e' : '#38bdf8');
  ctx.lineWidth = 8;
  ctx.strokeRect(8, 8, 1008, 240);

  ctx.fillStyle = crisis ? '#fca5a5' : (summary.smart40 ? '#4ade80' : '#38bdf8');
  ctx.font = 'bold 26px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  const hdr = crisis
    ? '⚠ ALERTA CCO — FALHA ATIVA NA PLANTA · VERIFICAR SMART 4.0 / B4 / LOTO'
    : (summary.smart40
      ? 'PAINEL ANDON 4.0 — OEE & TELEMETRIA DES AO VIVO (CLP CONECTADO)'
      : 'PAINEL ANDON 4.0 — TELEMETRIA AO VIVO · PLANTA PRAXISVIRTUAL PRO');
  ctx.fillText(hdr, 512, 48);

  const colorFor = (st) => st === 'parada' ? '#ef4444' : (st === 'alerta' ? '#f59e0b' : '#22c55e');
  const labelFor = (st, desState) => {
    if (desState === 'SETUP') return 'SETUP SMED';
    if (desState === 'STARVED') return 'SEM MAT.';
    if (desState === 'BLOCKED') return 'BLOQUEADA';
    if (desState === 'DOWN_FAIL') return 'PARADA';
    return st === 'parada' ? 'PARADA' : (st === 'alerta' ? 'ALERTA' : 'OPERANDO');
  };

  const stA = summary.lineA || 'normal';
  const stB = summary.lineB || 'normal';
  const stC = summary.lineC || 'normal';
  const oeeVal = Number(summary.oeeGlobal ?? 0);
  const oeeCol = oeeVal >= 75 ? '#22c55e' : (oeeVal >= 55 ? '#f59e0b' : '#ef4444');
  const wipVal = summary.wip ?? 0;
  const ltVal = Number(summary.leadTimeMin ?? 0);

  const cards = [
    { x: 28,  title: 'LINHA A', value: labelFor(stA, summary.desA), sub: `Buf: ${summary.bufA ?? 4}/6`, col: colorFor(stA) },
    { x: 224, title: 'LINHA B (SMED)', value: labelFor(stB, summary.desB), sub: `Setup: ${summary.smedSeg ?? 150}s`, col: colorFor(stB) },
    { x: 420, title: 'LINHA C', value: labelFor(stC, summary.desC), sub: `Buf: ${summary.bufC ?? 4}/6`, col: colorFor(stC) },
    { x: 616, title: 'OEE GLOBAL', value: `${oeeVal.toFixed(1)}%`, sub: `Garg: ${(summary.gargalo || 'Linha_B').replace('Linha_', 'L')}`, col: oeeCol },
    { x: 812, title: 'LEI DE LITTLE', value: `${ltVal.toFixed(1)} min`, sub: `WIP: ${wipVal} pç`, col: '#38bdf8' }
  ];
  cards.forEach(({ x, title, value, sub, col }) => {
    ctx.fillStyle = '#0f172a';
    ctx.fillRect(x, 72, 184, 156);
    ctx.strokeStyle = col;
    ctx.lineWidth = 4;
    ctx.strokeRect(x, 72, 184, 156);
    ctx.fillStyle = '#94a3b8';
    ctx.font = 'bold 16px Segoe UI, sans-serif';
    ctx.fillText(title, x + 92, 104);
    ctx.fillStyle = col;
    ctx.font = 'bold 23px Segoe UI, sans-serif';
    ctx.fillText(value, x + 92, 154, 170);
    ctx.fillStyle = '#cbd5e1';
    ctx.font = 'bold 15px monospace';
    ctx.fillText(sub, x + 92, 198, 170);
  });
}

function makeAndon40Dynamic() {
  const canvas = document.createElement('canvas');
  canvas.width = 1024;
  canvas.height = 256;
  drawAndon40Canvas(canvas, {});
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  return {
    canvas,
    tex,
    update(summary) {
      drawAndon40Canvas(canvas, summary);
      tex.needsUpdate = true;
    }
  };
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
  pkSign.position.set(0, 2.42, -0.38);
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

  // Caixas extras que aparecem na Quarentena quando o Squad bloqueia os lotes divergentes no B2_CONF
  const extraQuar = new THREE.Group();
  extraQuar.visible = false;
  [[-0.25, 0.80, -0.05], [0.28, 0.80, 0.05]].forEach(([bx, by, bz]) => {
    const qBox = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.42, 0.44), cartonMat);
    qBox.position.set(bx, by, bz);
    qBox.castShadow = true;
    const redTag = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.16, 0.03), new THREE.MeshStandardMaterial({ color: 0xef4444, emissive: 0x991b1b, emissiveIntensity: 0.7 }));
    redTag.position.set(bx, by + 0.03, bz + 0.23);
    extraQuar.add(qBox, redTag);
  });
  quarGroup.add(extraQuar);
  if (animRegistry) animRegistry.b2QuarantineExtra = extraQuar;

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
  // 4. PAINEL ANDON 4.0 DIGITAL SUSPENSO DINÂMICO (CENTRAL — BLOCO 5)
  // =========================================================================
  const andonDynamic = makeAndon40Dynamic();
  const andonGroup = new THREE.Group();
  andonGroup.name = 'Painel_Andon_40';
  andonGroup.position.set(0, 4.45, -5.35);
  andonGroup.userData.hideIn2D = true;

  const andonFrame = new THREE.Mesh(new THREE.BoxGeometry(5.0, 1.25, 0.16), steelDark);
  const andonFace = new THREE.Mesh(
    new THREE.PlaneGeometry(4.84, 1.12),
    new THREE.MeshStandardMaterial({
      map: andonDynamic.tex,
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
  if (animRegistry) {
    animRegistry.andonBoard = andonGroup;
    animRegistry.updateAndon40 = andonDynamic.update;
  }
  // =========================================================================
  // 5. ANEXO NORTE — ESCRITÓRIO MODERNO DA FÁBRICA + PORTA AUTOMÁTICA DE VIDRO
  //    Área interna: X [-20.0 a -6.0] (14m), Z [-21.5 a -12.5] (9m), H = 3.65m
  // =========================================================================
  const officeRoot = new THREE.Group();
  officeRoot.name = 'Anexo_Escritorio_Moderno';

  // Textura de piso laminado amadeirado claro
  const woodFloorCanvas = document.createElement('canvas');
  woodFloorCanvas.width = 512; woodFloorCanvas.height = 512;
  const wfCtx = woodFloorCanvas.getContext('2d');
  wfCtx.fillStyle = '#d6c3a5';
  wfCtx.fillRect(0, 0, 512, 512);
  for (let y = 0; y < 512; y += 32) {
    wfCtx.fillStyle = y % 64 === 0 ? 'rgba(139,98,57,0.09)' : 'rgba(255,255,255,0.06)';
    wfCtx.fillRect(0, y, 512, 30);
    wfCtx.fillStyle = 'rgba(71,52,33,0.18)';
    wfCtx.fillRect(0, y + 30, 512, 2);
  }
  const woodFloorTex = new THREE.CanvasTexture(woodFloorCanvas);
  woodFloorTex.wrapS = woodFloorTex.wrapT = THREE.RepeatWrapping;
  woodFloorTex.repeat.set(5, 3);
  woodFloorTex.colorSpace = THREE.SRGBColorSpace;

  const officeFloor = new THREE.Mesh(
    new THREE.PlaneGeometry(14, 9),
    new THREE.MeshStandardMaterial({ map: woodFloorTex, roughness: 0.48, metalness: 0.08 })
  );
  officeFloor.rotation.x = -Math.PI / 2;
  officeFloor.position.set(-13.0, 0.004, -17.0);
  officeFloor.receiveShadow = true;
  officeRoot.add(officeFloor);

  // Paredes corporativas (off-white + parede de destaque escura ao fundo)
  const officeWallMat = new THREE.MeshStandardMaterial({ color: 0xe2e8f0, roughness: 0.65, metalness: 0.05 });
  const accentWallMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.55, metalness: 0.15 });
  const ceilingMat = new THREE.MeshStandardMaterial({ color: 0xf1f5f9, roughness: 0.75 });

  const makeOfficeWall = (w, h, d, x, y, z, mat, hide2D = false) => {
    const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
    m.position.set(x, y, z);
    m.receiveShadow = true;
    m.userData.hideIn2D = hide2D;
    officeRoot.add(m);
  };
  makeOfficeWall(14.2, 3.7, 0.25, -13.0, 1.85, -21.5, accentWallMat); // Parede Norte (fundo)
  makeOfficeWall(0.25, 3.7, 9.2, -20.0, 1.85, -17.0, officeWallMat);  // Parede Oeste
  makeOfficeWall(0.25, 3.7, 9.2, -6.0, 1.85, -17.0, officeWallMat);   // Parede Leste
  makeOfficeWall(14.2, 0.18, 9.2, -13.0, 3.68, -17.0, ceilingMat, true); // Forro (oculta no 2D)

  // Luminárias LED lineares no forro + luz interna suave
  const ledStripMat = new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xf8fafc, emissiveIntensity: 2.0 });
  [-16.8, -12.5, -8.4].forEach((lx) => {
    const led = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.05, 6.4), ledStripMat);
    led.position.set(lx, 3.56, -17.0);
    led.userData.hideIn2D = true;
    officeRoot.add(led);
  });
  const officeLight = new THREE.PointLight(0xfffbeb, 1.4, 16, 1.4);
  officeLight.position.set(-12.8, 3.25, -17.0);
  officeRoot.add(officeLight);

  // Painel Corporativo TV 4.0 + Aparador na Parede Norte
  const kpiTv = new THREE.Mesh(
    new THREE.BoxGeometry(3.8, 1.08, 0.08),
    new THREE.MeshStandardMaterial({
      map: makeSignTexture('ESCRITÓRIO PRAXISVIRTUAL · PCP & GESTÃO', 'INDICADORES DE TURNO · INDÚSTRIA 4.0 · SENAI/SC', '#38bdf8', '#020617'),
      emissive: 0x0c4a6e,
      emissiveIntensity: 0.35
    })
  );
  kpiTv.position.set(-12.6, 2.15, -21.32);
  officeRoot.add(kpiTv);

  const credenza = new THREE.Mesh(new THREE.BoxGeometry(3.5, 0.78, 0.56), steelDark);
  credenza.position.set(-12.6, 0.39, -21.05);
  credenza.castShadow = true;
  officeRoot.add(credenza);
  addCollider('Escritorio_Aparador', -12.6, -21.05, 3.6, 0.7);

  // Função auxiliar para montar ilhas modernas de 4 estações com computadores
  const deskWoodMat = new THREE.MeshStandardMaterial({ color: 0xe6d2b5, roughness: 0.42 });
  const dividerMat = new THREE.MeshStandardMaterial({ color: 0x0284c7, roughness: 0.7 });
  const chairMat = new THREE.MeshStandardMaterial({ color: 0x1e293b, roughness: 0.55 });
  const screenGlowA = new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x0284c7, emissiveIntensity: 0.9 });
  const screenGlowB = new THREE.MeshStandardMaterial({ color: 0x34d399, emissive: 0x059669, emissiveIntensity: 0.85 });

  function buildWorkstationPod(cx, cz, colliderId) {
    const pod = new THREE.Group();
    pod.position.set(cx, 0, cz);

    // Tampo compartilhado 2x2 + pernas metálicas + divisória acústica
    const top = new THREE.Mesh(new THREE.BoxGeometry(2.8, 0.06, 1.56), deskWoodMat);
    top.position.y = 0.75; top.castShadow = true; top.receiveShadow = true;
    pod.add(top);

    const divider = new THREE.Mesh(new THREE.BoxGeometry(2.76, 0.42, 0.05), dividerMat);
    divider.position.set(0, 0.99, 0);
    pod.add(divider);

    for (const [lx, lz] of [[-1.32, -0.72], [1.32, -0.72], [-1.32, 0.72], [1.32, 0.72]]) {
      const leg = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.74, 0.06), steelDark);
      leg.position.set(lx, 0.37, lz);
      pod.add(leg);
    }

    // 4 Computadores + 4 Cadeiras Ergonômicas (2 lado Norte, 2 lado Sul)
    const seats = [
      { dx: -0.7, side: -1, mat: screenGlowA },
      { dx:  0.7, side: -1, mat: screenGlowB },
      { dx: -0.7, side:  1, mat: screenGlowB },
      { dx:  0.7, side:  1, mat: screenGlowA }
    ];
    seats.forEach(({ dx, side, mat }) => {
      // Monitor + Base + Teclado
      const stand = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.16, 0.06), steelDark);
      stand.position.set(dx, 0.86, side * 0.18);
      const monFrame = new THREE.Mesh(new THREE.BoxGeometry(0.62, 0.36, 0.04), steelDark);
      monFrame.position.set(dx, 1.04, side * 0.18);
      const monScreen = new THREE.Mesh(new THREE.PlaneGeometry(0.56, 0.30), mat);
      monScreen.position.set(dx, 1.04, side * 0.205);
      if (side < 0) monScreen.rotation.y = Math.PI;
      const kb = new THREE.Mesh(new THREE.BoxGeometry(0.36, 0.02, 0.14), steelDark);
      kb.position.set(dx, 0.79, side * 0.48);
      pod.add(stand, monFrame, monScreen, kb);

      // Cadeira ergonômica moderna
      const chair = new THREE.Group();
      chair.position.set(dx, 0, side * 1.12);
      const cBase = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.24, 0.05, 10), steelGray);
      cBase.position.y = 0.04;
      const cStem = new THREE.Mesh(new THREE.CylinderGeometry(0.035, 0.035, 0.4, 8), steelDark);
      cStem.position.y = 0.24;
      const cSeat = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.07, 0.44), chairMat);
      cSeat.position.y = 0.46; cSeat.castShadow = true;
      const cBack = new THREE.Mesh(new THREE.BoxGeometry(0.44, 0.52, 0.06), chairMat);
      cBack.position.set(0, 0.74, side * 0.20); cBack.castShadow = true;
      chair.add(cBase, cStem, cSeat, cBack);
      pod.add(chair);
    });

    officeRoot.add(pod);
    addCollider(colliderId, cx, cz, 2.95, 2.75);
  }

  // 2 Ilhas modernas (8 computadores no total), deixando corredor central livre em X=-12.0
  buildWorkstationPod(-16.8, -17.3, 'Escritorio_Ilha_Oeste');
  buildWorkstationPod(-8.4, -17.3, 'Escritorio_Ilha_Leste');

  // Vasos com plantas decorativas nos cantos do escritório
  const potMat = new THREE.MeshStandardMaterial({ color: 0xf8fafc, roughness: 0.4 });
  const leafMat = new THREE.MeshStandardMaterial({ color: 0x15803d, roughness: 0.75 });
  [[-19.2, -20.7], [-6.8, -20.7], [-19.2, -13.3]].forEach(([px, pz]) => {
    const pot = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.18, 0.42, 12), potMat);
    pot.position.set(px, 0.21, pz); pot.castShadow = true;
    const foliage = new THREE.Mesh(new THREE.DodecahedronGeometry(0.36, 0), leafMat);
    foliage.position.set(px, 0.72, pz); foliage.castShadow = true;
    officeRoot.add(pot, foliage);
  });

  // Relógio de Ponto Eletrônico no lado interno do Escritório (ao lado da porta)
  const clockBody = new THREE.Mesh(new THREE.BoxGeometry(0.34, 0.52, 0.14), steelDark);
  clockBody.position.set(-10.1, 1.42, -12.72);
  const clockScreen = new THREE.Mesh(
    new THREE.BoxGeometry(0.24, 0.18, 0.02),
    new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x0284c7, emissiveIntensity: 1.0 })
  );
  clockScreen.position.set(-10.1, 1.50, -12.80);
  const clockLed = new THREE.Mesh(
    new THREE.BoxGeometry(0.18, 0.05, 0.02),
    new THREE.MeshStandardMaterial({ color: 0x22c55e, emissive: 0x22c55e, emissiveIntensity: 1.8 })
  );
  clockLed.position.set(-10.1, 1.32, -12.80);
  officeRoot.add(clockBody, clockScreen, clockLed);

  // PORTA AUTOMÁTICA DE VIDRO DUPLA DESLIZANTE (X = -12.0, Z = -12.5)
  const doorFrameGroup = new THREE.Group();
  doorFrameGroup.position.set(-12.0, 0, -12.5);

  const glassDoorMat = new THREE.MeshStandardMaterial({
    color: 0xbae6fd,
    transparent: true,
    opacity: 0.34,
    roughness: 0.08,
    metalness: 0.25,
    side: THREE.DoubleSide
  });

  // Pórtico de alumínio escuro + trilho superior
  const doorHeader = new THREE.Mesh(new THREE.BoxGeometry(2.6, 0.16, 0.34), steelDark);
  doorHeader.position.set(0, 2.58, 0);
  doorFrameGroup.add(doorHeader);
  [-1.24, 1.24].forEach((jx) => {
    const jamb = new THREE.Mesh(new THREE.BoxGeometry(0.1, 2.58, 0.34), steelDark);
    jamb.position.set(jx, 1.29, 0);
    doorFrameGroup.add(jamb);
  });

  // Sensor de presença (muda de ciano para verde ao abrir)
  const sensorLedMat = new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x38bdf8, emissiveIntensity: 1.8 });
  const sensorBox = new THREE.Mesh(new THREE.BoxGeometry(0.36, 0.08, 0.38), steelDark);
  sensorBox.position.set(0, 2.66, 0);
  const sensorLed = new THREE.Mesh(new THREE.BoxGeometry(0.20, 0.03, 0.40), sensorLedMat);
  sensorLed.position.set(0, 2.66, 0);
  doorFrameGroup.add(sensorBox, sensorLed);

  // Duas folhas de vidro com moldura fina e faixa de segurança
  const makeGlassLeaf = (initX) => {
    const leaf = new THREE.Group();
    leaf.position.set(initX, 0, 0);
    const pane = new THREE.Mesh(new THREE.BoxGeometry(1.16, 2.48, 0.04), glassDoorMat);
    pane.position.y = 1.25;
    const stripe = new THREE.Mesh(new THREE.BoxGeometry(1.16, 0.12, 0.05), steelGray);
    stripe.position.y = 1.15;
    const topRail = new THREE.Mesh(new THREE.BoxGeometry(1.18, 0.07, 0.06), steelDark);
    topRail.position.y = 2.48;
    const botRail = new THREE.Mesh(new THREE.BoxGeometry(1.18, 0.10, 0.06), steelDark);
    botRail.position.y = 0.05;
    leaf.add(pane, stripe, topRail, botRail);
    return leaf;
  };
  const leftLeaf = makeGlassLeaf(-0.60);
  const rightLeaf = makeGlassLeaf(0.60);
  doorFrameGroup.add(leftLeaf, rightLeaf);

  // Placas nos dois lados da porta (lado Vestiário e lado Escritório)
  const signVestSide = new THREE.Mesh(
    new THREE.BoxGeometry(2.6, 0.62, 0.06),
    new THREE.MeshStandardMaterial({
      map: makeSignTexture('ESCRITÓRIO DA FÁBRICA', 'ACESSO AUTOMÁTICO · PONTO INTERNO', '#38bdf8')
    })
  );
  signVestSide.position.set(0, 3.12, 0.20);
  doorFrameGroup.add(signVestSide);

  const signOfficeSide = new THREE.Mesh(
    new THREE.BoxGeometry(2.6, 0.56, 0.06),
    new THREE.MeshStandardMaterial({
      map: makeSignTexture('SAÍDA PARA O VESTIÁRIO (NR-6)', 'EQUIPAR EPIs ANTES DE ENTRAR NA PLANTA', '#22c55e')
    })
  );
  signOfficeSide.rotation.y = Math.PI;
  signOfficeSide.position.set(0, 3.05, -0.20);
  doorFrameGroup.add(signOfficeSide);

  officeRoot.add(doorFrameGroup);
  scene.add(officeRoot);

  // Colisões da parede norte dividida (deixando o vão livre X[-13.2 a -10.8]) + paredes do escritório
  addCollider('Parede_Norte_Esq', -16.6, -12.5, 6.8, 0.42);
  addCollider('Parede_Norte_Dir', 4.6, -12.5, 30.8, 0.42);
  addCollider('Escritorio_Parede_Oeste', -20.0, -17.0, 0.4, 9.2);
  addCollider('Escritorio_Parede_Leste', -6.0, -17.0, 0.4, 9.2);
  addCollider('Escritorio_Parede_Norte', -13.0, -21.5, 14.2, 0.4);

  if (animRegistry) {
    animRegistry.officeDoor = { leftLeaf, rightLeaf, doorX: -12.0, doorZ: -12.5, sensorLedMat };
  }
}