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
      { id: "entrevista_fernanda", tipo: "table", lockedCols: [0], allowAddRow: false, label: "Entrevista Técnica de Integração na Recepção SST (Eng. Fernanda — 3 Perguntas Obrigatórias no 3D)", instrucao: "O que fazer aqui: Converse com a Eng. Fernanda [E] na Recepção SST do Simulador 3D, pergunte os 3 temas abaixo (ou clique nos botões prontos do diálogo) e anote com suas palavras o que ela explicou e como aplicar na fábrica.", cols: ["Tema Perguntado à Eng. Fernanda", "Resumo Técnico da Resposta Obtida", "Aplicação Prática no Chão de Fábrica"], rows: [
        ["1. Diferença prática entre Perigo × Risco (NR-01/GRO)", "", ""],
        ["2. Por que EPC vem antes do EPI na hierarquia de controles?", "", ""],
        ["3. Regra de CA vigente e EPIs específicos por setor (NR-06)", "", ""]
      ]},
      { id: "riscos_setor", tipo: "table", lockedCols: [0], allowAddRow: true, syncWithRiskMap: true, instrucao: "O que fazer aqui: Para cada setor marcado no Mapa de Riscos 2D acima, escolha a cor/grupo e a intensidade (P/M/G) nos seletores, identifique o Perigo (fonte) × Risco (dano) e indique primeiro o EPC (proteção coletiva) e depois o EPI (NR-06).", colSelects: {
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
      { id: "auditoria_epis_nr06", tipo: "table", lockedCols: [0, 1, 2], allowAddRow: false, instrucao: "O que fazer aqui: Ao abrir o Dispenser de EPIs [E] no Vestiário do 3D (Aba 1 e Aba 2), anote na última coluna em qual setor cada EPI é obrigatório — e na última linha explique por que boné, tênis comum e óculos riscado/vencido são reprovados pela NR-06.", label: "Auditoria Completa do Dispenser Automático NR-06 (3 Básicos + 4 Específicos da Aba 2 + 3 Distratores)", cols: ["Equipamento / Item", "Categoria", "Nº CA / Validade", "Setor Exigido ou Motivo da Reprovação"], rows: [
        ["Botina c/ Biqueira Composite", "Básico (Circulação)", "CA 42108", ""],
        ["Óculos Policarbonato Antirrisco", "Básico (Circulação)", "CA 11268", ""],
        ["Protetor Auricular 19 dB", "Básico (Circulação)", "CA 14235", ""],
        ["Capacete + Colete Refletivo (NR-11)", "Específico (Aba 2)", "CA 31469", ""],
        ["Luvas Isolantes Classe 0 (NR-10)", "Específico (Aba 2)", "CA 28910", ""],
        ["Luvas Anticorte Nível 5 (NR-12)", "Específico (Aba 2)", "CA 35412", ""],
        ["Respirador PFF2 + Luva Química (CONAMA)", "Específico (Aba 2)", "CA 38944", ""],
        ["Distratores (Boné / Tênis / Óculos Riscado Vencido)", "Reprovado", "Sem CA / Vencido", ""]
      ]},
      { id: "just_epi", tipo: "textarea", instrucao: "Escreva em 4 a 6 linhas comparando o EPI real que você conferiu na oficina do SENAI (nº do CA) com a Planta PRAXIS e explicando por que o EPC vem antes do EPI.", label: "Síntese Técnica NR-06, Hierarquia de Controles e Comparativo Oficina SENAI × Planta PRAXIS", placeholder: "Compare os riscos/EPIs reais observados na oficina/escola do SENAI (CA na mão) com a Planta PRAXIS e justifique tecnicamente por que o EPI é sempre a última barreira..." }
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
    casosPraticos: [
      {
        id: "e02_c1",
        titulo: "Caso 1 — Seiri ou Seiton? (A gaveta cheia de chaves quebradas na bancada)",
        contexto: "Na bancada da oficina, um aprendiz encontrou 15 chaves misturadas: 6 em bom uso, 5 quebradas/espanadas e 4 duplicadas que ninguém usa há meses. Ele comprou etiquetas coloridas e organizou TODAS as 15 na parede.",
        perguntas: "1) Qual senso do 5S ele pulou ANTES de organizar (Seiton)? 2) O que deveria ser feito primeiro com as chaves quebradas e sem uso? 3) Qual a diferença prática entre Seiri e Seiton?",
        placeholder: "Explique por que o 1S (Seiri — descartar/separar o útil do inútil) sempre vem antes do 2S (Seiton — organizar)..."
      },
      {
        id: "e02_c2",
        titulo: "Caso 2 — Princípio de Incêndio no Painel Elétrico 380V (NR-23 + NR-26)",
        contexto: "Saiu fumaça de um painel elétrico na manutenção e um colega correu para pegar o extintor de Água Pressurizada (Classe A), mas o extintor de CO₂ ao lado estava tampado por um palete vazio.",
        perguntas: "1) Por que NUNCA se pode jogar água em incêndio elétrico (Classe C)? Qual extintor usar? 2) Qual norma (NR-23/NR-26) e cor de piso foram violadas ao colocar um palete na frente do extintor?",
        placeholder: "Cite choque elétrico, extintor CO₂/PQS (Classe C), NR-23 (área livre) e cor Vermelha da NR-26..."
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
    titulo: "Diagnóstico Inicial — Jornada 3D Automática & Análise Real na Oficina SENAI",
    tipo: "xlsx",
    arquivo: "arquivos/T03_Folha_Verificacao_Paradas.xlsx",
    resumo: "Sem precisar subir arquivos manualmente: sua Jornada de 8 Etapas no Simulador 3D sincroniza direto aqui no relatório automático! Depois você usa o Checklist da Oficina Real do SENAI para desenhar o Espaguete real, identificar desperdícios Lean e avaliar o OEE de forma visual (sem cálculos).",
    special: "e03-auto-oficina",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe até 2 fotos reais da Oficina Mecânica do SENAI (ou foto do rascunho de Espaguete feito no papel). O Espaguete do Simulador 3D entra sozinho pela sincronização automática!",
    campos: [
      {
        id: "analise_3d",
        tipo: "textarea",
        label: "Análise da sua Jornada 3D (Relatório Automático acima)",
        instrucao: "Olhe o Relatório Automático sincronizado do Simulador 3D acima (suas 8 etapas, metros caminhados, 285 s de paradas e os números de OEE) e responda de forma direta: qual etapa gerou mais atraso/desvio no trajeto e qual dos 3 pilares do OEE (Disponibilidade, Performance ou Qualidade) ficou mais baixo?",
        placeholder: "Ex.: A etapa que mais atrasou foi a Fase 1 (150 s na troca de molde) e subir/descer ao PCP aumentou muito o Espaguete (___ m). O pior pilar do OEE foi ___ (___%)."
      },
      {
        id: "desperdicios_oficina",
        tipo: "table",
        allowAddRow: true,
        label: "Desperdícios Lean Identificados na Oficina Real do SENAI",
        instrucao: "O que fazer aqui: Usando o Checklist de Campo na Oficina Mecânica real do SENAI (acima), anote 4 desperdícios reais que você presenciou hoje durante uma atividade na oficina (ex.: colega buscando chave longe, fila na máquina, peça fora de medida, material acumulado) e sugira 1 ideia simples para reduzir.",
        colSelects: {
          1: [
            "",
            "1. Transporte (mover peças/materiais demais)",
            "2. Estoque Excessivo (peças paradas / acúmulo)",
            "3. Movimentação (pessoas andando demais)",
            "4. Espera (máquina ou colega parado aguardando)",
            "5. Superprodução (produzir antes da hora)",
            "6. Superprocessamento (etapa desnecessária)",
            "7. Defeitos / Retrabalho (peça errada/refugo)",
            "+1. Talento Não Aproveitado (ideias ignoradas)"
          ]
        },
        colPlaceholders: [
          "Ex.: Torno / Bancada 02 da Oficina SENAI",
          "Selecione o desperdício Lean",
          "Ex.: Aluno foi 4 vezes ao armário longe buscar chaves e paquímetro",
          "Ex.: Deixar kit básico de ferramentas identificado perto da bancada"
        ],
        cols: ["Local / Posto na Oficina SENAI", "Desperdício Lean", "O que aconteceu na prática (Oficina Real)", "Ideia simples para reduzir na oficina"],
        rows: [
          ["", "", "", ""],
          ["", "", "", ""],
          ["", "", "", ""],
          ["", "", "", ""]
        ]
      },
      {
        id: "oee_visual_oficina",
        tipo: "table",
        lockedCols: [0, 1],
        allowAddRow: false,
        label: "Análise Visual do OEE na Oficina Real do SENAI (Sem Cálculos!)",
        instrucao: "O que fazer aqui: Você NÃO precisa fazer nenhuma conta! Avalie visualmente o que você observou hoje na Oficina Mecânica do SENAI escolhendo Alto, Médio ou Baixo para cada pilar do OEE e explicando em 1 frase o motivo real observado.",
        colSelects: {
          2: [
            "",
            "🟢 Alto (Quase sem perdas)",
            "🟡 Médio (Algumas perdas visíveis)",
            "🔴 Baixo (Muitas paradas / falhas)"
          ]
        },
        colPlaceholders: [
          "",
          "",
          "Escolha Alto / Médio / Baixo",
          "Ex.: A máquina ficou parada esperando ferramenta ou ajuste do professor..."
        ],
        cols: ["Pilar do OEE", "O que observar na Oficina (sem conta!)", "Nível Observado", "Evidência real vista na Oficina SENAI"],
        rows: [
          ["Disponibilidade (D)", "A máquina / bancada ficou produzindo ou parou muito esperando algo?", "", ""],
          ["Performance (P)", "O ritmo de trabalho na oficina foi fluido ou ficou travado/lento?", "", ""],
          ["Qualidade (Q)", "As peças/atividades saíram certas de 1ª ou houve erro/retrabalho?", "", ""]
        ]
      },
      {
        id: "espaguete_obs",
        tipo: "textarea",
        label: "Resumo do Diagnóstico Inicial — Espaguete, Gargalo e Prioridades para o Encontro 04",
        instrucao: "Responda em 4 frases curtas unindo sua vivência no Simulador 3D e na Oficina Real do SENAI: (1) O que o Diagrama Espaguete revelou; (2) Qual foi o principal gargalo/ponto de parada; (3) Qual pilar do OEE merece atenção primeiro; (4) Quais 2 melhorias priorizar no Encontro 04.",
        placeholder: "1) Nos Espaguetes (3D e Oficina) vimos muitas idas e vindas em ___. 2) Principal parada/gargalo: ___. 3) Pilar OEE prioritário: ___. 4) Duas melhorias para o Encontro 04: ..."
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
      instrucao: "Troque a tela com um colega: confira se o Relatório Automático do 3D sincronizou (8/8 etapas), se o Espaguete e os desperdícios da Oficina Real do SENAI estão bem descritos e se Transporte × Movimentação não foram trocados."
    },
    desafioBonus: {
      titulo: "Simulação Rápida de Ganho no OEE + Conversa com Carlos (Produção)",
      setorNpc: "Supervisor Carlos (Produção) + Juliana (PCP 2º Andar)",
      descricao: "Converse com o Supervisor Carlos no Simulador 3D após concluir a Jornada 8/8. Depois abra a Calculadora de OEE na Aba 2 (Biblioteca) e simule quanto ficaria o novo OEE se a Disponibilidade (D) subisse +15 pontos percentuais mantendo P e Q iguais!",
      placeholder: "Mostre o resultado da simulação (OEE antes ___% → OEE simulado ___%) e o que o Supervisor Carlos recomendou..."
    }
  },
  {
    id: "T04",
    bloco: 1,
    encontro: "04",
    titulo: "Pareto (80/20), 4 Melhorias 3D e Troca de Molde Real na Oficina/Injetora SENAI",
    tipo: "xlsx",
    arquivo: "arquivos/T04_Planilha_Pareto_80_20.xlsx",
    resumo: "Simples e direto: (1) No Simulador 3D, assista à aula na Sala SENAI, vista EPIs e siga a seta verde nas 4 Melhorias Pareto (285 s → 85 s, sincronizado direto aqui!); (2) Na Oficina/Injetora Real do SENAI, preencha a APR antes de agir e cronometre a Troca de Molde Real (Antes × Depois)!",
    special: "pareto",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe até 2 fotos da Troca de Molde real na Oficina/Injetora do SENAI (kit organizado / segurança NR-12) ou print do Painel OEE [O] no 3D.",
    checklistCampo: {
      titulo: "📋 Passo a Passo Simples do Encontro 04 (Simulador 3D + Troca de Molde na Oficina/Injetora SENAI)",
      tag: "Vale 25 pts no Bloco 1 (soma 100 pts!)",
      itens: [
        { id: "c1", titulo: "1. Sala de Aula SENAI no 3D (5 pts)", texto: "Entre na Sala SENAI, sente na carteira [E], assista aos slides do Prof. Fabio sobre Pareto 80/20 + APR e responda às 5 questões para destravar o acesso à fábrica." },
        { id: "c2", titulo: "2. 4 Melhorias no Simulador 3D + Saída NR-06 (8 pts)", texto: "Vista uniforme e EPIs no Vestiário, siga a seta verde nas 4 Melhorias Pareto (285 s → 85 s, -70,2%), devolva os EPIs, troque para roupa civil e clique em Salvar e Sair!" },
        { id: "c3", titulo: "3. APR + Troca de Molde Real na Oficina/Injetora do SENAI", texto: "Preencha a APR (logo abaixo) ANTES de encostar na máquina! Em equipe, cronometre a Troca de Molde Real Antes (sem preparo prévio) × Depois (kit de chaves/molde preparado antes + NR-12)." },
        { id: "c4", titulo: "4. Fechar Relatório no ERP & Gerar PDF do Bloco 1 (12 pts)", texto: "Registre os tempos reais da Troca de Molde, responda os 2 Casos Práticos, faça a Conferência em Duplas e gere o PDF Oficial (com a nota do Encontro e do Bloco 1) para subir no AVA!" }
      ]
    },
    campos: [
      {
        id: "oficina_pareto",
        tipo: "table",
        lockedCols: [0],
        allowAddRow: false,
        label: "Troca de Molde Real na Oficina / Injetora do SENAI (Antes × Depois com APR)",
        instrucao: "O que fazer aqui: Preencha durante a prática real de Troca de Molde na Oficina/Injetora do SENAI! Anote o tempo da 1ª troca (Antes), o que mais atrasou (Pareto), o tempo da 2ª troca organizada (Depois) e os cuidados de segurança (APR + EPC + EPI) respeitados pela equipe.",
        colSelects: {
          2: ["", "🔴 Demora procurando ferramentas / parafusos", "🟠 Molde não preparado / posicionado antes", "🟡 Falta de divisão clara de papéis na equipe", "🟢 Ajuste fino / alinhamento da máquina"]
        },
        colPlaceholders: [
          "",
          "Ex.: 12 min 40 s (ou 760 s)",
          "Escolha o maior atraso",
          "Ex.: Separamos chaves e molde no carrinho antes de parar · APR + trava NR-12 + Luva Anticorte"
        ],
        cols: ["Etapa da Troca de Molde Real (Oficina/Injetora SENAI)", "Tempo Cronometrado", "Maior Causa de Atraso (80/20)", "Melhoria Aplicada & Cuidado de Segurança (APR / EPI)"],
        rows: [
          ["Rodada 1 — Troca de Molde ANTES (padrão inicial)", "", "", ""],
          ["Rodada 2 — Troca de Molde DEPOIS (kit preparado + equipe organizada)", "", "", ""]
        ]
      },
      {
        id: "conclusao_pareto",
        tipo: "textarea",
        instrucao: "Responda em 3 frases simples: (1) No Simulador 3D, quanto caiu o tempo parado (285 s → ___ s) e se bateu a meta ≥ 30%; (2) Na Troca de Molde real na Oficina/Injetora do SENAI, quanto tempo a equipe economizou; (3) Qual cuidado de segurança (APR / NR-12) foi indispensável.",
        label: "Resumo Final — Ganho no Simulador 3D + Ganho na Troca de Molde Real (SENAI)",
        placeholder: "1) No 3D as paradas caíram de 285 s para ___ s (-___%, meta >= 30% batida!). 2) Na Troca de Molde real no SENAI baixamos de ___ para ___. 3) Segurança (APR/NR-12): ..."
      }
    ],
    casosPraticos: [
      {
        id: "e04_c1",
        titulo: "Caso 1 — Regra 80/20 na Prática: Qual Problema Atacar Esta Semana?",
        contexto: "A equipe de produção só tem tempo e verba nesta semana para atacar UMA das 4 paradas medidas no Encontro 03: Fase 1 Troca de Molde (150 s), Expedição Galpão 2 (60 s), Manutenção/Gargalo (45 s) ou Qualidade Rebarba (30 s). Um colega quer começar pela rebarba porque 'é mais rápido de mexer'.",
        perguntas: "1) Pelo Princípio de Pareto (80/20), qual causa deve ser atacada primeiro e quantos % das paradas totais (285 s) ela representa sozinha? 2) Por que atacar primeiro a menor causa (30 s) não resolve a meta de ≥ 30%?",
        placeholder: "Compare 150 s ÷ 285 s (52,6%) contra 30 s ÷ 285 s (10,5%) usando a regra dos poucos vitais (80/20)..."
      },
      {
        id: "e04_c2",
        titulo: "Caso 2 — 'É Rapidinho, Só 2 Minutos!' (APR Antes da Intervenção)",
        contexto: "Para acelerar a melhoria na Fase 1 (Injetora PA66), um operador decide ajustar o molde sem preencher a APR, sem colocar Luva Anticorte (NR-12) e deixando a porta de proteção destravada porque 'leva só 2 minutinhos'.",
        perguntas: "1) Por que a APR é obrigatória ANTES mesmo de tarefas rápidas? 2) Qual perigo grave existe ao burlar a porta NR-12 da injetora? 3) Cite 1 EPC e 1 EPI obrigatórios para fazer essa troca de forma segura.",
        placeholder: "Explique o papel preventivo da APR, o risco de esmagamento/queimadura na injetora e cite trava NR-12 (EPC) + Luva Anticorte (EPI)..."
      }
    ],
    auditoriaCruzada: {
      papel: "Revisor de Pareto & APR (Conferência em Duplas)",
      instrucao: "Troque a tela com um colega: confira se o Gráfico de Pareto está ordenado da maior causa para a menor, se a redução ≥ 30% foi comprovada no 3D (285 s → 85 s), se a APR citou EPC antes de EPI e se os 2 Casos Práticos estão coerentes."
    },
    desafioBonus: {
      titulo: "Custo da Hora Parada — Impacto Financeiro da Redução Comprovada",
      setorNpc: "Patrícia (Gerente Financeiro — 2º Andar Mezanino)",
      descricao: "Considerando que cada minuto de linha parada na PRAXIS custa R$ 28,00 (mão de obra + energia + máquina parada), calcule quanto dinheiro a sua redução de paradas (ex.: 200 s ≈ 3,33 min por ciclo × 4 ciclos/turno) economiza em 1 turno, em 1 semana (5 turnos) e em 1 mês (22 turnos).",
      placeholder: "Apresente o cálculo de economia em R$ (turno / semana / mês) e valide o impacto na margem com Patrícia..."
    }
  },
  {
    id: "T05",
    bloco: 1,
    encontro: "04",
    titulo: "APR das 4 Intervenções de Melhoria e Fechamento do Bloco 1 (Ficha SP1)",
    tipo: "docx",
    arquivo: "arquivos/T05_APR_Abastecimento.docx",
    resumo: "Análise Preliminar de Risco (APR) simplificada para as 4 melhorias reais do Pareto na Fábrica PRAXIS + Síntese do Bloco 1 (Ficha SP1).",
    allowSimlab: true,
    campos: [
      {
        id: "apr_rows",
        tipo: "table",
        lockedCols: [0],
        allowAddRow: true,
        instrucao: "O que fazer aqui: Preencha esta APR ANTES de realizar a Troca de Molde na Oficina/Injetora do SENAI e as melhorias no Simulador 3D! Escolha a Severidade no seletor e lembre: sempre escreva primeiro o EPC (proteção coletiva) e depois o EPI!",
        colSelects: {
          3: ["", "🔴 Alta (Risco Grave)", "🟡 Média (Moderado)", "🟢 Baixa (Leve)"]
        },
        colPlaceholders: [
          "",
          "Ex.: Molde pesado / superfície quente / empilhadeira / energia",
          "Ex.: Prensamento, queimadura, corte, atropelamento ou choque",
          "Escolha Severidade",
          "EPC: trava NR-12 / talha / faixa verde · EPI: Luva Anticorte / Botina"
        ],
        label: "Matriz de Análise Preliminar de Risco (APR) — Troca de Molde SENAI & 4 Melhorias 3D",
        cols: ["Atividade / Melhoria", "Perigo (Fonte)", "Risco / Possível Dano", "Severidade", "Controles (1º EPC · 2º EPI Obrigatório)"],
        rows: [
          ["1. Troca de Molde na Oficina/Injetora SENAI & Fase 1 (NR-12 · 150s -> 45s)", "", "", "", ""],
          ["2. Expedição Galpão 2 & Baia WMS — Fluxo de Cargas (NR-11 · 60s -> 15s)", "", "", "", ""],
          ["3. Manutenção / Gargalo Fase 2 — Ferramentas & Energia (NR-10 · 45s -> 15s)", "", "", "", ""],
          ["4. Sala de Qualidade — Inspeção de Rebarba NOK (NR-12 / NR-06 · 30s -> 10s)", "", "", "", ""]
        ]
      },
      {
        id: "sp1_resumo",
        tipo: "textarea",
        instrucao: "Feche o Bloco 1 (Encontros 01 a 04) em 4 linhas diretas: (1) Paradas Antes × Depois (285 s → 85 s); (2) Ganho de OEE observado no 3D; (3) O que mais marcou nas visitas à Oficina SENAI; (4) Seu maior aprendizado de SST + Lean no Bloco 1.",
        label: "Síntese de Fechamento do Bloco 1 (Ficha Técnica SP1 — Antes × Depois)",
        placeholder: "1) Paradas: 285 s -> ___ s (-___%). 2) OEE subiu para ___%. 3) Na Oficina SENAI aprendi que ___. 4) Maior lição do Bloco 1: ..."
      }
    ]
  },
  {
    id: "T06",
    bloco: 2,
    encontro: "05",
    titulo: "Conferência Documental dos 8 Lotes (PV-400), Propriedades de Materiais e RNC Formal",
    tipo: "docx",
    arquivo: "arquivos/T06_Pacote_OPs_e_RNC.docx",
    resumo: "Sem precisar subir CSV: sua conferência de 6 lotes na Sala de Qualidade 3D sincroniza direto aqui! Depois você audita os 8 lotes da OP-2026-408, compara Aço × Alumínio × PA66, abre 2 RNCs formais e responde 2 dilemas éticos.",
    special: "b2-conf-auto",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe print da Gaiola de Quarentena ou do Lab. de Ensaios de Materiais no Simulador 3D.",
    campos: [
      { id: "op_lotes", tipo: "table", lockedCols: [0, 1], allowAddRow: false, instrucao: "O que fazer aqui: Compare cada lote abaixo com o padrão oficial da OP-2026-408 (Rev. 03 | Parafuso M6×20 Aço SAE 1020 | Carcaça PA66-GF30 | 120 un | Validade vigente). Selecione a Classe de Material, decida Liberar (OK) ou Quarentena (NOK) e anote o motivo exato!", colSelects: {
          2: ["", "Ferroso (Aço)", "Não-Ferroso (Alumínio)", "Polímero (PA66)", "Não Identificado"],
          3: ["", "🟢 Liberar (OK)", "🔴 Quarentena (NOK)"]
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
      { id: "materiais_pv400", tipo: "table", lockedCols: [0, 1], allowAddRow: false, instrucao: "O que fazer aqui: Consulte o card 'Atuador PV-400' na Biblioteca PRAXIS (Aba 2) ou o Lab. de Materiais no 3D e preencha para que serve cada material e qual problema aconteceria se alguém trocasse sem autorização.", label: "Estudo de Materiais Industriais do Atuador PV-400 (Consulta Biblioteca PRAXIS + Lab. Materiais)", cols: ["Material", "Classe", "Propriedade-Chave (Resistência / Peso / Isolação)", "Onde entra no PV-400", "Risco se substituído sem engenharia"], rows: [
        ["Aço Carbono SAE 1020", "Ferroso", "", "", ""],
        ["Alumínio 6061", "Não-Ferroso", "", "", ""],
        ["Poliamida PA66-GF30 (30% Fibra)", "Polímero Termoplástico", "", "", ""]
      ]},
      { id: "rnc_formais", tipo: "table", allowAddRow: true, instrucao: "O que fazer aqui: Escolha 2 lotes que você mandou para Quarentena acima e abra 2 RNCs formais! Descreva apenas FATOS objetivos (nº da revisão, medida M8 vs M6, validade vencida — sem 'eu acho') e escolha a contenção imediata.", colSelects: {
          3: ["", "🔴 Segregar na Gaiola de Quarentena (Etiqueta Vermelha)", "🟡 Bloquear na Doca / Devolver ao Fornecedor", "🟠 Aguardar Concessão Formal Engenharia/Qualidade"]
        }, label: "Abertura de 2 Registros de Não Conformidade (RNC) Formais — Padrão Qualidade PRAXIS", cols: ["Nº RNC", "Lote Segregado", "Descrição Objetiva da Não Conformidade (Sem Achismo)", "Contenção Imediata", "Responsável / Prazo"], rows: [
        ["RNC-2026-01", "", "", "", ""],
        ["RNC-2026-02", "", "", "", ""]
      ]},
      { id: "rnc_just", tipo: "textarea", instrucao: "Escreva em 3 a 5 linhas como você manteria a postura ética e firme diante da cobrança por meta do turno, explicando o papel da rastreabilidade.", label: "Posicionamento Ético Frente à Pressão de Produção e Alinhamento com Helena & Paulo (Docas)", placeholder: "Descreva os critérios técnicos usados para manter os lotes divergentes na Gaiola de Quarentena diante da cobrança por meta do Supervisor Carlos..." }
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
    resumo: "Triagem visual prática na Oficina Real do SENAI usando Amostra-Padrão (Golden Sample) + alinhamento com Qualidade/Retrabalho no 3D + 2 Casos Práticos + Teste Cruzado em Duplas.",
    allowSimlab: false,
    allowPhotos: true,
    photoHint: "Anexe até 2 fotos reais da Amostra-Padrão (OK × NOK) e da bancada de triagem na Oficina SENAI.",
    checklistCampo: {
      titulo: "📋 Checklist Prático de Bancada — Triagem Visual com Amostra-Padrão (Oficina SENAI)",
      tag: "Prática real de inspeção!",
      itens: [
        { id: "c1", titulo: "1. Preparar a bancada segura (10 min)", texto: "Verifique boa iluminação, óculos de proteção (NR-06/NR-12), duas caixas separadas (Verde OK e Vermelha NOK) e a Amostra-Padrão (Golden Sample) bem visível." },
        { id: "c2", titulo: "2. Definir critérios objetivos sem 'eu acho' (15 min)", texto: "Antes de triar, combine critérios claros que qualquer turno entenda (ex.: rebarba perceptível ao toque ou trinca visível = NOK)." },
        { id: "c3", titulo: "3. Executar a triagem e contar OK × NOK (35 min)", texto: "Compare peça por peça com a Amostra-Padrão, anote as quantidades na tabela abaixo e fotografe 1 peça OK ao lado de 1 peça NOK." },
        { id: "c4", titulo: "4. Preencher Etiqueta Vermelha & Teste Cruzado (20 min)", texto: "Segregue o lote NOK e peça para um colega reinspecionar 5 peças usando APENAS seus critérios escritos para provar se são claros!" }
      ]
    },
    campos: [
      { id: "triagem", tipo: "table", lockedCols: [0], allowAddRow: true, instrucao: "O que fazer aqui: Preencha o critério objetivo de aprovação (OK) e reprovação (NOK) para cada atributo observado na triagem física da Oficina SENAI, lance quantas peças deram OK / NOK e escolha o destino do lote no seletor.", colSelects: {
          5: ["", "🟢 Liberar Lote (100% OK)", "🟡 Segregar NOK p/ Retrabalho", "🔴 Bloquear na Quarentena (Etiqueta Vermelha)"]
        }, label: "Inspeção Visual por Atributos (Critérios Objetivos entre Turnos — Oficina SENAI)", cols: ["Atributo Avaliado", "Critério Padrão OK", "Critério Objetivo NOK (Sem 'eu acho')", "Qtd OK", "Qtd NOK", "Decisão do Lote"], rows: [
        ["Superfície (rebarbas, riscos, empeno)", "", "", "", "", ""],
        ["Cor / Acabamento / Identificação", "", "", "", "", ""],
        ["Mistura de componentes / fixadores", "", "", "", "", ""],
        ["Integridade da embalagem / etiqueta", "", "", "", "", ""]
      ]},
      { id: "etiqueta_quar", tipo: "textarea", instrucao: "Preencha como se estivesse preenchendo uma Etiqueta Vermelha real de Quarentena: nº do lote, quantidade segregada, defeito objetivo encontrado e cuidados NR-11/NR-12 na bancada.", label: "Dados da Etiqueta Vermelha de Quarentena, Destino (Retrabalho/Descarte) e NR-11/NR-12", placeholder: "Informe código do lote, quantidade segregada, defeito objetivo verificado no teste cruzado entre turnos e cuidados NR-11/NR-12 na bancada..." }
    ],
    casosPraticos: [
      {
        id: "e06_c1",
        titulo: "Caso 1 — Critério Subjetivo entre o 1º e o 2º Turno ('Para mim tá bom!')",
        contexto: "No 1º turno, o inspetor aprovou 40 carcaças com riscos leves na lateral. No 2º turno, outro inspetor reprovou exatamente as mesmas 40 peças dizendo que 'estavam feias demais'. Não havia Amostra-Padrão na bancada.",
        perguntas: "1) Por que critérios vagos como 'meio riscado' ou 'feio' geram briga entre turnos? 2) Como a Amostra-Padrão (Golden Sample) + fotos OK × NOK resolvem esse problema definitivamente?",
        placeholder: "Explique a diferença entre inspeção subjetiva × critério objetivo com Amostra-Padrão (Golden Sample)..."
      },
      {
        id: "e06_c2",
        titulo: "Caso 2 — Caixa Sem Etiqueta Misturada ao Lado da Esteira",
        contexto: "Durante a triagem, você encontra uma caixa azul com 18 atuadores PV-400 sem nenhuma etiqueta de lote nem identificação OK/NOK encostada perto da expedição.",
        perguntas: "1) Você pode misturar essas 18 peças no lote aprovado porque 'parecem novas'? Por quê? 2) Qual o procedimento imediato correto (Quarentena / Etiqueta Vermelha / Reinspeção 100%)?",
        placeholder: "Cite rastreabilidade, risco de enviar defeito oculto ao cliente e segregação obrigatória com Etiqueta Vermelha..."
      }
    ],
    auditoriaCruzada: {
      papel: "Inspetor do 2º Turno (Teste Cruzado de 5 Peças / Critérios)",
      instrucao: "Troque a tela com um colega: leia APENAS os critérios escritos na tabela acima (sem explicação verbal!) e confira se você chegaria ao mesmo veredito OK/NOK em 5 peças. Aponte qualquer palavra vaga ('meio', 'um pouco', 'parece')."
    },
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
    resumo: "Investigação CSI em campo (entrevistas 3D com Roberto, Helena, Carlos e Analytics [O]), separação Fato × Opinião, Diagrama Ishikawa 6M, cadeia 5 Porquês com Prova Reversa ('Portanto...'), 2 mini-casos e Banca CSI.",
    allowSimlab: false,
    allowPhotos: true,
    photoHint: "Opcional: anexe print do Painel Analytics [O] (gráfico de refugo) ou da Fase 2 Submontagem no Simulador 3D.",
    checklistCampo: {
      titulo: "📋 Roteiro do Investigador CSI — Passo a Passo no 3D e no ERP",
      tag: "Regra de ouro: nunca culpe o operador!",
      itens: [
        { id: "c1", titulo: "1. Olhar o Boletim & Analytics [O] no 3D (15 min)", texto: "Abra o Painel OEE [O] no Simulador 3D e visite a Fase 2 (Submontagem) para ver onde nascem os refugos do PV-400." },
        { id: "c2", titulo: "2. Interrogar as 3 testemunhas no 3D (25 min)", texto: "Fale com Roberto (Sala DDS), Helena (Qualidade/PCP) e Carlos (Produção) separando o que é FATO comprovável do que é OPINIÃO." },
        { id: "c3", titulo: "3. Preencher Ishikawa 6M + 5 Porquês (40 min)", texto: "Distribua os fatos nos 6 Ms e faça os 5 Porquês testando a leitura de baixo para cima com a palavra 'PORTANTO...'." }
      ]
    },
    campos: [
      { id: "csi_pistas", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Anote o que cada chefia/painel revelou no Simulador 3D. Separe com rigor: na 2ª coluna só entra FATO comprovável (número, peça, processo); na 3ª coluna o achismo/culpa que o investigador CSI deve descartar!", label: "Pistas Coletadas nas Entrevistas 3D na Planta PRAXIS (Separe Fato Verificável × Opinião/Achismo)", cols: ["Testemunha / Fonte", "Evidência Factual Verificável (Fato)", "Ruído / Suposição a Descartar (Opinião)"], rows: [
        ["Roberto (Sala DDS / 2º Turno)", "", ""],
        ["Helena (Sala de Qualidade / Recebimento)", "", ""],
        ["Carlos (Supervisor / Fase 2 Submontagem)", "", ""],
        ["Painel Analytics [O] (Refugo & Paradas)", "", ""]
      ]},
      { id: "ishikawa", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Organize os fatos coletados nos 6 Ms da Espinha de Peixe (Ishikawa) e use o seletor para marcar quais 2 ou 3 causas são realmente críticas.", colSelects: { 2: ["", "🔴 Sim — Causa Crítica", "⚪ Não — Secundária"] }, label: "Diagrama de Ishikawa (6M) — Efeito: Lotes PV-400 Devolvidos por Montagem Invertida / Mistura", cols: ["M (Categoria)", "Causas Prováveis Baseadas em Fatos (Sem Achismos)", "É Causa Crítica?"], rows: [
        ["Método", "", ""], ["Máquina / Dispositivo (Gabarito)", "", ""], ["Material", "", ""],
        ["Mão de Obra (Treinamento/Turno)", "", ""], ["Meio Ambiente (Iluminação/Layout)", "", ""], ["Medição / Inspeção", "", ""]
      ]},
      { id: "cinco_porques", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Aprofunde a causa crítica até a falha no PROCESSO/GABARITO (nunca pare em 'falta de atenção'!). Na 3ª coluna, leia de baixo para cima começando por 'PORTANTO...' para testar se a lógica fecha!", label: "Cadeia dos 5 Porquês + Teste de Lógica Reversa ('Portanto...') — Proibido Parar em 'Culpa do Operador'", cols: ["Nível", "Por quê? (Baseado em Evidências)", "Prova Reversa (Leia de baixo p/ cima: 'Portanto...')"], rows: [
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
    resumo: "Construção do protótipo físico Poka-Yoke em sala + Teste de Estresse Cruzado + validação 0% escape sincronizada direto do Simulador 3D (B2_POKAYOKE) + 2 Casos Práticos + Conferência em Duplas.",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe até 2 fotos do seu protótipo físico Poka-Yoke construído em sala + print da esteira desviando peças NOK no 3D!",
    checklistCampo: {
      titulo: "📋 Checklist Maker — Construção & Teste do Protótipo Poka-Yoke em Sala (SENAI)",
      tag: "Mão na massa · 0% de escape!",
      itens: [
        { id: "c1", titulo: "1. Escolher o erro a impedir (10 min)", texto: "Defina qual erro real do PV-400 (encaixe invertido, peça faltando ou mistura de parafuso) seu dispositivo físico vai bloquear." },
        { id: "c2", titulo: "2. Prototipar com materiais simples (45 min)", texto: "Use papelão, EVA, palitos, gabarito recortado ou guias assimétricos (pino deslocado) para que a peça errada NÃO encaixe fisicamente." },
        { id: "c3", titulo: "3. Teste de Estresse Cruzado (20 min)", texto: "Troque o protótipo com outra dupla: tente montar errado de propósito 5 vezes! Se alguma peça errada passar, reforce o bloqueio." },
        { id: "c4", titulo: "4. Validar no Simulador 3D + Foto (25 min)", texto: "No 3D (B2_POKAYOKE), vista Luva NR-12, valide a Bancada Poka-Yoke (sincroniza automático!) e anexe a foto do seu protótipo abaixo." }
      ]
    },
    campos: [
      { id: "pk_teste", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Registre quantas vezes vocês tentaram forçar o erro no protótipo físico (e no 3D), quantas o Poka-Yoke bloqueou e classifique o nível do dispositivo no seletor!", colSelects: {
          1: ["", "🛡️ Controle (Bloqueio Físico — Impede o erro)", "🔔 Advertência (Alerta Visual/Sonoro)"]
        }, label: "Resultados do Teste de Estresse Cruzado (Sala) e Ensaio 3D (Bancada B2_POKAYOKE)", cols: ["Ensaio Realizado", "Tipo de Poka-Yoke", "Tentativas Forçadas / Bloqueadas", "Ajustes Feitos Após o Teste"], rows: [
        ["Protótipo físico em sala (Teste Cruzado com colega)", "", "", ""],
        ["Bancada Poka-Yoke Simulador 3D (0% escape — auto-sync)", "", "", ""]
      ]},
      { id: "pk_spec", tipo: "textarea", instrucao: "Explique em 4 frases como funciona seu dispositivo físico, quais materiais usou, quanto custaria e como a Gestão Visual (OK verde / NOK vermelho) ajuda qualquer operador novo.", label: "Especificação do Poka-Yoke (Controle × Advertência) e Gestão Visual — Fechamento SP2", placeholder: "Explique como o dispositivo impede fisicamente a montagem invertida ou mistura de peças do PV-400, materiais utilizados, custo estimado e gestão visual OK/NOK..." }
    ],
    casosPraticos: [
      {
        id: "e08_c1",
        titulo: "Caso 1 — Por que um Cartaz 'ATENÇÃO: NÃO MONTE INVERTIDO!' Não é Poka-Yoke de Controle?",
        contexto: "Após 12 peças invertidas na Fase 2, o líder imprimiu um cartaz gigante vermelho 'CUIDADO AO ENCAIXAR O CONECTOR!' e colou na parede. Na semana seguinte, no fim do 3º turno, mais 8 peças saíram invertidas.",
        perguntas: "1) Qual a diferença entre Poka-Yoke de ADVERTÊNCIA e Poka-Yoke de CONTROLE (bloqueio físico)? 2) Dê 1 exemplo do nosso dia a dia (ex.: chip de celular, tomada ou USB) onde o formato físico impede o erro mesmo cansado.",
        placeholder: "Explique por que cartaz depende 100% da memória/atenção humana, enquanto um pino/chanfro assimétrico bloqueia o erro fisicamente..."
      },
      {
        id: "e08_c2",
        titulo: "Caso 2 — Segurança NR-12 ao Instalar o Dispositivo na Linha",
        contexto: "A equipe projetou uma chapa metálica com quinas vivas como gabarito na Fase 2. Na pressa de testar, o aprendiz foi encaixar o gabarito sem Luva Anticorte (NR-12) e sem travar a esteira.",
        perguntas: "1) Qual EPI específico do Dispenser (com CA) é obrigatório nessa atividade? 2) Que melhoria simples no próprio gabarito (EPC / projeto) elimina o risco de corte para sempre?",
        placeholder: "Cite Luvas Anticorte NR-12 (CA 35412), bloqueio da esteira e arredondar/rebarbar as quinas (EPC de projeto)..."
      }
    ],
    auditoriaCruzada: {
      papel: "Testador de Estresse Poka-Yoke (Conferência em Duplas)",
      instrucao: "Teste o protótipo físico e o relatório de um colega tentando montar errado de propósito: o dispositivo realmente bloqueia o erro (0% escape) ou depende só de aviso visual? Registre seu parecer abaixo."
    },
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
    resumo: "Adequação NR-11/NR-17 na Fase 2 (sincronizada automaticamente do 3D!) + Dinâmica de Comunicação Não Violenta (CNV) em sala + 2 Casos Práticos + Conferência em Duplas.",
    allowSimlab: true,
    checklistCampo: {
      titulo: "📋 Roteiro Prático — Adequação NR-17 no 3D + Dinâmica CNV em Sala (SENAI)",
      tag: "Ergonomia + Comunicação Respeitosa",
      itens: [
        { id: "c1", titulo: "1. Ajustar a Estação NR-17 no 3D (25 min)", texto: "No 3D (B3_ERGO), ajuste altura 90–102 cm, carga ≤ 20 kg e recursos até R$ 3.500 (auto-sync no ERP!). Empurre um carrinho [E] e visite Roberto na Sala DDS." },
        { id: "c2", titulo: "2. Dinâmica 'Telefone sem Fio Industrial' (25 min)", texto: "Em grupo na sala, passe uma ocorrência de turno de colega em colega e observe como ruídos sem checklist distorcem a informação!" },
        { id: "c3", titulo: "3. Roleplay de Passagem de Turno em CNV (30 min)", texto: "Pratique com um colega uma passagem do 1º para o 2º turno usando os 4 passos da CNV (Observação → Sentimento → Necessidade → Pedido), sem acusar ninguém." }
      ]
    },
    campos: [
      { id: "ergo_tab", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Registre os parâmetros que você validou na Estação NR-17 do Simulador 3D (Zona Neutra 90–102 cm, limite ≤ 20 kg, Mesa Pantográfica + Paleteira + Micropausas dentro de R$ 3.500) e escolha o principal ganho no seletor.", colSelects: {
          3: ["", "🟢 Reduz sobrecarga lombar (NR-17)", "🔵 Elimina transporte manual pesado (NR-11)", "🟡 Reduz fadiga e mantém Performance (OEE)"]
        }, label: "Intervenções Ergonômicas NR-11 / NR-17 (Fase 2 · Linha B Submontagem)", cols: ["Fator Ergonômico", "Antes (Posto Baixo)", "Adequação Aplicada no 3D (e Custo R$)", "Principal Benefício NR-11/NR-17"], rows: [
        ["Altura de trabalho (Zona Neutra 90–102 cm)", "", "", ""],
        ["Limite de carga manual (≤ 20 kg)", "", "", ""],
        ["Movimentação auxiliar (Carrinho / Paleteira)", "", "", ""]
      ]},
      { id: "cnv_texto", tipo: "textarea", instrucao: "Escreva: (1) Um Checklist curto de 4 itens para passagem de turno (Segurança, Qualidade, Produção e Pendências); (2) Uma fala curta de passagem de turno usando os 4 passos da CNV (sem culpar o colega).", label: "Checklist Padrão de Passagem de Turno (1º → 2º) e Roteiro CNV (Roberto / RH Camila)", placeholder: "Checklist (4 itens): 1. SST... 2. Qualidade... | Fala CNV: 'Notei que (Observação)... fico preocupado (Sentimento)... porque precisamos (Necessidade)... podemos combinar (Pedido)?'" }
    ],
    casosPraticos: [
      {
        id: "e09_c1",
        titulo: "Caso 1 — Empurrando Caixa de 28 kg no Braço ('Sou Forte, Não Preciso de Carrinho!')",
        contexto: "Um aprendiz preferiu carregar 12 caixas de 28 kg de peças SAE 1020 nos braços em vez de usar a paleteira/carrinho plataforma (NR-11) disponível a 3 metros, curvando a coluna para pegá-las direto do chão.",
        perguntas: "1) Quais 2 regras da NR-11 e NR-17 foram desrespeitadas? 2) Quais danos à saúde podem ocorrer ao longo do tempo e como a Mesa Pantográfica + Carrinho resolvem o problema?",
        placeholder: "Cite o limite seguro (≤ 20 kg / Zona Neutra 90–102 cm), risco de lesão lombar/L.E.R. e o uso do carrinho/mesa pantográfica..."
      },
      {
        id: "e09_c2",
        titulo: "Caso 2 — Passagem de Turno com Acusação × Passagem em CNV",
        contexto: "Na troca do 1º para o 2º turno, a bancada ficou sem parafusos M6 e o colega do 2º turno gritou: 'Vocês do 1º turno são preguiçosos e nunca abastecem nada direito!'. O clima ficou péssimo e houve atraso de 15 minutos.",
        perguntas: "1) Por que começar com rótulo ('preguiçosos') trava a solução do problema? 2) Reescreva essa abordagem em 1 frase respeitosa usando os 4 passos da CNV (Observação, Sentimento, Necessidade, Pedido).",
        placeholder: "Mostre a fala em CNV focada no fato (caixa vazia de M6) e no pedido combinável, sem atacar a pessoa..."
      }
    ],
    auditoriaCruzada: {
      papel: "Parceiro de Roleplay CNV & Ergonomia (Conferência em Duplas)",
      instrucao: "Leia a fala de passagem de turno CNV do colega em voz alta: ela realmente descreve o fato sem julgar/acusar? E o orçamento ergonômico da Fase 2 ficou dentro de R$ 3.500 com altura 90–102 cm?"
    },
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
    resumo: "4 passos LOTO na Subestação Externa 380V (sincronizados do 3D!) + Júri Simulado em sala diferenciando Imprudência, Imperícia e Negligência + 2 Casos Práticos + Revisão em Duplas.",
    allowSimlab: true,
    checklistCampo: {
      titulo: "📋 Checklist do Júri Simulado & Bloqueio LOTO 380V (3D + Sala SENAI)",
      tag: "Segurança Elétrica + Ética Industrial",
      itens: [
        { id: "c1", titulo: "1. Executar LOTO 380V no Simulador 3D (30 min)", texto: "Retire Luvas Isolantes NR-10 (CA 28910), saia pela Porta Oeste até a Subestação Externa 380V e conclua os 4 passos na ordem exata (auto-sync ERP!)." },
        { id: "c2", titulo: "2. Preparar o Papel no Júri Simulado (30 min)", texto: "Organize os argumentos da sua bancada (Acusação, Defesa, Perícia SST ou Júri) consultando a Biblioteca e a Eng. Fernanda no 3D." },
        { id: "c3", titulo: "3. Sessão de Júri & Veredito Ético (50 min)", texto: "Apresente argumentos baseados em NR-01/NR-10/NR-12, diferencie Imprudência × Imperícia × Negligência e vote o Protocolo Anti-Burla!" }
      ]
    },
    campos: [
      { id: "loto_passos", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Anote na ORDEM EXATA os 4 passos de Energia Zero que você executou no Painel 380V da Subestação Externa no Simulador 3D e selecione o foco de segurança de cada passo.", colSelects: {
          2: ["", "⚡ Desligar / Seccionar fonte 380V (Luva NR-10)", "🔒 Travar com Cadeado Individual (Lockout)", "🏷️ Identificar com Etiqueta (Tagout)", "✅ Testar Energia Zero (0V / Botoeira)"]
        }, label: "Conferência dos 4 Passos de Energia Zero (LOTO — Subestação Externa 380V)", cols: ["Ordem", "Etapa Executada no Painel 380V", "Barreira / Ação NR-10 / NR-12"], rows: [
        ["Passo 1", "", ""], ["Passo 2", "", ""], ["Passo 3", "", ""], ["Passo 4", "", ""]
      ]},
      { id: "juri_conc", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Diferencie os 3 conceitos ético-legais do Júri Simulado escolhendo o resumo correto no seletor e explicando como apareceu no caso debatido em sala.", colSelects: {
          1: ["", "Agir sem cautela / burlar regra sabendo do risco", "Falta de qualificação / treinamento para a tarefa", "Omissão / deixar de fazer manutenção ou fiscalizar"]
        }, label: "Fundamentação Técnico-Legal do Acidente (Parecer Perita Fernanda & Júri)", cols: ["Conceito", "Definição Prática", "Exemplo no Caso do Júri + Norma (NR-01/10/12)"], rows: [
        ["Imprudência", "", ""], ["Imperícia", "", ""], ["Negligência", "", ""]
      ]},
      { id: "veredito", tipo: "textarea", instrucao: "Registre o veredito final do Júri, 2 medidas invioláveis para impedir burla de segurança e como o aprendiz deve usar o Direito de Recusa (NR-01) diante de risco grave.", label: "Veredito do Júri e Protocolo Preventivo Anti-Burla / Direito de Recusa (SP3)", placeholder: "Registre responsabilidades apuradas, medidas técnicas invioláveis NR-12/LOTO e como acionar o Direito de Recusa (NR-01) sob pressão por meta..." }
    ],
    casosPraticos: [
      {
        id: "e10_c1",
        titulo: "Caso 1 — 'Já Desliguei o Disjuntor, Não Precisa de Cadeado!' (Falta do Passo 2 e 4)",
        contexto: "Um técnico desligou o disjuntor do painel 380V para trocar um contator, mas não colocou cadeado individual nem testou energia zero. Outro operador achou que o painel tinha caído por engano e religou a chave.",
        perguntas: "1) Quais dois passos do LOTO teriam evitado esse acidente fatal? 2) Por que o Passo 4 (Testar Energia Zero) é indispensável mesmo depois de desligar o disjuntor?",
        placeholder: "Cite o Cadeado Individual + Etiqueta (Passos 2 e 3) e a verificação física de 0V/energia residual (Passo 4)..."
      },
      {
        id: "e10_c2",
        titulo: "Caso 2 — Direito de Recusa (NR-01) sob Pressão de Entrega",
        contexto: "Um supervisor pede para um jovem aprendiz (sem curso NR-10) entrar na Subestação 380V para 'só apertar um fio solto' e liberar a linha antes do caminhão sair.",
        perguntas: "1) Aceitar essa tarefa caracterizaria Imperícia, Imprudência ou Negligência? 2) O aprendiz tem amparo legal na NR-01 (Direito de Recusa) para recusar com respeito e chamar a Manutenção/SST?",
        placeholder: "Explique a falta de habilitação NR-10 (imperícia/negligência de quem mandou) e como exercer o Direito de Recusa com postura profissional..."
      }
    ],
    auditoriaCruzada: {
      papel: "Escrivão / Revisor da Ata do Júri (Conferência em Duplas)",
      instrucao: "Confira a Ata do colega: os 4 passos LOTO estão na sequência exata (1.Desligar → 2.Cadeado → 3.Etiqueta → 4.Testar 0V)? Imprudência, Imperícia e Negligência não foram trocadas?"
    },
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
    resumo: "Calculadora automática Empurrado × Puxado (Takt & Lei de Little sem conta manual!) + Dinâmica Física em Sala + Calibração Kanban/FIFO no Galpão 2 (auto-sync 3D!) + 2 Casos Práticos + Conferência em Duplas.",
    special: "fabrica-puxada",
    allowSimlab: true,
    checklistCampo: {
      titulo: "📋 Checklist da Dinâmica Física 'Fábrica Puxada' em Sala (SENAI)",
      tag: "Vivência prática: Empurrado × Puxado!",
      itens: [
        { id: "c1", titulo: "1. Montar as 3 bancadas + Mini-Supermercado (15 min)", texto: "Organize em sala os postos (Fase 1, Fase 2, Fase 3), o Supermercado FIFO e a bandeja do Milk Run com cartões Kanban." },
        { id: "c2", titulo: "2. Rodada 1 — Sistema Empurrado (20 min)", texto: "Produza sem limite de estoque e lance na Calculadora acima: total produzido, peças OK, pilha de peças paradas (WIP) e rupturas!" },
        { id: "c3", titulo: "3. Rodada 2 — Sistema Puxado Kanban/FIFO (25 min)", texto: "Só produza quando o cartão Kanban voltar! Lance os números na Calculadora acima e compare o Lead Time automático (Lei de Little)." },
        { id: "c4", titulo: "4. Calibrar Galpão 2 no 3D (25 min)", texto: "No 3D (B4_KANBAN), retire Capacete+Colete NR-11, ative FIFO (2–3 cartões, WIP 6–12) no Galpão 2 (sincroniza automático!) e teste a empilhadeira." }
      ]
    },
    campos: [
      { id: "fifo_cfg", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Preencha o endereço FIFO e os parâmetros que vocês usaram no Supermercado Kanban do Galpão 2 (ou na dinâmica da sala) e escolha o tipo de fluxo no seletor.", colSelects: {
          1: ["", "🟢 Fluxo Puxado (Kanban / FIFO)", "🔴 Fluxo Empurrado (Sem limite WIP)"]
        }, label: "Dimensionamento do Supermercado FIFO, e-Kanban e Milk Run (Galpão 2)", cols: ["Setor / Fase PV-400", "Modo de Fluxo", "Cartões Kanban / Ponto Pedido", "Janela Milk Run / AGV (min)", "Cuidado NR-11 no Abastecimento"], rows: [
        ["Fase 1 — Injetora PA66", "", "", "", ""],
        ["Fase 2 — Supermercado Submontagem", "", "", "", ""],
        ["Fase 3 — Embalagem & Paletização", "", "", "", ""]
      ]},
      { id: "km_analise", tipo: "textarea", instrucao: "Explique em 4 frases curtas olhando os cartões verdes da Calculadora acima: o que aconteceu com o estoque parado (WIP), o tempo de travessia (Lead Time) e as rupturas ao trocar de Empurrado para Puxado!", label: "Análise Lean (Empurrado × Puxado, Lei de Little, Galpão 2 & Empilhadeira NR-11)", placeholder: "Compare WIP, Lead Time automático (Lei de Little), rupturas da Rodada 1 → Rodada 2 e os cuidados NR-11 no Galpão 2..." }
    ],
    casosPraticos: [
      {
        id: "e11_c1",
        titulo: "Caso 1 — A Armadilha da Superprodução ('Vamos Fazer Estoque p/ Garantir!')",
        contexto: "Na Rodada Empurrada, a Fase 1 produziu 30 carcaças sem olhar o ritmo da Fase 2. Metade ficou empilhada no chão (WIP alto) e, quando acharam um defeito de rebarba, todas as 30 já estavam contaminadas.",
        perguntas: "1) Pela Lei de Little (mais WIP = maior Lead Time), o que acontece com o prazo de entrega quando enchemos a fábrica de peças paradas? 2) Como o Cartão Kanban impede esse desperdício?",
        placeholder: "Explique que produzir antes da hora aumenta Lead Time, esconde defeitos e trava espaço; o Kanban limita o WIP..."
      },
      {
        id: "e11_c2",
        titulo: "Caso 2 — Regra FIFO (PEPS) com Resina PA66 que Tem Validade",
        contexto: "No Porta-Paletes do Galpão 2 chegaram 4 paletes novos de resina PA66 (Val. 2028) e o operador colocou eles NA FRENTE de 2 paletes antigos (Val. 2027), pegando sempre o mais novo da frente.",
        perguntas: "1) O que significa FIFO / PEPS e por que essa prática quebra a regra? 2) Qual prejuízo acontece quando os paletes do fundo vencem?",
        placeholder: "FIFO = Primeiro que Entra é o Primeiro que Sai! Explique vencimento/refugo e uso do Flow-Rack..."
      }
    ],
    auditoriaCruzada: {
      papel: "Auditor de Logística Lean (Conferência em Duplas)",
      instrucao: "Confira a Calculadora do colega: na Rodada 2 (Puxado) o WIP e o Lead Time diminuíram em relação à Rodada 1 (Empurrado)? O Kanban no 3D foi sincronizado com 0 rupturas?"
    },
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
    resumo: "Visita técnica guiada no Lab. de Plásticos SENAI + Calculadora SMED automática + aplicação na Injetora PA66 & Talha 3D (150 s → ≤ 55 s com auto-sync ERP!) + 2 Casos Práticos + Conferência em Duplas.",
    special: "smed-setup",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Anexe até 2 fotos da visita ao Laboratório de Plásticos (quando permitida) ou print da Talha SMED 3D na Fase 1.",
    checklistCampo: {
      titulo: "📋 Checklist da Visita Técnica — Laboratório de Plásticos Real (SENAI)",
      tag: "Observação segura de Setup Real!",
      itens: [
        { id: "c1", titulo: "1. Segurança na entrada do Lab. Plásticos (10 min)", texto: "Use óculos e calçado fechado, respeite a distância da zona quente da injetora (260 °C) e jamais toque em molde ou bico sem autorização." },
        { id: "c2", titulo: "2. Cronometrar as etapas do Setup real (35 min)", texto: "Anote na tabela abaixo quanto tempo levou cada passo (buscar ferramentas, parar máquina, soltar/fixar molde, ajustar temperatura, 1ª peça)." },
        { id: "c3", titulo: "3. Separar Interno × Externo (20 min)", texto: "Pergunte: 'O que dava para preparar FORA com a máquina ainda produzindo o lote anterior?' — isso é Setup Externo (SMED)!" },
        { id: "c4", titulo: "4. Validar SMED ≤ 55 s no Simulador 3D (25 min)", texto: "No 3D (B4_SMED), vista Luva NR-12, opere a Injetora/Estação SMED derrubando de 150 s para ≤ 55 s (auto-sync no ERP!)." }
      ]
    },
    campos: [
      { id: "visita_setup", tipo: "table", lockedCols: [0], allowAddRow: true, instrucao: "O que fazer aqui: Preencha o tempo observado em cada etapa no Lab. de Plásticos (ou na demonstração da aula), escolha no seletor se hoje é Interno (máquina parada) ou Externo (preparado fora) e proponha como ganhar tempo sem quebrar a NR-12!", colSelects: { 2: ["", "🔴 Interno (Máquina Parada)", "🟢 Externo (Fora da Máquina)"] }, label: "Cronoanálise Real do Setup de Injetora — Laboratório de Plásticos (SENAI)", cols: ["Etapa Observada (Troca/Preparação de Molde)", "Tempo Real (s)", "Classificação SMED", "Ação SMED (Externar / Engate Rápido + NR-12)", "Tempo Projetado (s)"], rows: [
        ["Separação prévia de molde, ferramentas e resina PA66", "", "", "", ""],
        ["Parada segura, bloqueio NR-12 e verificação térmica", "", "", "", ""],
        ["Retirada do molde anterior com talha e limpeza", "", "", "", ""],
        ["Posicionamento, fixação e conexões do novo molde", "", "", "", ""],
        ["Ajuste de parâmetros (temp./ciclo) e purga", "", "", "", ""],
        ["Inspeção da 1ª peça PV-400 aprovada e liberação", "", "", "", ""]
      ]},
      { id: "smed_linhab", tipo: "textarea", instrucao: "Explique em 4 frases o que você externou na troca de molde da Fase 1 (Injetora PA66 + Talha SMED), como a NR-12 foi preservada e quantos minutos por turno a fábrica ganhou.", label: "Transferência SMED para a Fase 1 · Injetora PA66 + Talha 3D (150 s → ≤ 55 s) & Ferramentaria", placeholder: "Descreva como o pré-aquecimento externo na Ferramentaria, a Talha SMED e os engates rápidos reduziram o setup sem violar a Porta NR-12, e o impacto na Disponibilidade do OEE..." }
    ],
    casosPraticos: [
      {
        id: "e12_c1",
        titulo: "Caso 1 — Analogia do Pit-Stop da Fórmula 1 (Setup Interno × Externo)",
        contexto: "Na Fórmula 1, os mecânicos já estão de pé com os 4 pneus aquecidos e pistolas na mão ANTES do carro parar no box. Numa fábrica sem SMED, o operador primeiro desliga a injetora e só depois vai buscar chaves, molde e resina.",
        perguntas: "1) Cite 2 atividades que são EXTERNAS (dá para fazer com a injetora ligada) e 2 que são obrigatoriamente INTERNAS (só com máquina parada e travada pela NR-12). 2) Como o SMED aumenta a Disponibilidade (D) do OEE?",
        placeholder: "Externas: buscar molde/chaves/pré-aquecer; Internas: abrir porta NR-12 e soltar/fixar o molde na placa..."
      },
      {
        id: "e12_c2",
        titulo: "Caso 2 — Atalho Perigoso para Bater a Meta de 55 Segundos",
        contexto: "Para reduzir o tempo de troca, um operador sugeriu retirar a porta de proteção NR-12 da injetora e soltar os parafusos do molde enquanto a máquina ainda termina o último ciclo.",
        perguntas: "1) Por que essa ideia é terminantemente proibida no SMED e na NR-12? 2) Cite 2 melhorias mecânicas SEGURAS (Estágio 4 SMED) que cortam tempo sem tirar nenhuma proteção!",
        placeholder: "Cite risco de esmagamento/NR-12 e melhorias seguras: grampos de engate rápido 1/4 de volta + batente fixo de centragem..."
      }
    ],
    auditoriaCruzada: {
      papel: "Auditor SMED & NR-12 (Conferência em Duplas)",
      instrucao: "Confira a tabela do colega: ele não classificou nenhuma tarefa de dentro do molde como 'Externa' (o que violaria a NR-12)? A Calculadora SMED atingiu meta ≤ 55 s?"
    },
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
    resumo: "Segregação na Central Ambiental do Galpão 2 (com Respirador PFF2 + Luva Química — auto-sync 3D!) + produção do boletim 'Rádio da Fábrica' (até 2 min) + 2 Casos Práticos + Audição em Duplas.",
    allowSimlab: true,
    checklistCampo: {
      titulo: "📋 Checklist Prático — Triagem CONAMA 3D + Produção 'Rádio da Fábrica' (SENAI)",
      tag: "ESG na Prática + Boletim de 2 min!",
      itens: [
        { id: "c1", titulo: "1. Validar Ecoponto CONAMA no 3D (25 min)", texto: "Retire Respirador PFF2 + Luva Química (CA 38944), classifique 6/6 resíduos na Central Ambiental do Galpão 2 + Dique Classe I + Logística Reversa KLT (auto-sync!)." },
        { id: "c2", titulo: "2. Escrever o Roteiro da Rádio (35 min)", texto: "Crie um boletim criativo e direto de 1m30s a 2m00s alertando o turno sobre contaminação cruzada e os 5Rs na fábrica." },
        { id: "c3", titulo: "3. Gravar ou Apresentar + Audição em Duplas (35 min)", texto: "Grave o áudio no celular (ou apresente ao vivo) e troque feedback com outra dupla conferindo clareza e correção das cores CONAMA!" }
      ]
    },
    campos: [
      { id: "conama_tab", tipo: "table", lockedCols: [0], allowAddRow: true, instrucao: "O que fazer aqui: Escolha a cor/classe oficial CONAMA 275 para cada resíduo industrial (cuidado com contaminação cruzada por óleo!) e indique o risco e o destino correto.", colSelects: { 1: ["", "🔵 Azul — Papel", "🔴 Vermelho — Plástico", "🟡 Amarelo — Metal", "🟢 Verde — Vidro", "🟠 Laranja — Perigoso Classe I (NR-25)", "♻️ Retornável (Logística Reversa)"] }, label: "Matriz CONAMA 275 / NR-25 e Logística Reversa (Galpão 2)", cols: ["Resíduo Industrial", "Cor / Classe", "Risco de Contaminação Cruzada", "Destino / Logística Reversa"], rows: [
        ["Papelão limpo (embalagens)", "", "", ""],
        ["Aparas/borras de PA66 limpas (Moagem)", "", "", ""],
        ["Sucata metálica (aço/alumínio)", "", "", ""],
        ["Estopa ou embalagem com óleo (NR-25)", "", "", ""],
        ["Caixas KLT e Euro-Paletes retornáveis", "", "", ""]
      ]},
      { id: "roteiro_radio", tipo: "textarea", instrucao: "Estruture seu roteiro em 4 blocos curtos (Abertura, Problema Real, Regra CONAMA/5Rs e Chamada à Ação) usando linguagem simples que todo operador de fábrica entenda!", label: "Roteiro do Episódio 'Rádio da Fábrica / Dica de Turno' (1m30s–2m00s)", placeholder: "Escreva: Abertura (0:00-0:20) | Problema real (0:20-0:55) | Regra CONAMA 275/5Rs (0:55-1:35) | Chamada à ação para o turno (1:35-2:00)..." }
    ],
    casosPraticos: [
      {
        id: "e13_c1",
        titulo: "Caso 1 — Contaminação Cruzada: O Pote Plástico Sujo de Óleo no Coletor Vermelho",
        contexto: "Um operador jogou 2 galões plásticos sujos de óleo hidráulico no coletor Vermelho (Plástico) cheio de aparas limpas de PA66. O óleo escorreu e melou todo o saco.",
        perguntas: "1) Em qual coletor (cor e classe NR-25) o plástico sujo de óleo deveria ter sido descartado? 2) O que acontece agora com todo o plástico limpo que foi contaminado pelo óleo?",
        placeholder: "Explique a regra da Contaminação Cruzada: resíduo com óleo vira Classe I (Laranja — Perigoso) e condena todo o lote misturado..."
      },
      {
        id: "e13_c2",
        titulo: "Caso 2 — Caixas de Papelão Descartáveis × Caixas KLT Retornáveis (Logística Reversa)",
        contexto: "A PRAXIS gastava 400 caixas de papelão por semana para receber peças de fornecedores, gerando montanhas de lixo no Galpão 2. Juliana propôs migrar para caixas plásticas KLT retornáveis.",
        perguntas: "1) Qual dos 5Rs (Reutilizar / Reduzir) essa mudança aplica na prática? 2) Cite 2 ganhos (ambiental e financeiro/operacional) da Logística Reversa com caixas KLT.",
        placeholder: "Cite Reduzir/Reutilizar, menos lixo/custo de papelão, empilhamento seguro no Kanban e retorno no mesmo caminhão..."
      }
    ],
    auditoriaCruzada: {
      papel: "Ouvinte & Auditor Ambiental (Conferência em Duplas)",
      instrucao: "Ouça/leia o episódio 'Rádio da Fábrica' do colega e confira a matriz CONAMA: todas as cores estão corretas (especialmente óleo = Laranja Classe I) e a mensagem cabe em 2 minutos?"
    },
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
    resumo: "Mapeamento SIPOC ponta a ponta do PV-400 + consultoria no Mezanino 2º Andar (PCP/Financeiro/Marketing) + Priorizador R$ 5.000 automático + Payback + 2 dilemas orçamentários + Comitê Financeiro.",
    special: "budget-5w2h",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe print de um dos 3 Painéis 4K Dinâmicos do Mezanino 2º Andar (Financeiro, RH ou Marketing) ou do Analytics [O].",
    campos: [
      { id: "consultoria_mezanino", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Suba a escada do Mezanino (2º Andar) no Simulador 3D, olhe os Painéis 4K Dinâmicos nas salas de PCP, Financeiro e Marketing e converse [E] com Helena, Patrícia e Lucas anotando 1 indicador e 1 dica de cada área.", label: "Consultoria Corporativa Presencial no 2º Andar (Leitura dos Painéis 4K + Entrevista com os 3 Gerentes)", cols: ["Gerente / Sala (2º Andar)", "Indicador Lido no Painel 4K Ao Vivo", "Recomendação Coletada na Entrevista 3D"], rows: [
        ["Helena (Escritório PCP · 2º Andar)", "", ""],
        ["Patrícia (Financeiro & Contabilidade)", "", ""],
        ["Lucas (Marketing & Comercial · PV-400)", "", ""]
      ]},
      { id: "sipoc_resumo", tipo: "table", allowAddRow: true, instrucao: "O que fazer aqui: SIPOC é a sigla de Fornecedores (S), Entradas (I), Processo (P), Saídas (O) e Clientes (C). Preencha o que entra e o que sai em cada uma das 3 fases da fabricação do Atuador PV-400!", label: "Mapeamento SIPOC Completo do Fluxo Produtivo do Atuador PV-400", cols: ["Suppliers (Fornecedores)", "Inputs (Entradas)", "Process (Etapas Fases 1–3)", "Outputs (Saídas)", "Customers (Clientes / OTIF)"], rows: [
        ["Recebimento / Forn. PA66 e Aço", "", "Fase 1 · Injeção PA66", "", ""],
        ["Almoxarifado MRO / Galpão 2", "", "Fase 2 · Submontagem NR-17", "", ""],
        ["Supermercado Kanban / Qualidade", "", "Fase 3 · Célula Robótica & Expedição", "", ""]
      ]},
      { id: "payback_tab", tipo: "table", allowAddRow: true, instrucao: "O que fazer aqui: Para cada melhoria marcada dentro do teto de R$ 5.000 acima, estime em quantos meses ela 'se paga' (Payback = Custo ÷ Economia por Mês) e selecione a prioridade!", colSelects: {
          4: ["", "🔴 Q1 — Alto Impacto / Baixo Esforço (Fazer Já!)", "🟡 Q2 — Projeto Estratégico (Planejar)", "⚪ Fase 2 — Aguardar Próxima Verba"]
        }, label: "Análise de Retorno Financeiro — Payback Simples (Investimento ÷ Economia Mensal)", cols: ["Melhoria Aprovada no Teto R$ 5.000", "Investimento (R$)", "Economia Mensal Estimada (R$)", "Payback (Meses)", "Quadrante Impacto × Esforço"], rows: [
        ["", "", "", "", ""],
        ["", "", "", "", ""],
        ["", "", "", "", ""]
      ]},
      { id: "mezanino_parecer", tipo: "textarea", instrucao: "Escreva sua defesa executiva em 4 linhas para a diretoria: por que o pacote dentro de R$ 5.000 protege primeiro a segurança (NRs) e traz maior ganho de OEE e prazo ao cliente (OTIF).", label: "Defesa Executiva do Plano 5W2H (Fechamento do Bloco 4 — Ficha SP4)", placeholder: "Defenda por que o pacote selecionado dentro do teto de R$ 5.000 gera o melhor equilíbrio entre segurança (NRs), qualidade, OEE e entrega ao cliente (OTIF)..." }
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
    resumo: "Visita guiada ao Lab. Smart 4.0 SENAI + Sala de Instrumentação & CCO 4.0 (auto-sync 3D!) + 3 ciclos PDCA + política LGPD + 2 Casos Práticos + Conferência em Duplas.",
    allowSimlab: true,
    checklistCampo: {
      titulo: "📋 Checklist da Visita Técnica — Laboratório Smart 4.0 (SENAI) + CCO 4.0 no 3D",
      tag: "Indústria 4.0 explicada na prática!",
      itens: [
        { id: "c1", titulo: "1. Observar sensores no Lab. Smart 4.0 (35 min)", texto: "Identifique ao vivo a diferença prática entre Sensor Indutivo (só metal), Capacitivo (plástico/nível) e Óptico (presença/cor) + manômetro/termômetro." },
        { id: "c2", titulo: "2. Calibrar Instrumentação & CLP no 3D (30 min)", texto: "No 3D (B5_SMART40), visite a Sala de Instrumentação (4–20 mA) e ative limites seguros + 3 sensores + 3 ciclos PDCA no CCO/Lab Smart 4.0 (auto-sync ERP!)." },
        { id: "c3", titulo: "3. Conferir LGPD nos painéis (15 min)", texto: "Note por que os painéis SCADA e relatórios usam códigos anônimos (Aprendiz_01) sem expor CPF nem nome pessoal em telas públicas." }
      ]
    },
    campos: [
      { id: "smart_tab", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Para cada tecnologia 4.0 vista no Lab. Smart 4.0 e no Simulador 3D, escolha no seletor o que ela detecta/mede e descreva onde atua no Atuador PV-400 e qual ganho gera.", colSelects: {
          1: ["", "🔩 Detecta somente METAIS (Aço/Alumínio)", "📦 Detecta PLÁSTICO / NÍVEL / SÓLIDOS (PA66)", "👁️ Detecta PRESENÇA / COR / POSIÇÃO (Feixe Luz)", "🌡️ Mede PRESSÃO / TEMPERATURA / NÍVEL (4–20 mA)", "🤖 Controla LÓGICA / ALERTA / PAINEL EM TEMPO REAL"]
        }, label: "Tecnologias 4.0 Observadas no Lab. Smart 4.0 → Aplicação na Planta PRAXIS", cols: ["Componente / Instrumento", "O que Detecta / Faz", "Onde Atua na Planta PV-400", "Ganho Operacional"], rows: [
        ["Sensor Indutivo (M18)", "", "", ""],
        ["Sensor Óptico (Poka-Yoke / Presença)", "", "", ""],
        ["Sensor Capacitivo (Nível / PA66)", "", "", ""],
        ["Instrumentação (Pressão/Temp./4–20 mA)", "", "", ""],
        ["CLP + Robô 6-Eixos + Torre Andon 4.0", "", "", ""]
      ]},
      { id: "smart_lgpd", tipo: "textarea", instrucao: "Explique em 4 frases curtas: (1) Como funcionam as cores da Torre Andon (Verde/Amarelo/Vermelho); (2) O que os 3 ciclos PDCA garantiram; (3) Por que a LGPD proíbe expor CPF/dados pessoais em painéis ou grupos de WhatsApp da fábrica.", label: "Lógica CLP → Andon (3 Ciclos PDCA), Diagnóstico IA PraxisOS e Diretrizes LGPD", placeholder: "Explique os gatilhos Verde/Amarelo/Vermelho, o diagnóstico do Copiloto IA e por que dashboards e relatórios usam códigos anônimos (LGPD)..." }
    ],
    casosPraticos: [
      {
        id: "e15_c1",
        titulo: "Caso 1 — Sensor Indutivo na Esteira de Carcaças Plásticas PA66 ('O Sensor Não Enxerga!')",
        contexto: "Um técnico instalou um Sensor Indutivo na saída da Fase 1 para contar carcaças plásticas (Poliamida PA66) do PV-400, mas o contador ficou zerado o turno inteiro.",
        perguntas: "1) Por que o Sensor Indutivo não detectou a carcaça de plástico PA66? 2) Qual tipo de sensor (Óptico ou Capacitivo) deveria ser usado nesse ponto — e onde o Indutivo funciona bem no PV-400?",
        placeholder: "Sensor Indutivo só detecta METAIS (ex.: eixo/suporte de aço SAE 1020)! Para plástico PA66 usar Óptico ou Capacitivo..."
      },
      {
        id: "e15_c2",
        titulo: "Caso 2 — Foto de Crachá e Planilha com CPF no Grupo de WhatsApp (LGPD)",
        contexto: "Para mostrar quem produziu mais no turno, um colega tirou foto da tela do computador com nome completo, CPF e avaliação individual de 12 aprendizes e postou num grupo aberto de WhatsApp.",
        perguntas: "1) Por que essa atitude viola a LGPD (Lei 13.709/2018)? 2) Como divulgar metas de produção na Gestão à Vista com segurança e respeito à privacidade?",
        placeholder: "Cite exposição de dados pessoais (CPF/nome) sem base legal e uso de indicadores por equipe/turno ou código anônimo..."
      }
    ],
    auditoriaCruzada: {
      papel: "Revisor Smart 4.0 & LGPD (Conferência em Duplas)",
      instrucao: "Confira a tabela de sensores do colega: ele associou Indutivo a Metal e Óptico/Capacitivo a Plástico/PA66 corretamente? E explicou bem a proteção de dados pela LGPD?"
    },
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
    resumo: "Contenção das 3 falhas simultâneas no 3D (auto-sync!) + criação de POP Visual Inclusivo (ABNT NBR 9050 / Lei 13.146) + 2 Casos Práticos + Teste de Leitura em Duplas.",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional: anexe foto ou print do seu POP Visual desenhado/diagramado em alto contraste.",
    checklistCampo: {
      titulo: "📋 Checklist Prático — Crise Total no CCO + POP Inclusivo NBR 9050 (3D + Sala)",
      tag: "1º Vidas/NRs → 2º Qualidade → 3º Fluxo!",
      itens: [
        { id: "c1", titulo: "1. Resolver as 3 Falhas na Ordem Certa no 3D (30 min)", texto: "No 3D (B5_CRISE), priorize SEMPRE: 1º Subestação 380V (Luva NR-10 / LOTO) → 2º Sensor/CLP Smart 4.0 → 3º Ruptura Kanban G2 (NR-11). Tudo sincroniza no ERP!" },
        { id: "c2", titulo: "2. Montar o POP Visual Acessível de 1 Página (45 min)", texto: "Escreva instruções curtas com verbos diretos (ex.: 'TRAVAR disjuntor'), alto contraste de cores e recurso de acessibilidade (ícones, áudio/QR ou altura alcance)." },
        { id: "c3", titulo: "3. Teste de Leitura em Menos de 2 Minutos (25 min)", texto: "Entregue seu POP para um colega ler sem você explicar nada: ele entendeu todos os passos em menos de 2 min?" }
      ]
    },
    campos: [
      { id: "crise_tab", tipo: "table", lockedCols: [0, 1], allowAddRow: false, instrucao: "O que fazer aqui: Escolha no seletor a ORDEM DE PRIORIDADE correta usada no Simulado de Crise Total (1º Vidas/Segurança, 2º Qualidade/Sensor, 3º Fluxo) e descreva a ação executada e a NR preservada.", colSelects: {
          2: ["", "🔴 1º Prioridade Máxima (Vidas / NR-10 / LOTO)", "🟡 2º Prioridade Qualidade (Sensor / CLP / NR-12)", "🔵 3º Prioridade Fluxo (Abastecimento / NR-11)"]
        }, label: "Diário de Bordo — Simulado de Crise Total no CCO 4.0", cols: ["Alerta Simultâneo", "Setor & EPI Exigido", "Ordem de Prioridade (Decisão)", "Ação Executada & Norma Preservada"], rows: [
        ["Sobretemperatura / Alarme Elétrico", "Subestação Externa 380V (Luva NR-10)", "", ""],
        ["Falha Sensor / CLP na Linha", "CCO 4.0 / Lab. Smart 4.0", "", ""],
        ["Ruptura de Abastecimento Milk Run", "Galpão 2 Kanban (Capacete+Colete NR-11)", "", ""]
      ]},
      { id: "pop_passos", tipo: "table", lockedCols: [0], allowAddRow: true, instrucao: "O que fazer aqui: Monte um POP Visual de 4 passos fáceis de ler por qualquer pessoa (inclusive colegas com baixa visão, daltonismo ou deficiência auditiva), escolhendo o recurso inclusivo no seletor!", colSelects: {
          3: ["", "👁️ Alto contraste + letra grande + ícone (não depender só da cor)", "🔊 QR Code c/ áudio + sinal luminoso piscante (PcD Auditiva)", "♿ Painel instalado em altura acessível (0,90–1,20 m · NBR 9050)"]
        }, label: "POP Visual Acessível de 1 Página (ABNT NBR 9050 / Lei 13.146/2015)", cols: ["Passo", "Cor / Pictograma", "Instrução Curta (Comece com Verbo)", "Recurso de Acessibilidade (NBR 9050 / LBI)"], rows: [
        ["01", "Azul — EPI Obrigatório", "", ""],
        ["02", "Amarelo — Conferência Segura", "", ""],
        ["03", "Verde — Operação Padrão", "", ""],
        ["04", "Vermelho — Emergência / LOTO", "", ""]
      ]},
      { id: "pop_teste", tipo: "textarea", instrucao: "Anote quem testou seu POP Visual em sala, quanto tempo levou para entender (meta < 2 min) e qual melhoria de clareza ou acessibilidade vocês fizeram!", label: "Resultado do Teste de Usabilidade Cruzado (< 2 min) e Validação com Roberto", placeholder: "Quem testou o POP? Conseguiu executar com autonomia em menos de 2 minutos? Quais ajustes de contraste, fonte ou pictograma foram aplicados?" }
    ],
    casosPraticos: [
      {
        id: "e16_c1",
        titulo: "Caso 1 — Três Alarmes Tocando Juntos: Qual Atender Primeiro?",
        contexto: "No CCO 4.0 tocam ao mesmo tempo: (A) Falta de caixas no Galpão 2; (B) Alarme de sobretemperatura e curto no Painel 380V da Subestação; (C) Sensor óptico desalinhado na Fase 3. O líder de expedição grita pedindo para resolver o Galpão 2 primeiro.",
        perguntas: "1) Qual é a ordem correta de atendimento (1º, 2º e 3º) e por quê? 2) O que aconteceria se você atendesse a logística antes do alarme elétrico 380V?",
        placeholder: "Ordem inegociável: 1º Vidas/Segurança (380V com Luva NR-10) → 2º Qualidade/Sensor → 3º Fluxo/Logística..."
      },
      {
        id: "e16_c2",
        titulo: "Caso 2 — Inclusão na Fábrica: Colega com Daltonismo ou Deficiência Auditiva",
        contexto: "Um novo aprendiz com daltonismo entrou na Fase 2, onde os avisos só usam bolinhas 'Verde' e 'Vermelha' sem nenhum texto nem símbolo — e a empilhadeira só tem bip sonoro sem giroflex visual.",
        perguntas: "1) Por que depender APENAS da cor ou APENAS do som exclui pessoas (Lei 13.146 / NBR 9050)? 2) Sugira 2 adaptações simples que ajudam tanto pessoas com deficiência quanto todos os outros operadores!",
        placeholder: "Símbolos/texto junto das cores (OK ✓ / PARE ✕) + sinal luminoso (giroflex/blue spot) junto do alarme sonoro..."
      }
    ],
    auditoriaCruzada: {
      papel: "Testador de Usabilidade do POP (< 2 min · Duplas)",
      instrucao: "Cronometre quanto tempo você leva para ler e entender o POP Visual do colega sem explicação falada: está abaixo de 2 min? Tem ícones/texto além das cores (NBR 9050)?"
    },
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
    resumo: "Boletim C1–C6 sincronizado automaticamente do Simulador 3D (seed individual anti-cola + SHA-256!) + justificativa técnica rigorosa C1–C6 + 2 Cenários de Auditoria Integrada + Pré-Diagnóstico do Hackathon.",
    special: "b5-audit-card",
    allowSimlab: true,
    allowPhotos: true,
    photoHint: "Opcional (Pré-Hackathon E18): anexe print do setor-alvo escolhido na Planta PRAXIS ou do Painel Analytics [O] após sua prova individual.",
    campos: [
      { id: "audit_tab", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Olhe o Boletim C1–C6 sincronizado automaticamente acima e justifique tecnicamente (em 1 a 2 frases por critério) o que você fez em cada estação da Prova Individual e qual norma garantiu o resultado!", label: "Justificativa Técnica Individual das Decisões (Critérios Críticos C1 a C6)", cols: ["Critério Crítico MSEP", "Ação Executada no Circuito B5_AUDIT", "Base Normativa / Resultado Obtido"], rows: [
        ["C1 — SST / EPIs por Setor / 5S / NR-17 / LOTO 380V", "", ""],
        ["C2 — Conferência 6 Lotes PV-400 / Quarentena / Poka-Yoke", "", ""],
        ["C3 — Fluxo Kanban-FIFO (G2) / SMED Injetora PA66 (≤ 55 s)", "", ""],
        ["C4 — Segregação CONAMA 275 / NR-25 & Logística Reversa", "", ""],
        ["C5 — Sensores, Instrumentação, CLP & 3 Ciclos PDCA (4.0)", "", ""],
        ["C6 — Ética, Encerramento de Turno NR-06 e SHA-256 Íntegro", "", ""]
      ]},
      { id: "rec_obs", tipo: "textarea", instrucao: "Faça uma autoanálise honesta: qual estação deu mais trabalho, o que você revisou na Recuperação Paralela (se houve) e qual aprendizado leva para o Hackathon!", label: "Autoanálise Pós-Prova & Plano de Recuperação Paralela (se aplicável)", placeholder: "Qual estação exigiu maior rigor técnico? Se houve alguma pendência em C1–C6, descreva o ajuste técnico realizado..." }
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
      papel: "Revisão de Pares Pós-Prova (Somente após concluir o circuito individual)",
      instrucao: "Após concluir sua Prova Individual, revise com um colega os 2 cenários da Auditoria Integrada verificando se todas as normas (NR-06/10/12, CONAMA 275, FIFO e PDCA) foram citadas com rigor."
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
    titulo: "Canvas Hackathon Inova+ — Sprints de Ideação, Protótipo e Viabilidade",
    tipo: "docx",
    arquivo: "arquivos/T19_Canvas_Hackathon_e_Viabilidade.docx",
    resumo: "Roteiro cronometrado dos 4 Sprints do Hackathon Inova+ + Canvas da Solução Industrial + validação no Mezanino 2º Andar + fotos do protótipo + Revisão entre Equipes.",
    allowSimlab: false,
    allowPhotos: true,
    photoHint: "Anexe até 4 fotos do protótipo físico/digital do Hackathon Inova+ e prints do setor-alvo na Planta PRAXIS!",
    checklistCampo: {
      titulo: "📋 Checklist dos 4 Sprints do Hackathon Inova+ (4 Horas em Equipe)",
      tag: "Ideação → Protótipo Tangível!",
      itens: [
        { id: "c1", titulo: "Sprint 1 — Escolher a Dor Real (35 min)", texto: "Defina 1 problema concreto da Planta PRAXIS (ou de uma indústria real de Joinville) com dados numéricos de parada, risco NR ou refugo." },
        { id: "c2", titulo: "Sprint 2 — Validar NRs & Custos no 3D (35 min)", texto: "Consulte Patrícia (Financeiro), Fernanda (SST/NRs) e Carlos (Produção) no 3D para checar se a ideia é segura e economicamente viável." },
        { id: "c3", titulo: "Sprint 3 — Construir o Protótipo Tangível (75 min)", texto: "Crie um protótipo físico (maquete, gabarito, placa visual) ou digital (tela, fluxo, app simulado) e tire fotos do resultado!" },
        { id: "c4", titulo: "Sprint 4 — Preencher o Canvas & Validação Cruzada (45 min)", texto: "Complete o Canvas abaixo e apresente em 3 min para outra equipe coletar melhorias antes do Encontro 19!" }
      ]
    },
    campos: [
      { id: "canvas_tab", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Preencha cada bloco do Canvas de Inovação escolhendo o pilar principal no seletor e explicando de forma clara, visual e com números reais!", colSelects: {
          1: ["", "🦺 SST / Ergonomia / NRs", "🔍 Qualidade / Zero Defeito", "📊 Produtividade / Lean / OEE", "♻️ ESG / Sustentabilidade", "🤖 Indústria 4.0 / Digital"]
        }, label: "Canvas Hackathon Inova+ & Análise de Viabilidade", cols: ["Bloco do Canvas", "Pilar Principal", "Definição Prática com Base em Dados"], rows: [
        ["1. Dor / Problema Real (com números Antes)", "", ""],
        ["2. Solução Inovadora Proposta", "", ""],
        ["3. Protótipo Tangível (Físico ou Digital)", "", ""],
        ["4. Ganho Esperado (Tempo / OEE / Segurança)", "", ""],
        ["5. Custo Estimado & Payback (Financeiro)", "", ""],
        ["6. Respeito às NRs, NBR 9050 e Meio Ambiente", "", ""]
      ]},
      { id: "hack_resumo", tipo: "textarea", instrucao: "Resuma em 3 a 5 linhas como o protótipo funciona na mão do operador do chão de fábrica e o que falta polir para gravar o vídeo Pitch no Encontro 19.", label: "Descrição do Funcionamento do Protótipo e Próximos Ajustes (Ponte p/ E19)", placeholder: "Descreva como um operador usaria sua solução no dia a dia e quais ajustes farão na abertura do Encontro 19..." }
    ],
    auditoriaCruzada: {
      papel: "Banca Amiga entre Equipes (Feedback de Protótipo)",
      instrucao: "Assista à demonstração de 3 minutos de outra equipe: a dor ficou clara? O protótipo resolve mesmo o problema respeitando NRs e custo realista? Deixe 2 elogios e 2 sugestões práticas!"
    },
    desafioBonus: {
      titulo: "Plano de Escalabilidade — Replicando a Solução para a Empresa Real",
      setorNpc: "Lucas (Marketing 2º Andar) + Patrícia (Financeiro 2º Andar)",
      descricao: "Imagine que um diretor da empresa parceira do SENAI se interessou pelo seu protótipo. Quais seriam os 3 passos de implantação piloto em 30 dias numa fábrica real (treinamento, indicador de sucesso e custo de escala)?",
      placeholder: "Estruture o Plano Piloto de 30 dias para convencer um diretor industrial na Banca Final..."
    }
  },
  {
    id: "T19B",
    bloco: 5,
    encontro: "19",
    titulo: "Roteiro de Vídeo Pitch (2–3 min) e Blindagem na Sabatina dos Tubarões",
    tipo: "docx",
    arquivo: "arquivos/T19_Canvas_Hackathon_e_Viabilidade.docx",
    resumo: "Finalização do protótipo, gravação do vídeo/podcast demonstrativo (2–3 min) com cenas do 3D e blindagem das 4 objeções críticas na Sabatina dos Tubarões (preparo direto para a Grande Final E20!).",
    allowSimlab: false,
    allowPhotos: true,
    photoHint: "Anexe até 4 imagens: foto final do protótipo acabado + prints de gráficos [O] / cenas 3D usados no Vídeo Pitch!",
    checklistCampo: {
      titulo: "📋 Checklist de Produção — Vídeo Pitch (2–3 min) + Sabatina dos Tubarões",
      tag: "Ensaio cronometrado p/ a Grande Final!",
      itens: [
        { id: "c1", titulo: "1. Finalizar o Protótipo & Capturar Cenas 3D (40 min)", texto: "Dê acabamento final ao protótipo e tire prints ou grave trechos curtos do Simulador 3D mostrando o setor da sua dor." },
        { id: "c2", titulo: "2. Gravar Vídeo ou Podcast Pitch de 2 a 3 min (60 min)", texto: "Siga o roteiro de 4 blocos abaixo (Dor → Demonstração → Ganho em R$/% → Fechamento) falando com voz firme e clara." },
        { id: "c3", titulo: "3. Sabatina dos Tubarões (3D + Sala · 60 min)", texto: "Teste suas respostas contra perguntas difíceis de Custo (Patrícia), Segurança NR (Fernanda), Operação (Carlos) e Cliente (Lucas)!" }
      ]
    },
    campos: [
      { id: "pitch_roteiro", tipo: "table", lockedCols: [0, 1], allowAddRow: false, instrucao: "O que fazer aqui: Preencha o que será falado e mostrado em cada bloco do seu vídeo/apresentação de 2 a 3 minutos. Dica: menos texto lido e mais demonstração prática do protótipo!", label: "Roteiro Estruturado do Vídeo / Pitch Demonstrativo (2 a 3 Minutos)", cols: ["Bloco", "Tempo", "O que vamos FALAR (Roteiro Direto)", "O que vamos MOSTRAR (Protótipo / Cena 3D / Gráfico)"], rows: [
        ["1. Gancho & Dor Real", "0:00 – 0:40", "", ""],
        ["2. Nossa Solução & Protótipo", "0:40 – 1:45", "", ""],
        ["3. Ganho Real (OEE / R$ / NR)", "1:45 – 2:30", "", ""],
        ["4. Fechamento & Impacto", "2:30 – 3:00", "", ""]
      ]},
      { id: "sabatina_objecoes", tipo: "table", lockedCols: [0], allowAddRow: true, instrucao: "O que fazer aqui: Prepare-se para as perguntas difíceis dos avaliadores ('Tubarões')! Escreva sua resposta objetiva com dados e marque no seletor se a objeção já está blindada!", colSelects: {
          2: ["", "🛡️ Blindado (Resposta com dados pronta ✓)", "⚠️ Precisa ajustar antes da Banca E20"]
        }, label: "Matriz de Blindagem — Sabatina dos Tubarões (4 Dimensões Críticas)", cols: ["Tubarão / Pergunta Difícil", "Nossa Resposta Blindada (com Dados e NRs)", "Status de Preparo"], rows: [
        ["Patrícia (Financeiro): Quanto custa e em quantos meses se paga (Payback)?", "", ""],
        ["Fernanda (SST): Isso respeita 100% as NRs e a acessibilidade NBR 9050?", "", ""],
        ["Carlos (Produção): O operador do 3º turno vai usar sem atrasar a linha?", "", ""],
        ["Lucas (Marketing/Cliente): Como isso melhora a qualidade/prazo do PV-400?", "", ""]
      ]}
    ],
    auditoriaCruzada: {
      papel: "Tubarão Convidado — Ensaio Cronometrado de Pitch (Duplas/Grupos)",
      instrucao: "Cronometre o Pitch/Vídeo da equipe colega: ficou entre 2 e 3 minutos? A dor, o protótipo e o ganho numérico ficaram fáceis de entender? Faça 1 pergunta difícil de Sabatina e registre o feedback!"
    },
    desafioBonus: {
      titulo: "Elevador Pitch de 30 Segundos (Versão Ultra-Curta p/ Diretoria)",
      setorNpc: "Lucas (Marketing 2º Andar) + Patrícia (Financeiro)",
      descricao: "Resuma TODO o seu projeto em apenas 3 frases (30 segundos falados) como se encontrasse o Diretor Industrial no elevador: [1. Qual dor] + [2. Qual solução] + [3. Qual ganho comprovado]!",
      placeholder: "Escreva seu Elevator Pitch de 30 segundos (máx. 4 linhas)..."
    }
  },
  {
    id: "T20",
    bloco: 5,
    encontro: "20",
    titulo: "Dossiê Operacional Consolidado, Autoavaliação (CS1–CS8) e Portfólio de Carreira",
    tipo: "docx",
    arquivo: "arquivos/T20_Dossie_Consolidado_Autoavaliacao_Portfolio.docx",
    resumo: "Fechamento da UC (80h): apresentação Shark Tank (Modo Cinema 3D), conferência dos 5 Blocos no AVA, autoavaliação socioemocional CS1–CS8 e resumo profissional pronto para Currículo e LinkedIn do Jovem Aprendiz.",
    allowSimlab: true,
    checklistCampo: {
      titulo: "📋 Checklist da Grande Final — Shark Tank & Encerramento da UC (80h)",
      tag: "Dia de Brilhar na Banca Final!",
      itens: [
        { id: "c1", titulo: "1. Apresentação ao Vivo (Shark Tank · 3 min + Perguntas)", texto: "Apresente seu protótipo, vídeo Pitch e tour rápido em Modo Cinema no Simulador 3D mostrando os ganhos comprovados!" },
        { id: "c2", titulo: "2. Conferir os 5 Blocos no Dossiê abaixo (15 min)", texto: "Marque o status de cada bloco entregue ao longo dos 20 encontros e destaque o maior ganho de cada etapa." },
        { id: "c3", titulo: "3. Autoavaliação + Texto Pronto p/ Currículo/LinkedIn (30 min)", texto: "Escreva seu resumo profissional abaixo — você poderá copiar e colar direto no seu Currículo real e no LinkedIn!" }
      ]
    },
    campos: [
      { id: "dossie_check", tipo: "table", lockedCols: [0, 1], allowAddRow: false, instrucao: "O que fazer aqui: Relembre sua jornada completa nos 5 Blocos da UC, registre 1 resultado ou aprendizado marcante de cada bloco e atualize o status no seletor.", colSelects: { 3: ["", "✅ Postado no AVA", "🟡 Em Revisão", "⏳ Pendente"] }, label: "Conferência do Dossiê Operacional Consolidado (Blocos 1 a 5)", cols: ["Bloco", "Principais Ferramentas Dominadas", "Indicador / Ganho Comprovado", "Status AVA"], rows: [
        ["Bloco 1 (ENC 01–04)", "NR-06, Mapa de Riscos, 5S, Espaguete, Pareto 80/20, APR", "", ""],
        ["Bloco 2 (ENC 05–08)", "OP×Lote PV-400, RNC, Quarentena, Ishikawa 6M, 5 Porquês, Poka-Yoke", "", ""],
        ["Bloco 3 (ENC 09–10)", "Ergonomia NR-17, Passagem de Turno CNV, LOTO 380V, Ética/Júri", "", ""],
        ["Bloco 4 (ENC 11–14)", "Kanban/FIFO, Lei de Little, SMED Injetora PA66, CONAMA 275, SIPOC/5W2H", "", ""],
        ["Bloco 5 (ENC 15–20)", "Smart 4.0/CLP/LGPD, Crise CCO, POP NBR 9050, Auditoria C1–C6, Hackathon", "", ""]
      ]},
      { id: "autoaval", tipo: "table", lockedCols: [0], allowAddRow: false, instrucao: "O que fazer aqui: Avalie com sinceridade sua evolução comportamental ao longo das 80 horas escolhendo uma nota de 1 a 5 e dando 1 exemplo concreto vivido nas aulas!", colSelects: { 1: ["", "5 — Excelente", "4 — Bom", "3 — Adequado", "2 — Em Desenvolvimento", "1 — Inicial"] }, label: "Autoavaliação Socioemocional (CS1–CS8)", cols: ["Competência Socioemocional", "Nota (1 a 5)", "Evidência Prática da Minha Trajetória na UC"], rows: [
        ["Comunicação assertiva, escuta ativa e CNV (CS2/CS5)", "", ""],
        ["Autogestão, disciplina operacional e gestão do tempo (CS8)", "", ""],
        ["Ética, segurança em 1º lugar e postura crítica (CS6/CS7)", "", ""],
        ["Proatividade, criatividade e resolução de problemas (CS4)", "", ""]
      ]},
      { id: "portfolio_txt", tipo: "textarea", instrucao: "Dica de Carreira: escreva em 1ª pessoa como um resumo pronto para colocar no seu Currículo / LinkedIn! Cite: 'Aprendiz Industrial (SENAI) com vivência prática em 5S, Mapa de Riscos, Pareto 80/20, Ishikawa, Poka-Yoke, LOTO, Kanban/FIFO, SMED, CONAMA 275 e Indústria 4.0...'", label: "Resumo Profissional para Currículo / LinkedIn / Portfólio Técnico (4–6 linhas)", placeholder: "Ex.: Jovem Aprendiz em Assistente de Produção Industrial (SENAI) com prática em SST (NR-01/06/10/12/17/23/26), Lean Manufacturing (5S, Espaguete, Pareto, Kanban, SMED), Qualidade (RNC, Ishikawa, 5 Porquês, Poka-Yoke) e Indústria 4.0..." }
    ],
    auditoriaCruzada: {
      papel: "Coavaliação da Banca & Colegas (Reconhecimento Final)",
      instrucao: "Escreva um retorno construtivo e sincero para um colega da turma destacando 2 fortalezas profissionais que você viu crescer nele(a) durante os 20 encontros!"
    },
    desafioBonus: {
      titulo: "Plano de Desenvolvimento Individual (PDI — Próximos 6 Meses no SENAI/Indústria)",
      setorNpc: "Prof. Fabio (Centro de Treinamento SENAI) + Camila (RH)",
      descricao: "Defina 2 metas técnicas (ex.: aprofundar Excel/BI, CLP, Lean Six Sigma ou NRs) e 1 meta comportamental para os próximos 6 meses da sua carreira como Assistente de Produção Industrial (AIAP).",
      placeholder: "Escreva seu PDI com metas mensuráveis, prazo e ações práticas..."
    }
  }
];
