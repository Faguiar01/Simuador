# Contrato Pedagógico → Simulador PraxisVirtual 3D + PRAXIS ERP Industrial (AIAP 2027)

> **Documento de Engenharia e Alinhamento Curricular**  
> **Curso:** Aprendizagem Industrial de Assistente de Produção (AIAP — CONAP 409 · CBO 7842-05)  
> **UC:** Aprimoramento Profissional (80h — 20 encontros de 4h) · **Oferta:** `2027/01` (SENAI/SC Joinville Norte I)  
> **Produto Industrial Oficial:** **Atuador Eletromecânico Industrial 24V (`PV-400`)** — Fase 1 Injetora PA66 + Fase 2 Submontagem NR-17 + Fase 3 Célula Robótica NR-12 + Galpão 2 Logística + Mezanino Adm 2º Andar + Subestação Externa 380V.  
> **Documento Pai:** [Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx](./Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx) (`FM-NP-220-SESI-SENAI-004`)  
> **Arquitetura:** **Duplo Ambiente Integrado** — Simulador 3D Unity 6.3 URP WebGL + **PRAXIS ERP Industrial** (`erp.html`, Base de Conhecimento + Formulários + Calculadoras + PDF Oficial AVA), **R$ 0 (100% estático na Vercel)** e **LGPD by design** (uso individual por aprendiz, sem termo "Squad" no simulador).

---

## 1. Propósito deste Contrato

Este documento traduz cada exigência pedagógica do **Plano de Ensino Revisado AIAP 2027** em especificações técnicas concretas para a **Fase 2 (Evolução do Simulador PraxisVirtual Pro)**. Nenhuma funcionalidade 3D deve ser adicionada por estética isolada: toda evolução abaixo existe para sustentar um **Critério Crítico (`C1–C6`)**, uma **Capacidade Integradora (`CI1–CI7`)** ou um **Entregável AVA (`T01–T20`)**.

---

## 2. Matriz Encontro-a-Encontro (Plano de Ensino → Requisitos do Simulador)

