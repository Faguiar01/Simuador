/* ==========================================================================
   BASE DE CONHECIMENTO CORPORATIVA — PRAXIS INDUSTRIAL ®
   © 2027 Prof. Fabio Aguiar — Todos os direitos reservados. Marca Registrada ®
   Manual Técnico PV-400 + Biblioteca Completa de Normas, Ferramentas e Fontes Oficiais (ENC 01–20)
   ========================================================================== */
window.PRAXIS_KNOWLEDGE = [
  {
    id: "kb-pv400",
    encontros: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20],
    categoria: "Produto & Planta PRAXIS",
    grupoFiltro: "produto",
    icone: "⚙️",
    cor: "#0284c7",
    titulo: "Manual do Produto Oficial — Atuador Eletromecânico Industrial 24V (PV-400)",
    resumo: "Todo o complexo de 2 galpões (146×44 m) fabrica, testa e expede o Atuador Eletromecânico Industrial 24V (PV-400). Use este mapa para localizar sempre onde ocorre cada etapa ou parada.",
    cuidado: "Sempre identifique em qual Fase (Fase 1 Injetora PA66, Fase 2 Submontagem NR-17 ou Fase 3 Célula Robótica) ou Galpão 2 cada desvio acontece.",
    linkLancamento: { texto: "Abrir Lançamentos do Encontro →", target: "form-top" },
    fontes: [
      { titulo: "Portal da Indústria (CNI / SENAI) — Manufatura & Indústria", url: "https://www.portaldaindustria.com.br/senai/" },
      { titulo: "Mundo SENAI — Carreira e Qualificação Industrial", url: "https://www.mundosenai.com.br/" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Fase / Setor</th><th>Processo Principal</th><th>Componentes &amp; Materiais</th></tr></thead>
        <tbody>
          <tr><td><b>Fase 1 (Linha A)</b></td><td>Injeção Termoplástica PA66 + Talha SMED + Ferramentaria + Central de Polímeros</td><td>Moldes PV-400 A (Carcaça 24V), B (Bucha PA66 12mm) e C (Tampa Estanque IP65)</td></tr>
          <tr><td><b>Fase 2 (Linha B)</b></td><td>Submontagem Ergonômica NR-17 + Supermercado Kanban (Roletes FIFO)</td><td>Eixo Aço SAE 1020 (ferroso), Parafuso M6×20, Anel NBR, Conector 24V</td></tr>
          <tr><td><b>Fase 3 (Linha C)</b></td><td>Célula Robótica 6-Eixos NR-12 + Teste Funcional + Paletização + Retrabalho</td><td>Embalagem, Etiqueta QR de rastreabilidade e Expedição ao Galpão 2</td></tr>
          <tr><td><b>Galpão 2 (Logística)</b></td><td>4 Ruas Porta-Paletes, Picking/Kitting, Empilhadeiras NR-11, AGV Milk Run, Docas &amp; Central CONAMA 275</td><td>Recebimento de Resina PA66 / Kits e Expedição em Carretas (OTIF)</td></tr>
        </tbody>
      </table>
    `
  },
  {
    id: "kb-perigo-risco",
    encontros: [1, 4, 17],
    categoria: "SST · NR-01",
    grupoFiltro: "sst",
    icone: "⚠️",
    cor: "#16a34a",
    titulo: "Diferença Essencial: Perigo × Risco (NR-01 / GRO e PGR)",
    resumo: "Nunca confunda a fonte (Perigo) com a probabilidade e gravidade de dano (Risco) ao montar o Mapa de Riscos ou a APR.",
    cuidado: "Cuidado no relatório: 'óleo no piso' ou 'ruído 92 dB' é PERIGO (fonte); 'escorregamento/fratura' ou 'perda auditiva' é RISCO!",
    linkLancamento: { texto: "Abrir Matriz de Riscos →", target: "riscos_setor" },
    fontes: [
      { titulo: "MTE / GOV.BR — NR-01 (Disposições Gerais e GRO/PGR)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-1-nr-1" },
      { titulo: "Fundacentro — Publicações Técnicas de SST", url: "https://www.gov.br/fundacentro/pt-br" }
    ],
    html: `
      <ul>
        <li><b>PERIGO (Fonte ou Situação):</b> elemento intrínseco com potencial de causar lesão ou doença. Ex.: <i>ruído de 92 dB na injetora, óleo derramado no piso, painel elétrico 380V energizado, carga de 28 kg no chão</i>.</li>
        <li><b>RISCO (Exposição × Probabilidade × Severidade):</b> combinação da probabilidade de ocorrer um evento perigoso com a gravidade do dano. Ex.: <i>perda auditiva induzida por ruído, escorregamento e fratura, choque elétrico/arco voltaico, lesão lombar</i>.</li>
        <li><b>GRO / PGR (NR-01):</b> o Gerenciamento de Riscos Ocupacionais organiza o Inventário de Riscos e o Plano de Ação contínuo para eliminar ou controlar perigos antes que virem acidentes.</li>
      </ul>
    `
  },
  {
    id: "kb-5-grupos-risco",
    encontros: [1, 4, 17],
    categoria: "SST · Mapa de Riscos",
    grupoFiltro: "sst",
    icone: "🎨",
    cor: "#eab308",
    titulo: "Os 5 Grupos de Riscos Ocupacionais e Suas Cores Oficiais",
    resumo: "Use rigorosamente as 5 cores padrão e o tamanho proporcional do círculo (Pequeno, Médio ou Grande) no Mapa de Riscos da fábrica.",
    cuidado: "Erro clássico: confundir Amarelo (Ergonômico — postura/peso) com Azul (Acidentes — choque, máquinas, empilhadeira).",
    linkLancamento: { texto: "Abrir no Mapa de Riscos →", target: "risk-map" },
    fontes: [
      { titulo: "MTE / GOV.BR — NR-05 (CIPA e Percepção de Riscos)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-5-nr-5" },
      { titulo: "MTE / GOV.BR — Todas as Normas Regulamentadoras Vigentes", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Cor / Grupo</th><th>Exemplos na Planta PRAXIS e na Oficina SENAI</th></tr></thead>
        <tbody>
          <tr><td><span class="swatch" style="background:#16a34a"></span><b>Verde — Físico</b></td><td>Ruído contínuo (Injetora/Compressores), calor (barril 265 °C), vibração, umidade, radiação não-ionizante.</td></tr>
          <tr><td><span class="swatch" style="background:#dc2626"></span><b>Vermelho — Químico</b></td><td>Poeira de polímero PA66, vapores térmicos, óleos lubrificantes, solventes, tintas e resíduos Classe I.</td></tr>
          <tr><td><span class="swatch" style="background:#78350f"></span><b>Marrom — Biológico</b></td><td>Vírus, bactérias e fungos (sanitários, vestiários, áreas úmidas ou lixo orgânico sem higienização).</td></tr>
          <tr><td><span class="swatch" style="background:#eab308"></span><b>Amarelo — Ergonômico</b></td><td>Postura inadequada (pegar caixas no chão), esforço físico intenso, repetitividade, ritmo excessivo.</td></tr>
          <tr><td><span class="swatch" style="background:#2563eb"></span><b>Azul — Acidentes</b></td><td>Atropelamento (Empilhadeira/AGV), esmagamento (molde/robô NR-12), choque 380V (NR-10), incêndio (NR-23), queda.</td></tr>
        </tbody>
      </table>
    `
  },
  {
    id: "kb-nr06-epc-epi",
    encontros: [1, 4, 10, 13, 17],
    categoria: "SST · NR-06",
    grupoFiltro: "sst",
    icone: "🦺",
    cor: "#059669",
    titulo: "Hierarquia de Controles (EPC antes de EPI) e Validade do CA (NR-06)",
    resumo: "O EPI é sempre a última barreira — primeiro eliminamos ou controlamos o risco na fonte com proteção coletiva (EPC)!",
    cuidado: "Cuidado na prova/relatório: óculos riscado/sem CA, tênis esportivo ou boné comum NÃO contam como EPI pela NR-06!",
    linkLancamento: { texto: "Ir para Auditoria NR-06 →", target: "auditoria_epis_nr06" },
    fontes: [
      { titulo: "MTE / GOV.BR — NR-06 (Equipamento de Proteção Individual)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-6-nr-6" },
      { titulo: "GOV.BR — Consulta Oficial de CA (Certificado de Aprovação)", url: "https://caepi.mte.gov.br/internet/ConsultaCAInternet.aspx" }
    ],
    html: `
      <ul>
        <li><b>Hierarquia NR-01/NR-06:</b> 1º Eliminar o perigo → 2º Substituir → 3º <b>EPC (Proteção Coletiva:</b> enclausuramento acústico, cortina de luz NR-12, exaustor, dique de contenção, guarda-corpo) → 4º Medidas Administrativas (POP, rodízio, sinalização) → 5º <b>EPI (Equipamento de Proteção Individual)</b>.</li>
        <li><b>CA (Certificado de Aprovação):</b> todo EPI só é legal pela NR-06 se possuir <b>CA válido</b> gravado na peça e estado íntegro. Boné comum ou óculos riscado/sem CA <b>não são EPIs</b>.</li>
        <li><b>EPIs Progressivos na PRAXIS:</b> Kit Básico (Óculos, Protetor Auricular, Botina) p/ circulação + Específicos no Dispenser: <b>NR-11</b> (Capacete+Colete), <b>NR-12</b> (Luva Anticorte Nível 5), <b>NR-10</b> (Luva Isolante Classe 0) e <b>CONAMA/NR-25</b> (Respirador PFF2 + Luva Química).</li>
      </ul>
    `
  },
  {
    id: "kb-5s-nr23-nr26",
    encontros: [2, 4, 17],
    categoria: "Lean & 5S · 5 Sensos",
    grupoFiltro: "lean",
    icone: "🧹",
    cor: "#16a34a",
    titulo: "Os 5 Sensos (5S) na Prática — Fábrica Modelo × Oficina SENAI",
    resumo: "Não confunda Seiri com Seiton nem Seiso com Seiketsu ao auditar os 8 pontos da Planta PRAXIS ou a Oficina do SENAI.",
    cuidado: "Cuidado clássico: Seiri é DESCARTAR/REMANEJAR o que não serve; Seiton é ORGANIZAR com lugar definido; Seiso é LIMPAR inspecionando vazamentos e falhas!",
    linkLancamento: { texto: "Abrir Auditoria 5S (T02) →", target: "conf_5s" },
    fontes: [
      { titulo: "Sebrae — Programa 5S: o que é e como aplicar", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/programa-5s-o-que-e-e-como-aplicar,2d8c7b7e5c6d4810VgnVCM1000001b00320aRCRD" },
      { titulo: "Lean Institute Brasil — Léxico Lean (5S e Gestão Visual)", url: "https://www.lean.org.br/conceitos-lean.aspx" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Senso</th><th>Nome</th><th>Exemplo Prático (Planta PRAXIS / Oficina SENAI)</th></tr></thead>
        <tbody>
          <tr><td><b>1S · Seiri</b></td><td>Utilização</td><td>Retirar caixas vazias, sucatas e peças quebradas da bancada; destinar corretamente nos coletores CONAMA 275.</td></tr>
          <tr><td><b>2S · Seiton</b></td><td>Ordenação</td><td>Quadro Sombra de ferramentas na Manutenção Mecânica, Supermercado Kanban com endereço fixo e faixas no piso.</td></tr>
          <tr><td><b>3S · Seiso</b></td><td>Limpeza</td><td>Estação de Limpeza 5S no ponto de uso; limpar piso e máquinas para detectar imediatamente qualquer vazamento de óleo.</td></tr>
          <tr><td><b>4S · Seiketsu</b></td><td>Padronização</td><td>Eletrocalhas aéreas com cabos identificados (NR-10), cores padrão NR-26 e etiquetas visuais iguais em todos os turnos.</td></tr>
          <tr><td><b>5S · Shitsuke</b></td><td>Autodisciplina</td><td>Sala DDS &amp; Quadro Kaizen atualizados todo turno; equipe devolve ferramentas nos 5 min finais sem precisar de cobrança.</td></tr>
        </tbody>
      </table>
    `
  },
  {
    id: "kb-nrs-praticas",
    encontros: [1, 2, 4, 9, 10, 13, 17],
    categoria: "SST · Resumo Geral das NRs",
    grupoFiltro: "sst",
    icone: "📘",
    cor: "#0284c7",
    titulo: "Resumo Prático das Principais NRs da Indústria (Com Exemplos Reais)",
    resumo: "Guia de bolso das Normas Regulamentadoras cobradas nas auditorias da Fábrica Modelo PRAXIS e da Oficina SENAI.",
    cuidado: "Na auditoria, nunca escreva só 'NR violada' — sempre cite o número da NR (ex.: NR-23, NR-10, NR-26) e o fato físico observado!",
    linkLancamento: { texto: "Ir para Lançamentos →", target: "desvios_5s" },
    fontes: [
      { titulo: "MTE / GOV.BR — Portal Oficial de Todas as NRs Vigentes", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes" },
      { titulo: "SESI / CNI — Segurança e Saúde na Indústria", url: "https://www.portaldaindustria.com.br/sesi/canais/seguranca-e-saude-no-trabalho/" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Norma</th><th>O que regula</th><th>Exemplo Prático na Fábrica / Oficina</th></tr></thead>
        <tbody>
          <tr><td><b>NR-01</b></td><td>Disposições Gerais &amp; GRO/PGR</td><td>Identificar Perigo × Risco, treinar integração SST e garantir o Direito de Recusa diante de risco grave.</td></tr>
          <tr><td><b>NR-06</b></td><td>Equipamentos de Proteção Individual</td><td>Usar apenas EPI com <b>CA válido</b> (óculos, protetor auricular, botina) após priorizar EPC; boné e tênis não são EPI.</td></tr>
          <tr><td><b>NR-10</b></td><td>Segurança em Eletricidade</td><td>Cabos protegidos em <b>eletrocalha aérea</b> na Manutenção Elétrica, sem extensão jogada em piso úmido, e LOTO 380V.</td></tr>
          <tr><td><b>NR-11</b></td><td>Transporte e Movimentação de Cargas</td><td>Empilhadeira com operador habilitado, buzina/giroflex, faixa exclusiva AGV separada de pedestres e carga manual ≤ 20 kg.</td></tr>
          <tr><td><b>NR-12</b></td><td>Segurança em Máquinas e Equipamentos</td><td>Porta intertravada na Injetora PA66, cortina de luz/grade no Robô 6-Eixos e botão de emergência acessível.</td></tr>
          <tr><td><b>NR-17</b></td><td>Ergonomia</td><td>Bancada na altura da cintura (90–102 cm), uso de carrinho/paleteira em vez de carregar caixas no chão, pausas.</td></tr>
          <tr><td><b>NR-23</b></td><td>Proteção Contra Incêndios</td><td>Extintores com manômetro no verde, hidrantes com área vermelha no piso 100% livre e Porta Corta-Fogo destravada.</td></tr>
          <tr><td><b>NR-25 / CONAMA 275</b></td><td>Resíduos Industriais &amp; Coleta Seletiva</td><td>Separar papel (Azul), plástico (Vermelho), metal (Amarelo), vidro (Verde) e estopa c/ óleo no <b>Laranja (Perigoso)</b>.</td></tr>
          <tr><td><b>NR-26</b></td><td>Sinalização de Segurança &amp; Cores</td><td>Faixas de piso, placas de EPI obrigatório (Azul), rotas de fuga (Verde), incêndio (Vermelho) e rotulagem química (GHS).</td></tr>
        </tbody>
      </table>
    `
  },
  {
    id: "kb-nr23-nr26-guia",
    encontros: [2, 4, 17],
    categoria: "SST · NR-23 & NR-26 Visual",
    grupoFiltro: "sst",
    icone: "🧯",
    cor: "#dc2626",
    titulo: "Guia Visual NR-23 (Incêndio / Extintores) e NR-26 (Cores na Fábrica)",
    resumo: "Como auditar rapidamente rotas de fuga, extintores e demarcações de piso pelo padrão oficial de cores.",
    cuidado: "Erro comum na oficina: encostar carrinho, caixa ou banco 'só por 5 minutos' na faixa vermelha do extintor ou na frente da saída de emergência — é infração direta à NR-23!",
    linkLancamento: { texto: "Registrar Oportunidade na Oficina →", target: "desvios_5s" },
    fontes: [
      { titulo: "MTE / GOV.BR — NR-23 (Proteção Contra Incêndios)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-23-nr-23" },
      { titulo: "MTE / GOV.BR — NR-26 (Sinalização de Segurança)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-26-nr-26" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Cor NR-26</th><th>Significado Oficial</th><th>Exemplo Prático (Certo × Errado)</th></tr></thead>
        <tbody>
          <tr><td><span class="swatch" style="background:#dc2626"></span><b>Vermelho</b></td><td>Combate a incêndio &amp; parada de emergência</td><td><b>Certo:</b> quadro vermelho livre sob extintor/hidrante. <b>Errado:</b> palete ou caixa bloqueando o acesso.</td></tr>
          <tr><td><span class="swatch" style="background:#eab308"></span><b>Amarelo</b></td><td>Cuidado / Atenção / Contorno de áreas</td><td><b>Certo:</b> guarda-corpos, escadas, bordas de células e pilares pintados. <b>Errado:</b> faixa apagada sem manutenção.</td></tr>
          <tr><td><span class="swatch" style="background:#16a34a"></span><b>Verde</b></td><td>Segurança, corredores pedestres, primeiros socorros</td><td><b>Certo:</b> faixa verde pedestre limpa, placa Saída de Emergência e Chuveiro/Lava-Olhos desobstruídos.</td></tr>
          <tr><td><span class="swatch" style="background:#2563eb"></span><b>Azul</b></td><td>Ação obrigatória (uso de EPI)</td><td><b>Certo:</b> placa "NR-26 · EPI Obrigatório" visível na entrada de cada galpão e máquina.</td></tr>
          <tr><td><span class="swatch" style="background:#ea580c"></span><b>Laranja</b></td><td>Perigo de partes móveis / elétrico / resíduo Classe I</td><td><b>Certo:</b> faces internas de proteções mecânicas e coletor de estopas contaminadas com óleo.</td></tr>
        </tbody>
      </table>
      <p style="margin-top:6px;"><b>Classes de Extintores (NR-23):</b> <b>Classe A</b> (papel, madeira, papelão → Água/PQS) · <b>Classe B</b> (óleo, solvente, graxa → PQS/CO₂) · <b>Classe C</b> (painel elétrico 380V energizado → <b>CO₂ ou PQS — NUNCA água!</b>).</p>
    `
  },
  {
    id: "kb-lean-oee-espaguete",
    encontros: [3, 4, 11, 12, 14, 19],
    categoria: "Fórmulas & Produção · OEE",
    grupoFiltro: "formulas",
    icone: "🧮",
    cor: "#0ea5e9",
    titulo: "OEE Explicado do Zero — Como Ler no Simulador e Calcular (D × P × Q)",
    resumo: "O OEE (Eficiência Global do Equipamento) é a 'nota de 0 a 100%' que mostra o quanto a fábrica realmente aproveitou seu tempo de produção.",
    cuidado: "Para multiplicar porcentagens na conta do OEE, passe para decimal! Ex.: 80% × 90% × 95% = 0,80 × 0,90 × 0,95 = 0,684 = 68,4%. Use a Calculadora Rápida acima para conferir!",
    linkLancamento: { texto: "Ir para Análise Visual do OEE (T03) →", target: "oee_visual_oficina" },
    fontes: [
      { titulo: "Lean Institute Brasil — O que é OEE e como calcular", url: "https://www.lean.org.br/artigos/221/oee---eficiencia-global-dos-equipamentos.aspx" },
      { titulo: "Portal da Indústria (CNI) — Produtividade e Eficiência Industrial", url: "https://www.portaldaindustria.com.br/industria-de-a-z/produtividade/" }
    ],
    html: `
      <p style="margin-bottom:6px;"><b>Onde ver no Simulador 3D:</b> clique no botão azul <b>OEE [O]</b> na barra superior direita. O painel já mostra <b>Disponibilidade (%)</b>, <b>Performance (%)</b>, <b>Qualidade (%)</b> e o <b>OEE Global (%)</b> prontos!</p>
      <table class="kb-mini-table">
        <thead><tr><th>Pilar do OEE</th><th>Pergunta Simples</th><th>Exemplo Prático (Turno de 100 min)</th></tr></thead>
        <tbody>
          <tr><td><b>D · Disponibilidade</b></td><td>A máquina ficou <b>ligada</b> trabalhando ou ficou parada?</td><td>Era para rodar 100 min, mas parou 20 min (quebra/falta de peça) → rodou 80 min = <b>80%</b>.</td></tr>
          <tr><td><b>P · Performance</b></td><td>Enquanto rodou, trabalhou na <b>velocidade normal</b> ou lenta?</td><td>Dava para fazer 100 peças, mas fez 90 por microparadas/lentidão = <b>90%</b>.</td></tr>
          <tr><td><b>Q · Qualidade</b></td><td>Das peças feitas, quantas saíram <b>boas (OK)</b> sem refugo?</td><td>De 100 peças produzidas, 95 saíram OK e 5 com defeito (NOK) = <b>95%</b>.</td></tr>
          <tr><td><b>OEE Global</b></td><td><code>D × P × Q</code> (multiplique os 3 em decimal!)</td><td><code>0,80 × 0,90 × 0,95 = 0,684</code> → <b>68,4%</b>!</td></tr>
        </tbody>
      </table>
      <p style="margin-top:6px;"><b>Faixas de Referência:</b> <b>&lt; 65%</b> Crítico (muitas perdas) · <b>65% a 84%</b> Regular/Bom (com espaço para melhorar) · <b>≥ 85%</b> Classe Mundial (excelência industrial).</p>
    `
  },
  {
    id: "kb-7-desperdicios",
    encontros: [3, 4, 11, 14],
    categoria: "Lean & Produção · 7+1 Desperdícios",
    grupoFiltro: "lean",
    icone: "♻️",
    cor: "#059669",
    titulo: "Os 7+1 Desperdícios do Lean (TIMWOODS) — Com Exemplos Fáceis",
    resumo: "Desperdício (Muda) é tudo aquilo que consome tempo, esforço ou dinheiro na fábrica sem agregar valor para o cliente que compra o PV-400.",
    cuidado: "Não troque os dois parecidos: TRANSPORTE é mover PEÇAS/CAIXAS de um lugar a outro; MOVIMENTAÇÃO é a PESSOA (operador) andando, se abaixando ou procurando ferramentas!",
    linkLancamento: { texto: "Abrir Desperdícios na Oficina (T03) →", target: "desperdicios_oficina" },
    fontes: [
      { titulo: "Lean Institute Brasil — Os Desperdícios no Sistema Toyota de Produção", url: "https://www.lean.org.br/conceitos-lean.aspx" },
      { titulo: "Sebrae — Lean Manufacturing: como reduzir desperdícios", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/lean-manufacturing-saiba-como-aplicar-na-sua-empresa,f8a5438af1c92410VgnVCM100000b272010aRCRD" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Desperdício</th><th>O que é (em linguagem simples)</th><th>Exemplo Real na PRAXIS / Oficina</th></tr></thead>
        <tbody>
          <tr><td><b>1. Transporte</b></td><td>Carregar <b>materiais/peças</b> por longas distâncias à toa.</td><td>Levar caixas de um galpão ao outro várias vezes por layout ruim.</td></tr>
          <tr><td><b>2. Estoque (WIP)</b></td><td>Pilha excessiva de peças paradas esperando uso.</td><td>Dezenas de carcaças PA66 acumuladas no Buffer 1 travando a passagem.</td></tr>
          <tr><td><b>3. Movimentação</b></td><td><b>Pessoas</b> andando demais, esticando ou procurando itens.</td><td>Operador caminhando 200 m atrás de parafuso/chave (visto no Espaguete!).</td></tr>
          <tr><td><b>4. Espera</b></td><td>Pessoa ou máquina parada aguardando algo chegar.</td><td>Linha B parada esperando resina, molde ou liberação da Qualidade.</td></tr>
          <tr><td><b>5. Superprodução</b></td><td>Produzir <b>mais ou antes</b> do que a próxima fase precisa.</td><td>Injetora rodando no máximo enquanto a Fase 2 está engarrafada (pior desperdício!).</td></tr>
          <tr><td><b>6. Superprocessamento</b></td><td>Fazer etapa extra que o cliente não pediu/não precisa.</td><td>Conferir a mesma etiqueta 3 vezes seguidas ou retrabalhar sem padrão.</td></tr>
          <tr><td><b>7. Defeitos / Retrabalho</b></td><td>Peça fora do padrão (NOK) que precisa refazer ou jogar fora.</td><td>Atuador PV-400 montado invertido ou carcaça com rebarba/bolha.</td></tr>
          <tr><td><b>+1. Talento Humano</b></td><td>Não ouvir ideias de melhoria de quem opera o posto todo dia.</td><td>Ignorar sugestões dos operadores no DDS / Caixa de Ideias Kaizen.</td></tr>
        </tbody>
      </table>
    `
  },
  {
    id: "kb-espaguete-gargalo",
    encontros: [3, 4, 11],
    categoria: "Lean & Produção · Espaguete & Gargalo",
    grupoFiltro: "lean",
    icone: "🗺️",
    cor: "#7c3aed",
    titulo: "Diagrama Espaguete, Folha de Verificação e Gargalo (Teoria das Restrições)",
    resumo: "Entenda como enxergar o caminho desperdiçado no piso, apontar paradas com método e descobrir qual máquina manda no ritmo da fábrica.",
    cuidado: "Analogia do funil (Gargalo): acelerar uma máquina que vem ANTES do gargalo NÃO aumenta a entrega final — só cria pilha de estoque (WIP) no meio da fábrica!",
    linkLancamento: { texto: "Abrir Diagnóstico Espaguete (T03) →", target: "espaguete_obs" },
    fontes: [
      { titulo: "Lean Institute Brasil — Diagrama de Espaguete e Fluxo", url: "https://www.lean.org.br/conceitos-lean.aspx" },
      { titulo: "Sebrae — Ferramentas da Qualidade (Folha de Verificação)", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/conheca-as-7-ferramentas-da-qualidade,5c28d53342603410VgnVCM100000b272010aRCRD" }
    ],
    html: `
      <ul>
        <li><b>Diagrama Espaguete:</b> é o desenho em linha do trajeto real que o operador percorre durante o turno. Quando o desenho parece um "prato de macarrão" cheio de idas e vindas, há desperdício alto de <b>Movimentação</b>! <i>No Simulador 3D: aperte a tecla <b>T</b> (ou abra <b>Mapa [M] → Trilha</b>) para ligar a linha azul no chão e clique em <b>Exportar Espaguete PNG</b> no Mapa.</i></li>
        <li><b>Folha de Verificação:</b> tabela organizada para anotar <b>quando</b>, <b>onde</b>, <b>por quanto tempo</b> e <b>por que motivo</b> a linha parou — eliminando o "eu acho" na hora de decidir melhorias.</li>
        <li><b>Gargalo (Teoria das Restrições — TOC):</b> é a fase mais lenta da linha, que limita a produção de TODA a fábrica (como a boca estreita de um funil). Na PRAXIS, o painel <b>OEE [O]</b> mostra qual linha é o <b>Gargalo</b> atual (ex.: <i>Linha B — Submontagem</i>).</li>
      </ul>
    `
  },
  {
    id: "kb-pareto-apr",
    encontros: [4, 7, 14],
    categoria: "Fórmulas & Qualidade · Pareto / APR",
    grupoFiltro: "formulas",
    icone: "📊",
    cor: "#d97706",
    titulo: "Princípio de Pareto (80/20) e Análise Preliminar de Risco (APR) — Guia Prático",
    resumo: "Entenda sem complicação como atacar os 20% das causas que geram 80% das paradas — e como preencher uma APR segura antes de qualquer intervenção!",
    cuidado: "No Pareto, SEMPRE ordene da maior perda para a menor (o ERP já faz isso automático!). Na APR, escreva primeiro o EPC (proteção coletiva) e só depois o EPI específico!",
    linkLancamento: { texto: "Abrir Gráfico de Pareto (T04) →", target: "pareto" },
    fontes: [
      { titulo: "Sebrae — Gráfico de Pareto e as 7 Ferramentas da Qualidade", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/conheca-as-7-ferramentas-da-qualidade,5c28d53342603410VgnVCM100000b272010aRCRD" },
      { titulo: "MTE / GOV.BR — NR-01 (Avaliação e Controle de Riscos / APR)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-1-nr-1" }
    ],
    html: `
      <p style="margin-bottom:6px;"><b>Regra 80/20 (Pareto) na prática do Encontro 03 → 04:</b> em vez de tentar arrumar 10 coisas pequenas de uma vez, atacamos primeiro as <b>1 ou 2 maiores causas</b> que derrubam a fábrica!</p>
      <table class="kb-mini-table">
        <thead><tr><th>Causa de Parada (Jornada OP-408)</th><th>Antes (s)</th><th>% do Total</th><th>% Acumulado</th><th>Prioridade</th></tr></thead>
        <tbody>
          <tr><td><b>1. Fase 1 · Troca de Molde Injetora</b></td><td>150 s</td><td>52,6%</td><td><b>52,6%</b></td><td>🔴 <b>Vital (Atacar 1º!)</b></td></tr>
          <tr><td><b>2. Galpão 2 · Expedição / WMS (WIP)</b></td><td>60 s</td><td>21,1%</td><td><b>73,7%</b></td><td>🔴 <b>Vital (Atacar 2º!)</b></td></tr>
          <tr><td><b>3. Manutenção · Desvio Gargalo F2</b></td><td>45 s</td><td>15,8%</td><td>89,5%</td><td>🟡 Importante</td></tr>
          <tr><td><b>4. Sala de Qualidade · 3 Peças NOK</b></td><td>30 s</td><td>10,5%</td><td>100,0%</td><td>🟢 Menor impacto</td></tr>
        </tbody>
      </table>
      <p style="margin-top:8px;"><b>Modelo de APR (sempre ANTES da melhoria):</b></p>
      <ul>
        <li><b>Etapa:</b> Trocar molde na Fase 1 · <b>Perigo:</b> Molde quente/pesado · <b>Risco:</b> Queimadura / esmagamento · <b>Controles:</b> <b>1º EPC</b> (porta travada NR-12 + talha) → <b>2º Adm.</b> (APR/treinamento) → <b>3º EPI</b> (Luva Anticorte CA 35412 + Botina + Óculos).</li>
      </ul>
    `
  },
  {
    id: "kb-op-materiais-rnc",
    encontros: [5, 6, 17],
    categoria: "Qualidade & Materiais",
    grupoFiltro: "qualidade",
    icone: "📋",
    cor: "#7c3aed",
    titulo: "Conferência OP × Desenho × Etiqueta, Materiais e Abertura de RNC",
    resumo: "Rastreabilidade exige conformidade documental + física. Peça sem etiqueta ou em revisão obsoleta vai para Quarentena!",
    cuidado: "Jamais libere revisão obsoleta (Rev. 02) ou caixa sem etiqueta verbalmente sob pressão — segregue na Quarentena e abra RNC!",
    linkLancamento: { texto: "Abrir Auditoria dos 8 Lotes →", target: "op_lotes" },
    fontes: [
      { titulo: "ABNT Catálogo — NBR ISO 9001 (Controle de Saídas Não Conformes)", url: "https://www.abntcatalogo.com.br/" },
      { titulo: "Sebrae — Gestão da Qualidade e Rastreabilidade na Produção", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/gestao-da-qualidade-o-que-e-e-como-aplicar,07b9d53342603410VgnVCM100000b272010aRCRD" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Classe de Material</th><th>Exemplos no PV-400</th><th>Características</th></tr></thead>
        <tbody>
          <tr><td><b>Ferroso</b></td><td>Aço Carbono SAE 1020 (eixo, parafuso M6×20)</td><td>Contém ferro, alta resistência mecânica, <b>atraído por ímã</b> e detectado por sensor indutivo.</td></tr>
          <tr><td><b>Não-Ferroso</b></td><td>Alumínio, Cobre (condutores 24V), Latão</td><td>Leve ou condutor elétrico, <b>não atraído por ímã</b> (ex.: suporte de alumínio diverge da OP em PA66!).</td></tr>
          <tr><td><b>Polímero</b></td><td>Poliamida 6.6 (PA66 — carcaça/bucha/tampa)</td><td>Isolante elétrico, leve, injetado a ~265 °C, exige desumidificação prévia (evita bolhas/fragilidade).</td></tr>
        </tbody>
      </table>
      <p style="margin-top:6px;"><b>RNC (Registro de Não Conformidade):</b> formaliza código do lote, OP, divergência objetiva, quantidade bloqueada, ação de contenção (Quarentena com Etiqueta Vermelha) e responsável.</p>
    `
  },
  {
    id: "kb-inspecao-atributos",
    encontros: [6],
    categoria: "Qualidade · Inspeção",
    grupoFiltro: "qualidade",
    icone: "🔍",
    cor: "#6366f1",
    titulo: "Inspeção por Atributos × Variáveis e Amostra-Padrão (Golden Sample)",
    resumo: "Objetividade garante que dois operadores de turnos diferentes cheguem exatamente ao mesmo veredito.",
    cuidado: "Nunca escreva critérios subjetivos ('meio riscado', 'parece torto') — use medida/limite objetivo comparado à Amostra-Padrão.",
    linkLancamento: { texto: "Ir para Folha de Inspeção →", target: "triagem" },
    fontes: [
      { titulo: "ABNT Catálogo — NBR 5426 (Planos de Amostragem na Inspeção por Atributos)", url: "https://www.abntcatalogo.com.br/" },
      { titulo: "INMETRO — Metrologia e Instrumentação Industrial", url: "https://www.gov.br/inmetro/pt-br" }
    ],
    html: `
      <ul>
        <li><b>Inspeção por Atributos:</b> classificação qualitativa objetiva (<b>OK / NOK</b>, Passa / Não-Passa, presença de rebarba, risco, cor errada, falta de etiqueta).</li>
        <li><b>Inspeção por Variáveis:</b> medição numérica contínua com instrumento calibrado (paquímetro, micrômetro — ex.: diâmetro <code>12,00 ± 0,20 mm</code>).</li>
        <li><b>Amostra-Padrão (Golden Sample):</b> peça física validada pela Engenharia mostrando o limite exato de aceitação. Elimina o subjetivo <i>"eu acho que passa"</i>.</li>
      </ul>
    `
  },
  {
    id: "kb-ishikawa-5p",
    encontros: [7, 8],
    categoria: "Qualidade · MASP / CSI",
    grupoFiltro: "qualidade",
    icone: "🕵️",
    cor: "#ec4899",
    titulo: "Causa Raiz: Diagrama de Ishikawa (6M) e 5 Porquês",
    resumo: "'Erro humano / falta de atenção' é SINTOMA, jamais causa raiz! Investigue falhas no sistema e no processo.",
    cuidado: "Teste obrigatório: leia os 5 Porquês de baixo para cima usando 'PORTANTO...'. Se parar em 'falta de atenção', refaça!",
    linkLancamento: { texto: "Abrir Dossiê CSI →", target: "ishikawa" },
    fontes: [
      { titulo: "Sebrae — Diagrama de Ishikawa (Espinha de Peixe) e 5 Porquês", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/conheca-as-7-ferramentas-da-qualidade,5c28d53342603410VgnVCM100000b272010aRCRD" },
      { titulo: "Lean Institute Brasil — Resolução de Problemas (A3 e 5 Porquês)", url: "https://www.lean.org.br/conceitos-lean.aspx" }
    ],
    html: `
      <ul>
        <li><b>Os 6Ms do Ishikawa:</b> <b>Método</b> (POP/sequência), <b>Máquina</b> (gabarito simétrico/ajuste), <b>Material</b> (caixas iguais/especificação), <b>Mão de Obra</b> (treinamento/integração), <b>Meio Ambiente</b> (iluminação/layout) e <b>Medição</b> (critério de inspeção).</li>
        <li><b>5 Porquês:</b> encadeie perguntas baseadas em <b>fatos verificados</b> (não suposições) até chegar a uma falha de processo/dispositivo que possa ser bloqueada definitivamente (ex.: gabarito simétrico → criar Poka-Yoke assimétrico).</li>
      </ul>
    `
  },
  {
    id: "kb-pokayoke",
    encontros: [8, 17],
    categoria: "Qualidade & Lean · Poka-Yoke",
    grupoFiltro: "qualidade",
    icone: "🔒",
    cor: "#7c3aed",
    titulo: "Poka-Yoke (À Prova de Erros): Controle × Advertência e Gestão Visual",
    resumo: "Um cartaz escrito 'Atenção!' NÃO é Poka-Yoke. O verdadeiro Poka-Yoke torna o erro fisicamente impossível!",
    cuidado: "Aviso em cartaz ou 'treinar mais o operador' NÃO é Poka-Yoke de Controle — prefira pino assimétrico ou bloqueio físico.",
    linkLancamento: { texto: "Ir para Ficha Poka-Yoke →", target: "pk_spec" },
    fontes: [
      { titulo: "Lean Institute Brasil — Poka-Yoke e Qualidade na Fonte (Jidoka)", url: "https://www.lean.org.br/conceitos-lean.aspx" },
      { titulo: "Portal da Indústria (CNI) — Qualidade e Inovação Industrial", url: "https://www.portaldaindustria.com.br/senai/" }
    ],
    html: `
      <ul>
        <li><b>Poka-Yoke de Controle (Bloqueio):</b> impede fisicamente o erro ou para a máquina automaticamente (ex.: pino-guia assimétrico que não deixa encaixar invertido; sensor + desviador que rejeita peça NOK).</li>
        <li><b>Poka-Yoke de Advertência:</b> alerta o operador por luz/som (ex.: torre Andon, bip de leitor QR) quando detecta desvio.</li>
        <li><b>Gestão Visual Integrada:</b> caixas KLT com cores padronizadas (Verde = OK, Vermelha = NOK/Quarentena) + Amostra-Padrão no posto.</li>
      </ul>
    `
  },
  {
    id: "kb-ergo-cnv",
    encontros: [9, 17],
    categoria: "SST & Pessoas · NR-17 / NR-11 / CNV",
    grupoFiltro: "sst",
    icone: "🪑",
    cor: "#f59e0b",
    titulo: "Ergonomia (NR-17 / NR-11) e Passagem de Turno com CNV",
    resumo: "Adapte o trabalho ao ser humano (Zona Neutra) e comunique fatos sem agressividade na troca de turno.",
    cuidado: "Na CNV, 'você é desleixado' é julgamento (proibido!); substitua por fato observável + pedido objetivo.",
    linkLancamento: { texto: "Abrir Relatório Ergonômico →", target: "ergo_tab" },
    fontes: [
      { titulo: "MTE / GOV.BR — NR-17 (Ergonomia)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-17-nr-17" },
      { titulo: "MTE / GOV.BR — NR-11 (Transporte, Movimentação e Manuseio de Materiais)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-11-nr-11" }
    ],
    html: `
      <ul>
        <li><b>NR-17 (Zona Neutra):</b> altura ideal de bancada de pé fica entre <b>90 e 102 cm</b> (altura dos cotovelos/cintura), evitando flexão de coluna ao pegar caixas no chão.</li>
        <li><b>NR-11 (Movimentação de Cargas):</b> evitar sobrecarga manual (manter volumes manuais <b>≤ 20 kg</b> e priorizar carrinhos com rodízios, paleteiras ou mesas pantográficas).</li>
        <li><b>4 Passos da CNV (Comunicação Não-Violenta):</b> 1. <b>Observação</b> (fato neutro sem acusação) → 2. <b>Sentimento</b> → 3. <b>Necessidade</b> (segurança, meta, clareza) → 4. <b>Pedido</b> (ação concreta e respeitosa).</li>
      </ul>
    `
  },
  {
    id: "kb-loto-etica",
    encontros: [10, 16, 17],
    categoria: "SST & Ética · NR-10 / NR-12 / LOTO",
    grupoFiltro: "sst",
    icone: "⚡",
    cor: "#dc2626",
    titulo: "Bloqueio LOTO (4 Passos de Energia Zero) e Imprudência × Imperícia × Negligência",
    resumo: "Jamais burle proteções NR-12 nem intervenha em máquina/painel 380V sem bloqueio LOTO individual.",
    cuidado: "Nunca pule o Passo 4 (Testar Energia Zero) — desligar a chave sem testar ausência de tensão causa acidentes fatais!",
    linkLancamento: { texto: "Ir para Protocolo LOTO →", target: "loto_passos" },
    fontes: [
      { titulo: "MTE / GOV.BR — NR-10 (Segurança em Instalações e Serviços em Eletricidade)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-10-nr-10" },
      { titulo: "MTE / GOV.BR — NR-12 (Segurança no Trabalho em Máquinas e Equipamentos)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-12-nr-12" }
    ],
    html: `
      <ol style="padding-left:18px;font-size:0.83rem;margin-bottom:8px;">
        <li><b>1º Desligar a carga/equipamento</b> pelo comando operacional (IHM/botoeira).</li>
        <li><b>2º Seccionar a fonte de energia</b> (chave geral 380V / válvula pneumática NR-13).</li>
        <li><b>3º Bloquear e Etiquetar (Lockout / Tagout)</b> com cadeado individual + etiqueta de identificação.</li>
        <li><b>4º Testar ausência de energia (Energia Zero)</b> com instrumento calibrado / tentativa de partida.</li>
      </ol>
      <ul>
        <li><b>Imprudência:</b> agir com pressa/excesso de confiança sabendo do risco (ex.: burlar cortina de luz NR-12).</li>
        <li><b>Imperícia:</b> executar tarefa técnica sem qualificação/habilitação (ex.: mexer em 380V sem NR-10).</li>
        <li><b>Negligência:</b> omissão/descaso — deixar de fazer o que era obrigatório (ex.: não treinar, não fornecer EPI ou ignorar manutenção).</li>
        <li><b>Direito de Recusa (NR-01):</b> o trabalhador tem respaldo legal para interromper tarefa diante de risco grave e iminente. Acidentes exigem emissão de <b>CAT</b>.</li>
      </ul>
    `
  },
  {
    id: "kb-kanban-little",
    encontros: [11, 14, 17],
    categoria: "Fórmulas & Lean · Kanban / FIFO / Little",
    grupoFiltro: "formulas",
    icone: "🔄",
    cor: "#0d9488",
    titulo: "Fábrica Puxada: Kanban, FIFO (PEPS), Milk Run e Lei de Little",
    resumo: "Produzir sem limite (empurrado) cria montanhas de WIP e explode o Lead Time!",
    cuidado: "Na Lei de Little (W = WIP ÷ λ), dobrar o estoque intermediário (WIP) dobra o tempo de entrega sem aumentar a produção!",
    linkLancamento: { texto: "Abrir Fábrica Puxada →", target: "fabrica-puxada" },
    fontes: [
      { titulo: "Lean Institute Brasil — Sistema Puxado, Kanban, Supermercado e Takt-Time", url: "https://www.lean.org.br/conceitos-lean.aspx" },
      { titulo: "Sebrae — Método Kanban: como organizar o fluxo de trabalho", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/kanban-o-que-e-e-como-aplicar-na-sua-empresa,c645b6e5f5a5a710VgnVCM100000d701210aRCRD" }
    ],
    html: `
      <ul>
        <li><b>Takt-Time:</b> ritmo ditado pelo cliente — <code>Takt = Tempo Disponível / Demanda</code>.</li>
        <li><b>Lei de Little:</b> <code>Lead Time (W) = WIP / Taxa de Saída (λ)</code>. Quanto maior o estoque em processo (WIP), mais tempo cada peça demora para atravessar a fábrica!</li>
        <li><b>Regra FIFO / PEPS:</b> <i>First In, First Out</i> (abastece por trás dos roletes inclinados, consome pela frente) garantindo rastreabilidade e validade.</li>
        <li><b>Kanban &amp; Milk Run:</b> cartão/QR só autoriza repor o que foi consumido; rota cíclica Milk Run (AGV ou rebocador) entrega cheios e recolhe vazios em janela fixa.</li>
      </ul>
    `
  },
  {
    id: "kb-smed",
    encontros: [12, 17],
    categoria: "Lean & Produção · Setup Rápido SMED",
    grupoFiltro: "lean",
    icone: "⏱️",
    cor: "#8b5cf6",
    titulo: "Metodologia SMED (Single Minute Exchange of Die — Troca Rápida)",
    resumo: "Reduzir o tempo de máquina parada eleva drasticamente a Disponibilidade do OEE — sem jamais violar a NR-12!",
    cuidado: "Burlar a porta de segurança NR-12 para ganhar segundos REPROVA o SMED — ganhe tempo externando o preset na Ferramentaria!",
    linkLancamento: { texto: "Abrir Módulo SMED →", target: "smed-setup" },
    fontes: [
      { titulo: "Lean Institute Brasil — Troca Rápida de Ferramentas (SMED)", url: "https://www.lean.org.br/conceitos-lean.aspx" },
      { titulo: "MTE / GOV.BR — NR-12 (Segurança em Troca de Moldes / Injetoras)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-12-nr-12" }
    ],
    html: `
      <ul>
        <li><b>Setup Interno (IED):</b> só pode ser feito com a <b>máquina parada e segura (NR-12)</b> — ex.: abrir porta NR-12, soltar molde antigo, posicionar e travar novo molde com a talha.</li>
        <li><b>Setup Externo (OED):</b> pode e deve ser feito com a <b>máquina ainda rodando</b> — ex.: separar ferramentas no quadro sombra, trazer molde no carrinho, pré-aquecer na Ferramentaria (80 °C) e desumidificar resina PA66.</li>
        <li><b>Os 4 Estágios do SMED:</b> 1. Observar e cronometrar → 2. Separar Interno × Externo → 3. Converter Interno em Externo (Preset) → 4. Agilizar o Interno (engates rápidos, batentes padronizados, sem parafusos longos).</li>
      </ul>
    `
  },
  {
    id: "kb-conama-nr25",
    encontros: [13, 17],
    categoria: "SST & ESG · CONAMA 275 / NR-25",
    grupoFiltro: "sst",
    icone: "♻️",
    cor: "#16a34a",
    titulo: "Resolução CONAMA 275, NR-25 (Classe I) e Logística Reversa",
    resumo: "Atenção à Contaminação Cruzada: plástico ou papelão sujos de óleo viram Resíduo Perigoso (Laranja / Classe I)!",
    cuidado: "Erro mais comum: jogar estopa ou embalagem plástica contaminada com óleo no Vermelho — o certo é LARANJA (NR-25 Classe I)!",
    linkLancamento: { texto: "Abrir Matriz CONAMA →", target: "conama_tab" },
    fontes: [
      { titulo: "Planalto — Lei nº 12.305/2010 (Política Nacional de Resíduos Sólidos)", url: "https://www.planalto.gov.br/ccivil_03/_ato2007-2010/2010/lei/l12305.htm" },
      { titulo: "MTE / GOV.BR — NR-25 (Resíduos Industriais)", url: "https://www.gov.br/trabalho-e-emprego/pt-br/acesso-a-informacao/participacao-social/conselhos-e-orgaos-colegiados/comissao-tripartite-partitaria-permanente/normas-regulamentadora/normas-regulamentadoras-vigentes/norma-regulamentadora-no-25-nr-25" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Cor CONAMA 275</th><th>Resíduo</th><th>Regra Prática PRAXIS</th></tr></thead>
        <tbody>
          <tr><td><span class="swatch" style="background:#2563eb"></span><b>Azul</b></td><td>Papel / Papelão</td><td>Apenas limpos e secos.</td></tr>
          <tr><td><span class="swatch" style="background:#dc2626"></span><b>Vermelho</b></td><td>Plástico</td><td>Embalagens/aparas limpas (borra PA66 limpa vai p/ moagem!).</td></tr>
          <tr><td><span class="swatch" style="background:#eab308"></span><b>Amarelo</b></td><td>Metal</td><td>Cavacos, sucata ferrosa/alumínio limpos.</td></tr>
          <tr><td><span class="swatch" style="background:#16a34a"></span><b>Verde</b></td><td>Vidro</td><td>Sem mistura com químicos.</td></tr>
          <tr><td><span class="swatch" style="background:#f97316"></span><b>Laranja (NR-25)</b></td><td><b>Perigoso (Classe I)</b></td><td><b>Estopas, luvas e plásticos contaminados com óleo/graxa/solvente!</b> Dique de contenção obrigatório.</td></tr>
          <tr><td><span class="swatch" style="background:#64748b"></span><b>Cinza</b></td><td>Não Reciclável</td><td>Rejeitos comuns sem contaminação química.</td></tr>
        </tbody>
      </table>
      <p style="margin-top:6px;"><b>Logística Reversa &amp; 5Rs:</b> caixas KLT e Euro-Paletes <b>não vão para o lixo</b> — retornam ao circuito limpo de abastecimento!</p>
    `
  },
  {
    id: "kb-sipoc-5w2h",
    encontros: [14, 18],
    categoria: "Lean & Gestão · SIPOC / 5W2H / Payback",
    grupoFiltro: "lean",
    icone: "💼",
    cor: "#0369a1",
    titulo: "Matriz SIPOC, Impacto × Esforço (Orçamento), Payback e Plano 5W2H",
    resumo: "Com orçamento limitado (R$ 5.000), boas decisões priorizam alto impacto com menor esforço e menor Payback.",
    cuidado: "Nunca estoure o teto de R$ 5.000 e nunca corte item obrigatório de NR para sobrar verba — calcule Payback = Investimento ÷ Economia Mensal.",
    linkLancamento: { texto: "Abrir Orçamento & 5W2H →", target: "budget-5w2h" },
    fontes: [
      { titulo: "Sebrae — Plano de Ação 5W2H: o que é e como montar", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/5w2h-entenda-o-que-e-e-como-usar-essa-ferramenta,9f6e5c6d4810VgnVCM1000001b00320aRCRD" },
      { titulo: "Sebrae — Cálculo de Payback e Viabilidade Financeira", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/o-que-e-payback-e-como-calcular,a4c8d53342603410VgnVCM100000b272010aRCRD" }
    ],
    html: `
      <ul>
        <li><b>SIPOC:</b> <b>S</b>uppliers (Fornecedores) → <b>I</b>nputs (Insumos) → <b>P</b>rocess (Etapas) → <b>O</b>utputs (Produtos/Entregas) → <b>C</b>ustomers (Clientes internos/externos).</li>
        <li><b>Matriz Impacto × Esforço:</b> priorize <b>Vitórias Rápidas</b> (Alto Impacto + Baixo Esforço/Custo) dentro do teto financeiro; deixe projetos caros e longos para Fase 2.</li>
        <li><b>Payback Simples:</b> <code>Meses = Investimento (R$) ÷ Economia Mensal (R$)</code>. Quanto menor, mais rápido o projeto se paga!</li>
        <li><b>5W2H:</b> <i>What</i> (O quê), <i>Why</i> (Por quê), <i>Where</i> (Onde), <i>When</i> (Quando), <i>Who</i> (Quem), <i>How</i> (Como — detalhado!) e <i>How Much</i> (Quanto custa).</li>
      </ul>
    `
  },
  {
    id: "kb-smart40-lgpd",
    encontros: [15, 16, 17],
    categoria: "Produto & Indústria 4.0 · CLP / LGPD",
    grupoFiltro: "produto",
    icone: "🤖",
    cor: "#06b6d4",
    titulo: "Sensores Industriais, Instrumentação, CLP/SCADA e LGPD na Fábrica",
    resumo: "Escolher o sensor errado para o material faz a linha cegar ou disparar falsos alarmes!",
    cuidado: "Pegadinha clássica: Sensor INDUTIVO só detecta METAIS — para caixa plástica KLT ou nível de PA66, use Óptico ou Capacitivo!",
    linkLancamento: { texto: "Abrir Relatório Smart 4.0 →", target: "smart_tab" },
    fontes: [
      { titulo: "Planalto — Lei nº 13.709/2018 (LGPD — Proteção de Dados Pessoais)", url: "https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709.htm" },
      { titulo: "Portal da Indústria (CNI / SENAI) — Indústria 4.0 e Automação", url: "https://www.portaldaindustria.com.br/industria-de-a-z/industria-4-0/" }
    ],
    html: `
      <table class="kb-mini-table">
        <thead><tr><th>Tipo de Sensor</th><th>O que Detecta</th><th>Uso na Planta PV-400</th></tr></thead>
        <tbody>
          <tr><td><b>Indutivo (M18)</b></td><td><b>Apenas metais</b> (campo eletromagnético)</td><td>Detectar eixo Aço SAE 1020 / parafuso M6 metálico (<b>NÃO detecta caixa plástica KLT!</b>).</td></tr>
          <tr><td><b>Óptico (Fotoelétrico)</b></td><td>Qualquer objeto opaco (feixe de luz)</td><td>Contagem de peças e caixas KLT nas esteiras e no Flow-Rack.</td></tr>
          <tr><td><b>Capacitivo</b></td><td>Sólidos, plásticos, líquidos e grãos</td><td>Nível de resina PA66 no funil da injetora e detecção de caixas plásticas.</td></tr>
        </tbody>
      </table>
      <p style="margin-top:6px;"><b>CLP → SCADA → Andon:</b> sensores enviam sinais digitais/analógicos (4–20 mA) ao CLP, que atualiza telas SCADA e acende torres Andon (Verde = Normal, Amarelo = Atenção/Abastecer, Vermelho = Parada/Emergência). <b>LGPD:</b> dashboards públicos e arquivos <code>.simlab</code> usam códigos anônimos — nunca expor CPF ou dados sensíveis no chão de fábrica!</p>
    `
  },
  {
    id: "kb-crise-nbr9050",
    encontros: [16],
    categoria: "SST & Inclusão · Crise CCO / NBR 9050",
    grupoFiltro: "sst",
    icone: "♿",
    cor: "#0891b2",
    titulo: "Gestão de Crises (CCO) e POP Visual Acessível (ABNT NBR 9050 / Lei 13.146)",
    resumo: "Em crises simultâneas, a ordem é sempre: 1º Vidas/Segurança (NRs) → 2º Qualidade/Contenção → 3º Fluxo/Produção.",
    cuidado: "No POP NBR 9050, comece cada passo com verbo no infinitivo, use alto contraste e preveja altura de fixação de 1,20 m a 1,50 m.",
    linkLancamento: { texto: "Abrir POP Acessível →", target: "pop_passos" },
    fontes: [
      { titulo: "Planalto — Lei nº 13.146/2015 (Lei Brasileira de Inclusão — LBI)", url: "https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2015/lei/l13146.htm" },
      { titulo: "ABNT Catálogo — NBR 9050 (Acessibilidade a Edificações, Mobiliário e Sinalização)", url: "https://www.abntcatalogo.com.br/" }
    ],
    html: `
      <ul>
        <li><b>POP Visual Acessível (1 Página):</b> passos numerados curtos começando com <b>verbo no infinitivo</b> (ex.: <i>"1. Vestir óculos CA 12345"</i>), pictogramas universais, fonte sem serifa grande e <b>alto contraste</b> (ABNT NBR 9050).</li>
        <li><b>Inclusão (Lei 13.146/2015 — LBI):</b> altura de fixação legível para pessoas em cadeira de rodas (<b>1,20 m a 1,50 m</b>), apoio de QR Code com áudio-descrição / vídeo em Libras e linguagem simples testável em menos de 2 minutos.</li>
      </ul>
    `
  },
  {
    id: "kb-pitch-portfolio",
    encontros: [18, 19, 20],
    categoria: "Lean & Carreira · Pitch / Portfólio",
    grupoFiltro: "lean",
    icone: "🎤",
    cor: "#059669",
    titulo: "Estrutura de Pitch Executivo (2–3 min), Sabatina e Portfólio de Carreira",
    resumo: "Diretores e recrutadores valorizam resultados numéricos comprovados (Diagnóstico Inicial × Cenário Melhorado) mais do que frases genéricas.",
    cuidado: "Evite slides cheios de texto! Leve números reais (OEE %, segundos economizados, payback em meses) e resposta pronta para NRs.",
    linkLancamento: { texto: "Abrir Canvas / Portfólio →", target: "form-top" },
    fontes: [
      { titulo: "Sebrae — Como fazer um Pitch de sucesso", url: "https://sebrae.com.br/sites/PortalSebrae/artigos/como-fazer-um-pitch-de-sucesso,2f8d53342603410VgnVCM100000b272010aRCRD" },
      { titulo: "Mundo SENAI — Preparação de Currículo e Carreira Industrial", url: "https://www.mundosenai.com.br/" }
    ],
    html: `
      <ul>
        <li><b>Roteiro Pitch (2–3 min):</b> <b>1. Dor Real com Dados</b> (segundos parados, refugo, risco) → <b>2. Solução + Protótipo ao Vivo</b> → <b>3. Ganho &amp; Payback</b> (OEE, custo, NRs) → <b>4. Fechamento</b>.</li>
        <li><b>Blindagem Sabatina:</b> sempre leve respostas prontas para (a) <i>Quanto custa e em quanto tempo se paga?</i> (b) <i>Como evitar que o 3º turno abandone?</i> (c) <i>Respeita todas as NRs?</i></li>
        <li><b>Currículo / LinkedIn orientado a resultados:</b> em vez de <i>"Fiz curso de produção"</i>, escreva <i>"Atuei na redução simulada de paradas (>30%) e setup SMED (150s→50s) aplicando 5S, Pareto 80/20, Ishikawa, Poka-Yoke, Kanban/FIFO, NR-10/12/17 e Indústria 4.0 (CLP/SCADA)"</i>.</li>
      </ul>
    `
  }
];
