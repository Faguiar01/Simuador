#!/usr/bin/env node
/**
 * Validador automatizado de integridade do ecossistema Portal SENAI + PraxisVirtual + AVA.
 * Uso: node scripts/validate-project.mjs
 */

import fs from "node:fs";
import path from "node:path";
import crypto from "node:crypto";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, "..");

const errors = [];
const warnings = [];

function checkJson(relPath) {
  const full = path.join(ROOT, relPath);
  if (!fs.existsSync(full)) {
    errors.push(`Arquivo JSON ausente: ${relPath}`);
    return null;
  }
  try {
    return JSON.parse(fs.readFileSync(full, "utf8"));
  } catch (err) {
    errors.push(`JSON inválido em ${relPath}: ${err.message}`);
    return null;
  }
}

const catalogo = checkJson("dados/catalogo.json");
const cenario = checkJson("simulador/cenario.json");
const plant = checkJson("simulador/plant.json");
const trilha = checkJson("dados/aprendizagem/assistente-producao/aprimoramento-profissional.json");

checkJson("dados/aprendizagem/assistente-producao/curso.json");
checkJson("dados/tecnico/desenvolvimento-sistemas/curso.json");
checkJson("dados/qualificacao/assistente-controle-qualidade/curso.json");

if (catalogo && Array.isArray(catalogo.etapas)) {
  for (const etapa of catalogo.etapas) {
    for (const c of etapa.cursos || []) {
      const cursoRel = `dados/${etapa.id}/${c.id}/curso.json`;
      const cursoObj = checkJson(cursoRel);
      if (cursoObj) {
        for (const uc of cursoObj.ucs || []) {
          if (uc.trilhaArquivo) {
            const trRel = `dados/${etapa.id}/${c.id}/${uc.trilhaArquivo}`;
            if (!fs.existsSync(path.join(ROOT, trRel))) {
              errors.push(`Trilha referenciada não encontrada: ${trRel}`);
            }
          }
        }
      }
    }
  }
}

if (cenario?.avatar?.glbUrl) {
  const glbPath = path.join(ROOT, "simulador", cenario.avatar.glbUrl);
  if (!fs.existsSync(glbPath)) {
    errors.push(`Avatar GLB ausente: simulador/${cenario.avatar.glbUrl}`);
  }
}

if (trilha && cenario) {
  const validCenarios = new Set(Object.keys(cenario.cenarios || {}));
  const usedCenarios = new Set();
  const seenTitles = new Set();
  const seenHashes = new Map();
  const outDir = path.join(ROOT, ...(trilha.pastaAluno || "aluno/aiap/aprimoramento").split("/"));

  if (trilha.encontros.length !== 20) {
    errors.push(`Esperado 20 encontros na trilha, encontrado ${trilha.encontros.length}`);
  }

  // Checa se restou referência antiga a NorteMetais no JSON da trilha
  const rawTrilha = JSON.stringify(trilha);
  if (/nortemetais/i.test(rawTrilha)) {
    warnings.push("Referência residual 'NorteMetais' encontrada em aprimoramento-profissional.json");
  }

  for (const enc of trilha.encontros) {
    const num = String(enc.id).padStart(2, "0");
    if (seenTitles.has(enc.titulo)) {
      errors.push(`Título duplicado no Encontro ${num}: ${enc.titulo}`);
    }
    seenTitles.add(enc.titulo);

    if (!enc.criteriosCriticos?.length) {
      errors.push(`Encontro ${num} sem criteriosCriticos definidos (MSEP).`);
    }

    if (enc.simulador?.ativo && enc.simulador?.cenario) {
      if (!validCenarios.has(enc.simulador.cenario)) {
        errors.push(`Encontro ${num} referencia cenário inexistente em cenario.json: ${enc.simulador.cenario}`);
      } else {
        usedCenarios.add(enc.simulador.cenario);
      }
    }

    for (const t of enc.templatesAva || []) {
      const fPath = path.join(ROOT, "templates-ava", "arquivos", t.arquivo);
      if (!fs.existsSync(fPath)) {
        errors.push(`Template AVA ausente (ENC ${num}): templates-ava/arquivos/${t.arquivo}`);
      }
    }

    const htmlPath = path.join(outDir, `encontro-${num}.html`);
    if (!fs.existsSync(htmlPath)) {
      errors.push(`Página do aluno ausente: ${htmlPath}`);
    } else {
      const content = fs.readFileSync(htmlPath, "utf8");
      const hash = crypto.createHash("md5").update(content).digest("hex");
      if (seenHashes.has(hash)) {
        errors.push(`Página encontro-${num}.html é cópia idêntica de ${seenHashes.get(hash)}!`);
      } else {
        seenHashes.set(hash, `encontro-${num}.html`);
      }
      if (!content.includes(`ENC ${num}`)) {
        errors.push(`Página encontro-${num}.html não contém o marcador ENC ${num}`);
      }
      if (enc.simulador?.ativo && enc.simulador?.cenario && !content.includes(`cenario=${enc.simulador.cenario}`)) {
        errors.push(`Página encontro-${num}.html não possui link para o cenário ${enc.simulador.cenario}`);
      }
    }
  }

  for (const cen of validCenarios) {
    if (!usedCenarios.has(cen)) {
      errors.push(`Cenário definido em cenario.json não está vinculado a nenhum encontro: ${cen}`);
    }
  }
}