| Enc. | Bloco | Cenário (Fase 2) | Entregável AVA | Requisitos Técnicos Exatos no PraxisVirtual Pro (Fase 2) | Exportações Obrigatórias |
| :---: | :---: | :--- | :---: | :--- | :--- |
| **01** | B1 | `B1_DIAG` | `T01` | Seletor de avatar do aprendiz no login (perfis variados, ajuste fino do colete/capacete NR-06 sem clipping); 4 NPCs distintos (Fernanda e Helena femininos, Carlos e Roberto masculinos); Bancada NR-06 com validação de CA; Planta 2D `68×44 m`; som ambiente industrial sutil. | `Planta_2D_Limpa.png` |
| **02** | B1 | `B1_5S` | `T02` | 8 desvios 5S/NR-23/NR-26 com texturas PBR CC0 realistas (poça de óleo brilhante, hidrante obstruído, cabos soltos, caixas na faixa amarela); inspeção diagnóstica pura (sem correção prévia liberada). | Log de 8/8 inspeções |
| **03** | B1 | `B1_ANTES` | `T03` | **Motor DES (`simEngine.js`)** com PRNG `xmur3/Mulberry32` preso à `seed` da turma; geração estocástica real de paradas (MTBF/MTTR); acúmulo físico de caixas nas esteiras A/B/C; **OEE (`D×P×Q`) + Detector de Gargalo ao vivo** no HUD e Andon 3D. | `Paradas_Antes.csv`, `Telemetria_Antes.csv`, `Espaguete_Antes.png` |
| **04** | B1 | `B1_DEPOIS` | `T04`, `T05` | Corrigir os 8 desvios altera **realmente** parâmetros MTBF/MTTR e tempo de deslocamento no motor DES (fim da tabela estática); comprovação matemática de ganho ≥ 30% nas paradas e elevação de OEE. | `Paradas_Depois.csv`, `Telemetria_Depois.csv`, `.simlab` B1 (SHA-256) |
| **05** | B2 | `B2_CONF` | `T06` | 6 lotes com variação controlada por `seed` + desenho técnico SVG (`M6×20 ±0,2 mm`, `Rev. 03`, Aço × PA66); bloquear lotes divergentes reduz diretamente a taxa real de refugo (`Qualidade` no OEE). | `Espelho_RNC_B2.csv` |
| **06** | B2 | `B2_CONF` | `T07` | Segregação visual 3D na área de **Quarentena (Etiqueta Vermelha)** + desvio visual de peças NOK na esteira de inspeção. | Atualização `Espelho_RNC_B2.csv` |
| **07** | B2 | *Rádio JOTA* | `T08` | **Rádio JOTA com Voz pt-BR** diferenciada (vozes femininas para Fernanda/Helena, masculinas para Carlos/Roberto) + leitura automática dos logs reais de refugo, paradas e OEE do turno para fundamentar o CSI (Ishikawa/5P). | Transcrição / Histórico JOTA |
| **08** | B2 | `B2_POKAYOKE` | `T09` | Bancada 3 camadas + Lote-Teste animado de 10 peças (0% escape); após aprovado, zera falhas por montagem invertida no motor DES. | Status `B2_POKAYOKE` no `.simlab` |
| **09** | B3 | `B3_ERGO` | `T10` | Célula Ergonômica Pantográfica 3D (altura da bancada, limite de peso, carrinho, teto `R$ 3.500`); decisões corretas reduzem a **curva real de fadiga** no DES (melhorando `Performance` do OEE); passagem de turno em CNV com Roberto no Rádio JOTA. | Relatório Ergo no `.simlab` |
| **10** | B3 | `S5A_LOTO` | `T11` | **Painel Elétrico 380V (Ala Oeste):** execução visual e sonora dos 4 passos LOTO (Desligar seccionadora → Cadeado pessoal → Etiqueta de advertência → Teste de energia zero), travando fisicamente a linha e silenciando o zumbido NR-10. | Status `S5A_LOTO` no `.simlab` |
| **11** | B4 | `B4_KANBAN` | `T12` | **Fábrica Puxada unificada ao 3D:** estantes Flow-Rack FIFO da Sala B4 esvaziam/enchem de verdade; **carrinho Milk Run animado** circula da Sala B4 às Linhas A/B/C; acúmulo (blocking) e falta de material (starvation) visíveis nas esteiras; painel de **WIP e Lead Time (Lei de Little `W = WIP / λ`)** na simulação 8h. | `Kanban_FIFO_B4.csv` |
| **12** | B4 | `B4_SMED` *(Novo)* | `T13` | **Transferência da Visita ao Lab. de Plásticos (Setup de Máquina):** estação dedicada de troca rápida da Linha B (`150 s → ≤ 55 s`), separando Setup Interno × Externo com trava obrigatória NR-12; impacto direto no estado `SETUP` e na **Disponibilidade do OEE** do motor DES. | `SMED_Fluxo_B4.csv` |
| **13** | B4 | `B4_RESIDUOS` | `T14` | **Central Ambiental CONAMA 275 / NR-25 (Ala Leste S6B):** coletores rotulados + Dique Classe I + Logística Reversa KLT + 6 casos-armadilha de contaminação cruzada (ex.: estopa/plástico com óleo → Laranja NR-25). | Status `B4_RESIDUOS` no `.simlab` |
| **14** | B4 | *Analytics* | `T15` | **Dashboard Analytics Integrado:** gráficos reais ao vivo (`Pareto 80/20`, `Yamazumi Takt × Cycle`, `OEE D×P×Q`, `Gargalo`) gerados pelo motor DES para embasar a Matriz Impacto × Esforço e o 5W2H. | `Telemetria_Consolidada.csv` |
| **15** | B5 | `B5_SMART40` | `T16` | **Lab. Smart 4.0 (Ala Sul S5C):** bancada de sensores M18 + variáveis de instrumentação (`pressão`, `temperatura`, `nível`) + 3 regras CLP + 3 ciclos PDCA animando o **Robô 6-eixos** e ativando as telas **SCADA/OEE 3D reais** na planta (fim de telas estáticas decorativas). | Status `B5_SMART40` + SCADA ativo |
| **16** | B5 | `B5_CRISE` *(Novo)* | `T17` | **Failure Injection Docente (`Ctrl+Shift+P`):** o professor dispara ao vivo eventos de crise (falha sensor Linha B, atraso de rota Milk Run, sobretemperatura/LOTO), acionando torres Andon 3D + sirene espacial Web Audio e exigindo resposta coordenada no CCO. | Log de Resposta à Crise |
| **17** | B5 | `B5_AUDIT` | `T18` | **Auditoria Individual Anti-Cola:** sessão individual com `seed` única gerada pelo código do aprendiz (`A1–A5`), validação integrada das **9 estações** (`EPI`, `5S`, `B2_CONF`, `B2_POKAYOKE`, `B3_ERGO`, `S5A_LOTO`, `B4_KANBAN`, `B4_SMED`, `B4_RESIDUOS`, `B5_SMART40`), OEE final e selo `.simlab` v3 SHA-256 lido em lote por `docente-auditoria.html`. | `.simlab` v3 (SHA-256) |
| **18–20** | B5 | *Apoio Banca* | `T19`, `T20` | Modo apresentação/consulta de evidências (Antes × Depois, OEE, Pareto, Espaguete) + Sabatina dos Tubarões no Rádio JOTA. | Dossiê Consolidado AVA |

