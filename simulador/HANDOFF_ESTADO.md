# Estado Consolidado — NorteMetais SimLab 4.0 (Handoff para Novo Chat)

## Regra de Trabalho Combinada
- Desenvolvimento em sprints estruturadas e sequenciais, passo a passo (sem despejar código em excesso de uma vez).
- Validar com testes reais no navegador (aba anônima) antes de avançar de etapa.
- Avisar proativamente quando a memória do chat começar a pesar para migrar para um chat limpo com novo handoff.

## Arquitetura Congelada (Base: Manual Completo v2.6 Final)
- **Motor:** Three.js PBR (v0.170.0 via CDN importmap) + HTML/CSS/JS puro + GitHub Pages (`https://faguiar01.github.io/nortemetais-simlab-40/`).
- **Repositório:** `Faguiar01/nortemetais-simlab-40` (editado via `github.dev`).
- **Dados e Regras:** `cenario.json` desacoplado (`seed: B1_SEED_2027`), auto-save em `localStorage`, `.simlab` com checksum SHA-256 (`js/sha256.js`, flag `ADULTERADO` em `C6_Etica`), apenas 2 CSVs estatísticos (Paradas B1 e SMED_Fluxo B4, UTF-8 BOM, `;`, vírgula decimal), LGPD por Squad/pseudônimo.
- **Prefixos obrigatórios:** `Avatar_`, `Portao_`, `Trigger_`, `Obs_`, `Linha_`, `Estacao_SMED_`, `Coletor_`.
- **Chaves (hash SHA-256 em `js/dataEngine.js`):** B1 `NM-B1-DIAG`, B2 `NM-B2-METRO`, B3 `NM-B3-ERGO`, B4 `NM-B4-KANBAN`, B5 `NM-B5-AUDIT`, Painel Docente (`Ctrl+Shift+P`) `SENAI2027`.

## O que já está pronto e homologado
- **Release `v0.1-bloco1`:** Galpão 40m x 25m PBR, Linhas A/B/C com Andon 3 cores, 8 pontos `Obs_` (1.080s Antes -> -580s Depois), Central de EPIs 3D no Vestiário, marcadores `[E]` pulsantes no piso, Modo 2D (`M`), Diagrama Espaguete + PNG, Painel Docente `Ctrl+Shift+P`.
- **Sprint 2 (`v0.1.8-avatar-glb` — Parte 1 concluída):**
  - Primeiro operador humano realista ativo em `assets/models/operador_nortemetais-v1.glb` (2,23 MB, 7,8 MB VRAM, texturas 512x512 WebP, clipe `mixamo.com` validado, créditos registrados em `CREDITOS_LICENCAS.md`).
  - `js/sceneBuilder.js` atualizado: autoescala para 1,75 m, filtro de clipes válidos (ignora `Take 001` vazio), geração de `Idle_Pose` quando há 1 clipe, e EPIs NR-6 (colete refletivo, capacete, abafador auricular e óculos) acoplados aos ossos `Head` e `Spine1` do esqueleto Mixamo.

## Pipeline Validado sem Blender (Mixamo -> GLB leve para 60 FPS)
1. Mixamo: escolher personagem -> animação `Walking` com **`In Place` marcado** -> Download (`FBX Binary`, `With Skin`, `30 fps`, `Uniform`).
2. `threejs.org/editor`: `Arquivo -> Importar` (.fbx) -> `Arquivo -> Exportar GLB`.
3. `gltf.report` (desativar tradução automática do Chrome): rodar script único **sem `prune()`** e **sem Draco**:
   `import { dedup, quantize, resample, textureCompress, weld } from '@gltf-transform/functions'; await document.transform(dedup(), resample(), textureCompress({ targetFormat: 'webp', resize: [512, 512] }), quantize(), weld());`
4. Exportar `Binary (.glb)` (~2 MB), subir em `assets/models/` e registrar em `CREDITOS_LICENCAS.md`.

## Próximo Passo Imediato (Continuação da Sprint 2 -> `v0.1.8-avatar-glb`)
1. Baixar e converter mais 3 avatares diversos no Mixamo (homens e mulheres de diferentes etnias) usando o pipeline acima.
2. Implementar catálogo de avatares no `cenario.json` e seletor visual na tela inicial (`index.html`, `css/style.css`, `js/main.js`, `js/sceneBuilder.js`) com carregamento sob demanda (60 FPS) e persistência LGPD (`avatarId` no `localStorage` e `.simlab`).
3. Fechar release `v0.1.8-avatar-glb` e iniciar Sprint 3 (`v0.2a-metrologia`).