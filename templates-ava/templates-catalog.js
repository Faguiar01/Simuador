/* Catálogo Unificado dos 20 Templates AVA (HTML Interativo/PDF + .xlsx/.docx) */
window.AVA_TEMPLATES = [
  {
    id: "T01",
    bloco: 1,
    encontro: "01",
    titulo: "Mapa de Riscos da Planta e Justificativa NR-06",
    tipo: "docx",
    arquivo: "arquivos/T01_Mapa_de_Riscos_e_EPIs.docx",
    resumo: "Planta Baixa 2D interativa com círculos proporcionais (5 grupos de riscos) + tabela EPC antes de EPI.",
    special: "risk-map",
    campos: [
      { id: "riscos_setor", tipo: "table", label: "Matriz de Riscos por Setor (Perigo × Risco × EPC × EPI)", cols: ["Setor", "Grupo/Cor", "Intensidade (P/M/G)", "Perigo vs Risco", "EPC Prioritário", "EPI (NR-06)"], rows: [
        ["Vestiário / Acesso B1", "", "", "", "", ""],
        ["Linha de Montagem A", "", "", "", "", ""],
        ["Linha de Montagem B", "", "", "", "", ""],
        ["Linha de Montagem C", "", "", "", "", ""],
        ["Corredores / Hidrantes", "", "", "", "", ""]
      ]},
      { id: "just_epi", tipo: "textarea", label: "Justificativa Técnica dos 3 EPIs com CA Válido e Itens Descartados (NR-06)", placeholder: "Explique por que calçado, óculos e protetor com CA válido foram aprovados e por que itens avariados/boné foram rejeitados..." }
    ]
  },
  {
    id: "T02",
    bloco: 1,
    encontro: "02",
    titulo: "Relatório Fotográfico 5S, NR-23 e NR-26",
    tipo: "docx",
    arquivo: "arquivos/T02_Relatorio_Fotografico_5S.docx",
    resumo: "Auditoria combinada da oficina real SENAI (3 conformidades + 3 melhorias) e dos 8 pontos do PraxisVirtual.",
    campos: [
      { id: "conf_5s", tipo: "table", label: "Conformidades Observadas na Oficina SENAI (Mínimo 3)", cols: ["Local / Foto", "Senso 5S / Norma", "Por que é boa prática?"], rows: [["", "", ""], ["", "", ""], ["", "", ""]] },
      { id: "desvios_5s", tipo: "table", label: "Desvios e Propostas Práticas (Oficina + PraxisVirtual B1_5S)", cols: ["Ponto / Evidência", "Senso 5S / NR", "Impacto", "Ação Corretiva Proposta"], rows: [["", "", "", ""], ["", "", "", ""], ["", "", "", ""], ["", "", "", ""]] }
    ]
  },
  {
    id: "T03",
    bloco: 1,
    encontro: "03",
    titulo: "Folha de Verificação de Paradas (Antes)",
    tipo: "xlsx",
    arquivo: "arquivos/T03_Folha_Verificacao_Paradas.xlsx",
    resumo: "Planilha de apontamento cronometrado das Linhas A, B e C com soma automática por categoria de parada.",
    campos: [
      { id: "apontamentos", tipo: "table", label: "Apontamento de Paradas da Rodada Antes", cols: ["Minuto", "Linha (A/B/C)", "Categoria", "Tempo (s)", "Observação de Campo"], rows: [
        ["0:20", "Linha_A", "Desabastecimento", "130", ""],
        ["0:55", "Linha_B", "Obstrucao_5S", "110", ""],
        ["1:35", "Linha_C", "Desabastecimento", "120", ""],
        ["2:20", "Linha_A", "Peca_Fora_Especificacao", "60", ""],
        ["3:10", "Linha_B", "Setup_Lento", "150", ""],
        ["", "", "", "", ""]
      ]},
      { id: "espaguete_obs", tipo: "textarea", label: "Análise do Diagrama Espaguete (Antes)", placeholder: "Registre a distância total percorrida (m) e os principais desperdícios de movimentação observados..." }
    ]
  },
  {
    id: "T04",
    bloco: 1,
    encontro: "04",
    titulo: "Planilha e Gráfico de Pareto (80/20)",
    tipo: "xlsx",
    arquivo: "arquivos/T04_Planilha_Pareto_80_20.xlsx",
    resumo: "Importe o CSV do PraxisVirtual (Antes e Depois), calcule % acumulado, visualize o Pareto 80/20 e valide a meta >= 30%.",
    special: "pareto",
    campos: [
      { id: "conclusao_pareto", tipo: "textarea", label: "Conclusão Técnica do Squad (Regra 80/20 e Meta >= 30%)", placeholder: "Quais causas concentram os 80% críticos das paradas e qual foi o ganho comprovado na Rodada Depois?" }
    ]
  },
  {
    id: "T05",
    bloco: 1,
    encontro: "04",
    titulo: "APR de Abastecimento e Ficha Técnica SP1",
    tipo: "docx",
    arquivo: "arquivos/T05_APR_Abastecimento.docx",
    resumo: "Análise Preliminar de Risco antes das intervenções 5S + quadro comparativo Antes × Depois (SP1).",
    campos: [
      { id: "apr_rows", tipo: "table", label: "Matriz de Análise Preliminar de Risco (APR)", cols: ["Etapa", "Perigo", "Risco / Dano", "Severidade", "Controle (EPC / Adm. / EPI)"], rows: [
        ["Desobstruir hidrante e corredores", "", "", "", ""],
        ["Contenção de óleo no piso", "", "", "", ""],
        ["Manutenção carrinho travado", "", "", "", ""],
        ["Instalar passa-cabos no corredor", "", "", "", ""],
        ["Segregar resíduos e abastecer linhas", "", "", "", ""]
      ]},
      { id: "sp1_resumo", tipo: "textarea", label: "Síntese da Ficha Técnica de Solução SP1 (Antes × Depois)", placeholder: "Registre paradas Antes (s), Depois (s), redução %, distância Antes × Depois e aprendizado do Bloco 1..." }
    ]
  },
  {
    id: "T06",
    bloco: 2,
    encontro: "05",
    titulo: "Pacote de 6 OPs, Conferência e RNC",
    tipo: "docx",
    arquivo: "arquivos/T06_Pacote_OPs_e_RNC.docx",
    resumo: "Confronto real entre OP-2026-408 (Rev. 03, M6×20 Aço, PA66) e 6 lotes recebidos + Registro de Não Conformidade (RNC).",
    campos: [
      { id: "op_lotes", tipo: "table", label: "Conferência dos 6 Lotes (Ref.: OP-2026-408 | CJ-410 Rev. 03 | M6×20 Aço | PA66 | 120 un)", cols: ["Lote", "Dados da Etiqueta/Amostra", "Material (Ferroso/Não-F/Polím.)", "Decisão (Liberar/Bloquear)", "Divergência"], rows: [
        ["Lote 01", "CJ-410 | Rev. 03 | L-882 | M6×20 Aço | 120 un | Íntegra", "", "", ""],
        ["Lote 02", "CJ-410 | Rev. 02 | L-882 | M6×20 Aço | 120 un", "", "", ""],
        ["Lote 03", "Sem etiqueta de lote/revisão | Caixa avariada | 120 un", "", "", ""],
        ["Lote 04", "FIX-M8 | Rev. 03 | L-882 | Parafuso M8×20 Aço | 120 un", "", "", ""],
        ["Lote 05", "SUP-AL | Rev. 03 | L-882 | Suporte Alumínio (vs PA66)", "", "", ""],
        ["Lote 06", "CJ-410 | Rev. 03 | L-883 | M6×20 Aço | 120 un | Val. 12/2027", "", "", ""]
      ]},
      { id: "rnc_just", tipo: "textarea", label: "Registro de Não Conformidade (RNC) e Posicionamento frente à Pressão de Produção", placeholder: "Descreva os lotes bloqueados, ação de contenção imediata e argumento técnico apresentado à chefia..." }
    ]
  },
  {
    id: "T07",
    bloco: 2,
    encontro: "06",
    titulo: "Folha de Inspeção por Atributos e Quarentena",
    tipo: "docx",
    arquivo: "arquivos/T07_Folha_Inspecao_Atributos_Quarentena.docx",
    resumo: "Triagem visual com amostra-padrão (Golden Sample) em oficina e Etiqueta Vermelha de Quarentena (NR-11/NR-12).",
    campos: [
      { id: "triagem", tipo: "table", label: "Inspeção Visual por Atributos (Amostra-Padrão)", cols: ["Atributo", "Padrão OK", "Critério NOK", "Qtd OK", "Qtd NOK"], rows: [
        ["Superfície (riscos/rebarbas)", "", "", "", ""],
        ["Cor / Identificação visual", "", "", "", ""],
        ["Mistura de componentes", "", "", "", ""],
        ["Embalagem / Etiqueta", "", "", "", ""]
      ]},
      { id: "etiqueta_quar", tipo: "textarea", label: "Dados da Etiqueta Vermelha de Quarentena & Cuidados NR-11/NR-12", placeholder: "Informe código do lote, quantidade segregada, defeito objetivo, destino recomendado e regras NR-11/NR-12..." }
    ]
  },
  {
    id: "T08",
    bloco: 2,
    encontro: "07",
    titulo: "Dossiê CSI — Ishikawa (6M) e 5 Porquês",
    tipo: "docx",
    arquivo: "arquivos/T08_Dossie_CSI_Ishikawa_5Porques.docx",
    resumo: "Investigação de causa raiz com depoimentos das chefias no Mentor JOTA, espinha de peixe 6M e cadeia dos 5 Porquês.",
    campos: [
      { id: "ishikawa", tipo: "table", label: "Diagrama de Ishikawa (6M) — Efeito: Lote Devolvido por Peça Trocada/Invertida", cols: ["M (Categoria)", "Causas Prováveis Baseadas nas Evidências / Entrevistas JOTA"], rows: [
        ["Método", ""], ["Máquina / Dispositivo", ""], ["Material", ""],
        ["Mão de Obra", ""], ["Meio Ambiente", ""], ["Medição / Inspeção", ""]
      ]},
      { id: "cinco_porques", tipo: "table", label: "Cadeia dos 5 Porquês até a Causa Raiz", cols: ["Nível", "Por quê? (Baseado em Fatos)"], rows: [
        ["1º Por quê?", ""], ["2º Por quê?", ""], ["3º Por quê?", ""], ["4º Por quê?", ""], ["5º Por quê? (Causa Raiz)", ""], ["Contramedida Bloqueadora", ""]
      ]}
    ]
  },
  {
    id: "T09",
    bloco: 2,
    encontro: "08",
    titulo: "Ficha Técnica SP2 — Poka-Yoke e Gestão Visual",
    tipo: "docx",
    arquivo: "arquivos/T09_Ficha_Tecnica_PokaYoke.docx",
    resumo: "Especificação do Poka-Yoke de baixo custo, protótipo físico em sala, teste de estresse cruzado e validação no B2_POKAYOKE.",
    campos: [
      { id: "pk_spec", tipo: "textarea", label: "Descrição Técnica do Dispositivo Poka-Yoke (Controle × Advertência) e Gestão Visual", placeholder: "Detalhe como o dispositivo bloqueia fisicamente o erro, materiais usados, custo estimado e gestão visual..." },
      { id: "pk_teste", tipo: "table", label: "Resultados do Teste de Estresse Cruzado e Ensaio PraxisVirtual", cols: ["Ensaio", "Tentativas de Erro", "Erros Bloqueados", "Melhorias Aplicadas"], rows: [
        ["Protótipo físico em bancada (Squad avaliador)", "", "", ""],
        ["Bancada PraxisVirtual (B2_POKAYOKE)", "", "", ""]
      ]}
    ]
  },
  {
    id: "T10",
    bloco: 3,
    encontro: "09",
    titulo: "Relatório Ergonômico e Checklist de Turno (CNV)",
    tipo: "docx",
    arquivo: "arquivos/T10_Relatorio_Ergonomia_e_Checklist_Turno_CNV.docx",
    resumo: "Adequação NR-11/NR-17 (meta >= 30%) + Checklist Padrão de Passagem de Turno + roteiro CNV.",
    campos: [
      { id: "ergo_tab", tipo: "table", label: "Intervenções Ergonômicas NR-11 / NR-17 (Linha B)", cols: ["Fator", "Antes", "Melhoria Aplicada", "Redução %"], rows: [
        ["Altura das caixas (Zona Neutra)", "", "", ""],
        ["Transporte (Carrinho / Rodízios)", "", "", ""],
        ["Distância de suprimento", "", "", ""]
      ]},
      { id: "cnv_texto", tipo: "textarea", label: "Checklist de Passagem de Turno (1 → 2) e Roteiro CNV (Observação, Sentimento, Necessidade, Pedido)", placeholder: "Registre pendências objetivas de SST, linhas, qualidade e a fala estruturada em CNV para o Turno 2..." }
    ]
  },
  {
    id: "T11",
    bloco: 3,
    encontro: "10",
    titulo: "Ata e Veredito do Júri Simulado (Ética e NR-12)",
    tipo: "docx",
    arquivo: "arquivos/T11_Ata_Veredito_Juri_e_SP3.docx",
    resumo: "Qualificação de imprudência, imperícia e negligência, parecer técnico NR-12/NR-06 e protocolo de recusa segura.",
    campos: [
      { id: "juri_conc", tipo: "table", label: "Fundamentação Técnico-Legal do Acidente", cols: ["Conceito", "Aplicação no Caso do Júri", "Normas / Evidências"], rows: [
        ["Imprudência", "", ""], ["Imperícia", "", ""], ["Negligência", "", ""]
      ]},
      { id: "veredito", tipo: "textarea", label: "Veredito do Conselho de Sentença e Plano Preventivo (Ficha SP3)", placeholder: "Registre responsabilidades apuradas, medidas técnicas NR-12/LOTO e protocolo ético diante de pressão por meta..." }
    ]
  },
  {
    id: "T12",
    bloco: 4,
    encontro: "11",
    titulo: "Planilha Dinâmica Fábrica Puxada — Kanban, FIFO, Milk Run e Lei de Little",
    tipo: "xlsx",
    arquivo: "arquivos/T12_Dinamica_Fabrica_Puxada_Kanban_FIFO.xlsx",
    resumo: "Calculadora ao vivo da Dinâmica Fábrica Puxada (Empurrado × Puxado): Takt-time, refugo, WIP, Lei de Little (Lead Time) e dimensionamento FIFO/Kanban/Milk Run.",
    special: "fabrica-puxada",
    campos: [
      { id: "fifo_cfg", tipo: "table", label: "Dimensionamento do Supermercado FIFO, Cartões Kanban e Milk Run (Sala + B4_KANBAN)", cols: ["Linha / Estação", "Endereço FIFO (Rua-Módulo-Nível)", "Cartões Kanban", "Ponto de Pedido (Amarelo)", "Janela Milk Run (min)"], rows: [
        ["Linha A — Montagem", "R01-M01-N01", "4", "2", "20"],
        ["Linha B — Acabamento", "R01-M02-N01", "3", "1", "20"],
        ["Linha C — Expedição", "R01-M03-N01", "3", "1", "20"]
      ]},
      { id: "km_analise", tipo: "textarea", label: "Análise Lean do Squad (Empurrado × Puxado, Lei de Little e Simulação 8h B4_KANBAN)", placeholder: "Compare WIP, Lead Time pela Lei de Little (W = WIP / λ), rupturas, uso de cartões Kanban/QR Code e o giro FIFO..." }
    ]
  },
  {
    id: "T13",
    bloco: 4,
    encontro: "12",
    titulo: "Relatório Lab. Plásticos — Análise Real de Setup de Máquina e Plano SMED",
    tipo: "docx",
    arquivo: "arquivos/T13_Relatorio_Lab_Plasticos_Setup_SMED.docx",
    resumo: "Cronoanálise exclusiva do setup real de máquina no Laboratório de Plásticos (SENAI) + classificação Interno × Externo (SMED) + otimização da Linha B (150 s → ≤ 55 s).",
    special: "smed-setup",
    campos: [
      { id: "visita_setup", tipo: "table", label: "Cronoanálise Real do Setup de Máquina — Laboratório de Plásticos (SENAI)", cols: ["Etapa Observada (Troca/Preparação de Molde)", "Tempo Real (s)", "Tipo Atual (Interno/Externo)", "Ação SMED (Externar / Agilizar + NR-12)", "Tempo Projetado (s)"], rows: [
        ["Separação prévia de molde/ferramentas/resina", "", "Interno", "", ""],
        ["Parada segura, bloqueio NR-12 e verificação térmica", "", "Interno", "", ""],
        ["Retirada e limpeza do molde anterior", "", "Interno", "", ""],
        ["Posicionamento, fixação e conexões do novo molde", "", "Interno", "", ""],
        ["Ajuste de parâmetros (pressão/temp./ciclo) e purga", "", "Interno", "", ""],
        ["Inspeção da 1ª peça aprovada e liberação", "", "Interno", "", ""]
      ]},
      { id: "smed_linhab", tipo: "textarea", label: "Transferência SMED para a Linha B do PraxisVirtual (150 s → ≤ 55 s) e Evidência CSV B4", placeholder: "Detalhe quais etapas foram convertidas para Setup Externo na Linha B, qual trava NR-12 permaneceu obrigatória e o ganho na Disponibilidade do OEE..." }
    ]
  },
  {
    id: "T14",
    bloco: 4,
    encontro: "13",
    titulo: "Registro CONAMA 275 / NR-25 e Roteiro Rádio da Fábrica",
    tipo: "docx",
    arquivo: "arquivos/T14_Roteiro_Radio_Fabrica_e_CONAMA275.docx",
    resumo: "Segregação CONAMA 275/NR-25 (incluindo contaminação cruzada e retornáveis) + roteiro do podcast/vídeo de 2 min.",
    campos: [
      { id: "conama_tab", tipo: "table", label: "Matriz CONAMA 275 / NR-25 e Logística Reversa", cols: ["Resíduo", "Cor / Classe", "Contaminação Cruzada", "Destino / Retornável"], rows: [
        ["Papelão limpo", "", "", ""],
        ["Aparas plásticas limpas", "", "", ""],
        ["Sucata metálica", "", "", ""],
        ["Estopa / plástico com óleo (NR-25)", "", "", ""],
        ["Caixas KLT e paletes", "", "", ""]
      ]},
      { id: "roteiro_radio", tipo: "textarea", label: "Roteiro do Episódio 'Rádio da Fábrica / Dica de Turno' (1m30s–2m00s)", placeholder: "Escreva Abertura (0:00-0:20), Problema (0:20-0:55), Regra CONAMA/5Rs (0:55-1:35) e Fechamento (1:35-2:00)..." }
    ]
  },
  {
    id: "T15",
    bloco: 4,
    encontro: "14",
    titulo: "SIPOC, Matriz Impacto × Esforço (Orçamento) e 5W2H",
    tipo: "xlsx",
    arquivo: "arquivos/T15_SIPOC_ImpactoEsforco_5W2H.xlsx",
    resumo: "Mapeamento SIPOC + priorização com alerta automático de teto orçamentário (R$ 5.000) + Plano de Ação 5W2H.",
    special: "budget-5w2h",
    campos: [
      { id: "sipoc_resumo", tipo: "table", label: "Mapeamento SIPOC do Fluxo de Abastecimento", cols: ["Suppliers", "Inputs", "Process", "Outputs", "Customers"], rows: [["", "", "", "", ""], ["", "", "", "", ""], ["", "", "", "", ""]] }
    ]
  },
  {
    id: "T16",
    bloco: 5,
    encontro: "15",
    titulo: "Relatório Lab. Smart 4.0 — Sensores, CLP, Andon e LGPD",
    tipo: "docx",
    arquivo: "arquivos/T16_Relatorio_Smart40_Sensores_CLP.docx",
    resumo: "Mapeamento de sensores (indutivo/óptico/capacitivo), CLP, Andon 4.0 (B5_SMART40), PDCA e segurança digital LGPD.",
    campos: [
      { id: "smart_tab", tipo: "table", label: "Tecnologias Observadas no Lab. Smart 4.0 → Aplicação na Planta", cols: ["Componente 4.0", "Princípio", "Aplicação PraxisVirtual", "Ganho"], rows: [
        ["Sensor Indutivo", "", "", ""],
        ["Sensor Óptico / Capacitivo", "", "", ""],
        ["CLP", "", "", ""],
        ["Painel / Torre Andon 4.0", "", "", ""]
      ]},
      { id: "smart_lgpd", tipo: "textarea", label: "Lógica CLP → Andon (3 ciclos PDCA) e Diretrizes LGPD", placeholder: "Explique os gatilhos Verde/Amarelo/Vermelho e os cuidados de segurança da informação e LGPD na planta..." }
    ]
  },
  {
    id: "T17",
    bloco: 5,
    encontro: "16",
    titulo: "Diário da Crise Total (CCO) e POP Visual Acessível (NBR 9050)",
    tipo: "docx",
    arquivo: "arquivos/T17_Diario_Crise_e_POP_Acessivel_NBR9050.docx",
    resumo: "Registro das decisões sob crise simultânea (Efeito Dominó) + POP Visual Inclusivo de 1 página (NBR 9050 / Lei 13.146).",
    campos: [
      { id: "crise_tab", tipo: "table", label: "Diário de Bordo — Simulado de Crise Total (CCO)", cols: ["Alerta Simultâneo", "Setores", "Decisão Prioritária", "Norma Preservada"], rows: [
        ["Ruptura de estoque Linha A", "", "", ""],
        ["Alerta Andon / Superaquecimento Linha B", "", "", ""],
        ["Risco ergonômico / desvio SST", "", "", ""]
      ]},
      { id: "pop_passos", tipo: "table", label: "POP Visual Acessível (NBR 9050 / Lei 13.146/2015)", cols: ["Passo", "Pictograma / Cor", "Instrução Curta (Linguagem Simples)", "Ponto Crítico / Acessibilidade"], rows: [
        ["01", "EPI Obrigatório", "", ""],
        ["02", "Conferência", "", ""],
        ["03", "Operação Segura", "", ""],
        ["04", "5S / Descarte", "", ""]
      ]},
      { id: "pop_teste", tipo: "textarea", label: "Resultado do Teste de Usabilidade Cruzado Entre Squads", placeholder: "Qual Squad testou o POP? Conseguiu compreender em < 2 min? Quais ajustes de alto contraste/pictograma foram feitos?" }
    ]
  },
  {
    id: "T18",
    bloco: 5,
    encontro: "17",
    titulo: "Relatório Individual — Auditoria PraxisVirtual (C1 a C6)",
    tipo: "docx",
    arquivo: "arquivos/T18_Relatorio_Individual_Auditoria_C1_C6.docx",
    resumo: "Justificativa técnica individual (C1 a C6) acompanhando o arquivo .simlab assinado com SHA-256 na Prova Prática.",
    campos: [
      { id: "audit_tab", tipo: "table", label: "Justificativa Individual das Decisões (Critérios Críticos C1 a C6)", cols: ["Critério Crítico", "Decisão Tomada no Turno", "Base Técnica / Norma Aplicada"], rows: [
        ["C1 — SST / EPIs / NR-11 / NR-17", "", ""],
        ["C2 — Conferência OP × Lote / Poka-Yoke", "", ""],
        ["C3 — Fluxo / Kanban / Milk Run / SMED", "", ""],
        ["C4 — Resíduos CONAMA 275 / NR-25", "", ""],
        ["C5 — Causa Raiz / Sensores & Andon 4.0", "", ""],
        ["C6 — Ética e Integridade SHA-256", "", ""]
      ]}
    ]
  },
  {
    id: "T19",
    bloco: 5,
    encontro: "18",
    titulo: "Canvas Hackathon Inova+ e Preparação Sabatina",
    tipo: "docx",
    arquivo: "arquivos/T19_Canvas_Hackathon_e_Viabilidade.docx",
    resumo: "Canvas da solução industrial, protótipo tangível, custos/retorno e respostas blindadas para a Banca dos Tubarões.",
    campos: [
      { id: "canvas_tab", tipo: "table", label: "Canvas Hackathon Inova+", cols: ["Bloco do Canvas", "Definição do Squad"], rows: [
        ["1. Dor / Problema Real (com dados)", ""],
        ["2. Solução Proposta", ""],
        ["3. Protótipo (Físico / Digital)", ""],
        ["4. Ganho Operacional Estimado", ""],
        ["5. Custo, Prazo e Viabilidade", ""],
        ["6. NRs, Acessibilidade e Sustentabilidade", ""]
      ]},
      { id: "sabatina_prep", tipo: "textarea", label: "Blindagem para a Sabatina dos Tubarões (Encontro 19)", placeholder: "Como responder objeções sobre orçamento, adesão dos operadores e segurança?" }
    ]
  },
  {
    id: "T20",
    bloco: 5,
    encontro: "20",
    titulo: "Dossiê Consolidado, Autoavaliação e Portfólio",
    tipo: "docx",
    arquivo: "arquivos/T20_Dossie_Consolidado_Autoavaliacao_Portfolio.docx",
    resumo: "Conferência final dos 5 blocos no AVA, autoavaliação socioemocional (CS1–CS8) e resumo executivo para currículo/LinkedIn.",
    campos: [
      { id: "autoaval", tipo: "table", label: "Autoavaliação e Coavaliação Socioemocional (CS1–CS8)", cols: ["Competência Socioemocional", "Nota (1-5)", "Evidência Prática da Minha Atuação"], rows: [
        ["Comunicação, empatia e colaboração (CS2/CS5)", "", ""],
        ["Autogestão, prazos e rodízio de papéis (CS8)", "", ""],
        ["Ética, segurança em 1º lugar e senso crítico (CS6/CS7)", "", ""],
        ["Proatividade e resolução de problemas (CS4)", "", ""]
      ]},
      { id: "portfolio_txt", tipo: "textarea", label: "Resumo Profissional para Currículo / LinkedIn / Portfólio (3–5 linhas)", placeholder: "Sintetize os projetos, ferramentas (5S, Pareto, Ishikawa, Poka-Yoke, Kanban, SMED, CONAMA 275, Indústria 4.0) e resultados alcançados..." }
    ]
  }
];