// Checa integridade estrutural de simulador/plant.json (Sprint C + D)
if (plant) {
  if (!Array.isArray(plant.sectors) || plant.sectors.length < 6) {
    errors.push(`simulador/plant.json deve conter ao menos 6 setores (encontrado ${plant.sectors?.length || 0})`);
  }
  if (!Array.isArray(plant.npcs) || plant.npcs.length < 4) {
    errors.push(`simulador/plant.json deve conter ao menos 4 NPCs de chefia (encontrado ${plant.npcs?.length || 0})`);
  }
  if (!Array.isArray(plant.walkableZones) || plant.walkableZones.length < 2) {
    errors.push(`simulador/plant.json deve conter ao menos 2 walkableZones`);
  }
  if (cenario?.cenarios && plant.objetivosCenario) {
    for (const cenKey of Object.keys(cenario.cenarios)) {
      if (!Array.isArray(plant.objetivosCenario[cenKey]) || !plant.objetivosCenario[cenKey].length) {
        errors.push(`simulador/plant.json sem objetivosCenario para o cenário ${cenKey}`);
      }
    }
  }
}

// Checa arquivos essenciais das Sprints B, C, D e Documentos Oficiais AIAP 2027
for (const reqFile of [
  "documentos/Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx",
  "documentos/Contrato_Pedagogico_Simulador_AIAP_2027.md",
  "scripts/generate-plano-ensino-docx.py",
  "templates-ava/index.html",
  "templates-ava/editor.html",
  "templates-ava/templates-catalog.js",
  "index.html",
  "portal-docente.html",
  "erp.html",
  "css/erp.css",
  "js/praxis-pass.js",
  "js/praxis-knowledge.js",
  "js/praxis-erp.js",
  "docente-passes.html",
  "docente-auditoria.html",
  "js/docenteAuditoria.js",
  "simulador/plant.json",
  "simulador/js/core/spatialPhysics.js",
  "simulador/js/core/assetLoader.js",
  "simulador/js/core/sectorBuilder.js",
  "simulador/js/core/npcManagers.js",
  "simulador/js/core/avatarFactory.js",
  "simulador/js/core/pbrMaterials.js",
  "simulador/js/core/audioEngine.js",
  "simulador/js/core/prng.js",
  "simulador/js/core/simEngine.js",
  "simulador/js/core/analyticsDrawer.js",
  "simulador/js/core/jotaRadio.js",
  "simulador/js/core/hudEnhancer.js",
  "simulador/js/interactiveMissions.js"
]) {
  const full = path.join(ROOT, reqFile);
  if (!fs.existsSync(full)) {
    errors.push(`Arquivo obrigatório ausente: ${reqFile}`);
  } else if (fs.statSync(full).size === 0) {
    errors.push(`Arquivo obrigatório está vazio: ${reqFile}`);
  }
}

// Garante assinatura OOXML (PK) no Plano de Ensino .docx oficial
const planoDocx = path.join(ROOT, "documentos/Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx");
if (fs.existsSync(planoDocx)) {
  const buf = fs.readFileSync(planoDocx);
  if (buf.length < 15000 || buf[0] !== 0x50 || buf[1] !== 0x4b) {
    errors.push("documentos/Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx não parece um arquivo .docx/OOXML válido.");
  }
}

console.log("=== Validação de Integridade — Portal SENAI / PraxisVirtual ===");
if (warnings.length) {
  console.warn(`Avisos (${warnings.length}):`);
  warnings.forEach((w) => console.warn(`  [AVISO] ${w}`));
}
if (errors.length) {
  console.error(`Falhas encontradas (${errors.length}):`);
  errors.forEach((e) => console.error(`  [ERRO] ${e}`));
  process.exit(1);
}
console.log("OK! Todas as verificações passaram com 0 erros.");
