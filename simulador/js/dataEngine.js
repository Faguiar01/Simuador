import { sha256Sync } from './sha256.js';

// Códigos-chave armazenados exclusivamente como hash SHA-256 (Seção 5.2)
export const KEY_HASHES = {
  B1: 'a5ba8ba0d3a9a63d41b5b68b96d7e911ee61d42c756bc3907b41b4ce5b0a6338',
  B2: '1f88bcf6dd94af54a529a2f2c075e6074a7d335990411771dc162b6fa2455e8a',
  B3: 'ca9989862017d4097e43cb1320bbf3df589c30250b74ef4057f0136b0e8c3809',
  B4: 'd1f83c8bcd4411022cbd5a936ab4321150a395072402de3a8876799426177f8c',
  B5: '3f85979ef74844a3c2e210128a0595d7b1854e4ea5e819087aed7919b90ebedb',
  DOCENTE: '3aed4aba2aa35f02d767b8b3275828bf4ef827408f39010bdbcce2efb42c2363'
};

const STORAGE_KEY = 'praxisvirtual_simlab_autosave';
const LEGACY_STORAGE_KEY = 'nortemetais_simlab_v26_autosave';
const CHECKSUM_SALT = 'NM_SIMLAB_40_V26_INTEGRITY_2027';

function canonicalize(value) {
  if (Array.isArray(value)) return value.map(canonicalize);
  if (value && typeof value === 'object') {
    const out = {};
    Object.keys(value).sort().forEach((k) => {
      if (value[k] !== undefined) out[k] = canonicalize(value[k]);
    });
    return out;
  }
  return value;
}

function sanitizeCsvField(val) {
  return String(val ?? '').replace(/[;\r\n]+/g, ' ').trim();
}