---

## 3. Arquitetura de Execução da Fase 2 (3 Ondas — 100% Gratuitas)

### Onda 1 — Realismo Visual, Variedade de Avatares e Áudio Espacial 3D
1. **Avatares Variados (Mixamo / Avaturn / GLB otimizado):**
   * Substituir a reutilização de um único boneco por **4 modelos distintos para as Chefias** (2 modelos femininos para **Fernanda** e **Helena**; 2 modelos masculinos para **Carlos** e **Roberto**) com animações `idle` suaves.
   * Adicionar **Seletor de Avatar do Aprendiz** na tela de entrada do simulador (mínimo 4 opções diversas) com calibração exata dos ossos `Spine2`/`Head` para eliminar qualquer *clipping* do colete refletivo, capacete e protetor auricular NR-06.
   * Inserir **operadores animados trabalhando** junto às Linhas A, B e C (postura de montagem/inspeção) para eliminar o aspecto de "fábrica vazia".
2. **Realismo de Fábrica (CC0 — R$ 0):**
   * Aplicar mapas PBR gratuitos (Poly Haven / AmbientCG, compactados `512px–1024px`) em piso epóxi industrial, paredes, aço escovado das esteiras, paletes de madeira e desvios 5S.
   * Adicionar **HDRI industrial 1K + cobertura/tesouras metálicas + luminárias suspensas** no galpão `68×44 m`.
   * Popular `modelosCustom` com GLBs CC0 leves (empilhadeira real nas Docas `S6A`, carrinho Milk Run, robô 6-eixos, estantes Flow-Rack detalhadas, bancada de sensores e painel LOTO 380V).
3. **Áudio Espacial Procedural (Web Audio API — zero arquivos pesados):**
   * Sons sintetizados/espaciais com botão `Mudo/Volume` no HUD: zumbido contínuo das esteiras, pulso pneumático de setup/robô, bip de ré na empilhadeira/Milk Run, zumbido elétrico NR-10 no Painel LOTO (que cessa ao travar o cadeado) e sirene Andon em falhas/crise.
   * Melhoria da síntese de voz do **Rádio JOTA** (escolha automática de vozes pt-BR femininas/masculinas compatíveis com Edge/Chrome).

