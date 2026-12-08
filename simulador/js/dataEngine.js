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

const STORAGE_KEY = 'nortemetais_simlab_v26_autosave';
const CHECKSUM_SALT = 'NM_SIMLAB_40_V26_INTEGRITY_2027';

export function formatTimestamp(date = new Date()) {
  const pad = (n) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}`;
}

export function createInitialSession() {
  return {
    versao: '2.6 Final',
    seed: 'B1_SEED_2027',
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
  const corrigidosCount = Object.values(session.obstaculosCorrigidos).filter(Boolean).length;
  const inspecionadosCount = Object.values(session.obstaculosInspecionados).filter(Boolean).length;

  // C1: EPIs + desobstrução NR-23/SST (Obs_Hidrante_01, Obs_OleoPiso_01, Obs_FioExposto_01)
  const c1ObsOk = session.obstaculosCorrigidos['Obs_Hidrante_01'] &&
                  session.obstaculosCorrigidos['Obs_OleoPiso_01'] &&
                  session.obstaculosCorrigidos['Obs_FioExposto_01'];
  if (session.epiEquipado && c1ObsOk && session.violacoesEPI === 0) {
    session.criterios.C1_SST_NR12 = 'OK';
  } else if (session.violacoesEPI > 0) {
    session.criterios.C1_SST_NR12 = `ALERTA(${session.violacoesEPI}_VIOL)`;
  } else {
    session.criterios.C1_SST_NR12 = session.epiEquipado ? 'PARCIAL' : 'PEND';
  }

  // C2 e C3 (no Bloco 1, C3 monitora melhoria de desabastecimento / C2 permanece PEND para B2)
  session.criterios.C2_Qualidade = 'PEND';
  const resumo = computeDowntimeSummary(session, cenario);
  session.criterios.C3_Fluxo = resumo.reducaoPct >= 30 ? 'OK' : 'PEND';

  // C4: Descarte irregular (Obs_DescarteIrregular_01)
  session.criterios.C4_CONAMA = session.obstaculosCorrigidos['Obs_DescarteIrregular_01'] ? 'OK' : 'PEND';

  // C5: Causa Raiz (inspeção dos 8 pontos + CSV gerado)
  session.criterios.C5_CausaRaiz = inspecionadosCount >= 8 ? 'OK' : 'PEND';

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

  const depois = {
    Desabastecimento: Math.max(0, base.Desabastecimento - redDesab),
    Obstrucao_5S: Math.max(0, base.Obstrucao_5S - redObs),
    Setup_Lento: base.Setup_Lento,
    Peca_Fora_Especificacao: base.Peca_Fora_Especificacao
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
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    return JSON.parse(raw);
  } catch {
    return null;
  }
}

export function clearLocalStorage() {
  localStorage.removeItem(STORAGE_KEY);
}

// Geração e validação do arquivo .simlab com Checksum SHA-256 anti-adulteração (Seção 5.3)
function buildCanonicalPayload(session) {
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

export function exportSimlabFile(session, blocoTag = 'B1') {
  const payloadStr = buildCanonicalPayload(session);
  const checksum = sha256Sync(payloadStr + '|' + CHECKSUM_SALT);

  const fileObj = {
    formato: 'NorteMetais_SimLab_State',
    geradoEm: formatTimestamp(),
    checksumSHA256: checksum,
    dados: session
  };

  const blob = new Blob([JSON.stringify(fileObj, null, 2)], { type: 'application/json;charset=utf-8' });
  const filename = `NorteMetais_${session.equipe}_${blocoTag}.simlab`;
  triggerDownload(blob, filename);
  return filename;
}

export function parseAndVerifySimlabFile(jsonText) {
  const parsed = JSON.parse(jsonText);
  if (!parsed || !parsed.dados || !parsed.checksumSHA256) {
    throw new Error('Arquivo .simlab inválido ou corrompido.');
  }
  const loaded = parsed.dados;
  const expectedChecksum = sha256Sync(buildCanonicalPayload(loaded) + '|' + CHECKSUM_SALT);
  const isValid = expectedChecksum === parsed.checksumSHA256;

  if (!isValid) {
    loaded.adulterado = true;
    loaded.criterios = loaded.criterios || {};
    loaded.criterios.C6_Etica = 'ADULTERADO';
    loaded.historicoAuditoria = loaded.historicoAuditoria || [];
    loaded.historicoAuditoria.push({
      ts: formatTimestamp(),
      evento: 'CHECKSUM_INVALIDO',
      detalhe: 'Divergência de assinatura SHA-256 ao carregar arquivo .simlab.'
    });
  }
  return { session: loaded, integrityOk: isValid };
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
        ts, session.equipe, papeisStr, 'Bloco_1', 'Antes', ev.linha,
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
        ts, session.equipe, papeisStr, 'Bloco_1', 'Depois', ev.linha,
        c.C1_SST_NR12, c.C2_Qualidade, c.C3_Fluxo, c.C4_CONAMA, c.C5_CausaRaiz, c.C6_Etica,
        ev.categoria, String(val).replace('.', ',')
      ].join(';'));
    });
  }

  const csvContent = '\uFEFF' + rows.join('\r\n');
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
  const filename = `NorteMetais_Paradas_${session.equipe}_Bloco1_${rodada}.csv`;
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