export function formatTimestamp(date = new Date()) {
  const pad = (n) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}`;
}

export function createInitialSession() {
  return {
    versao: '4.0 MSEP (PraxisVirtual Pro)',
    seed: 'B1_SEED_2027',
    cenarioAtivo: 'B1_DIAG',
    avatarPreset: 'ana_fem',
    oeeSnapshot: null,
    autenticado: false,
    modoReposicao: false,
    equipe: 'Squad_01',
    papeis: { LT: 'A1', RT: 'A2', SST: 'A3', F4: 'A4', PV: 'A5' },
    blocosLiberados: [1],
    epiEquipado: false,
    epiJustificativa: '',
    violacoesEPI: 0,
    tentativasChaveInvalidas: 0,
    adulterado: false,
    rodadaAtual: 'Antes', // 'Antes' | 'Depois'
    rodadaStatus: 'nao_iniciada', // 'nao_iniciada' | 'em_andamento' | 'concluida'
    tempoDecorridoSeg: 0,
    obstaculosInspecionados: {},
    obstaculosCorrigidos: {},
    missoesBlocos: {},
    tentativasMissoes: {},
    eventosRegistradosAntes: [],
    eventosRegistradosDepois: [],
    distanciaAntesM: 0,
    distanciaDepoisM: 0,
    spaghettiAntes: [],
    spaghettiDepois: [],
    criterios: {
      C1_SST_NR12: 'PEND',
      C2_Qualidade: 'PEND',
      C3_Fluxo: 'PEND',
      C4_CONAMA: 'PEND',
      C5_CausaRaiz: 'PEND',
      C6_Etica: 'OK'
    },
    historicoAuditoria: []
  };
}

export function formatPapeisCSV(papeis) {
  return `LT:${papeis.LT} | RT:${papeis.RT} | SST:${papeis.SST} | F4:${papeis.F4} | PV:${papeis.PV}`;
}

export function validateBlockKey(inputCode, targetBlock = 'B1') {
  const clean = (inputCode || '').trim().toUpperCase();
  const digest = sha256Sync(clean);
  return digest === KEY_HASHES[targetBlock];
}

export function validateTeacherPassword(inputPwd) {
  const clean = (inputPwd || '').trim();
  return sha256Sync(clean) === KEY_HASHES.DOCENTE;
}

// Recalcula evidências pedagógicas C1 a C6 (apoio ao julgamento docente - Seção 2)
export function evaluateCriteria(session, cenario) {
  session.criterios = session.criterios || {};
  session.obstaculosInspecionados = session.obstaculosInspecionados || {};
  session.obstaculosCorrigidos = session.obstaculosCorrigidos || {};
  const mb = session.missoesBlocos || {};
  const inspecionadosCount = Object.values(session.obstaculosInspecionados).filter(Boolean).length;
  const cen = session.cenarioAtivo || '';
  const isAudit = cen === 'B5_AUDIT';

  // C1: EPIs + desobstrução NR-23/SST, Ergonomia B3 e LOTO NR-10/12 (rigoroso por cenário MSEP!)
  const c1ObsOk = session.obstaculosCorrigidos['Obs_Hidrante_01'] &&
                  session.obstaculosCorrigidos['Obs_OleoPiso_01'] &&
                  session.obstaculosCorrigidos['Obs_FioExposto_01'];
  if (session.violacoesEPI > 0) {
    session.criterios.C1_SST_NR12 = `ALERTA(${session.violacoesEPI}_VIOL)`;
  } else if (isAudit) {
    session.criterios.C1_SST_NR12 = (session.epiEquipado && c1ObsOk && mb.B3_ERGO && mb.B5_LOTO)
      ? 'OK'
      : ((session.epiEquipado || c1ObsOk || mb.B3_ERGO || mb.B5_LOTO) ? 'PARCIAL' : 'PEND');
  } else if (cen === 'S5A_LOTO') {
    session.criterios.C1_SST_NR12 = (session.epiEquipado && mb.B5_LOTO) ? 'OK' : (session.epiEquipado ? 'PARCIAL' : 'PEND');
  } else if (cen === 'B3_ERGO') {
    session.criterios.C1_SST_NR12 = (session.epiEquipado && mb.B3_ERGO) ? 'OK' : (session.epiEquipado ? 'PARCIAL' : 'PEND');
  } else if (session.epiEquipado && (c1ObsOk || mb.B3_ERGO || mb.B5_LOTO)) {
    session.criterios.C1_SST_NR12 = 'OK';
  } else {
    session.criterios.C1_SST_NR12 = session.epiEquipado ? 'PARCIAL' : 'PEND';
  }

  // C2: Qualidade (Conferência OP x Lote, Quarentena e Poka-Yoke no Bloco 2)
  if (mb.B2_CONF_OP && mb.B2_POKAYOKE) {
    session.criterios.C2_Qualidade = 'OK';
  } else if (mb.B2_CONF_OP || mb.B2_CONF_QUAR || mb.B2_POKAYOKE) {
    session.criterios.C2_Qualidade = 'PARCIAL';
  } else {
    session.criterios.C2_Qualidade = 'PEND';
  }

  // C3: Fluxo (Redução >= 30% no B1 e/ou Kanban + SMED <= 55 s no B4)
  const resumo = computeDowntimeSummary(session, cenario);
  const b4SmedOk = Boolean(mb.B4_MILKRUN_SMED) && resumo.depois.Setup_Lento <= 55;
  if (isAudit) {
    if (resumo.reducaoPct >= 30 && mb.B4_KANBAN && b4SmedOk) {
      session.criterios.C3_Fluxo = 'OK';
    } else if (mb.B4_KANBAN || mb.B4_MILKRUN_SMED || resumo.reducaoPct > 0) {
      session.criterios.C3_Fluxo = 'PARCIAL';
    } else {
      session.criterios.C3_Fluxo = 'PEND';
    }
  } else if (cen === 'B4_SMED') {
    session.criterios.C3_Fluxo = b4SmedOk ? 'OK' : (mb.B4_MILKRUN_SMED ? 'PARCIAL' : 'PEND');
  } else if (cen === 'B4_KANBAN') {
    session.criterios.C3_Fluxo = mb.B4_KANBAN ? 'OK' : 'PEND';
  } else if (resumo.reducaoPct >= 30 || (mb.B4_KANBAN && b4SmedOk)) {
    session.criterios.C3_Fluxo = 'OK';
  } else if (mb.B4_KANBAN || mb.B4_MILKRUN_SMED || resumo.reducaoPct > 0) {
    session.criterios.C3_Fluxo = 'PARCIAL';
  } else {
    session.criterios.C3_Fluxo = 'PEND';
  }

  // C4: Resíduos / CONAMA 275
  const c4Obs = Boolean(session.obstaculosCorrigidos['Obs_DescarteIrregular_01']);
  const c4Eco = Boolean(mb.B4_RESIDUOS);
  session.criterios.C4_CONAMA = isAudit
    ? ((c4Obs && c4Eco) ? 'OK' : ((c4Obs || c4Eco) ? 'PARCIAL' : 'PEND'))
    : ((c4Obs || c4Eco) ? 'OK' : 'PEND');

  // C5: Causa Raiz (na prova final B5_AUDIT exige 8/8 inspeções E Smart 4.0!)
  if (isAudit) {
    if (inspecionadosCount >= 8 && mb.B5_SMART40) {
      session.criterios.C5_CausaRaiz = 'OK';
    } else if (inspecionadosCount > 0 || mb.B5_SMART40) {
      session.criterios.C5_CausaRaiz = 'PARCIAL';
    } else {
      session.criterios.C5_CausaRaiz = 'PEND';
    }
  } else if (cen === 'B5_SMART40' || cen === 'B5_CRISE') {
    session.criterios.C5_CausaRaiz = mb.B5_SMART40 ? 'OK' : (inspecionadosCount > 0 ? 'PARCIAL' : 'PEND');
  } else if (inspecionadosCount >= 8 || mb.B5_SMART40) {
    session.criterios.C5_CausaRaiz = 'OK';
  } else if (inspecionadosCount > 0) {
    session.criterios.C5_CausaRaiz = 'PARCIAL';
  } else {
    session.criterios.C5_CausaRaiz = 'PEND';
  }

  // C6: Ética e integridade (.simlab checksum + ausência de brute-force de códigos)
  if (session.adulterado) {
    session.criterios.C6_Etica = 'ADULTERADO';
  } else if (session.tentativasChaveInvalidas >= 3) {
    session.criterios.C6_Etica = `ALERTA(${session.tentativasChaveInvalidas}_CHAVES)`;
  } else {
    session.criterios.C6_Etica = 'OK';
  }
  return session.criterios;
}

// Calcula tempos de parada Antes vs Depois com base nos pesos determinísticos do cenario.json (Seção 9.3 e 9.4)
export function computeDowntimeSummary(session, cenario) {
  const base = {
    Desabastecimento: 480,
    Obstrucao_5S: 330,
    Setup_Lento: 150,
    Peca_Fora_Especificacao: 120
  };

  let redDesab = 0;
  let redObs = 0;
  if (cenario && cenario.obstaculos) {
    cenario.obstaculos.forEach((o) => {
      if (session.obstaculosCorrigidos[o.id]) {
        if (o.categoria === 'Desabastecimento') redDesab += o.reducaoSeg;
        if (o.categoria === 'Obstrucao_5S') redObs += o.reducaoSeg;
      }
    });
  }

  const smedDepois = session.missoesBlocos?.B4_SMED_DETALHE?.depoisSeg != null
    ? Math.max(0, Math.min(base.Setup_Lento, Number(session.missoesBlocos.B4_SMED_DETALHE.depoisSeg)))
    : (session.missoesBlocos?.B4_MILKRUN_SMED ? 50 : base.Setup_Lento);

  const depois = {
    Desabastecimento: Math.max(0, base.Desabastecimento - redDesab),
    Obstrucao_5S: Math.max(0, base.Obstrucao_5S - redObs),
    Setup_Lento: smedDepois,
    Peca_Fora_Especificacao: session.missoesBlocos?.B2_POKAYOKE ? 20 : base.Peca_Fora_Especificacao
  };

  const totalAntes = 1080;
  const totalDepois = depois.Desabastecimento + depois.Obstrucao_5S + depois.Setup_Lento + depois.Peca_Fora_Especificacao;
  const reducaoSeg = totalAntes - totalDepois;
  const reducaoPct = (reducaoSeg / totalAntes) * 100;

  return { base, depois, totalAntes, totalDepois, reducaoSeg, reducaoPct, metaAtingida: reducaoPct >= 30 };
}

// Auto-save em localStorage
export function saveToLocalStorage(session) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  } catch (err) {
    console.warn('Falha ao salvar no localStorage:', err);
  }
}

export function loadFromLocalStorage() {
  try {
    let raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      raw = localStorage.getItem(LEGACY_STORAGE_KEY);
      if (raw) {
        try {
          localStorage.setItem(STORAGE_KEY, raw);
        } catch (_) {}
      }
    }
    if (!raw) return null;
    const parsed = JSON.parse(raw);
    if (parsed && typeof parsed === 'object') {
      parsed.obstaculosInspecionados = parsed.obstaculosInspecionados || {};
      parsed.obstaculosCorrigidos = parsed.obstaculosCorrigidos || {};
      parsed.missoesBlocos = parsed.missoesBlocos || {};
      parsed.tentativasMissoes = parsed.tentativasMissoes || {};
      parsed.historicoAuditoria = parsed.historicoAuditoria || [];
    }
    return parsed;
  } catch {
    return null;
  }
}

export function clearLocalStorage() {
  localStorage.removeItem(STORAGE_KEY);
  localStorage.removeItem(LEGACY_STORAGE_KEY);
}

// Geração e validação do arquivo .simlab com Checksum SHA-256 anti-adulteração (v2 + fallback v1)
function buildCanonicalPayloadV1(session) {
  return JSON.stringify({
    versao: session.versao,
    seed: session.seed,
    equipe: session.equipe,
    papeis: session.papeis,
    blocosLiberados: session.blocosLiberados,
    epiEquipado: session.epiEquipado,
    violacoesEPI: session.violacoesEPI,
    tentativasChaveInvalidas: session.tentativasChaveInvalidas,
    rodadaAtual: session.rodadaAtual,
    rodadaStatus: session.rodadaStatus,
    obstaculosInspecionados: session.obstaculosInspecionados,
    obstaculosCorrigidos: session.obstaculosCorrigidos,
    distanciaAntesM: Number((session.distanciaAntesM || 0).toFixed(2)),
    distanciaDepoisM: Number((session.distanciaDepoisM || 0).toFixed(2)),
    criterios: session.criterios
  });
}

export function buildCanonicalPayloadV2(session) {
  return JSON.stringify(canonicalize({
    versao: session.versao,
    seed: session.seed,
    cenarioAtivo: session.cenarioAtivo || null,
    modoReposicao: !!session.modoReposicao,
    equipe: session.equipe,
    papeis: session.papeis || {},
    blocosLiberados: session.blocosLiberados || [1],
    epiEquipado: !!session.epiEquipado,
    epiJustificativa: String(session.epiJustificativa || ''),
    violacoesEPI: Number(session.violacoesEPI || 0),
    tentativasChaveInvalidas: Number(session.tentativasChaveInvalidas || 0),
    rodadaAtual: session.rodadaAtual || 'Antes',
    rodadaStatus: session.rodadaStatus || 'nao_iniciada',
    obstaculosInspecionados: session.obstaculosInspecionados || {},
    obstaculosCorrigidos: session.obstaculosCorrigidos || {},
    missoesBlocos: session.missoesBlocos || {},
    tentativasMissoes: session.tentativasMissoes || {},
    distanciaAntesM: Number((session.distanciaAntesM || 0).toFixed(2)),
    distanciaDepoisM: Number((session.distanciaDepoisM || 0).toFixed(2)),
    criterios: session.criterios || {}
  }));
}

export function buildCanonicalPayloadV3(session) {
  return JSON.stringify(canonicalize({
    versao: session.versao,
    seed: session.seed,
    cenarioAtivo: session.cenarioAtivo || null,
    avatarPreset: session.avatarPreset || 'ana_fem',
    modoReposicao: !!session.modoReposicao,
    equipe: session.equipe,
    papeis: session.papeis || {},
    blocosLiberados: session.blocosLiberados || [1],
    epiEquipado: !!session.epiEquipado,
    epiJustificativa: String(session.epiJustificativa || ''),
    violacoesEPI: Number(session.violacoesEPI || 0),
    tentativasChaveInvalidas: Number(session.tentativasChaveInvalidas || 0),
    rodadaAtual: session.rodadaAtual || 'Antes',
    rodadaStatus: session.rodadaStatus || 'nao_iniciada',
    obstaculosInspecionados: session.obstaculosInspecionados || {},
    obstaculosCorrigidos: session.obstaculosCorrigidos || {},
    missoesBlocos: session.missoesBlocos || {},
    tentativasMissoes: session.tentativasMissoes || {},
    oeeSnapshot: session.oeeSnapshot || null,
    distanciaAntesM: Number((session.distanciaAntesM || 0).toFixed(2)),
    distanciaDepoisM: Number((session.distanciaDepoisM || 0).toFixed(2)),
    criterios: session.criterios || {}
  }));
}

export function buildSimlabFileObject(session) {
  const payloadStr = buildCanonicalPayloadV3(session);
  const checksum = sha256Sync(payloadStr + '|' + CHECKSUM_SALT);

  return {
    formato: 'PraxisVirtual_SimLab_State',
    schemaChecksum: 3,
    geradoEm: formatTimestamp(),
    checksumSHA256: checksum,
    dados: session
  };
}

export function exportSimlabFile(session, blocoTag = 'B1') {
  const fileObj = buildSimlabFileObject(session);
  const blob = new Blob([JSON.stringify(fileObj, null, 2)], { type: 'application/json;charset=utf-8' });
  const safeEquipe = String(session.equipe || 'Squad').replace(/[^a-zA-Z0-9_-]/g, '_');
  const filename = `PraxisVirtual_${safeEquipe}_${blocoTag}.simlab`;
  triggerDownload(blob, filename);
  return filename;
}

export function parseAndVerifySimlabFile(jsonText) {
  const parsed = JSON.parse(jsonText);
  if (!parsed || !parsed.dados || !parsed.checksumSHA256) {
    throw new Error('Arquivo .simlab inválido ou corrompido.');
  }
  const loaded = parsed.dados;
  loaded.obstaculosInspecionados = loaded.obstaculosInspecionados || {};
  loaded.obstaculosCorrigidos = loaded.obstaculosCorrigidos || {};
  loaded.missoesBlocos = loaded.missoesBlocos || {};
  loaded.tentativasMissoes = loaded.tentativasMissoes || {};

  const schemaVersion = Number(parsed.schemaChecksum || 1);
  let expectedChecksum;
  if (schemaVersion >= 3) {
    expectedChecksum = sha256Sync(buildCanonicalPayloadV3(loaded) + '|' + CHECKSUM_SALT);
  } else if (schemaVersion === 2) {
    expectedChecksum = sha256Sync(buildCanonicalPayloadV2(loaded) + '|' + CHECKSUM_SALT);
  } else {
    expectedChecksum = sha256Sync(buildCanonicalPayloadV1(loaded) + '|' + CHECKSUM_SALT);
  }
  const isValid = expectedChecksum === parsed.checksumSHA256;

  if (!isValid) {
    loaded.adulterado = true;
    loaded.criterios = loaded.criterios || {};
    loaded.criterios.C6_Etica = 'ADULTERADO';
    loaded.historicoAuditoria = loaded.historicoAuditoria || [];
    loaded.historicoAuditoria.push({
      ts: formatTimestamp(),
      evento: 'CHECKSUM_INVALIDO',
      detalhe: `Divergência de assinatura SHA-256 (schema v${schemaVersion}) ao carregar arquivo .simlab.`
    });
  }
  return { session: loaded, integrityOk: isValid, schemaVersion, geradoEm: parsed.geradoEm || null };
}

// Exportação CSV Estatística Padrão Excel Brasil (UTF-8 BOM, ; e vírgula decimal - Seção 5.3)
export function exportParadasCSV(session, cenario, rodada = 'Antes') {
  evaluateCriteria(session, cenario);
  const c = session.criterios;
  const papeisStr = formatPapeisCSV(session.papeis);
  const resumo = computeDowntimeSummary(session, cenario);

  const header = [
    'Timestamp', 'Equipe', 'Papeis_Squad', 'Bloco', 'Cenario', 'Linha',
    'C1_SST_NR12', 'C2_Qualidade', 'C3_Fluxo', 'C4_CONAMA', 'C5_CausaRaiz', 'C6_Etica',
    'Categoria_Falha', 'Tempo_Parada_Seg'
  ].join(';');

  const rows = [header];
  const baseDate = new Date();

  if (rodada === 'Antes') {
    cenario.paradasAntes.forEach((ev, idx) => {
      const ts = formatTimestamp(new Date(baseDate.getTime() - (10 - idx) * 60000));
      rows.push([
        ts, sanitizeCsvField(session.equipe), sanitizeCsvField(papeisStr), 'Bloco_1', 'Antes', ev.linha,
        c.C1_SST_NR12, c.C2_Qualidade, c.C3_Fluxo, c.C4_CONAMA, c.C5_CausaRaiz, c.C6_Etica,
        ev.categoria, String(ev.tempoParadaSeg).replace('.', ',')
      ].join(';'));
    });
  } else {
    // Rodada Depois: distribui proporcionalmente os tempos remanescentes por categoria/linha
    const fatorDesab = resumo.depois.Desabastecimento / resumo.base.Desabastecimento;
    const fatorObs = resumo.depois.Obstrucao_5S / resumo.base.Obstrucao_5S;

    let accDesab = 0;
    let accObs = 0;
    const desabEvents = cenario.paradasAntes.filter(e => e.categoria === 'Desabastecimento');
    const obsEvents = cenario.paradasAntes.filter(e => e.categoria === 'Obstrucao_5S');
    let dIdx = 0;
    let oIdx = 0;

    cenario.paradasAntes.forEach((ev, idx) => {
      let val = ev.tempoParadaSeg;
      if (ev.categoria === 'Desabastecimento') {
        dIdx++;
        if (dIdx < desabEvents.length) {
          val = Math.round(ev.tempoParadaSeg * fatorDesab);
          accDesab += val;
        } else {
          val = Math.max(0, resumo.depois.Desabastecimento - accDesab);
        }
      } else if (ev.categoria === 'Obstrucao_5S') {
        oIdx++;
        if (oIdx < obsEvents.length) {
          val = Math.round(ev.tempoParadaSeg * fatorObs);
          accObs += val;
        } else {
          val = Math.max(0, resumo.depois.Obstrucao_5S - accObs);
        }
      }

      const ts = formatTimestamp(new Date(baseDate.getTime() - (10 - idx) * 60000));
      rows.push([
        ts, sanitizeCsvField(session.equipe), sanitizeCsvField(papeisStr), 'Bloco_1', 'Depois', ev.linha,
        c.C1_SST_NR12, c.C2_Qualidade, c.C3_Fluxo, c.C4_CONAMA, c.C5_CausaRaiz, c.C6_Etica,
        ev.categoria, String(val).replace('.', ',')
      ].join(';'));
    });
  }

  const csvContent = '\uFEFF' + rows.join('\r\n');
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
  const safeEquipe = String(session.equipe || 'Squad').replace(/[^a-zA-Z0-9_-]/g, '_');
  const filename = `PraxisVirtual_Paradas_${safeEquipe}_Bloco1_${rodada}.csv`;
  triggerDownload(blob, filename);
  return filename;
}

// 2º CSV Estatístico — Simulação de Fluxo Puxado (Kanban/FIFO/Milk Run) & Troca Rápida SMED (Bloco 4)
export function buildFluxoSmedCSVContent(session) {
  const mb = session.missoesBlocos || {};
  const kb = mb.B4_KANBAN_SIM || {};
  const smed = mb.B4_SMED_DETALHE || {};
  const ts = formatTimestamp();
  const eq = sanitizeCsvField(session.equipe || 'Squad');

  const header = [
    'Timestamp', 'Equipe', 'Tipo_Registro', 'Item_ou_Etapa',
    'Parametro_ou_Antes_Seg', 'Config_ou_Depois_Seg', 'Indicador_ou_Ganho', 'Status'
  ].join(';');
  const rows = [header];

  rows.push([
    ts, eq, 'KANBAN_SIM_8H',
    sanitizeCsvField(`FlowRack:${kb.fluxo || 'NA'} | Gatilho:${kb.gatilho || 'NA'}`),
    String(kb.cartoes ?? 0).replace('.', ','),
    String(kb.cicloMilkRunMin ?? 0).replace('.', ','),
    sanitizeCsvField(`Rupturas:${kb.rupturas ?? 'NA'} | WIP:${kb.wipTotal ?? 'NA'} caixas`),
    mb.B4_KANBAN ? 'CONFORME' : 'PENDENTE'
  ].join(';'));

  const etapas = Array.isArray(smed.etapas) ? smed.etapas : [];
  etapas.forEach((et) => {
    const ganho = Math.max(0, Number(et.antesSeg || 0) - Number(et.depoisSeg || 0));
    rows.push([
      ts, eq, 'SMED_ETAPA',
      sanitizeCsvField(et.nome),
      String(et.antesSeg ?? 0).replace('.', ','),
      String(et.depoisSeg ?? 0).replace('.', ','),
      String(ganho).replace('.', ','),
      sanitizeCsvField(et.modo || 'interno_atual')
    ].join(';'));
  });

  rows.push([
    ts, eq, 'SMED_TOTAL',
    'Setup Linha B (Meta <= 55 s)',
    String(smed.antesSeg ?? 150).replace('.', ','),
    String(smed.depoisSeg ?? 150).replace('.', ','),
    `${Number(smed.reducaoPct || 0).toFixed(1).replace('.', ',')}%`,
    mb.B4_MILKRUN_SMED ? 'CONFORME' : 'PENDENTE'
  ].join(';'));

  return '\uFEFF' + rows.join('\r\n');
}

export function exportFluxoSmedCSV(session) {
  const csvContent = buildFluxoSmedCSVContent(session);
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
  const safeEquipe = String(session.equipe || 'Squad').replace(/[^a-zA-Z0-9_-]/g, '_');
  const filename = `PraxisVirtual_SMED_Fluxo_${safeEquipe}_B4.csv`;
  triggerDownload(blob, filename);
  return filename;
}

export function exportRncEspelhoCSV(session) {
  const det = session.missoesBlocos?.B2_CONF_DETALHE || {};
  const lotes = Array.isArray(det.lotes) ? det.lotes : [];
  const ts = formatTimestamp();
  const eq = sanitizeCsvField(session.equipe || 'Squad');

  const header = ['Timestamp', 'Equipe', 'OP', 'Lote', 'Material_Classificado', 'Decisao', 'Motivo_RNC', 'Acertou'].join(';');
  const rows = [header];
  lotes.forEach((l) => {
    rows.push([
      ts, eq, 'OP-2026-408', sanitizeCsvField(l.id),
      sanitizeCsvField(l.material), sanitizeCsvField(l.decisao),
      sanitizeCsvField(l.motivo), l.ok ? 'SIM' : 'NAO'
    ].join(';'));
  });

  const csvContent = '\uFEFF' + rows.join('\r\n');
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
  const safeEquipe = String(session.equipe || 'Squad').replace(/[^a-zA-Z0-9_-]/g, '_');
  const filename = `PraxisVirtual_RNC_6Lotes_${safeEquipe}_B2.csv`;
  triggerDownload(blob, filename);
  return filename;
}

export function triggerDownload(blob, filename) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  setTimeout(() => {
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
  }, 150);
}