### Onda 2 — Motor de Simulação a Eventos Discretos (`simEngine.js`) & Fluxo Físico
1. **PRNG Determinístico (`simulador/js/prng.js`):**
   * Algoritmo `xmur3` + `Mulberry32` inicializado por `seed` (`turma + squad + cenario`), garantindo reprodutibilidade em estudos de caso e variação anti-cola na Prova Individual (`ENC 17`).
2. **Motor DES (`simulador/js/simEngine.js`):**
   * Ciclo real de produção das Linhas A, B e C com estados finitos (`RUNNING`, `BLOCKED`, `STARVED`, `DOWN_FAIL`, `SETUP`, `LOTO_LOCKED`).
   * Parâmetros estocásticos reais: `cycleTime`, `MTBF`, `MTTR`, taxa de refugo Bernoulli, curva de fadiga do operador (conectada à `B3_ERGO`) e tempo de setup da Linha B (conectado à `B4_SMED`).
   * **Acoplamento Pedagógico Real:** corrigir desvios 5S, aprovar Poka-Yoke, ajustar ergonomia, configurar Kanban/Milk Run e otimizar SMED modificam de fato os parâmetros do motor DES — encerrando qualquer tabela fixa de resultados.
3. **Buffers Finitos & Logística Animada:**
   * Filas físicas visíveis nas entradas/saídas das esteiras (`blocking` quando jusante cheia, `starvation` quando montante vazia).
   * Animação física do **carrinho Milk Run** percorrendo a rota `Almoxarifado S3 → Linha A → Linha B → Linha C → S3` em janelas fixas, consumindo e repondo estantes Flow-Rack FIFO.

### Onda 3 — KPIs Industriais ao Vivo, Novos Cenários (`B4_SMED`, `B5_CRISE`) e `.simlab` v3
1. **Painéis 3D Reais + Drawer Analytics:**
   * Telas Andon/SCADA 3D desenhadas via `CanvasTexture` atualizada a cada 1 s com **OEE (`D×P×Q`)**, **Takt × Cycle**, **WIP**, **Lead Time (Lei de Little)** e **Linha Gargalo**.
   * Drawer de gráficos ao vivo (Pareto 80/20, gráfico Yamazumi de balanceamento e histórico OEE) usando biblioteca leve embarcada localmente (sem depender de CDN instável em sala).
2. **Novos Cenários e Painel Docente Avançado:**
   * **`B4_SMED` (`ENC 12`):** estação dedicada de troca rápida de molde/ferramental da Linha B (`150 s → ≤ 55 s`) espelhando a visita ao Lab. de Plásticos.
   * **`B5_CRISE` (`ENC 16`) + Failure Injection (`Ctrl+Shift+P`):** botões exclusivos do docente para injetar em tempo real falha de sensor na Linha B, atraso no Milk Run, lote NOK emergencial ou alarme térmico/LOTO.
3. **Contrato `.simlab` v3 & Consolidador Docente:**
   * Estender o pacote `.simlab` (retrocompatível com v2) incluindo `seed`, `oee`, `littleLaw`, `smedLinhaB`, `lotoOk`, `criseOk` e hash **SHA-256** verificado em lote no [docente-auditoria.html](../docente-auditoria.html).

---

## 4. Critérios de Aceitação Técnica antes do Início das Aulas (Jan/2027)

1. **Desempenho:** ≥ 45 FPS estáveis em notebook/PC de laboratório escolar (Intel UHD integrada) com todos os setores, operadores, PBR e áudio ativos.
2. **Offline / Estático:** 100% funcional via GitHub Pages ou servidor local estático, sem backend pago nem chaves expostas.
3. **Coerência Pedagógica Total:** Todos os 20 encontros do `Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx` executáveis ponta a ponta com 0 erros no `scripts/validate-project.mjs`.
4. **Conformidade LGPD:** Zero coleta de nome completo, CPF ou e-mail pessoal no simulador, nos CSVs ou nos arquivos `.simlab`.
