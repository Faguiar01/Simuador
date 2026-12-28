/* Catálogo Unificado dos 20 Templates AVA / PRAXIS ERP Industrial (PDF Corporativo + .xlsx/.docx)
   Versão Turbinada 4h: Casos Práticos PRAXIS (PV-400) + Auditoria Cruzada entre Pares + Desafio Bônus de Excelência (T01-T20) */
window.AVA_TEMPLATES = [
  {
    id: "T01",
    bloco: 1,
    encontro: "01",
    titulo: "Mapa de Riscos da Planta PRAXIS, Auditoria NR-06 e Casos Práticos",
    tipo: "docx",
    arquivo: "arquivos/T01_Mapa_de_Riscos_e_EPIs.docx",
    resumo: "Planta Baixa 2D interativa (mín. 8 pontos nos 5 grupos), entrevista SST com Eng. Fernanda, auditoria dos 7 EPIs NR-06 (kit básico + setoriais + distratores), 3 casos práticos PRAXIS, fotos reais da oficina/escola e Auditoria Cruzada CIPA.",
    special: "risk-map",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Máx. 4 imagens no PDF (ex.: até 2 fotos reais de riscos/CA na oficina do SENAI + até 2 prints do Simulador 3D).",
    campos: [
      { id: "entrevista_fernanda", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Entrevista Técnica de Integração na Recepção SST (Eng. Fernanda — 3 Perguntas Obrigatórias no 3D)", cols: ["Tema Perguntado à Eng. Fernanda", "Resumo Técnico da Resposta Obtida", "Aplicação Prática no Chão de Fábrica"], rows: [
        ["1. Diferença prática entre Perigo × Risco (NR-01/GRO)", "", ""],
        ["2. Por que EPC vem antes do EPI na hierarquia de controles?", "", ""],
        ["3. Regra de CA vigente e EPIs específicos por setor (NR-06)", "", ""]
      ]},
      { id: "riscos_setor", tipo: "table", lockedCols: [0], allowAddRow: true, syncWithRiskMap: true, colSelects: {
          1: ["", "Verde — Físico", "Vermelho — Químico", "Marrom — Biológico", "Amarelo — Ergonômico", "Azul — Acidentes"],
          2: ["", "Pequeno (P)", "Médio (M)", "Grande (G)"]
        }, label: "Matriz de Riscos por Setor da Planta PRAXIS (Mínimo 8 Setores — Perigo × Risco × EPC × EPI)", cols: ["Setor da Fábrica", "Grupo / Cor", "Intensidade (P/M/G)", "Perigo (Fonte) × Risco (Exposição)", "EPC Prioritário", "EPI (NR-06 / CA)"], rows: [
        ["Recepção SST / Vestiário / Hall EPIs", "", "", "", "", ""],
        ["Fase 1 · Injetora PA66 & Central de Polímeros", "", "", "", "", ""],
        ["Fase 2 · Submontagem & Supermercado Kanban", "", "", "", "", ""],
        ["Fase 3 · Célula Robótica 6-Eixos (NR-12)", "", "", "", "", ""],
        ["Sala de Qualidade, Metrologia & Lab. Materiais", "", "", "", "", ""],
        ["Super Manutenção (Elétrica / Mecânica / Robótica)", "", "", "", "", ""],
        ["Subestação Externa 380V & Compressores NR-13 (Fundos)", "", "", "", "", ""],
        ["Galpão 2 · Logística, Empilhadeiras NR-11 & CONAMA", "", "", "", "", ""]
      ]},
      { id: "auditoria_epis_nr06", tipo: "table", lockedCols: [0, 1, 2], allowAddRow: false, label: "Auditoria Completa do Dispenser Automático NR-06 (3 Básicos + 4 Específicos da Aba 2 + 3 Distratores)", cols: ["Equipamento / Item", "Categoria", "Nº CA / Validade", "Setor Exigido ou Motivo da Reprovação"], rows: [
        ["Botina c/ Biqueira Composite", "Básico (Circulação)", "CA 42108", ""],
        ["Óculos Policarbonato Antirrisco", "Básico (Circulação)", "CA 11268", ""],
        ["Protetor Auricular 19 dB", "Básico (Circulação)", "CA 14235", ""],
        ["Capacete + Colete Refletivo (NR-11)", "Específico (Aba 2)", "CA 31469", ""],
        ["Luvas Isolantes Classe 0 (NR-10)", "Específico (Aba 2)", "CA 28910", ""],
        ["Luvas Anticorte Nível 5 (NR-12)", "Específico (Aba 2)", "CA 35412", ""],
        ["Respirador PFF2 + Luva Química (CONAMA)", "Específico (Aba 2)", "CA 38944", ""],
        ["Distratores (Boné / Tênis / Óculos Riscado Vencido)", "Reprovado", "Sem CA / Vencido", ""]
      ]},
      { id: "just_epi", tipo: "textarea", label: "Síntese Técnica NR-06, Hierarquia de Controles e Comparativo Oficina SENAI × Planta PRAXIS", placeholder: "Compare os riscos/EPIs reais observados na oficina/escola do SENAI (CA na mão) com a Planta PRAXIS e justifique tecnicamente por que o EPI é sempre a última barreira..." }
    ],
    casosPraticos: [
      {
        id: "e01_c1",
        titulo: "Caso 1 — Respingo Térmico na Purga da Injetora PA66 (Fase 1)",
        contexto: "Durante a purga da resina termoplástica PA66-GF30 a 260 °C na Fase 1, um operador abriu a proteção móvel sem aguardar o alívio de pressão. Ninguém se feriu, mas gotas de polímero quente atingiram o piso.",
        perguntas: "1) Qual é o PERIGO e qual é o RISCO? 2) Qual o Grupo e a Cor no Mapa de Riscos? 3) Aplique a Hierarquia de Controles (EPC prioritário + EPI complementar) para impedir recorrência.",
        placeholder: "Responda de forma técnica citando NR-01/GRO, NR-12, cor do risco e EPC antes de EPI..."
      },
      {
        id: "e01_c2",
        titulo: "Caso 2 — Acesso Indevido à Célula Robótica (Fase 3) e Pirâmide de Bird",
        contexto: "Um operador novato tentou esticar o braço por cima da grade da Fase 3 para destravar uma caixa do Atuador PV-400 sem acionar a parada de emergência. O sensor de cortina de luz parou o robô a tempo.",
        perguntas: "1) Na Pirâmide de Bird, esse evento é Desvio, Quase-Acidente ou Acidente com Afastamento? Por quê? 2) Qual EPC salvou o operador e qual procedimento NR-12 foi desrespeitado?",
        placeholder: "Justifique usando a Pirâmide de Bird, EPC (cortina de luz/intertravamento NR-12) e disciplina segura..."
      },
      {
        id: "e01_c3",
        titulo: "Caso 3 — Tráfego de Empilhadeira e Ruído no Galpão 2 (Logística)",
        contexto: "Um aprendiz entrou no corredor de porta-paletes do Galpão 2 fora da faixa de pedestres, usando apenas o Kit Básico (sem colete refletivo nem capacete NR-11), enquanto a empilhadeira dava ré com alarme sonoro.",
        perguntas: "1) Quais dois grupos/cores de risco estão presentes? 2) Quais EPIs específicos da Aba 2 do Dispenser (com CA) eram obrigatórios? 3) Que medidas de EPC/sinalização protegem o pedestre?",
        placeholder: "Cite os 2 grupos de risco, o CA 31469 (NR-11) e as barreiras coletivas (faixa, espelho convexo, segregação)..."
      }
    ],
    auditoriaCruzada: {
      papel: "Auditor CIPA / SESMT (Troca de Mapa de Riscos em Duplas)",
      instrucao: "Troque de tela/bancada com um colega: confira se o Mapa de Riscos tem pelo menos 8 pontos nos 5 grupos/cores corretos (ex.: Amarelo = Ergonômico, Azul = Acidente), se EPC veio antes de EPI e se os CAs estão coerentes."
    },
    desafioBonus: {
      titulo: "Entrevista Multissetorial NR-10 & NR-01 (Manutenção + RH 2º Andar)",
      setorNpc: "Líder Marcos (Manutenção Térreo Oeste) + Camila (RH 2º Andar Mezanino)",
      descricao: "No Simulador 3D, visite o Líder Marcos na Super Manutenção e a Camila no RH (2º Andar). Pergunte: (1) Qual o primeiro passo de segurança antes de entrar na Subestação Externa 380V? (2) Como funciona o Direito de Recusa (NR-01) quando um aprendiz identifica risco grave e iminente?",
      placeholder: "Registre as orientações obtidas com Marcos (NR-10/LOTO) e Camila (NR-01/Direito de Recusa) e explique como aplicá-las no seu 1º mês de empresa..."
    }
  },
  {
    id: "T02",
    bloco: 1,
    encontro: "02",
    titulo: "Relatório Fotográfico 5S, NR-23 e NR-26 (Fábrica Modelo 3D × Oficina Real SENAI)",
    tipo: "docx",
    arquivo: "arquivos/T02_Relatorio_Fotografico_5S.docx",
    resumo: "Auditoria comparativa em 2 etapas: primeiro registre as boas práticas observadas nos 8 pontos da Fábrica Modelo 3D + 2 conformidades reais da Oficina SENAI; depois documente 3 oportunidades de melhoria encontradas na Oficina SENAI com plano de ação 5S e fotos.",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Máx. 4 imagens no PDF: anexe 2 fotos de Boas Práticas (conformidades) + 2 fotos de Oportunidades de Melhoria tiradas na Oficina/Laboratório real do SENAI.",
    campos: [
      {
        id: "conf_5s",
        tipo: "table",
        allowAddRow: true,
        label: "Boas Práticas / Conformidades (Fábrica Modelo 3D + Oficina Real SENAI)",
        instrucao: "PASSO 1 — O que fazer aqui: Nas 4 primeiras linhas, registre o que você viu nos 8 pontos auditados no Simulador 3D (Fábrica Modelo PRAXIS). Nas 2 últimas linhas, substitua o texto pelo setor real da Oficina do SENAI onde você fotografou algo bem organizado (ex.: painel de ferramentas, extintor livre ou bancada limpa) e explique por que é um bom exemplo.",
        colSelects: {
          1: [
            "",
            "1S Seiri (Utilização / Descarte)",
            "2S Seiton (Organização / Local Fixo)",
            "3S Seiso (Limpeza / Inspeção)",
            "4S Seiketsu (Padronização / Visual)",
            "5S Shitsuke (Disciplina / Rotina)",
            "2S Seiton + NR-23 (Incêndio / Rota)",
            "2S Seiton + NR-26 (Cores / Faixas)",
            "4S Seiketsu + NR-10 (Eletrocalha / Elétrica)",
            "1S Seiri + CONAMA 275 / NR-25 (Resíduos)"
          ]
        },
        colPlaceholders: [
          "Ex.: Oficina SENAI · Bancada de Usinagem (Foto 1)",
          "Selecione o Senso / NR",
          "Ex.: Extintor com manômetro verde, piso vermelho livre e placa visível...",
          "Ex.: Garante acesso em segundos numa emergência e evita acidente..."
        ],
        cols: [
          "Origem / Local Auditado",
          "Senso 5S / Norma Aplicada",
          "O que você observou na prática (evidência visual)",
          "Por que isso protege pessoas ou melhora o fluxo?"
        ],
        rows: [
          ["PRAXIS 3D · Hidrante, Extintores & Rota de Fuga (Corredor Norte)", "2S Seiton + NR-23 (Incêndio / Rota)", "", ""],
          ["PRAXIS 3D · Quadro Sombra (Mecânica) & Eletrocalha NR-10 (Elétrica)", "4S Seiketsu + NR-10 (Eletrocalha / Elétrica)", "", ""],
          ["PRAXIS 3D · Estação Limpeza 5S, Supermercado Kanban & Sala DDS/Kaizen", "5S Shitsuke (Disciplina / Rotina)", "", ""],
          ["PRAXIS 3D · Faixa Pedestres/AGV & Central Ambiental CONAMA 275 (G2)", "1S Seiri + CONAMA 275 / NR-25 (Resíduos)", "", ""],
          ["Oficina SENAI (Real) · Boa Prática #1 — [escreva o local / Foto 1]", "", "", ""],
          ["Oficina SENAI (Real) · Boa Prática #2 — [escreva o local / Foto 2]", "", "", ""]
        ]
      },
      {
        id: "desvios_5s",
        tipo: "table",
        allowAddRow: true,
        label: "Oportunidades de Melhoria Encontradas na Oficina Real SENAI (Plano de Ação 5S)",
        instrucao: "PASSO 2 — O que fazer aqui: Percorra a Oficina/Laboratório real do SENAI comparando com a Fábrica Modelo 3D. Escolha 3 pontos que podem melhorar hoje (ex.: ferramentas misturadas, cabo solto no piso, lixeira sem separação, faixa desgastada ou área de extintor obstruída), fotografe, anexe em 'Evidências Fotográficas' abaixo e preencha como corrigir e manter no dia a dia.",
        colSelects: {
          1: [
            "",
            "1S Seiri (Excesso / Sem Uso)",
            "2S Seiton (Desorganização / Sem Local)",
            "3S Seiso (Sujeira / Vazamento)",
            "4S Seiketsu (Falta de Padrão Visual)",
            "5S Shitsuke (Falta de Rotina/Disciplina)",
            "NR-23 (Incêndio / Rota Obstruída)",
            "NR-26 (Cor / Sinalização Inadequada)",
            "NR-10 (Cabos / Risco Elétrico)",
            "NR-11 / NR-12 (Tráfego / Proteção Máquina)",
            "NR-25 / CONAMA 275 (Descarte Irregular)"
          ]
        },
        colPlaceholders: [
          "Ex.: Bancada 03 · Foto 3 — chaves soltas e sem etiqueta",
          "Selecione o Senso / NR violada",
          "Ex.: Operador perde tempo procurando chave + risco de queda/acidente",
          "Ex.: Criar quadro sombra / etiquetas + checklist de 5 min no fim da aula"
        ],
        cols: [
          "Local na Oficina SENAI + Nº da Foto",
          "Senso 5S / NR Violada",
          "O que está fora do padrão e qual o risco/perda?",
          "Ação Corretiva Imediata + Como Manter (Shitsuke)"
        ],
        rows: [
          ["", "", "", ""],
          ["", "", "", ""],
          ["", "", "", ""]
        ]
      }
    ],
    auditoriaCruzada: {
      papel: "Auditor 5S / NR-23 / NR-26 (Conferência Cruzada em Duplas)",
      instrucao: "Troque o relatório com um colega: confira se ele não trocou Seiri (descarte) por Seiton (organização), se citou as NRs corretas (ex.: NR-23 incêndio, NR-26 cores, NR-10 elétrica) e se cada oportunidade na Oficina SENAI tem uma ação prática viável."
    },
    desafioBonus: {
      titulo: "Checklist de Auditoria Relâmpago 5S (Nota 0 a 100)",
      setorNpc: "Sala DDS/Kaizen (Roberto) + Almoxarifado MRO (Paulo)",
      descricao: "Crie 5 critérios objetivos de auditoria semanal (1 por senso: Seiri, Seiton, Seiso, Seiketsu e Shitsuke) valendo 20 pontos cada, aplicáveis ao Almoxarifado MRO e à Oficina do SENAI, indicando a evidência visual que prova conformidade.",
      placeholder: "Liste os 5 critérios (20 pts cada) e explique como garantir o Shitsuke (disciplina) sem depender de cobrança diária..."
    }
  },
  {
    id: "T03",
    bloco: 1,
    encontro: "03",
    titulo: "Diagnóstico Inicial — Ronda de Paradas, OEE, Espaguete & Desperdícios",
    tipo: "xlsx",
    arquivo: "arquivos/T03_Folha_Verificacao_Paradas.xlsx",
    resumo: "Radiografia prática da fábrica (nível Aprendizagem Industrial): importe o .simlab v3 da Ronda de 4 Paradas no 3D, anexe a foto do Espaguete PNG, confira os 3 pilares do OEE (D × P × Q) e registre os desperdícios vistos no 3D e na Dinâmica da Oficina SENAI.",
    special: "stops-antes",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe a imagem 'Espaguete_Antes.png' (baixada no botão Mapa [M] → Espaguete PNG no Simulador 3D) e, se quiser, uma foto do rascunho da Dinâmica Espaguete feita em sala/oficina!",
    campos: [
      {
        id: "apontamentos",
        tipo: "table",
        allowAddRow: true,
        label: "Folha de Verificação — Os 4 Chamados de Parada da Ronda 3D",
        instrucao: "O que fazer aqui: Assim que importar seu arquivo .simlab v3 no card verde acima, clique em '⚡ Preencher Paradas & OEE com os dados deste .simlab' — os 4 chamados atendidos no Simulador 3D (Fases 1, 2, 3 e Galpão 2) serão preenchidos automaticamente! Você também pode completar ou editar à mão.",
        colSelects: {
          3: [
            "",
            "Espera (máquina/linha parada)",
            "Movimentação (pessoa andando demais)",
            "Transporte (mover peças à toa)",
            "Estoque Excessivo (peças paradas / WIP)",
            "Defeitos / Retrabalho (peças NOK)",
            "Superprodução (produzir antes da hora)",
            "Superprocessamento (etapa extra)"
          ]
        },
        colPlaceholders: [
          "Ex.: Fase 1 · Injetora PA66",
          "Ex.: Troca de molde demorada",
          "Ex.: 150",
          "Escolha o desperdício Lean",
          "Ex.: Operador só buscou ferramentas depois de parar"
        ],
        cols: ["Local / Fase do Chamado", "Motivo da Parada", "Tempo (s)", "Desperdício Lean Principal", "O que você observou na ronda"],
        rows: [
          ["Chamado 1 · Fase 1 (Injetora PA66)", "", "", "", ""],
          ["Chamado 2 · Fase 2 (Submontagem · Gargalo)", "", "", "", ""],
          ["Chamado 3 · Fase 3 (Célula Robótica)", "", "", "", ""],
          ["Chamado 4 · Galpão 2 (Logística / Picking)", "", "", "", ""]
        ]
      },
      {
        id: "calculo_oee",
        tipo: "table",
        lockedCols: [0, 1],
        allowAddRow: false,
        label: "Leitura Simples do OEE Inicial (3 Perguntas + Conta D × P × Q)",
        instrucao: "PASSO A PASSO FÁCIL: Ao clicar em '⚡ Preencher Paradas & OEE' no card do .simlab acima (ou lendo direto no botão OEE [O] do Simulador 3D), os 3 números prontos (D, P e Q) entram nas 3 primeiras linhas! Na 4ª linha (OEE Global), faça você mesmo a multiplicação em decimal (ex.: 0,80 × 0,90 × 0,95 = 68,4%) — pode testar na Calculadora da Biblioteca (Aba 2) — e escreva qual dos 3 pilares teve a pior nota!",
        colPlaceholders: [
          "",
          "",
          "Ex.: 78,5% (lido no 3D / .simlab)",
          "Ex.: Foi a menor nota — muitas paradas na troca de molde"
        ],
        cols: ["Pilar do OEE", "Pergunta Simples na Prática", "Valor Lido / Calculado (%)", "Qual foi a principal perda ou menor nota?"],
        rows: [
          ["Disponibilidade (D)", "A máquina ficou LIGADA trabalhando ou ficou muito tempo PARADA?", "", ""],
          ["Performance (P)", "Enquanto rodou, trabalhou na VELOCIDADE normal ou ficou lenta?", "", ""],
          ["Qualidade (Q)", "Das peças feitas, quantas saíram BOAS (OK), sem defeito?", "", ""],
          ["OEE Global (D × P × Q)", "Nota geral da fábrica! Multiplique D × P × Q em decimal e confira com o 3D (Meta: ≥ 85%)", "", ""]
        ]
      },
      {
        id: "desperdicios_7_1",
        tipo: "table",
        allowAddRow: true,
        label: "Caça aos Desperdícios (Fábrica PRAXIS 3D + Dinâmica na Oficina SENAI)",
        instrucao: "O que fazer aqui: Em vez de preencher teoria solta, escolha no seletor os 4 desperdícios que mais pesaram na sua ronda no Simulador 3D (linhas 1 a 4) e registre 2 desperdícios reais que sua dupla viu hoje na Dinâmica do Espaguete na sala/oficina do SENAI (linhas 5 e 6)!",
        colSelects: {
          1: [
            "",
            "1. Transporte (mover peças demais)",
            "2. Estoque Excessivo (peças paradas / WIP)",
            "3. Movimentação (pessoas andando demais)",
            "4. Espera (máquina ou pessoa parada)",
            "5. Superprodução (produzir antes da hora)",
            "6. Superprocessamento (etapa desnecessária)",
            "7. Defeitos / Retrabalho (peças NOK)",
            "+1. Talento Não Aproveitado (ideias ignoradas)"
          ]
        },
        colPlaceholders: [
          "Ex.: Oficina SENAI · Bancada / Dinâmica",
          "Selecione o desperdício",
          "Ex.: Colega deu 4 voltas na bancada para buscar 3 chaves",
          "Ex.: Deixar kit de chaves num quadro perto do posto"
        ],
        cols: ["Onde foi observado (3D ou Oficina SENAI)", "Desperdício Lean", "O que aconteceu na prática", "Ideia simples para reduzir no dia a dia"],
        rows: [
          ["PRAXIS 3D · Fase 1 (Injetora PA66)", "", "", ""],
          ["PRAXIS 3D · Fase 2 (Submontagem · Gargalo)", "", "", ""],
          ["PRAXIS 3D · Fase 3 (Célula Robótica)", "", "", ""],
          ["PRAXIS 3D · Galpão 2 (Logística / Picking)", "", "", ""],
          ["Oficina / Sala SENAI · Dinâmica Espaguete #1", "", "", ""],
          ["Oficina / Sala SENAI · Dinâmica Espaguete #2", "", "", ""]
        ]
      },
      {
        id: "espaguete_obs",
        tipo: "textarea",
        label: "Resumo do Diagnóstico Inicial — Espaguete, Gargalo e Prioridades para o Encontro 04",
        instrucao: "Responda em 4 frases curtas e diretas: (1) Quantos metros você caminhou no Simulador 3D (e o que a Dinâmica Espaguete na sala mostrou); (2) Qual foi o OEE Global inicial e o pior pilar; (3) Qual fase é o Gargalo; (4) Quais 2 problemas atacar primeiro no Encontro 04.",
        placeholder: "1) Caminhei ___ m no 3D (na sala vimos ___). 2) OEE inicial: ___% (pior pilar: ___). 3) Gargalo: Fase ___. 4) Duas prioridades para melhorar no Encontro 04: ..."
      }
    ],
    casosPraticos: [
      {
        id: "e03_c1",
        titulo: "Caso 1 — A fila na Fase 2: vale a pena acelerar a Injetora (Fase 1)?",
        contexto: "A Fase 1 (Injetora PA66) faz 60 carcaças por hora, a Fase 2 (Submontagem — o Gargalo) só consegue montar 38 por hora e a Fase 3 (Robô) embala 55 por hora. Um colega sugeriu acelerar a Injetora para 75 carcaças por hora.",
        perguntas: "1) Acelerar a Fase 1 aumenta a quantidade de atuadores prontos que saem da fábrica? Por quê? 2) O que acontece com as carcaças paradas entre a Fase 1 e a Fase 2? 3) Em qual fase devemos focar nossa melhoria?",
        placeholder: "Pense na analogia do funil (gargalo = Fase 2), montanha de peças paradas (Estoque/WIP) e Superprodução..."
      },
      {
        id: "e03_c2",
        titulo: "Caso 2 — Andando demais no turno (Transporte × Movimentação)",
        contexto: "No Diagnóstico Inicial, um operador caminhou 285 metros em 15 minutos cruzando o Galpão 1 várias vezes entre a bancada da Fase 2, o Almoxarifado e a Sala de Qualidade para buscar parafusos e ferramentas.",
        perguntas: "1) Qual a diferença entre TRANSPORTE e MOVIMENTAÇÃO? 2) Sugira 2 mudanças simples na organização do posto (ex.: supermercado de peças perto da bancada, quadro de ferramentas) para cortar essa caminhada.",
        placeholder: "Transporte = mover PEÇAS; Movimentação = PESSOA andando! Cite 2 ideias práticas para diminuir os passos..."
      }
    ],
    auditoriaCruzada: {
      papel: "Revisor de Dados & OEE (Conferência em Duplas)",
      instrucao: "Troque a tela com um colega: confira se os 4 chamados do 3D e os 2 da Oficina SENAI estão preenchidos, se a conta D × P × Q do OEE foi multiplicada corretamente em decimal e se Transporte × Movimentação não foram trocados."
    },
    desafioBonus: {
      titulo: "Simulação Rápida de Ganho no OEE + Conversa com Carlos (Produção)",
      setorNpc: "Supervisor Carlos (Produção) + Juliana (PCP 2º Andar)",
      descricao: "Converse com o Supervisor Carlos no Simulador 3D após concluir os 4/4 chamados. Depois abra a Calculadora de OEE na Aba 2 (Biblioteca) e simule quanto ficaria o novo OEE se a Disponibilidade (D) subisse +15 pontos percentuais mantendo P e Q iguais!",
      placeholder: "Mostre o resultado da simulação (OEE antes ___% → OEE simulado ___%) e o que o Supervisor Carlos recomendou..."
    }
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
    ],
    desafioBonus: {
      titulo: "Custo da Hora Parada — Impacto Financeiro da Redução Comprovada",
      setorNpc: "Patrícia (Gerente Financeiro — 2º Andar Mezanino)",
      descricao: "Considerando que cada minuto de linha parada na PRAXIS custa R$ 28,00 (mão de obra + energia + máquina parada), calcule quanto dinheiro a sua redução de paradas (Antes → Depois) economiza em 1 turno, em 1 semana (5 turnos) e em 1 mês (22 turnos).",
      placeholder: "Apresente o cálculo de economia em R$ (turno / semana / mês) e valide o impacto na margem com Patrícia..."
    }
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
      { id: "apr_rows", tipo: "table", lockedCols: [0], allowAddRow: true, label: "Matriz de Análise Preliminar de Risco (APR) — Pré-Intervenção", cols: ["Etapa / Ponto de Intervenção", "Perigo", "Risco / Dano", "Severidade", "Medidas de Controle (EPC / Adm. / EPI Específico)"], rows: [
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
    titulo: "Conferência Documental dos 8 Lotes (PV-400), Propriedades de Materiais e RNC Formal",
    tipo: "docx",
    arquivo: "arquivos/T06_Pacote_OPs_e_RNC.docx",
    resumo: "Confronto OP-2026-408 (PV-400 Rev. 03 | M6×20 Aço SAE 1020 | PA66-GF30) × 8 lotes recebidos + matriz de materiais + 2 RNCs formais completas + dilemas éticos + Auditoria Cruzada Qualidade.",
    special: "rnc-import",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe print da Gaiola de Quarentena ou do Lab. de Ensaios de Materiais no Simulador 3D.",
    campos: [
      { id: "op_lotes", tipo: "table", lockedCols: [0, 1], allowAddRow: false, colSelects: {
          2: ["", "Ferroso", "Não-Ferroso", "Polímero", "Não Identificado"],
          3: ["", "Liberar (OK)", "Quarentena (NOK)"]
        }, label: "Auditoria dos 8 Lotes do Atuador PV-400 (OP-2026-408 | Rev. 03 | M6×20 Aço SAE 1020 | PA66-GF30 | 120 un)", cols: ["Lote", "Dados da Etiqueta / Amostra Recebida", "Classe Material", "Decisão", "Divergência Encontrada"], rows: [
        ["Lote 01", "CJ-410 | Rev. 03 | L-882 | M6×20 Aço SAE 1020 | 120 un | Íntegra", "", "", ""],
        ["Lote 02", "CJ-410 | Rev. 02 (Obsoleta) | L-882 | M6×20 Aço | 120 un", "", "", ""],
        ["Lote 03", "Sem etiqueta de lote/revisão | Caixa avariada | 120 un", "", "", ""],
        ["Lote 04", "FIX-M8 | Rev. 03 | L-882 | Parafuso M8×20 Aço | 120 un", "", "", ""],
        ["Lote 05", "SUP-AL | Rev. 03 | L-882 | Suporte Alumínio (vs PA66)", "", "", ""],
        ["Lote 06", "CJ-410 | Rev. 03 | L-883 | Carcaça PA66-GF30 | 120 un | Val. 12/2027", "", "", ""],
        ["Lote 07", "RES-PA66 | Rev. 03 | L-884 | Saco PA66 furado c/ umidade | Val. 08/2025", "", "", ""],
        ["Lote 08", "FIX-M6 | Rev. 03 | L-885 | M6×20 Aço | 120 un | Sem Certificado de Corrida", "", "", ""]
      ]},
      { id: "materiais_pv400", tipo: "table", lockedCols: [0, 1], allowAddRow: false, label: "Estudo de Materiais Industriais do Atuador PV-400 (Consulta Biblioteca PRAXIS + Lab. Materiais)", cols: ["Material", "Classe", "Propriedade-Chave (Resistência / Peso / Isolação)", "Onde entra no PV-400", "Risco se substituído sem engenharia"], rows: [
        ["Aço Carbono SAE 1020", "Ferroso", "", "", ""],
        ["Alumínio 6061", "Não-Ferroso", "", "", ""],
        ["Poliamida PA66-GF30 (30% Fibra)", "Polímero Termoplástico", "", "", ""]
      ]},
      { id: "rnc_formais", tipo: "table", allowAddRow: true, label: "Abertura de 2 Registros de Não Conformidade (RNC) Formais — Padrão Qualidade PRAXIS", cols: ["Nº RNC", "Lote Segregado", "Descrição Objetiva da Não Conformidade (Sem Achismo)", "Contenção Imediata (Quarentena)", "Responsável / Prazo"], rows: [
        ["RNC-2026-01", "", "", "", ""],
        ["RNC-2026-02", "", "", "", ""]
      ]},
      { id: "rnc_just", tipo: "textarea", label: "Posicionamento Ético Frente à Pressão de Produção e Alinhamento com Helena & Paulo (Docas)", placeholder: "Descreva os critérios técnicos usados para manter os lotes divergentes na Gaiola de Quarentena diante da cobrança por meta do Supervisor Carlos..." }
    ],
    casosPraticos: [
      {
        id: "e05_c1",
        titulo: "Caso 1 — Pressão do Turno: 'Libera só 20 peças da Rev. 02 para não parar a linha!'",
        contexto: "A Fase 2 está com risco de parar em 15 minutos e o Supervisor Carlos pede para você liberar 'apenas 20 unidades' do Lote 02 (Rev. 02 obsoleta), prometendo que depois a Qualidade regulariza a papelada.",
        perguntas: "1) Você pode liberar verbalmente uma revisão obsoleta sem desvio formal de Engenharia/Qualidade? 2) Quais os 3 riscos dessa decisão (técnico no PV-400, rastreabilidade de recall e ético)? 3) Como responder a Carlos com firmeza e respeito?",
        placeholder: "Redija sua resposta técnica e ética citando rastreabilidade, risco de falha em campo e fluxo formal de RNC/Concessão..."
      },
      {
        id: "e05_c2",
        titulo: "Caso 2 — Divergência Nota Fiscal × Etiqueta nas Docas (Galpão 2)",
        contexto: "Ao entrevistar o Conferente Paulo nas Docas do Galpão 2, chega um caminhão cuja NF diz 'Resina PA66-GF30 — Lote L-884 (Val. 2027)', mas os sacos físicos estão com validade vencida e rasgados (umidade absorvida).",
        perguntas: "1) Qual documento prevalece no recebimento quando há divergência física? 2) O que a umidade na resina PA66 causa na injeção da Fase 1? 3) Qual o destino correto da carga (recusa na doca ou quarentena com etiqueta vermelha)?",
        placeholder: "Explique o procedimento de recebimento nas Docas (Paulo), o defeito por umidade no PA66 (bolhas/fragilidade) e o bloqueio..."
      }
    ],
    auditoriaCruzada: {
      papel: "Auditor de Garantia da Qualidade (Revisão dos 8 Lotes & RNCs)",
      instrucao: "Troque de tela com um colega: verifique se os 8 lotes tiveram decisão correta (quais passaram e quais foram bloqueados na Quarentena) e se as 2 RNCs descrevem fatos objetivos (número de revisão, cota, validade) sem 'eu acho'."
    },
    desafioBonus: {
      titulo: "Inspeção no Lab. de Ensaios de Materiais (Tração & Polímeros)",
      setorNpc: "Lab. de Ensaios de Materiais (Galpão 1) + Helena (Qualidade)",
      descricao: "Visite o Laboratório de Ensaios de Materiais no 3D, observe os equipamentos (máquina de tração, durômetro, estufa de secagem PA66) e proponha 1 ensaio rápido de recebimento para impedir que alumínio ou plástico reciclado passe por PA66-GF30.",
      placeholder: "Descreva o ensaio escolhido (ex.: densidade, imã/ferroso, secagem/umidade, tração) e como ele blinda o PV-400..."
    }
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
      { id: "triagem", tipo: "table", lockedCols: [0], allowAddRow: true, label: "Inspeção Visual por Atributos (Critérios Objetivos entre Turnos)", cols: ["Atributo Avaliado", "Critério Padrão OK", "Critério Objetivo NOK", "Qtd OK", "Qtd NOK"], rows: [
        ["Superfície (rebarbas, riscos, empeno)", "", "", "", ""],
        ["Cor / Acabamento / Identificação", "", "", "", ""],
        ["Mistura de componentes / fixadores", "", "", "", ""],
        ["Integridade da embalagem / etiqueta", "", "", "", ""]
      ]},
      { id: "etiqueta_quar", tipo: "textarea", label: "Dados da Etiqueta Vermelha de Quarentena, Destino (Retrabalho/Descarte) e NR-11/NR-12", placeholder: "Informe código do lote, quantidade segregada, defeito objetivo verificado no teste cruzado entre turnos e cuidados NR-11/NR-12 na bancada..." }
    ],
    desafioBonus: {
      titulo: "Plano de Amostragem × Inspeção 100% (Qualidade × Custo)",
      setorNpc: "Inspetora Bia / Helena (Sala de Qualidade & Metrologia)",
      descricao: "Explique em qual situação a PRAXIS deve aplicar Inspeção 100% (ex.: item de segurança/lote sob contenção) e quando deve usar Inspeção por Amostragem (NBR 5426), citando o impacto no tempo de ciclo e no custo.",
      placeholder: "Compare Inspeção 100% × Amostragem para os componentes do Atuador PV-400..."
    }
  },
  {
    id: "T08",
    bloco: 2,
    encontro: "07",
    titulo: "Dossiê CSI Chão de Fábrica — Fato × Opinião, Ishikawa (6M) e 5 Porquês com Prova Reversa",
    tipo: "docx",
    arquivo: "arquivos/T08_Dossie_CSI_Ishikawa_5Porques.docx",
    resumo: "Investigação de causa raiz em campo (entrevistas 3D com Roberto, Helena, Carlos e Analytics [O]), separação Fato × Opinião, Diagrama Ishikawa 6M, cadeia 5 Porquês com teste lógico reverso ('Portanto...'), 2 mini-casos extras e Banca CSI.",
    allowSimlab: false,
    allowPhotos: true,
    photoHint: "Opcional: anexe print do Painel Analytics [O] (gráfico de refugo) ou da Fase 2 Submontagem no Simulador 3D.",
    campos: [
      { id: "csi_pistas", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Pistas Coletadas nas Entrevistas 3D na Planta PRAXIS (Separe Fato Verificável × Opinião/Achismo)", cols: ["Testemunha / Fonte", "Evidência Factual Verificável (Fato)", "Ruído / Suposição a Descartar (Opinião)"], rows: [
        ["Roberto (Sala DDS / 2º Turno)", "", ""],
        ["Helena (Sala de Qualidade / Recebimento)", "", ""],
        ["Carlos (Supervisor / Fase 2 Submontagem)", "", ""],
        ["Painel Analytics [O] (Refugo & Paradas)", "", ""]
      ]},
      { id: "ishikawa", tipo: "table", lockedCols: [0], allowAddRow: false, colSelects: { 2: ["", "Sim — Causa Crítica", "Não — Secundária"] }, label: "Diagrama de Ishikawa (6M) — Efeito: Lotes PV-400 Devolvidos por Montagem Invertida / Mistura", cols: ["M (Categoria)", "Causas Prováveis Baseadas em Fatos (Sem Achismos)", "É Causa Crítica?"], rows: [
        ["Método", "", ""], ["Máquina / Dispositivo (Gabarito)", "", ""], ["Material", "", ""],
        ["Mão de Obra (Treinamento/Turno)", "", ""], ["Meio Ambiente (Iluminação/Layout)", "", ""], ["Medição / Inspeção", "", ""]
      ]},
      { id: "cinco_porques", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Cadeia dos 5 Porquês + Teste de Lógica Reversa ('Portanto...') — Proibido Parar em 'Culpa do Operador'", cols: ["Nível", "Por quê? (Baseado em Evidências)", "Prova Reversa (Leia de baixo p/ cima: 'Portanto...')"], rows: [
        ["1º Por quê?", "", ""], ["2º Por quê?", "", ""], ["3º Por quê?", "", ""], ["4º Por quê?", "", ""],
        ["5º Por quê? (Causa Raiz Sistêmica)", "", ""], ["Contramedida Bloqueadora (Poka-Yoke E08)", "", ""]
      ]}
    ],
    casosPraticos: [
      {
        id: "e07_c1",
        titulo: "Mini-Caso CSI 1 — Trinca na Carcaça PA66 Após Injeção (Sintoma × Causa Imediata × Causa Raiz)",
        contexto: "Três lotes do PV-400 apresentaram microtrincas na carcaça. Um operador disse: 'Foi falta de atenção do colega na injetora'. Ao checar o histórico, descobriu-se que a estufa de desumidificação estava sem plano de preventiva e a resistência falhou 2 dias antes.",
        perguntas: "Classifique claramente neste caso: (1) Qual é o SINTOMA? (2) Qual é a CAUSA IMEDIATA? (3) Qual é a CAUSA RAIZ SISTÊMICA e qual contramedida evita recorrência?",
        placeholder: "Separe Sintoma (trinca), Causa Imediata (resina úmida/estufa fria) e Causa Raiz Sistêmica (falta de preventiva/alarme térmico)..."
      },
      {
        id: "e07_c2",
        titulo: "Mini-Caso CSI 2 — Torque Fora de Faixa na Fase 3 (Parafusadeira Sem Calibração)",
        contexto: "O cliente reclamou de atuadores PV-400 com tampa solta. A parafusadeira pneumática da bancada estava com etiqueta de calibração vencida há 4 meses e a pressão da linha caiu de 6,5 bar para 4,2 bar nos horários de pico.",
        perguntas: "1) Quais 2 'Ms' do Ishikawa estão diretamente ligados a essa falha? 2) Monte uma cadeia curta de 3 Porquês chegando à falha de gestão (nunca culpando o operador) e proponha um bloqueio.",
        placeholder: "Cite Máquina/Medição, faça os 3 Porquês sistêmicos e proponha controle de calibração + pressostato/alarme..."
      }
    ],
    auditoriaCruzada: {
      papel: "Perito Revisor da Banca CSI (Teste de Solidez da Causa Raiz)",
      instrucao: "Troque o Dossiê CSI com um colega: leia os 5 Porquês de baixo para cima ('Portanto...') e verifique se a causa raiz é realmente sistêmica (gabarito simétrico / gestão visual / processo) ou se caiu na armadilha de culpar o operador."
    },
    desafioBonus: {
      titulo: "Custo da Não Qualidade (CNQ) com o Financeiro (2º Andar)",
      setorNpc: "Patrícia (Gerente Financeiro — 2º Andar Mezanino)",
      descricao: "Converse com Patrícia no 2º Andar e estime o Custo da Não Qualidade de um lote devolvido de 120 atuadores PV-400 (considere R$ 45/un de retrabalho + R$ 680 de frete reverso + R$ 1.200 de multa contratual). Compare esse prejuízo com o custo de um gabarito Poka-Yoke de R$ 350.",
      placeholder: "Calcule o CNQ total em R$, compare com o investimento no Poka-Yoke e redija um argumento de 3 linhas para a diretoria..."
    }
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
      { id: "pk_teste", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Resultados do Teste de Estresse Cruzado e Ensaio na Bancada PraxisVirtual", cols: ["Ensaio", "Tentativas de Erro Forçado", "Erros Bloqueados", "Ajustes Realizados"], rows: [
        ["Protótipo físico em bancada (Teste Cruzado)", "", "", ""],
        ["Bancada Poka-Yoke PraxisVirtual (10 peças — 0% escape)", "", "", ""]
      ]}
    ],
    desafioBonus: {
      titulo: "Versão 2.0 do Poka-Yoke (De Advertência para Controle Físico)",
      setorNpc: "Helena (Qualidade) + Eng. André (Lab. Smart 4.0)",
      descricao: "Se o seu protótipo físico do E08 for migrado para produção seriada na Fase 2 da PRAXIS, como evoluí-lo com um sensor óptico/indutivo ou pino guia metálico para garantir 0% de escape mesmo no 3º turno sob fadiga?",
      placeholder: "Descreva a evolução industrial do dispositivo (custo aproximado e retorno em redução de refugo)..."
    }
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
      { id: "ergo_tab", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Intervenções Ergonômicas NR-11 / NR-17 (Fase 2 · Linha B Submontagem)", cols: ["Fator Ergonômico", "Antes (Posto Baixo)", "Adequação Aplicada", "Custo (R$) / Redução %"], rows: [
        ["Altura de trabalho (Zona Neutra 90–102 cm)", "", "", ""],
        ["Limite de carga manual (≤ 20 kg)", "", "", ""],
        ["Movimentação auxiliar (Carrinho / Paleteira)", "", "", ""]
      ]},
      { id: "cnv_texto", tipo: "textarea", label: "Checklist Padrão de Passagem de Turno (1 → 2) e Roteiro CNV (Roberto / RH Camila)", placeholder: "Liste pendências objetivas de SST, qualidade e produção e redija sua fala usando Observação, Sentimento, Necessidade e Pedido (CNV)..." }
    ],
    desafioBonus: {
      titulo: "Reescrita em CNV de 2 Conflitos Reais de Chão de Fábrica",
      setorNpc: "Camila (Coordenadora de RH — 2º Andar) + Roberto (Sala DDS)",
      descricao: "Transforme duas falas agressivas em Comunicação Não Violenta (Observação + Sentimento + Necessidade + Pedido): (A) 'O 1º turno sempre deixa essa bancada uma bagunça!' e (B) 'Esse novato só atrasa a minha produção!'",
      placeholder: "Reescreva as falas A e B nos 4 passos da CNV e valide os critérios com Camila no 2º Andar..."
    }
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
      { id: "loto_passos", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Conferência dos 4 Passos de Energia Zero (LOTO — Subestação Externa 380V)", cols: ["Ordem", "Etapa Executada no Painel 380V", "EPI / Trava NR-10 / NR-12"], rows: [
        ["Passo 1", "", ""], ["Passo 2", "", ""], ["Passo 3", "", ""], ["Passo 4", "", ""]
      ]},
      { id: "juri_conc", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Fundamentação Técnico-Legal do Acidente (Parecer Perita Fernanda)", cols: ["Conceito", "Aplicação no Caso do Júri", "Normas (NR-01 / NR-10 / NR-12 / CAT)"], rows: [
        ["Imprudência", "", ""], ["Imperícia", "", ""], ["Negligência", "", ""]
      ]},
      { id: "veredito", tipo: "textarea", label: "Veredito do Júri e Protocolo Preventivo Anti-Burla / Direito de Recusa (SP3)", placeholder: "Registre responsabilidades apuradas, medidas técnicas invioláveis NR-12/LOTO e como acionar o Direito de Recusa (NR-01) sob pressão por meta..." }
    ],
    desafioBonus: {
      titulo: "Bloqueio Múltiplo (Garra LOTO com 3 Técnicos) + Energia Residual NR-13",
      setorNpc: "Líder Marcos (Manutenção) + Compressores NR-13 (Subestação Externa)",
      descricao: "Imagine que 1 eletricista, 1 mecânico e 1 técnico de robótica vão intervir juntos na célula. Como funciona o cadeado individual com garra multiplicadora LOTO? E além da energia elétrica 380V, qual outra energia perigosa existe na Subestação Externa (NR-13) que precisa ser purgada?",
      placeholder: "Explique a regra '1 pessoa = 1 cadeado individual' na garra LOTO e o alívio de energia pneumática (NR-13)..."
    }
  },
  {
    id: "T12",
    bloco: 4,
    encontro: "11",
    titulo: "Fábrica Puxada — Dinâmica Kanban, Supermercado FIFO, Milk Run e Lei de Little",
    tipo: "xlsx",
    arquivo: "arquivos/T12_Dinamica_Fabrica_Puxada_Kanban_FIFO.xlsx",
    resumo: "Calculadora ao vivo Empurrado × Puxado (Lei de Little) + dimensionamento real FIFO/Kanban/Milk Run no Galpão 2 Logística + prática NR-11.",
    special: "fabrica-puxada",
    allowSimlab: true,
    campos: [
      { id: "fifo_cfg", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Dimensionamento do Supermercado FIFO, e-Kanban e Milk Run (Calibre na Sala B4 e preencha seus valores)", cols: ["Setor / Fase PV-400", "Endereço FIFO (Rua-Mód-Nív)", "Cartões Kanban", "Ponto Pedido (Amarelo)", "Janela Milk Run / AGV (min)"], rows: [
        ["Fase 1 — Injetora PA66", "", "", "", ""],
        ["Fase 2 — Supermercado Submontagem", "", "", "", ""],
        ["Fase 3 — Embalagem & Paletização", "", "", "", ""]
      ]},
      { id: "km_analise", tipo: "textarea", label: "Análise Lean (Empurrado × Puxado, Lei de Little, Galpão 2 & Empilhadeira NR-11)", placeholder: "Compare WIP, Lead Time (W = WIP / λ), rupturas na simulação de 8h (Kanban_FIFO_B4.csv) e os cuidados NR-11 observados na operação do Galpão 2..." }
    ],
    desafioBonus: {
      titulo: "Cálculo Real de Endereçamento WMS + Rota AGV no Galpão 2",
      setorNpc: "Juliana (Supervisora Logística / PCP) + Galpão 2",
      descricao: "No Galpão 2, verifique as 4 Ruas de Porta-Paletes e explique qual critério (Curva ABC / giro de estoque) determina quais peças do PV-400 devem ficar nos níveis inferiores próximos à expedição e como a faixa exclusiva do AGV evita colisões com empilhadeiras.",
      placeholder: "Aplique Curva ABC ao endereçamento das Ruas R01–R04 e descreva as regras de segurança entre AGV e empilhadeira NR-11..."
    }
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
      { id: "visita_setup", tipo: "table", lockedCols: [0], allowAddRow: true, colSelects: { 2: ["Interno", "Externo"] }, label: "Cronoanálise Real do Setup de Injetora — Laboratório de Plásticos (SENAI)", cols: ["Etapa Observada (Troca/Preparação de Molde)", "Tempo Real (s)", "Classificação Atual", "Ação SMED (Externar / Engate Rápido + NR-12)", "Tempo Projetado (s)"], rows: [
        ["Separação prévia de molde, ferramentas e resina PA66", "", "Interno", "", ""],
        ["Parada segura, bloqueio NR-12 e verificação térmica", "", "Interno", "", ""],
        ["Retirada do molde anterior com talha e limpeza", "", "Interno", "", ""],
        ["Posicionamento, fixação e conexões do novo molde", "", "Interno", "", ""],
        ["Ajuste de parâmetros (temp./ciclo) e purga", "", "Interno", "", ""],
        ["Inspeção da 1ª peça PV-400 aprovada e liberação", "", "Interno", "", ""]
      ]},
      { id: "smed_linhab", tipo: "textarea", label: "Transferência SMED para a Fase 1 · Injetora PA66 + Talha 3D (150 s → ≤ 55 s) & Ferramentaria", placeholder: "Descreva como o pré-aquecimento externo na Ferramentaria, a Talha SMED e os engates rápidos reduziram o setup sem violar a Porta NR-12, e o impacto na Disponibilidade do OEE..." }
    ],
    desafioBonus: {
      titulo: "Cálculo de Ganho de Capacidade Produtiva com SMED (Lotes Menores)",
      setorNpc: "Ferramentaria + Fase 1 Injetora PA66",
      descricao: "Se a Injetora faz 6 trocas de molde por semana e o seu SMED economizou 95 segundos (ou mais) por troca no simulador — e na fábrica real de plásticos reduzisse de 45 min para 12 min — quantas carcaças extras do PV-400 (ciclo 30 s) passam a ser produzidas por mês sem comprar máquina nova?",
      placeholder: "Mostre o cálculo de horas ganhas/mês e peças extras PV-400 + por que SMED viabiliza lotes menores (Lean)..."
    }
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
      { id: "conama_tab", tipo: "table", lockedCols: [0], allowAddRow: true, colSelects: { 1: ["", "Azul — Papel", "Vermelho — Plástico", "Amarelo — Metal", "Verde — Vidro", "Laranja — Perigoso Classe I (NR-25)", "Retornável (Logística Reversa)"] }, label: "Matriz CONAMA 275 / NR-25 e Logística Reversa (Galpão 2)", cols: ["Resíduo Industrial", "Cor / Classe", "Risco de Contaminação Cruzada", "Destino / Logística Reversa"], rows: [
        ["Papelão limpo (embalagens)", "", "", ""],
        ["Aparas/borras de PA66 limpas (Moagem)", "", "", ""],
        ["Sucata metálica (aço/alumínio)", "", "", ""],
        ["Estopa ou embalagem com óleo (NR-25)", "", "", ""],
        ["Caixas KLT e Euro-Paletes retornáveis", "", "", ""]
      ]},
      { id: "roteiro_radio", tipo: "textarea", label: "Roteiro do Episódio 'Rádio da Fábrica / Dica de Turno' (1m30s–2m00s)", placeholder: "Escreva: Abertura (0:00-0:20) | Problema real (0:20-0:55) | Regra CONAMA 275/5Rs (0:55-1:35) | Chamada à ação para o turno (1:35-2:00)..." }
    ],
    desafioBonus: {
      titulo: "Política dos 5Rs + Economia Circular no PA66 e Embalagens KLT",
      setorNpc: "Central Ambiental CONAMA (Galpão 2) + Central de Polímeros",
      descricao: "Aplique os 5Rs (Repensar, Recusar, Reduzir, Reutilizar, Reciclar) à fabricação do PV-400 e estime o impacto de substituir caixas de papelão descartáveis por caixas KLT retornáveis no fornecimento entre Galpão 2 e Fase 2.",
      placeholder: "Relacione os 5Rs com exemplos práticos da PRAXIS e explique a diferença de custo/resíduo das caixas KLT..."
    }
  },
  {
    id: "T15",
    bloco: 4,
    encontro: "14",
    titulo: "SIPOC (PV-400), Consultoria 2º Andar, Priorização Orçamentária (R$ 5.000), Payback e 5W2H",
    tipo: "xlsx",
    arquivo: "arquivos/T15_SIPOC_ImpactoEsforco_5W2H.xlsx",
    resumo: "Mapeamento SIPOC ponta a ponta do PV-400 + roteiro de consultoria presencial com os 3 gerentes do Mezanino 2º Andar + cálculo de Payback Simples + 2 dilemas orçamentários + trava de teto R$ 5.000 + Auditoria Comitê Financeiro.",
    special: "budget-5w2h",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe print de um dos 3 Painéis 4K Dinâmicos do Mezanino 2º Andar (Financeiro, RH ou Marketing) ou do Analytics [O].",
    campos: [
      { id: "consultoria_mezanino", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Consultoria Corporativa Presencial no 2º Andar (Leitura dos Painéis 4K + Entrevista com os 3 Gerentes)", cols: ["Gerente / Sala (2º Andar)", "Indicador Lido no Painel 4K Ao Vivo", "Recomendação Coletada na Entrevista 3D"], rows: [
        ["Juliana (Escritório PCP)", "", ""],
        ["Patrícia (Financeiro & Contabilidade)", "", ""],
        ["Lucas (Marketing & Comercial · PV-400)", "", ""]
      ]},
      { id: "sipoc_resumo", tipo: "table", allowAddRow: true, label: "Mapeamento SIPOC Completo do Fluxo Produtivo do Atuador PV-400", cols: ["Suppliers (Fornecedores)", "Inputs (Entradas)", "Process (Etapas Fases 1–3)", "Outputs (Saídas)", "Customers (Clientes / OTIF)"], rows: [
        ["Recebimento / Forn. PA66 e Aço", "", "Fase 1 · Injeção PA66", "", ""],
        ["Almoxarifado MRO / Galpão 2", "", "Fase 2 · Submontagem NR-17", "", ""],
        ["Supermercado Kanban / Qualidade", "", "Fase 3 · Célula Robótica & Expedição", "", ""]
      ]},
      { id: "payback_tab", tipo: "table", allowAddRow: true, label: "Análise de Retorno Financeiro — Payback Simples (Investimento ÷ Economia Mensal)", cols: ["Melhoria Aprovada no Teto R$ 5.000", "Investimento (R$)", "Economia/Ganho Mensal Estimado (R$)", "Payback (Meses)", "Justificativa de Prioridade (Q1/Q2)"], rows: [
        ["", "", "", "", ""],
        ["", "", "", "", ""],
        ["", "", "", "", ""]
      ]},
      { id: "mezanino_parecer", tipo: "textarea", label: "Defesa Executiva do Plano 5W2H (Fechamento do Bloco 4 — Ficha SP4)", placeholder: "Defenda por que o pacote selecionado dentro do teto de R$ 5.000 gera o melhor equilíbrio entre segurança (NRs), qualidade, OEE e entrega ao cliente (OTIF)..." }
    ],
    casosPraticos: [
      {
        id: "e14_c1",
        titulo: "Dilema 1 — Corte Emergencial de 20% pela Diretoria (Teto cai para R$ 4.000)",
        contexto: "Após você fechar o plano em R$ 5.000, a Patrícia (Financeiro) avisa que a diretoria aprovou contingenciamento e reduziu a verba imediata para R$ 4.000,00.",
        perguntas: "1) Qual projeto do seu plano você moveria para a Fase 2 e quais ficam obrigatoriamente na Fase 1? 2) Que critério técnico-normativo (NR / Impacto × Esforço / Payback) sustenta o corte sem comprometer segurança?",
        placeholder: "Liste o que fica dentro de R$ 4.000, o que vai para Fase 2 e justifique sem cortar itens obrigatórios de NR..."
      },
      {
        id: "e14_c2",
        titulo: "Dilema 2 — Quebra de OTIF e Reclamação do Cliente (Letra C do SIPOC)",
        contexto: "O Lucas (Marketing) alerta que o principal cliente automotivo recebeu 2 pedidos do PV-400 atrasados e com 1 caixa fora de padrão, ameaçando reduzir o volume mensal em 30%.",
        perguntas: "1) Olhando o seu SIPOC, em quais elos (S, I, P ou O) nasceu esse atraso/desvio? 2) Quais 2 ações do seu 5W2H atacam diretamente o indicador OTIF (On-Time In-Full) e o NPS do cliente?",
        placeholder: "Conecte os elos do SIPOC às ações do 5W2H que recuperam prazo (On-Time) e qualidade (In-Full)..."
      }
    ],
    auditoriaCruzada: {
      papel: "Comitê Financeiro / Controladoria (Revisão Orçamentária & 5W2H)",
      instrucao: "Troque a tela com um colega: confira se o saldo do teto R$ 5.000 está positivo (zero estouro), se o cálculo de Payback faz sentido, se o 5W2H tem responsável (função, sem achismo) e prazo realista."
    },
    desafioBonus: {
      titulo: "Painel de KPIs Semanais da Gestão à Vista (Acompanhamento do 5W2H)",
      setorNpc: "Sala DDS/Kaizen + Painel Videowall CCO 4.0",
      descricao: "Para cada melhoria aprovada no seu plano 5W2H, defina 1 indicador semanal (KPI), a meta numérica, a fonte de coleta (ex.: Analytics, CSV, checklist 5S) e em qual quadro da planta PRAXIS ele ficará visível para o turno.",
      placeholder: "Monte a mini-matriz KPI × Meta × Fonte × Local de Gestão à Vista..."
    }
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
      { id: "smart_tab", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Tecnologias 4.0 Observadas no Lab. Smart 4.0 → Aplicação na Planta PRAXIS", cols: ["Componente / Instrumento", "Princípio de Funcionamento", "Onde Atua na Planta PV-400", "Ganho Operacional"], rows: [
        ["Sensor Indutivo (M18)", "", "", ""],
        ["Sensor Óptico / Capacitivo", "", "", ""],
        ["Instrumentação (Pressão/Temp./4–20 mA)", "", "", ""],
        ["CLP + Robô 6-Eixos (Fase 3)", "", "", ""],
        ["Painel SCADA / Torre Andon 4.0", "", "", ""]
      ]},
      { id: "smart_lgpd", tipo: "textarea", label: "Lógica CLP → Andon (3 Ciclos PDCA), Diagnóstico IA PraxisOS e Diretrizes LGPD", placeholder: "Explique os gatilhos Verde/Amarelo/Vermelho, o diagnóstico do Copiloto IA e por que dashboards e arquivos .simlab usam códigos anônimos (LGPD)..." }
    ],
    desafioBonus: {
      titulo: "Arquitetura IIoT — Do Sensor na Máquina ao Painel do 2º Andar",
      setorNpc: "Lab. Smart 4.0 (Cobot / Impressora 3D / Rack Edge) + CCO 4.0",
      descricao: "Descreva o caminho completo do dado industrial na PRAXIS (Sensor 4–20 mA / Digital → CLP S7-1500 → Rede Profinet/Edge → SCADA/CCO → Financeiro/PCP) e aponte 2 riscos de cibersegurança ou vazamento LGPD se essa rede não tiver controle de acesso.",
      placeholder: "Mapeie o fluxo Campo → CLP → Edge/SCADA → Gestão e liste 2 proteções de segurança da informação/LGPD..."
    }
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
      { id: "crise_tab", tipo: "table", lockedCols: [0, 1], allowAddRow: false, label: "Diário de Bordo — Simulado de Crise Total no CCO 4.0", cols: ["Alerta Simultâneo", "Setor & EPI Exigido", "Ordem de Prioridade / Ação Executada", "Norma Preservada"], rows: [
        ["Sobretemperatura / Alarme Elétrico", "Subestação Externa 380V (Luva NR-10)", "", ""],
        ["Falha Sensor / CLP na Linha", "CCO 4.0 / Lab. Smart 4.0", "", ""],
        ["Ruptura de Abastecimento Milk Run", "Galpão 2 Kanban (Capacete+Colete NR-11)", "", ""]
      ]},
      { id: "pop_passos", tipo: "table", lockedCols: [0], allowAddRow: true, label: "POP Visual Acessível de 1 Página (ABNT NBR 9050 / Lei 13.146/2015)", cols: ["Passo", "Pictograma / Cor Alto Contraste", "Instrução Curta (Verbo no Infinitivo)", "Recurso de Acessibilidade (PcD / Áudio / Altura)"], rows: [
        ["01", "EPI Obrigatório (Azul)", "", ""],
        ["02", "Conferência de Segurança (Amarelo)", "", ""],
        ["03", "Operação Padrão (Verde)", "", ""],
        ["04", "Emergência / Bloqueio (Vermelho)", "", ""]
      ]},
      { id: "pop_teste", tipo: "textarea", label: "Resultado do Teste de Usabilidade Cruzado (< 2 min) e Validação com Roberto", placeholder: "Quem testou o POP? Conseguiu executar com autonomia em menos de 2 minutos? Quais ajustes de contraste, fonte ou pictograma foram aplicados?" }
    ],
    desafioBonus: {
      titulo: "Checklist de Inclusão e Acessibilidade no Posto de Trabalho (NBR 9050)",
      setorNpc: "RH 2º Andar (Camila) + Fase 2 Submontagem",
      descricao: "Liste 4 adaptações físicas ou comunicacionais concretas (altura de alcance/painel, contraste visual, sinalização luminosa para pessoa surda, largura de corredor) para tornar a Fase 2 da PRAXIS 100% inclusiva conforme a Lei Brasileira de Inclusão.",
      placeholder: "Detalhe as 4 adaptações práticas citando NBR 9050 e Lei 13.146/2015..."
    }
  },
  {
    id: "T18",
    bloco: 5,
    encontro: "17",
    titulo: "Relatório Individual — Prova Prática Auditoria PraxisVirtual (C1 a C6) e Estudo Integrador",
    tipo: "docx",
    arquivo: "arquivos/T18_Relatorio_Individual_Auditoria_C1_C6.docx",
    resumo: "Importação do .simlab v3 SHA-256 individual (seed anti-cola) + justificativa técnica rigorosa C1–C6 + Estudo de Caso Integrador de Auditoria de 2ª Parte (para aproveitamento pleno das 4h durante a Recuperação Paralela).",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional (Pré-Hackathon E18): anexe print do setor-alvo escolhido na Planta PRAXIS ou do Painel Analytics [O] após sua prova individual.",
    campos: [
      { id: "audit_tab", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Justificativa Técnica Individual das Decisões (Critérios Críticos C1 a C6)", cols: ["Critério Crítico MSEP", "Ação Executada no Circuito B5_AUDIT", "Base Normativa / Resultado Obtido"], rows: [
        ["C1 — SST / EPIs por Setor / 5S / NR-17 / LOTO 380V", "", ""],
        ["C2 — Conferência 6 Lotes PV-400 / Quarentena / Poka-Yoke", "", ""],
        ["C3 — Fluxo Kanban-FIFO (G2) / SMED Injetora PA66 (≤ 55 s)", "", ""],
        ["C4 — Segregação CONAMA 275 / NR-25 & Logística Reversa", "", ""],
        ["C5 — Sensores, Instrumentação, CLP & 3 Ciclos PDCA (4.0)", "", ""],
        ["C6 — Ética, Encerramento de Turno NR-06 e SHA-256 Íntegro", "", ""]
      ]},
      { id: "rec_obs", tipo: "textarea", label: "Autoanálise Pós-Prova & Plano de Recuperação Paralela (se aplicável)", placeholder: "Qual estação exigiu maior rigor técnico? Se houve alguma pendência em C1–C6, descreva o ajuste técnico realizado..." }
    ],
    casosPraticos: [
      {
        id: "e17_c1",
        titulo: "Auditoria Integrada de 2ª Parte — Cenário 1 (SST + Manutenção + SMED)",
        contexto: "Durante auditoria de cliente na PRAXIS, o auditor flagrou um técnico trocando o molde da Fase 1 em 48 segundos (batendo a meta SMED), porém com a porta NR-12 burlada por fita adesiva e sem luva anticorte. A liderança alegou que 'o OEE subiu 12%'.",
        perguntas: "1) Como Auditor Interno, você aprova ou reprova essa prática? 2) Quais critérios MSEP (C1–C6) e NRs foram violados? 3) Como manter o setup ≤ 55 s de forma 100% segura e auditável?",
        placeholder: "Emita o parecer formal de auditoria conectando NR-12, NR-06, ética profissional e SMED legal (externar etapas + engate rápido)..."
      },
      {
        id: "e17_c2",
        titulo: "Auditoria Integrada de 2ª Parte — Cenário 2 (Qualidade + Logística + CONAMA + 4.0)",
        contexto: "No mesmo dia, o sensor óptico da Fase 3 parou de rejeitar caixas sem etiqueta, 15 lotes suspeitos foram misturados no porta-paletes do Galpão 2 e embalagens plásticas sujas de graxa foram jogadas no coletor Vermelho.",
        perguntas: "Estruture um plano de contenção imediata em 4 passos integrados envolvendo: (a) Qualidade/Quarentena, (b) Logística FIFO, (c) Meio Ambiente CONAMA/NR-25 e (d) Automação CLP/PDCA.",
        placeholder: "Detalhe as 4 ações imediatas coordenadas entre Qualidade, Logística, CONAMA e Lab. Smart 4.0..."
      }
    ],
    auditoriaCruzada: {
      papel: "Revisão de Pares Pós-Prova (Somente após finalizar o .simlab individual)",
      instrucao: "Após protocolar seu .simlab individual com o professor, revise com um colega aprovado os 2 cenários da Auditoria Integrada verificando se todas as normas (NR-06/10/12, CONAMA 275, FIFO e PDCA) foram citadas com rigor."
    },
    desafioBonus: {
      titulo: "Pré-Diagnóstico do Hackathon Inova+ (Ponte Direta para o E18)",
      setorNpc: "Setor-Alvo na Planta 3D + Painel Analytics [O]",
      descricao: "Já que você concluiu a Prova Individual com antecedência, percorra a planta 3D em busca da DOR REAL que pretende resolver no Hackathon Inova+ (E18): registre o setor, os dados-base atuais (OEE/parada/refugo/ergonomia) e 1 ideia inicial de protótipo.",
      placeholder: "Defina: Setor-alvo | Dor real medida em números | Ideia inicial de solução/protótipo para o E18..."
    }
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
      { id: "canvas_tab", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Parte 1 (ENC 18) — Canvas Hackathon Inova+ & Análise de Viabilidade", cols: ["Bloco do Canvas", "Definição Técnica com Base em Dados"], rows: [
        ["1. Dor / Problema Real (com dados Antes × Depois)", ""],
        ["2. Solução Inovadora Proposta", ""],
        ["3. Protótipo Tangível (Físico ou Digital)", ""],
        ["4. Ganho Operacional Mensurável (OEE / Tempo / Segurança)", ""],
        ["5. Custo Estimado, Payback e Viabilidade (Validação Financeiro)", ""],
        ["6. Conformidade com NRs, NBR 9050 e Sustentabilidade", ""]
      ]},
      { id: "pitch_roteiro", tipo: "textarea", label: "Parte 2 (ENC 19) — Roteiro do Vídeo/Podcast Demonstrativo (2 a 3 min)", placeholder: "Estruture: Gancho & Dor real (0:00–0:40) → Demonstração do Protótipo + Cenas 3D (0:40–1:50) → Ganho Quantitativo & Payback (1:50–2:40) → Fechamento (2:40–3:00)..." },
      { id: "sabatina_prep", tipo: "textarea", label: "Parte 3 (ENC 19) — Respostas Blindadas da Sabatina dos Tubarões", placeholder: "Registre as 3 objeções difíceis recebidas (custo/payback, adesão do 3º turno, riscos NR) e suas respostas fundamentadas..." }
    ],
    desafioBonus: {
      titulo: "Plano de Escalabilidade — Replicando a Solução para a Empresa Real",
      setorNpc: "Lucas (Marketing 2º Andar) + Patrícia (Financeiro 2º Andar)",
      descricao: "Imagine que um diretor da empresa parceira do SENAI se interessou pelo seu protótipo durante o Pitch. Quais seriam os 3 passos de implantação piloto em 30 dias numa fábrica real (treinamento, indicador de sucesso e custo de escala)?",
      placeholder: "Estruture o Plano Piloto de 30 dias para convencer um diretor industrial na Banca Final..."
    }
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
      { id: "dossie_check", tipo: "table", lockedCols: [0, 1], allowAddRow: false, colSelects: { 3: ["", "Postado no AVA ✓", "Em Revisão", "Pendente"] }, label: "Conferência do Dossiê Operacional Consolidado (Blocos 1 a 5)", cols: ["Bloco", "Principais Ferramentas Dominadas", "Indicador / Ganho Comprovado", "Status AVA"], rows: [
        ["Bloco 1 (ENC 01–04)", "NR-06, Mapa de Riscos, 5S, Espaguete, Pareto 80/20, APR", "", ""],
        ["Bloco 2 (ENC 05–08)", "OP×Lote PV-400, RNC, Quarentena, Ishikawa 6M, 5 Porquês, Poka-Yoke", "", ""],
        ["Bloco 3 (ENC 09–10)", "Ergonomia NR-17, Passagem de Turno CNV, LOTO 380V, Ética/Júri", "", ""],
        ["Bloco 4 (ENC 11–14)", "Kanban/FIFO, Lei de Little, SMED Injetora PA66, CONAMA 275, SIPOC/5W2H", "", ""],
        ["Bloco 5 (ENC 15–20)", "Smart 4.0/CLP/LGPD, Crise CCO, POP NBR 9050, Auditoria C1–C6, Hackathon", "", ""]
      ]},
      { id: "autoaval", tipo: "table", lockedCols: [0], allowAddRow: false, colSelects: { 1: ["", "5 — Excelente", "4 — Bom", "3 — Adequado", "2 — Em Desenvolvimento", "1 — Inicial"] }, label: "Autoavaliação Socioemocional (CS1–CS8)", cols: ["Competência Socioemocional", "Nota (1 a 5)", "Evidência Prática da Minha Trajetória na UC"], rows: [
        ["Comunicação assertiva, escuta ativa e CNV (CS2/CS5)", "", ""],
        ["Autogestão, disciplina operacional e gestão do tempo (CS8)", "", ""],
        ["Ética, segurança em 1º lugar e postura crítica (CS6/CS7)", "", ""],
        ["Proatividade, criatividade e resolução de problemas (CS4)", "", ""]
      ]},
      { id: "portfolio_txt", tipo: "textarea", label: "Resumo Profissional para Currículo / LinkedIn / Portfólio Técnico (4–6 linhas)", placeholder: "Sintetize sua experiência prática na Planta PRAXIS (PV-400), ferramentas Lean/Qualidade/SST/4.0 aplicadas e resultados quantitativos conquistados..." }
    ],
    desafioBonus: {
      titulo: "Plano de Desenvolvimento Individual (PDI — Próximos 6 Meses no SENAI/Indústria)",
      setorNpc: "Prof. Fabio (Centro de Treinamento SENAI) + Camila (RH)",
      descricao: "Defina 2 metas técnicas (ex.: aprofundar Excel/BI, CLP, Lean Six Sigma ou NRs) e 1 meta comportamental para os próximos 6 meses da sua carreira como Assistente de Produção Industrial (AIAP).",
      placeholder: "Escreva seu PDI com metas mensuráveis, prazo e ações práticas..."
    }
  }
];
