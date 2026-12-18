/* Catálogo Unificado dos 20 Templates AVA / PRAXIS ERP Industrial (PDF Corporativo + .xlsx/.docx) */
window.AVA_TEMPLATES = [
  {
    id: "T01",
    bloco: 1,
    encontro: "01",
    titulo: "Mapa de Riscos da Planta PRAXIS e Justificativa NR-06",
    tipo: "docx",
    arquivo: "arquivos/T01_Mapa_de_Riscos_e_EPIs.docx",
    resumo: "Planta Baixa 2D interativa (2 Galpões) com círculos proporcionais (5 grupos de riscos) + matriz EPC antes de EPI + validação NR-06.",
    special: "risk-map",
    allowSimlab: true,
    allowPhotos: false,
    campos: [
      { id: "riscos_setor", tipo: "table", label: "Matriz de Riscos por Setor da Planta PRAXIS (Perigo × Risco × EPC × EPI)", cols: ["Setor da Fábrica", "Grupo / Cor", "Intensidade (P/M/G)", "Perigo (Fonte) × Risco (Exposição)", "EPC Prioritário", "EPI (NR-06 / CA)"], rows: [
        ["Recepção SST / Vestiário / Hall EPIs", "", "", "", "", ""],
        ["Fase 1 · Injetora PA66 & Polímeros", "", "", "", "", ""],
        ["Fase 2 · Submontagem & Supermercado Kanban", "", "", "", "", ""],
        ["Fase 3 · Célula Robótica NR-12", "", "", "", "", ""],
        ["Manutenção / Subestação 380V (Fundos)", "", "", "", "", ""],
        ["Galpão 2 · Logística, Empilhadeiras & CONAMA", "", "", "", "", ""]
      ]},
      { id: "just_epi", tipo: "textarea", label: "Justificativa Técnica dos EPIs com CA Válido e Itens Descartados no Dispenser (NR-06)", placeholder: "Explique por que Óculos, Protetor Auricular e Botina com CA válido foram aprovados para circulação, por que boné/óculos riscado foram rejeitados e qual o papel dos EPIs específicos por setor..." }
    ]
  },
  {
    id: "T02",
    bloco: 1,
    encontro: "02",
    titulo: "Relatório Fotográfico 5S, NR-23 e NR-26 (Oficina SENAI × Fábrica Modelo)",
    tipo: "docx",
    arquivo: "arquivos/T02_Relatorio_Fotografico_5S.docx",
    resumo: "Auditoria combinada da Oficina Real SENAI (com fotos anexadas) contrastada com os 8 pontos exemplares da Fábrica Modelo 5S (PraxisVirtual).",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe fotos reais tiradas na Oficina/Laboratório do SENAI (ex.: 3 conformidades 5S e 3 oportunidades de melhoria).",
    campos: [
      { id: "conf_5s", tipo: "table", label: "Boas Práticas / Conformidades (Fábrica Modelo PRAXIS + Oficina SENAI)", cols: ["Local / Referência", "Senso 5S / Norma (NR-23/26)", "Por que é referência de conformidade?"], rows: [
        ["Hidrante & Rota de Fuga (G1)", "Seiton / NR-23", ""],
        ["Faixa Exclusiva AGV & Pedestres", "Seiton / NR-26", ""],
        ["Oficina SENAI — Conformidade 1", "", ""],
        ["Oficina SENAI — Conformidade 2", "", ""]
      ]},
      { id: "desvios_5s", tipo: "table", label: "Oportunidades de Melhoria Encontradas na Oficina Real SENAI", cols: ["Ponto / Foto Anexada", "Senso 5S / NR", "Impacto na Segurança/Fluxo", "Ação Corretiva e Sustentação (Shitsuke)"], rows: [
        ["", "", "", ""],
        ["", "", "", ""],
        ["", "", "", ""]
      ]}
    ]
  },
  {
    id: "T03",
    bloco: 1,
    encontro: "03",
    titulo: "Folha de Verificação de Paradas, Diagrama Espaguete e OEE Inicial (Antes)",
    tipo: "xlsx",
    arquivo: "arquivos/T03_Folha_Verificacao_Paradas.xlsx",
    resumo: "Apontamento cronometrado das paradas nas Fases 1, 2 e 3 do PV-400 + importação de Paradas_Antes.csv + análise de Espaguete e 7+1 Desperdícios.",
    special: "stops-antes",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe a imagem 'Espaguete_Antes.png' exportada do PraxisVirtual ou print do Painel Analytics [O].",
    campos: [
      { id: "apontamentos", tipo: "table", label: "Apontamento de Paradas da Rodada Antes (Fases 1, 2 e 3 · PV-400)", cols: ["Minuto", "Fase / Linha", "Categoria da Parada", "Tempo (s)", "Desperdício Lean (7+1) / Observação"], rows: [
        ["0:20", "Fase 1 (Linha A)", "Desabastecimento", "130", ""],
        ["0:55", "Fase 2 (Linha B)", "Obstrucao_5S", "110", ""],
        ["1:35", "Fase 3 (Linha C)", "Desabastecimento", "120", ""],
        ["2:20", "Fase 1 (Linha A)", "Peca_Fora_Especificacao", "60", ""],
        ["3:10", "Fase 1 (Injetora)", "Setup_Lento", "150", ""],
        ["", "", "", "", ""]
      ]},
      { id: "espaguete_obs", tipo: "textarea", label: "Análise do Diagrama Espaguete [T], OEE Inicial e 7+1 Desperdícios Lean", placeholder: "Informe a distância percorrida (m), OEE inicial (D×P×Q), linha gargalo observada no Analytics [O] e os desperdícios predominantes..." }
    ]
  },
  {
    id: "T04",
    bloco: 1,
    encontro: "04",
    titulo: "Planilha e Gráfico de Pareto (80/20) + Comparativo Antes × Depois",
    tipo: "xlsx",
    arquivo: "arquivos/T04_Planilha_Pareto_80_20.xlsx",
    resumo: "Importe os CSVs (Antes e Depois) do PraxisVirtual, visualize o Gráfico de Pareto 80/20 em tempo real e comprove redução ≥ 30%.",
    special: "pareto",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe o 'Espaguete_Depois.png' para comparar a rota com a Rodada Antes.",
    campos: [
      { id: "conclusao_pareto", tipo: "textarea", label: "Conclusão Técnica — Regra 80/20, EPIs Utilizados e Comprovação da Meta ≥ 30%", placeholder: "Quais categorias concentraram ~80% do tempo parado? Qual foi a redução % comprovada na Rodada Depois e o ganho no OEE?" }
    ]
  },
  {
    id: "T05",
    bloco: 1,
    encontro: "04",
    titulo: "APR de Intervenção Operacional e Ficha Técnica SP1",
    tipo: "docx",
    arquivo: "arquivos/T05_APR_Abastecimento.docx",
    resumo: "Análise Preliminar de Risco antes das intervenções da Rodada Depois (incluindo EPIs específicos NR-10/CONAMA) + síntese SP1.",
    allowSimlab: true,
    campos: [
      { id: "apr_rows", tipo: "table", label: "Matriz de Análise Preliminar de Risco (APR) — Pré-Intervenção", cols: ["Etapa / Ponto de Intervenção", "Perigo", "Risco / Dano", "Severidade", "Medidas de Controle (EPC / Adm. / EPI Específico)"], rows: [
        ["Inspeção de rota de fuga e hidrante (NR-23)", "", "", "", ""],
        ["Contenção/limpeza de óleo no piso (CONAMA)", "", "", "", ""],
        ["Movimentação de carrinhos e abastecimento (NR-11)", "", "", "", ""],
        ["Proteção de cabos/eletrocalhas (NR-10)", "", "", "", ""],
        ["Segregação de resíduos industriais (NR-25)", "", "", "", ""]
      ]},
      { id: "sp1_resumo", tipo: "textarea", label: "Síntese da Ficha Técnica SP1 (Antes × Depois — Fechamento Bloco 1)", placeholder: "Registre tempo parado Antes (s) × Depois (s), redução %, distância Antes × Depois (m), OEE e aprendizados do Bloco 1..." }
    ]
  },
  {
    id: "T06",
    bloco: 2,
    encontro: "05",
    titulo: "Conferência Documental dos 6 Lotes (PV-400), Materiais e RNC",
    tipo: "docx",
    arquivo: "arquivos/T06_Pacote_OPs_e_RNC.docx",
    resumo: "Confronto OP-2026-408 (PV-400 Rev. 03 | M6×20 Aço SAE 1020 | PA66) × 6 lotes recebidos + classificação de materiais + RNC.",
    special: "rnc-import",
    allowSimlab: true,
    campos: [
      { id: "op_lotes", tipo: "table", label: "Auditoria dos 6 Lotes do Atuador PV-400 (OP-2026-408 | Rev. 03 | M6×20 Aço | PA66 | 120 un)", cols: ["Lote", "Dados da Etiqueta / Amostra", "Classe Material (Ferroso/Não-F/Polím.)", "Decisão (Liberar/Quarentena)", "Divergência Encontrada"], rows: [
        ["Lote 01", "CJ-410 | Rev. 03 | L-882 | M6×20 Aço SAE 1020 | 120 un | Íntegra", "", "", ""],
        ["Lote 02", "CJ-410 | Rev. 02 (Obsoleta) | L-882 | M6×20 Aço | 120 un", "", "", ""],
        ["Lote 03", "Sem etiqueta de lote/revisão | Caixa avariada | 120 un", "", "", ""],
        ["Lote 04", "FIX-M8 | Rev. 03 | L-882 | Parafuso M8×20 Aço | 120 un", "", "", ""],
        ["Lote 05", "SUP-AL | Rev. 03 | L-882 | Suporte Alumínio (vs PA66)", "", "", ""],
        ["Lote 06", "CJ-410 | Rev. 03 | L-883 | Carcaça PA66 | 120 un | Val. 12/2027", "", "", ""]
      ]},
      { id: "rnc_just", tipo: "textarea", label: "Registro de Não Conformidade (RNC) e Posicionamento Ético Frente à Pressão de Produção", placeholder: "Descreva os lotes segregados na Gaiola de Quarentena, o impacto na qualidade do PV-400 e o argumento técnico usado diante da cobrança do Supervisor Carlos..." }
    ]
  },
  {
    id: "T07",
    bloco: 2,
    encontro: "06",
    titulo: "Folha de Inspeção Visual por Atributos, Amostra-Padrão e Quarentena",
    tipo: "docx",
    arquivo: "arquivos/T07_Folha_Inspecao_Atributos_Quarentena.docx",
    resumo: "Triagem visual na Oficina SENAI com Amostra-Padrão (Golden Sample) + alinhamento com Qualidade/Retrabalho da Planta PRAXIS.",
    allowSimlab: false,
    allowPhotos: true,
    photoHint: "Anexe foto da Amostra-Padrão (OK × NOK) ou da bancada de triagem da Oficina SENAI.",
    campos: [
      { id: "triagem", tipo: "table", label: "Inspeção Visual por Atributos (Critérios Objetivos entre Turnos)", cols: ["Atributo Avaliado", "Critério Padrão OK", "Critério Objetivo NOK", "Qtd OK", "Qtd NOK"], rows: [
        ["Superfície (rebarbas, riscos, empeno)", "", "", "", ""],
        ["Cor / Acabamento / Identificação", "", "", "", ""],
        ["Mistura de componentes / fixadores", "", "", "", ""],
        ["Integridade da embalagem / etiqueta", "", "", "", ""]
      ]},
      { id: "etiqueta_quar", tipo: "textarea", label: "Dados da Etiqueta Vermelha de Quarentena, Destino (Retrabalho/Descarte) e NR-11/NR-12", placeholder: "Informe código do lote, quantidade segregada, defeito objetivo verificado no teste cruzado entre turnos e cuidados NR-11/NR-12 na bancada..." }
    ]
  },
  {
    id: "T08",
    bloco: 2,
    encontro: "07",
    titulo: "Dossiê CSI Chão de Fábrica — Ishikawa (6M) e 5 Porquês",
    tipo: "docx",
    arquivo: "arquivos/T08_Dossie_CSI_Ishikawa_5Porques.docx",
    resumo: "Investigação de causa raiz em campo (entrevistas 3D com Roberto, Helena e Carlos + Analytics [O]), Diagrama Ishikawa 6M e cadeia 5 Porquês.",
    allowSimlab: false,
    campos: [
      { id: "csi_pistas", tipo: "table", label: "Pistas Coletadas nas Entrevistas 3D na Planta PRAXIS (Fase 2 · Qualidade · DDS)", cols: ["Testemunha / Setor", "Evidência Factual Relatada / Observada"], rows: [
        ["Roberto (Sala DDS / 2º Turno)", ""],
        ["Helena (Sala de Qualidade / Recebimento)", ""],
        ["Carlos (Supervisor / Fase 2 Submontagem)", ""],
        ["Painel Analytics [O] (Refugo & Paradas)", ""]
      ]},
      { id: "ishikawa", tipo: "table", label: "Diagrama de Ishikawa (6M) — Efeito: Lotes PV-400 Devolvidos por Montagem Invertida / Mistura", cols: ["M (Categoria)", "Causas Prováveis Baseadas em Fatos (Sem Achismos)"], rows: [
        ["Método", ""], ["Máquina / Dispositivo", ""], ["Material", ""],
        ["Mão de Obra", ""], ["Meio Ambiente", ""], ["Medição / Inspeção", ""]
      ]},
      { id: "cinco_porques", tipo: "table", label: "Cadeia dos 5 Porquês até a Causa Raiz Sistêmica (Sem Culpar o Operador)", cols: ["Nível", "Por quê? (Baseado em Evidências)"], rows: [
        ["1º Por quê?", ""], ["2º Por quê?", ""], ["3º Por quê?", ""], ["4º Por quê?", ""], ["5º Por quê? (Causa Raiz)", ""], ["Contramedida Bloqueadora (Poka-Yoke)", ""]
      ]}
    ]
  },
  {
    id: "T09",
    bloco: 2,
    encontro: "08",
    titulo: "Ficha Técnica SP2 — Dispositivo Poka-Yoke e Gestão Visual",
    tipo: "docx",
    arquivo: "arquivos/T09_Ficha_Tecnica_PokaYoke.docx",
    resumo: "Especificação do protótipo físico Poka-Yoke construído em sala + Teste de Estresse Cruzado + validação 0% escape em B2_POKAYOKE.",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe fotos do seu protótipo físico Poka-Yoke construído em sala de aula!",
    campos: [
      { id: "pk_spec", tipo: "textarea", label: "Especificação do Poka-Yoke (Controle × Advertência) e Gestão Visual na Fase 2", placeholder: "Explique como o dispositivo impede fisicamente a montagem invertida ou mistura de peças do PV-400, materiais utilizados, custo estimado e gestão visual OK/NOK..." },
      { id: "pk_teste", tipo: "table", label: "Resultados do Teste de Estresse Cruzado e Ensaio na Bancada PraxisVirtual", cols: ["Ensaio", "Tentativas de Erro Forçado", "Erros Bloqueados", "Ajustes Realizados"], rows: [
        ["Protótipo físico em bancada (Teste Cruzado)", "", "", ""],
        ["Bancada Poka-Yoke PraxisVirtual (10 peças — 0% escape)", "", "", ""]
      ]}
    ]
  },
  {
    id: "T10",
    bloco: 3,
    encontro: "09",
    titulo: "Relatório Ergonômico (NR-11/NR-17) e Checklist de Turno (CNV)",
    tipo: "docx",
    arquivo: "arquivos/T10_Relatorio_Ergonomia_e_Checklist_Turno_CNV.docx",
    resumo: "Adequação NR-11/NR-17 na Fase 2 (meta ≥ 30% dentro de R$ 3.500) + vivência com carrinhos [E] + Checklist Padrão de Turno e CNV na Sala DDS.",
    allowSimlab: true,
    campos: [
      { id: "ergo_tab", tipo: "table", label: "Intervenções Ergonômicas NR-11 / NR-17 (Fase 2 · Linha B Submontagem)", cols: ["Fator Ergonômico", "Antes (Posto Baixo)", "Adequação Aplicada", "Custo (R$) / Redução %"], rows: [
        ["Altura de trabalho (Zona Neutra 90–102 cm)", "", "", ""],
        ["Limite de carga manual (≤ 20 kg)", "", "", ""],
        ["Movimentação auxiliar (Carrinho / Paleteira)", "", "", ""]
      ]},
      { id: "cnv_texto", tipo: "textarea", label: "Checklist Padrão de Passagem de Turno (1 → 2) e Roteiro CNV (Roberto / RH Camila)", placeholder: "Liste pendências objetivas de SST, qualidade e produção e redija sua fala usando Observação, Sentimento, Necessidade e Pedido (CNV)..." }
    ]
  },
  {
    id: "T11",
    bloco: 3,
    encontro: "10",
    titulo: "Ata do Júri Simulado (Ética, NR-10/NR-12) e Protocolo LOTO 380V (SP3)",
    tipo: "docx",
    arquivo: "arquivos/T11_Ata_Veredito_Juri_e_SP3.docx",
    resumo: "Registro dos 4 passos LOTO na Subestação Externa 380V (com Luva NR-10) + qualificação de imprudência, imperícia e negligência + Ata do Júri.",
    allowSimlab: true,
    campos: [
      { id: "loto_passos", tipo: "table", label: "Conferência dos 4 Passos de Energia Zero (LOTO — Subestação Externa 380V)", cols: ["Ordem", "Etapa Executada no Painel 380V", "EPI / Trava NR-10 / NR-12"], rows: [
        ["Passo 1", "", ""], ["Passo 2", "", ""], ["Passo 3", "", ""], ["Passo 4", "", ""]
      ]},
      { id: "juri_conc", tipo: "table", label: "Fundamentação Técnico-Legal do Acidente (Parecer Perita Fernanda)", cols: ["Conceito", "Aplicação no Caso do Júri", "Normas (NR-01 / NR-10 / NR-12 / CAT)"], rows: [
        ["Imprudência", "", ""], ["Imperícia", "", ""], ["Negligência", "", ""]
      ]},
      { id: "veredito", tipo: "textarea", label: "Veredito do Júri e Protocolo Preventivo Anti-Burla / Direito de Recusa (SP3)", placeholder: "Registre responsabilidades apuradas, medidas técnicas invioláveis NR-12/LOTO e como acionar o Direito de Recusa (NR-01) sob pressão por meta..." }
    ]
  },
  {
    id: "T12",
    bloco: 4,
    encontro: "11",
    titulo: "Fábrica Puxada — Dinâmica Kanban, Supermercado FIFO, Milk Run e Lei de Little",
    tipo: "xlsx",
    arquivo: "arquivos/T12_Dinamica_Fabrica_Puxada_Kanban_FIFO.xlsx",
    resumo: "Calculadora ao vivo Empurrado × Puxado (Lei de Little) + dimensionamento FIFO/Kanban/Milk Run no Galpão 2 Logística + prática NR-11.",
    special: "fabrica-puxada",
    allowSimlab: true,
    campos: [
      { id: "fifo_cfg", tipo: "table", label: "Dimensionamento do Supermercado FIFO, e-Kanban e Milk Run (Galpão 2 → Fases 1–3)", cols: ["Setor / Fase PV-400", "Endereço FIFO (Rua-Mód-Nív)", "Cartões Kanban", "Ponto Pedido (Amarelo)", "Janela Milk Run / AGV (min)"], rows: [
        ["Fase 1 — Injetora PA66", "R01-M01-N01", "3", "1", "15"],
        ["Fase 2 — Supermercado Submontagem", "R02-M01-N01", "3", "2", "15"],
        ["Fase 3 — Embalagem & Paletização", "R03-M01-N01", "2", "1", "15"]
      ]},
      { id: "km_analise", tipo: "textarea", label: "Análise Lean (Empurrado × Puxado, Lei de Little, Galpão 2 & Empilhadeira NR-11)", placeholder: "Compare WIP, Lead Time (W = WIP / λ), rupturas na simulação de 8h (Kanban_FIFO_B4.csv) e os cuidados NR-11 observados na operação do Galpão 2..." }
    ]
  },
  {
    id: "T13",
    bloco: 4,
    encontro: "12",
    titulo: "Relatório Lab. Plásticos — Cronoanálise Real de Setup e SMED na Injetora PA66",
    tipo: "docx",
    arquivo: "arquivos/T13_Relatorio_Lab_Plasticos_Setup_SMED.docx",
    resumo: "Cronoanálise do setup real no Lab. de Plásticos SENAI + aplicação SMED na Fase 1 · Injetora PA66 & Talha 3D (150 s → ≤ 55 s com NR-12).",
    special: "smed-setup",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe foto da visita técnica ao Laboratório de Plásticos (quando permitida) ou print da troca de molde na Talha SMED 3D.",
    campos: [
      { id: "visita_setup", tipo: "table", label: "Cronoanálise Real do Setup de Injetora — Laboratório de Plásticos (SENAI)", cols: ["Etapa Observada (Troca/Preparação de Molde)", "Tempo Real (s)", "Classificação Atual", "Ação SMED (Externar / Engate Rápido + NR-12)", "Tempo Projetado (s)"], rows: [
        ["Separação prévia de molde, ferramentas e resina PA66", "", "Interno", "", ""],
        ["Parada segura, bloqueio NR-12 e verificação térmica", "", "Interno", "", ""],
        ["Retirada do molde anterior com talha e limpeza", "", "Interno", "", ""],
        ["Posicionamento, fixação e conexões do novo molde", "", "Interno", "", ""],
        ["Ajuste de parâmetros (temp./ciclo) e purga", "", "Interno", "", ""],
        ["Inspeção da 1ª peça PV-400 aprovada e liberação", "", "Interno", "", ""]
      ]},
      { id: "smed_linhab", tipo: "textarea", label: "Transferência SMED para a Fase 1 · Injetora PA66 + Talha 3D (150 s → ≤ 55 s) & Ferramentaria", placeholder: "Descreva como o pré-aquecimento externo na Ferramentaria, a Talha SMED e os engates rápidos reduziram o setup sem violar a Porta NR-12, e o impacto na Disponibilidade do OEE..." }
    ]
  },
  {
    id: "T14",
    bloco: 4,
    encontro: "13",
    titulo: "Registro CONAMA 275 / NR-25 e Roteiro Rádio da Fábrica",
    tipo: "docx",
    arquivo: "arquivos/T14_Roteiro_Radio_Fabrica_e_CONAMA275.docx",
    resumo: "Segregação na Central Ambiental do Galpão 2 (com Respirador PFF2 + Luva Química), combate à contaminação cruzada e Roteiro de Mídia (2 min).",
    allowSimlab: true,
    campos: [
      { id: "conama_tab", tipo: "table", label: "Matriz CONAMA 275 / NR-25 e Logística Reversa (Galpão 2)", cols: ["Resíduo Industrial", "Cor / Classe", "Risco de Contaminação Cruzada", "Destino / Logística Reversa"], rows: [
        ["Papelão limpo (embalagens)", "", "", ""],
        ["Aparas/borras de PA66 limpas (Moagem)", "", "", ""],
        ["Sucata metálica (aço/alumínio)", "", "", ""],
        ["Estopa ou embalagem com óleo (NR-25)", "", "", ""],
        ["Caixas KLT e Euro-Paletes retornáveis", "", "", ""]
      ]},
      { id: "roteiro_radio", tipo: "textarea", label: "Roteiro do Episódio 'Rádio da Fábrica / Dica de Turno' (1m30s–2m00s)", placeholder: "Escreva: Abertura (0:00-0:20) | Problema real (0:20-0:55) | Regra CONAMA 275/5Rs (0:55-1:35) | Chamada à ação para o turno (1:35-2:00)..." }
    ]
  },
  {
    id: "T15",
    bloco: 4,
    encontro: "14",
    titulo: "SIPOC (PV-400), Priorização Orçamentária (R$ 5.000) e Plano 5W2H",
    tipo: "xlsx",
    arquivo: "arquivos/T15_SIPOC_ImpactoEsforco_5W2H.xlsx",
    resumo: "Mapeamento SIPOC ponta a ponta do PV-400 + consulta ao Mezanino 2º Andar (PCP, Financeiro, Marketing) + trava de teto R$ 5.000 + 5W2H.",
    special: "budget-5w2h",
    allowSimlab: true,
    campos: [
      { id: "sipoc_resumo", tipo: "table", label: "Mapeamento SIPOC do Fluxo Produtivo do Atuador PV-400", cols: ["Suppliers (Fornecedores)", "Inputs (Entradas)", "Process (Etapas Fases 1–3)", "Outputs (Saídas)", "Customers (Clientes / OTIF)"], rows: [
        ["", "", "", "", ""],
        ["", "", "", "", ""],
        ["", "", "", "", ""]
      ]},
      { id: "mezanino_parecer", tipo: "textarea", label: "Alinhamento Corporativo no Mezanino 2º Andar (Juliana PCP · Patrícia Financeiro · Lucas Marketing)", placeholder: "Registre os indicadores de OEE/gargalo (PCP), a justificativa de retorno dentro do teto de R$ 5.000 (Financeiro) e o impacto na entrega ao cliente (Marketing)..." }
    ]
  },
  {
    id: "T16",
    bloco: 5,
    encontro: "15",
    titulo: "Relatório Lab. Smart 4.0 — Instrumentação, Sensores, CLP, Andon e LGPD",
    tipo: "docx",
    arquivo: "arquivos/T16_Relatorio_Smart40_Sensores_CLP.docx",
    resumo: "Mapeamento da visita ao Lab. Smart 4.0 SENAI + Sala de Instrumentação & CCO 4.0 (B5_SMART40) + 3 ciclos PDCA + política LGPD.",
    allowSimlab: true,
    campos: [
      { id: "smart_tab", tipo: "table", label: "Tecnologias 4.0 Observadas no Lab. Smart 4.0 → Aplicação na Planta PRAXIS", cols: ["Componente / Instrumento", "Princípio de Funcionamento", "Onde Atua na Planta PV-400", "Ganho Operacional"], rows: [
        ["Sensor Indutivo (M18)", "", "", ""],
        ["Sensor Óptico / Capacitivo", "", "", ""],
        ["Instrumentação (Pressão/Temp./4–20 mA)", "", "", ""],
        ["CLP + Robô 6-Eixos (Fase 3)", "", "", ""],
        ["Painel SCADA / Torre Andon 4.0", "", "", ""]
      ]},
      { id: "smart_lgpd", tipo: "textarea", label: "Lógica CLP → Andon (3 Ciclos PDCA), Diagnóstico IA PraxisOS e Diretrizes LGPD", placeholder: "Explique os gatilhos Verde/Amarelo/Vermelho, o diagnóstico do Copiloto IA e por que dashboards e arquivos .simlab usam códigos anônimos (LGPD)..." }
    ]
  },
  {
    id: "T17",
    bloco: 5,
    encontro: "16",
    titulo: "Diário da Crise Total (CCO) e POP Visual Acessível (NBR 9050)",
    tipo: "docx",
    arquivo: "arquivos/T17_Diario_Crise_e_POP_Acessivel_NBR9050.docx",
    resumo: "Contenção das 3 falhas simultâneas (Subestação 380V + Smart 4.0 + Kanban G2) + POP Visual Inclusivo de 1 página (ABNT NBR 9050 / Lei 13.146).",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe foto ou print do seu POP Visual desenhado/diagramado em alto contraste.",
    campos: [
      { id: "crise_tab", tipo: "table", label: "Diário de Bordo — Simulado de Crise Total no CCO 4.0", cols: ["Alerta Simultâneo", "Setor & EPI Exigido", "Ordem de Prioridade / Ação Executada", "Norma Preservada"], rows: [
        ["Sobretemperatura / Alarme Elétrico", "Subestação Externa 380V (Luva NR-10)", "", ""],
        ["Falha Sensor / CLP na Linha", "CCO 4.0 / Lab. Smart 4.0", "", ""],
        ["Ruptura de Abastecimento Milk Run", "Galpão 2 Kanban (Capacete+Colete NR-11)", "", ""]
      ]},
      { id: "pop_passos", tipo: "table", label: "POP Visual Acessível de 1 Página (ABNT NBR 9050 / Lei 13.146/2015)", cols: ["Passo", "Pictograma / Cor Alto Contraste", "Instrução Curta (Verbo no Infinitivo)", "Recurso de Acessibilidade (PcD / Áudio / Altura)"], rows: [
        ["01", "EPI Obrigatório (Azul)", "", ""],
        ["02", "Conferência de Segurança (Amarelo)", "", ""],
        ["03", "Operação Padrão (Verde)", "", ""],
        ["04", "Emergência / Bloqueio (Vermelho)", "", ""]
      ]},
      { id: "pop_teste", tipo: "textarea", label: "Resultado do Teste de Usabilidade Cruzado (< 2 min) e Validação com Roberto", placeholder: "Quem testou o POP? Conseguiu executar com autonomia em menos de 2 minutos? Quais ajustes de contraste, fonte ou pictograma foram aplicados?" }
    ]
  },
  {
    id: "T18",
    bloco: 5,
    encontro: "17",
    titulo: "Relatório Individual — Prova Prática Auditoria PraxisVirtual (C1 a C6)",
    tipo: "docx",
    arquivo: "arquivos/T18_Relatorio_Individual_Auditoria_C1_C6.docx",
    resumo: "Importação do .simlab v3 SHA-256 individual (seed anti-cola) + justificativa técnica rigorosa de cada Critério Crítico (C1 a C6).",
    allowSimlab: true,
    campos: [
      { id: "audit_tab", tipo: "table", label: "Justificativa Técnica Individual das Decisões (Critérios Críticos C1 a C6)", cols: ["Critério Crítico MSEP", "Ação Executada no Circuito B5_AUDIT", "Base Normativa / Resultado Obtido"], rows: [
        ["C1 — SST / EPIs por Setor / 5S / NR-17 / LOTO 380V", "", ""],
        ["C2 — Conferência 6 Lotes PV-400 / Quarentena / Poka-Yoke", "", ""],
        ["C3 — Fluxo Kanban-FIFO (G2) / SMED Injetora PA66 (≤ 55 s)", "", ""],
        ["C4 — Segregação CONAMA 275 / NR-25 & Logística Reversa", "", ""],
        ["C5 — Sensores, Instrumentação, CLP & 3 Ciclos PDCA (4.0)", "", ""],
        ["C6 — Ética, Encerramento de Turno NR-06 e SHA-256 Íntegro", "", ""]
      ]},
      { id: "rec_obs", tipo: "textarea", label: "Autoanálise Pós-Prova & Plano de Recuperação Paralela (se aplicável)", placeholder: "Qual estação exigiu maior rigor técnico? Se houve alguma pendência em C1–C6, descreva o ajuste técnico realizado..." }
    ]
  },
  {
    id: "T19",
    bloco: 5,
    encontro: "18",
    encontrosExtras: ["19"],
    titulo: "Canvas Hackathon Inova+, Protótipo e Blindagem Sabatina (ENC 18 & 19)",
    tipo: "docx",
    arquivo: "arquivos/T19_Canvas_Hackathon_e_Viabilidade.docx",
    resumo: "Canvas da inovação industrial + fotos do protótipo/prints 3D (ENC 18) + roteiro do vídeo Pitch (2–3 min) e respostas da Sabatina dos Tubarões (ENC 19).",
    allowSimlab: false,
    allowPhotos: true,
    photoHint: "Anexe fotos do protótipo físico/digital do Hackathon Inova+ e prints do setor-alvo na Planta PRAXIS!",
    campos: [
      { id: "canvas_tab", tipo: "table", label: "Parte 1 (ENC 18) — Canvas Hackathon Inova+ & Análise de Viabilidade", cols: ["Bloco do Canvas", "Definição Técnica com Base em Dados"], rows: [
        ["1. Dor / Problema Real (com dados Antes × Depois)", ""],
        ["2. Solução Inovadora Proposta", ""],
        ["3. Protótipo Tangível (Físico ou Digital)", ""],
        ["4. Ganho Operacional Mensurável (OEE / Tempo / Segurança)", ""],
        ["5. Custo Estimado, Payback e Viabilidade (Validação Financeiro)", ""],
        ["6. Conformidade com NRs, NBR 9050 e Sustentabilidade", ""]
      ]},
      { id: "pitch_roteiro", tipo: "textarea", label: "Parte 2 (ENC 19) — Roteiro do Vídeo/Podcast Demonstrativo (2 a 3 min)", placeholder: "Estruture: Gancho & Dor real (0:00–0:40) → Demonstração do Protótipo + Cenas 3D (0:40–1:50) → Ganho Quantitativo & Payback (1:50–2:40) → Fechamento (2:40–3:00)..." },
      { id: "sabatina_prep", tipo: "textarea", label: "Parte 3 (ENC 19) — Respostas Blindadas da Sabatina dos Tubarões", placeholder: "Registre as 3 objeções difíceis recebidas (custo/payback, adesão do 3º turno, riscos NR) e suas respostas fundamentadas..." }
    ]
  },
  {
    id: "T20",
    bloco: 5,
    encontro: "20",
    titulo: "Dossiê Operacional Consolidado, Autoavaliação (CS1–CS8) e Portfólio",
    tipo: "docx",
    arquivo: "arquivos/T20_Dossie_Consolidado_Autoavaliacao_Portfolio.docx",
    resumo: "Fechamento da UC (80h): conferência dos 5 Blocos no AVA, autoavaliação socioemocional CS1–CS8 e resumo profissional pronto para Currículo/LinkedIn.",
    allowSimlab: true,
    campos: [
      { id: "dossie_check", tipo: "table", label: "Conferência do Dossiê Operacional Consolidado (Blocos 1 a 5)", cols: ["Bloco", "Principais Ferramentas Dominadas", "Indicador / Ganho Comprovado", "Status AVA"], rows: [
        ["Bloco 1 (ENC 01–04)", "NR-06, Mapa de Riscos, 5S, Espaguete, Pareto 80/20, APR", "", ""],
        ["Bloco 2 (ENC 05–08)", "OP×Lote PV-400, RNC, Quarentena, Ishikawa 6M, 5 Porquês, Poka-Yoke", "", ""],
        ["Bloco 3 (ENC 09–10)", "Ergonomia NR-17, Passagem de Turno CNV, LOTO 380V, Ética/Júri", "", ""],
        ["Bloco 4 (ENC 11–14)", "Kanban/FIFO, Lei de Little, SMED Injetora PA66, CONAMA 275, SIPOC/5W2H", "", ""],
        ["Bloco 5 (ENC 15–20)", "Smart 4.0/CLP/LGPD, Crise CCO, POP NBR 9050, Auditoria C1–C6, Hackathon", "", ""]
      ]},
      { id: "autoaval", tipo: "table", label: "Autoavaliação Socioemocional (CS1–CS8)", cols: ["Competência Socioemocional", "Nota (1 a 5)", "Evidência Prática da Minha Trajetória na UC"], rows: [
        ["Comunicação assertiva, escuta ativa e CNV (CS2/CS5)", "", ""],
        ["Autogestão, disciplina operacional e gestão do tempo (CS8)", "", ""],
        ["Ética, segurança em 1º lugar e postura crítica (CS6/CS7)", "", ""],
        ["Proatividade, criatividade e resolução de problemas (CS4)", "", ""]
      ]},
      { id: "portfolio_txt", tipo: "textarea", label: "Resumo Profissional para Currículo / LinkedIn / Portfólio Técnico (4–6 linhas)", placeholder: "Sintetize sua experiência prática na Planta PRAXIS (PV-400), ferramentas Lean/Qualidade/SST/4.0 aplicadas e resultados quantitativos conquistados..." }
    ]
  }
];
