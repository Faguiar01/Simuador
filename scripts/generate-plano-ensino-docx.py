#!/usr/bin/env python3
"""
Gerador Oficial do Plano de Ensino (AIAP 2027 — UC Aprimoramento Profissional 80h)
Padrão Institucional SENAI/SC: Formulário FM-NP-220-SESI-SENAI-004 (Rev. 01 — 08/09/21)
Alinhado 100% ao PPC Oficial AIAP (FM-NP-207-SENAI-001 Rev. 04 — Outubro/2024)
e sincronizado diretamente com dados/aprendizagem/assistente-producao/aprimoramento-profissional.json.

Saída: documentos/Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx
"""

import json
import os
import zipfile
from xml.sax.saxutils import escape as xml_escape

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
JSON_PATH = os.path.join(
    ROOT_DIR,
    "dados",
    "aprendizagem",
    "assistente-producao",
    "aprimoramento-profissional.json",
)
OUT_DIR = os.path.join(ROOT_DIR, "documentos")
OUT_PATH = os.path.join(OUT_DIR, "Plano_de_Ensino_AIAP_Aprimoramento_Profissional_2027.docx")
os.makedirs(OUT_DIR, exist_ok=True)

# Paleta institucional SENAI / Engenharia
NAVY = "004B8D"      # Azul institucional SENAI
DARK = "0F172A"      # Ardósia escuro
CYAN = "0284C7"      # Destaque técnico
ICE = "E0F2FE"       # Fundo títulos de seção
SLATE_BG = "F1F5F9"  # Linhas alternadas
SOFT_WARN = "FEF3C7" # Caixa de atenção/alerta pedagógico
SOFT_OK = "DCFCE7"   # Caixa de destaque positivo / ajuste Bloco 4
BORDER_C = "94A3B8"
INNER_C = "CBD5E1"
TEXT_C = "1E293B"
MUTED_C = "475569"

PAGE_USABLE_W = 10206  # A4 (11906 dxa) - margens 2 x 850 dxa


# ============================================================================
# INFRAESTRUTURA OOXML (DOCUMENTO, ESTILOS, CABEÇALHO E RODAPÉ FM-NP-220)
# ============================================================================

CONTENT_TYPES_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
  <Override PartName="/word/header1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.header+xml"/>
  <Override PartName="/word/footer1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/>
</Types>"""

RELS_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
</Relationships>"""

DOC_RELS_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/header" Target="header1.xml"/>
  <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer1.xml"/>
</Relationships>"""

STYLES_XML = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:docDefaults>
    <w:rPrDefault>
      <w:rPr>
        <w:rFonts w:ascii="Calibri" w:hAnsi="Calibri" w:cs="Calibri"/>
        <w:sz w:val="20"/>
        <w:color w:val="{TEXT_C}"/>
      </w:rPr>
    </w:rPrDefault>
  </w:docDefaults>
  <w:style w:type="paragraph" w:default="1" w:styleId="Normal">
    <w:name w:val="Normal"/>
    <w:pPr><w:spacing w:after="90" w:line="250" w:lineRule="auto"/></w:pPr>
  </w:style>
  <w:style w:type="paragraph" w:styleId="Heading1">
    <w:name w:val="heading 1"/>
    <w:basedOn w:val="Normal"/>
    <w:qFormat/>
    <w:pPr>
      <w:keepNext/>
      <w:shd w:val="clear" w:color="auto" w:fill="{NAVY}"/>
      <w:spacing w:before="200" w:after="100"/>
      <w:ind w:left="80" w:right="80"/>
    </w:pPr>
    <w:rPr>
      <w:b/>
      <w:color w:val="FFFFFF"/>
      <w:sz w:val="23"/>
    </w:rPr>
  </w:style>
  <w:style w:type="paragraph" w:styleId="Heading2">
    <w:name w:val="heading 2"/>
    <w:basedOn w:val="Normal"/>
    <w:qFormat/>
    <w:pPr>
      <w:keepNext/>
      <w:shd w:val="clear" w:color="auto" w:fill="{ICE}"/>
      <w:spacing w:before="160" w:after="80"/>
      <w:pBdr><w:left w:val="single" w:sz="24" w:space="6" w:color="{NAVY}"/></w:pBdr>
    </w:pPr>
    <w:rPr>
      <w:b/>
      <w:color w:val="{DARK}"/>
      <w:sz w:val="21"/>
    </w:rPr>
  </w:style>
  <w:style w:type="paragraph" w:styleId="Heading3">
    <w:name w:val="heading 3"/>
    <w:basedOn w:val="Normal"/>
    <w:qFormat/>
    <w:pPr>
      <w:keepNext/>
      <w:spacing w:before="120" w:after="50"/>
    </w:pPr>
    <w:rPr>
      <w:b/>
      <w:color w:val="{NAVY}"/>
      <w:sz w:val="20"/>
    </w:rPr>
  </w:style>
</w:styles>"""


def make_header_xml():
    return f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:hdr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:tbl>
    <w:tblPr>
      <w:tblW w:w="{PAGE_USABLE_W}" w:type="dxa"/>
      <w:tblBorders>
        <w:top w:val="single" w:sz="8" w:space="0" w:color="{NAVY}"/>
        <w:left w:val="single" w:sz="8" w:space="0" w:color="{NAVY}"/>
        <w:bottom w:val="single" w:sz="8" w:space="0" w:color="{NAVY}"/>
        <w:right w:val="single" w:sz="8" w:space="0" w:color="{NAVY}"/>
        <w:insideV w:val="single" w:sz="6" w:space="0" w:color="{BORDER_C}"/>
      </w:tblBorders>
    </w:tblPr>
    <w:tblGrid>
      <w:gridCol w:w="2100"/>
      <w:gridCol w:w="5706"/>
      <w:gridCol w:w="2400"/>
    </w:tblGrid>
    <w:tr>
      <w:tc>
        <w:tcPr>
          <w:tcW w:w="2100" w:type="dxa"/>
          <w:shd w:val="clear" w:color="auto" w:fill="{NAVY}"/>
          <w:vAlign w:val="center"/>
          <w:tcMar><w:top w:w="60" w:type="dxa"/><w:bottom w:w="60" w:type="dxa"/><w:left w:w="90" w:type="dxa"/><w:right w:w="90" w:type="dxa"/></w:tcMar>
        </w:tcPr>
        <w:p><w:pPr><w:jc w:val="center"/><w:spacing w:before="0" w:after="0"/></w:pPr>
          <w:r><w:rPr><w:b/><w:color w:val="FFFFFF"/><w:sz w:val="22"/></w:rPr><w:t>SESI SENAI</w:t></w:r>
        </w:p>
        <w:p><w:pPr><w:jc w:val="center"/><w:spacing w:before="0" w:after="0"/></w:pPr>
          <w:r><w:rPr><w:color w:val="E0F2FE"/><w:sz w:val="14"/></w:rPr><w:t>Joinville Norte I • SC</w:t></w:r>
        </w:p>
      </w:tc>
      <w:tc>
        <w:tcPr>
          <w:tcW w:w="5706" w:type="dxa"/>
          <w:vAlign w:val="center"/>
          <w:tcMar><w:top w:w="60" w:type="dxa"/><w:bottom w:w="60" w:type="dxa"/><w:left w:w="100" w:type="dxa"/><w:right w:w="100" w:type="dxa"/></w:tcMar>
        </w:tcPr>
        <w:p><w:pPr><w:jc w:val="center"/><w:spacing w:before="0" w:after="20"/></w:pPr>
          <w:r><w:rPr><w:b/><w:color w:val="{DARK}"/><w:sz w:val="19"/></w:rPr><w:t>PLANO DE ENSINO — SITUAÇÃO DE APRENDIZAGEM &amp; PLANOS DE AULA</w:t></w:r>
        </w:p>
        <w:p><w:pPr><w:jc w:val="center"/><w:spacing w:before="0" w:after="0"/></w:pPr>
          <w:r><w:rPr><w:color w:val="{MUTED_C}"/><w:sz w:val="15"/></w:rPr><w:t>AI Assistente de Produção (CBO 7842-05) • UC Aprimoramento Profissional (80h) • Oferta 2027/01</w:t></w:r>
        </w:p>
      </w:tc>
      <w:tc>
        <w:tcPr>
          <w:tcW w:w="2400" w:type="dxa"/>
          <w:shd w:val="clear" w:color="auto" w:fill="{SLATE_BG}"/>
          <w:vAlign w:val="center"/>
          <w:tcMar><w:top w:w="60" w:type="dxa"/><w:bottom w:w="60" w:type="dxa"/><w:left w:w="80" w:type="dxa"/><w:right w:w="80" w:type="dxa"/></w:tcMar>
        </w:tcPr>
        <w:p><w:pPr><w:jc w:val="center"/><w:spacing w:before="0" w:after="10"/></w:pPr>
          <w:r><w:rPr><w:b/><w:color w:val="{NAVY}"/><w:sz w:val="16"/></w:rPr><w:t>FM-NP-220-SESI-SENAI-004</w:t></w:r>
        </w:p>
        <w:p><w:pPr><w:jc w:val="center"/><w:spacing w:before="0" w:after="0"/></w:pPr>
          <w:r><w:rPr><w:color w:val="{MUTED_C}"/><w:sz w:val="14"/></w:rPr><w:t>Rev. 01 • 08/09/21 • MSEP</w:t></w:r>
        </w:p>
      </w:tc>
    </w:tr>
  </w:tbl>
  <w:p><w:pPr><w:spacing w:before="0" w:after="40"/></w:pPr></w:p>
</w:hdr>"""


def make_footer_xml():
    return f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:ftr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:p>
    <w:pPr>
      <w:pBdr><w:top w:val="single" w:sz="6" w:space="4" w:color="{BORDER_C}"/></w:pBdr>
      <w:jc w:val="center"/>
      <w:spacing w:before="60" w:after="0"/>
    </w:pPr>
    <w:r><w:rPr><w:color w:val="{MUTED_C}"/><w:sz w:val="15"/></w:rPr>
      <w:t xml:space="preserve">FM-NP-220-SESI-SENAI-004 | Revisão: 01 | Data da revisão: 08/09/21 | Aprovado por: Aline Rita K Favetti | Página </w:t>
    </w:r>
    <w:fldSimple w:instr="PAGE"><w:r><w:rPr><w:b/><w:color w:val="{NAVY}"/><w:sz w:val="15"/></w:rPr><w:t>1</w:t></w:r></w:fldSimple>
    <w:r><w:rPr><w:color w:val="{MUTED_C}"/><w:sz w:val="15"/></w:rPr><w:t xml:space="preserve"> de </w:t></w:r>
    <w:fldSimple w:instr="NUMPAGES"><w:r><w:rPr><w:b/><w:color w:val="{NAVY}"/><w:sz w:val="15"/></w:rPr><w:t>1</w:t></w:r></w:fldSimple>
  </w:p>
</w:ftr>"""


# ============================================================================
# CONSTRUTORES DE PARÁGRAFOS, CAIXAS E TABELAS OOXML
# ============================================================================

def w_page_break():
    return '<w:p><w:r><w:br w:type="page"/></w:r></w:p>'


def w_h1(text):
    return f'<w:p><w:pPr><w:pStyle w:val="Heading1"/></w:pPr><w:r><w:t xml:space="preserve">{xml_escape(text)}</w:t></w:r></w:p>'


def w_h2(text):
    return f'<w:p><w:pPr><w:pStyle w:val="Heading2"/></w:pPr><w:r><w:t xml:space="preserve">{xml_escape(text)}</w:t></w:r></w:p>'


def w_h3(text):
    return f'<w:p><w:pPr><w:pStyle w:val="Heading3"/></w:pPr><w:r><w:t xml:space="preserve">{xml_escape(text)}</w:t></w:r></w:p>'


def w_para(
    text,
    bold=False,
    italic=False,
    size_pt=9.5,
    color=TEXT_C,
    bg=None,
    space_before=40,
    space_after=80,
    align="left",
    keep_next=False,
    left_indent=0,
    left_border=None,
):
    sz = int(size_pt * 2)
    ppr = []
    if align != "left":
        ppr.append(f'<w:jc w:val="{align}"/>')
    if keep_next:
        ppr.append("<w:keepNext/>")
    if bg:
        ppr.append(f'<w:shd w:val="clear" w:color="auto" w:fill="{bg}"/>')
    if left_border:
        ppr.append(
            f'<w:pBdr><w:left w:val="single" w:sz="18" w:space="8" w:color="{left_border}"/></w:pBdr>'
        )
    if left_indent:
        ppr.append(f'<w:ind w:left="{left_indent}"/>')
    ppr.append(f'<w:spacing w:before="{space_before}" w:after="{space_after}" w:line="240" w:lineRule="auto"/>')

    b_tag = "<w:b/>" if bold else ""
    i_tag = "<w:i/>" if italic else ""
    lines = str(text).split("\n")
    runs = []
    for idx, line in enumerate(lines):
        br = "<w:br/>" if idx > 0 else ""
        runs.append(
            f'<w:r><w:rPr>{b_tag}{i_tag}<w:color w:val="{color}"/><w:sz w:val="{sz}"/></w:rPr>{br}<w:t xml:space="preserve">{xml_escape(line)}</w:t></w:r>'
        )
    return f'<w:p><w:pPr>{"".join(ppr)}</w:pPr>{"".join(runs)}</w:p>'


def w_kv_para(label, value, size_pt=9.5, space_after=60, bg=None):
    sz = int(size_pt * 2)
    shd = f'<w:shd w:val="clear" w:color="auto" w:fill="{bg}"/>' if bg else ""
    return (
        f'<w:p><w:pPr>{shd}<w:spacing w:before="30" w:after="{space_after}" w:line="240" w:lineRule="auto"/></w:pPr>'
        f'<w:r><w:rPr><w:b/><w:color w:val="{DARK}"/><w:sz w:val="{sz}"/></w:rPr><w:t xml:space="preserve">{xml_escape(label)}</w:t></w:r>'
        f'<w:r><w:rPr><w:color w:val="{TEXT_C}"/><w:sz w:val="{sz}"/></w:rPr><w:t xml:space="preserve">{xml_escape(value)}</w:t></w:r></w:p>'
    )


def w_bullet(text, prefix=None, size_pt=9.2):
    sz = int(size_pt * 2)
    if prefix:
        runs = (
            f'<w:r><w:rPr><w:b/><w:color w:val="{NAVY}"/><w:sz w:val="{sz}"/></w:rPr><w:t xml:space="preserve">• {xml_escape(prefix)}: </w:t></w:r>'
            f'<w:r><w:rPr><w:color w:val="{TEXT_C}"/><w:sz w:val="{sz}"/></w:rPr><w:t xml:space="preserve">{xml_escape(text)}</w:t></w:r>'
        )
    else:
        runs = f'<w:r><w:rPr><w:color w:val="{TEXT_C}"/><w:sz w:val="{sz}"/></w:rPr><w:t xml:space="preserve">• {xml_escape(text)}</w:t></w:r>'
    return (
        f'<w:p><w:pPr><w:ind w:left="260" w:hanging="140"/>'
        f'<w:spacing w:before="20" w:after="40" w:line="235" w:lineRule="auto"/></w:pPr>{runs}</w:p>'
    )


def w_callout(title, body, bg=SOFT_WARN, border_col="D97706"):
    return (
        f'<w:tbl><w:tblPr><w:tblW w:w="{PAGE_USABLE_W}" w:type="dxa"/>'
        f'<w:tblBorders>'
        f'<w:top w:val="single" w:sz="4" w:space="0" w:color="{border_col}"/>'
        f'<w:bottom w:val="single" w:sz="4" w:space="0" w:color="{border_col}"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="{border_col}"/>'
        f'<w:left w:val="single" w:sz="24" w:space="0" w:color="{border_col}"/>'
        f'</w:tblBorders></w:tblPr>'
        f'<w:tblGrid><w:gridCol w:w="{PAGE_USABLE_W}"/></w:tblGrid>'
        f'<w:tr><w:trPr><w:cantSplit/></w:trPr><w:tc><w:tcPr>'
        f'<w:tcW w:w="{PAGE_USABLE_W}" w:type="dxa"/>'
        f'<w:shd w:val="clear" w:color="auto" w:fill="{bg}"/>'
        f'<w:tcMar><w:top w:w="90" w:type="dxa"/><w:bottom w:w="90" w:type="dxa"/><w:left w:w="140" w:type="dxa"/><w:right w:w="140" w:type="dxa"/></w:tcMar>'
        f'</w:tcPr>'
        f'{w_para(title, bold=True, size_pt=9.8, color=DARK, space_before=0, space_after=40)}'
        f'{w_para(body, size_pt=9.2, color=TEXT_C, space_before=0, space_after=0)}'
        f'</w:tc></w:tr></w:tbl>'
        f'<w:p><w:pPr><w:spacing w:before="0" w:after="60"/></w:pPr></w:p>'
    )


def w_table(headers, rows, col_widths_dxa=None, header_bg=NAVY, font_pt=8.8, bold_first_col=False):
    ncols = len(headers)
    if not col_widths_dxa:
        w = PAGE_USABLE_W // ncols
        col_widths_dxa = [w] * ncols
    total_w = sum(col_widths_dxa)

    grid = "".join(f'<w:gridCol w:w="{cw}"/>' for cw in col_widths_dxa)
    borders = f"""<w:tblBorders>
      <w:top w:val="single" w:sz="6" w:space="0" w:color="{BORDER_C}"/>
      <w:left w:val="single" w:sz="6" w:space="0" w:color="{BORDER_C}"/>
      <w:bottom w:val="single" w:sz="6" w:space="0" w:color="{BORDER_C}"/>
      <w:right w:val="single" w:sz="6" w:space="0" w:color="{BORDER_C}"/>
      <w:insideH w:val="single" w:sz="4" w:space="0" w:color="{INNER_C}"/>
      <w:insideV w:val="single" w:sz="4" w:space="0" w:color="{INNER_C}"/>
    </w:tblBorders>"""

    def make_cell(txt, width, is_head=False, alt=False, is_bold_cell=False):
        fill = header_bg if is_head else (SLATE_BG if alt else "FFFFFF")
        txt_col = "FFFFFF" if is_head else (DARK if is_bold_cell else TEXT_C)
        p = w_para(
            txt,
            bold=(is_head or is_bold_cell),
            size_pt=(font_pt if not is_head else max(font_pt, 8.8)),
            color=txt_col,
            space_before=30,
            space_after=30,
        )
        return (
            f'<w:tc><w:tcPr><w:tcW w:w="{width}" w:type="dxa"/>'
            f'<w:shd w:val="clear" w:color="auto" w:fill="{fill}"/>'
            f'<w:tcMar><w:top w:w="55" w:type="dxa"/><w:bottom w:w="55" w:type="dxa"/>'
            f'<w:left w:w="85" w:type="dxa"/><w:right w:w="85" w:type="dxa"/></w:tcMar></w:tcPr>{p}</w:tc>'
        )

    tr_head = "<w:tr><w:trPr><w:tblHeader/><w:cantSplit/></w:trPr>" + "".join(
        make_cell(h, col_widths_dxa[i], is_head=True) for i, h in enumerate(headers)
    ) + "</w:tr>"

    tr_rows = []
    for r_idx, row in enumerate(rows):
        cells = "".join(
            make_cell(
                row[i] if i < len(row) else "",
                col_widths_dxa[i],
                is_head=False,
                alt=(r_idx % 2 == 1),
                is_bold_cell=(bold_first_col and i == 0),
            )
            for i in range(ncols)
        )
        tr_rows.append(f"<w:tr><w:trPr><w:cantSplit/></w:trPr>{cells}</w:tr>")

    return (
        f'<w:tbl><w:tblPr><w:tblW w:w="{total_w}" w:type="dxa"/>{borders}</w:tblPr>'
        f'<w:tblGrid>{grid}</w:tblGrid>{tr_head}{"".join(tr_rows)}</w:tbl>'
        f'<w:p><w:pPr><w:spacing w:before="0" w:after="60"/></w:pPr></w:p>'
    )


# ============================================================================
# CONTRATO SIMULADOR PRAXISVIRTUAL PRO POR ENCONTRO (EXIGÊNCIAS P/ FASE 2)
# ============================================================================

SIM_CONTRACT_BY_ENC = {
    1: "B1_DIAG: Seletor de avatar do aprendiz + 4 NPCs distintos (Fernanda/Helena femininos, Carlos/Roberto masculinos) + Bancada NR-06 de CA + Planta 2D 68×44 m + áudio ambiente.",
    2: "B1_5S: 8 desvios 5S/NR-23/NR-26 com texturas PBR realistas (óleo, hidrante obstruído, cabos) em modo diagnóstico sem correção prévia.",
    3: "B1_ANTES: Motor DES com PRNG/seed por turma, paradas MTBF/MTTR, acúmulo físico nas esteiras A/B/C, OEE + Gargalo ao vivo, Espaguete PNG + Paradas_Antes.csv + Telemetria_Antes.csv.",
    4: "B1_DEPOIS: Correção real dos 8 desvios alterando MTBF/MTTR e OEE no motor DES (fim da tabela fixa), comprovando ganho ≥ 30% + selo .simlab SHA-256.",
    5: "B2_CONF: 6 lotes parametrizados + desenho técnico SVG (M6±0,2 mm, Rev. 03, Aço × PA66) reduzindo taxa real de refugo (Qualidade OEE) + Espelho RNC CSV.",
    6: "B2_CONF (Quarentena): Etiqueta Vermelha + segregação física 3D na área de Quarentena + peças NOK desviadas visualmente nas esteiras.",
    7: "Rádio JOTA com Voz + Histórico Real: Entrevistas socráticas com os 4 personagens (Fernanda, Carlos, Helena, Roberto) e leitura dos logs reais de refugo/paradas do turno.",
    8: "B2_POKAYOKE: Simulador de 3 camadas + Lote-Teste de 10 peças (0% escape) zerando falhas por montagem invertida no motor DES.",
    9: "B3_ERGO: Célula Ergonômica Pantográfica 3D (altura, peso, carrinho, teto R$ 3.500) reduzindo a curva real de fadiga no DES + conversa CNV com Roberto.",
    10: "S5A_LOTO (Ala Oeste): Procedimento 4 passos LOTO no Painel Elétrico 380V (cadeado/etiqueta/energia zero travando linha + áudio NR-10) + perito no JOTA.",
    11: "B4_KANBAN: Racks Flow-Rack FIFO da Sala B4 esvaziando/enchendo em tempo real, carrinho Milk Run animado abastecendo Linhas A/B/C, Lei de Little (WIP/Lead Time) e simulação de 8h.",
    12: "B4_SMED (evolução sobre B4): Estação dedicada de otimização SMED da Linha B (150 s → ≤ 55 s) com trava NR-12, impactando diretamente Setup e Disponibilidade do OEE + SMED_Fluxo_B4.csv.",
    13: "B4_RESIDUOS (Ala Leste S6B): Central CONAMA 275 rotulada + Dique Classe I NR-25 + Logística Reversa KLT + 6 armadilhas de contaminação cruzada.",
    14: "Dashboard Analytics Integrado: Leitura dos gráficos ao vivo (Pareto + Yamazumi Takt×Cycle + OEE + Gargalo) da planta para embasar prioridades no 5W2H.",
    15: "B5_SMART40 (Ala Sul S5C): Sensores M18 + variáveis de instrumentação (pressão/temp./nível) + 3 regras CLP + 3 ciclos PDCA animando Robô 6-eixos e SCADA/OEE 3D real.",
    16: "B5_CRISE + Failure Injection Docente (Ctrl+Shift+P): Injeção ao vivo de falhas (sensor Linha B, atraso Milk Run, alarme temperatura/LOTO) com sirene Andon 3D.",
    17: "B5_AUDIT: Sessão individual limpa com seed anti-cola, validação 9/9 estações + OEE/fluxo + .simlab v3 SHA-256 auditado em lote em docente-auditoria.html.",
    18: "Consulta a Evidências: Uso do histórico OEE, Pareto, Gargalo e Diagrama Espaguete como evidência quantitativa da dor no Canvas Hackathon.",
    19: "Demonstração Digital + Sabatina JOTA: Demonstração do Antes × Depois na planta 3D (ou protótipo físico) + sabatina na Banca dos Tubarões pelo Rádio JOTA.",
    20: "Painel Consolidado na Banca: Exibição do comparativo de indicadores (Antes × Depois) e fechamento do Dossiê Operacional completo no AVA.",
}

PRACTICE_BY_ENC = {
    1: "DDS, definição dos 5 papéis do Squad, construção do Mapa de Riscos proporcional sobre a Planta 2D Limpa + defesa técnica EPC antes de EPI.",
    2: "Auditoria fotográfica cronometrada em oficina real do SENAI (3 conformidades + 3 oportunidades de melhoria 5S/NR-26) + auditoria cruzada.",
    3: "Cronoanálise do turno 'Antes', preenchimento da Folha de Verificação (T03), cálculo do OEE inicial e identificação do posto gargalo.",
    4: "Importação do CSV para Gráfico de Pareto 80/20 (T04), emissão da APR de abastecimento (T05) e validação comparativa Antes × Depois (meta ≥ 30%).",
    5: "Confronto documental da OP-2026-408 (cotas M6×20 ±0,2 mm, Rev. 03, Aço × PA66), preenchimento de RNC real (T06) e negociação sob pressão.",
    6: "Ensaio físico de inspeção por atributos em bancada/oficina com Amostra-Padrão (Golden Sample), triagem de fixadores e emissão de Etiqueta Vermelha (T07).",
    7: "Dinâmica 'CSI Chão de Fábrica': entrevista de testemunhas no JOTA, construção do Diagrama de Ishikawa 6M e cadeia dos 5 Porquês (T08).",
    8: "Prototipagem física rápida em sala (papelão/EVA/cores) de Poka-Yoke de baixo custo + Teste de Estresse Cruzado (Squad × Squad) + questão individual (T09).",
    9: "Dinâmica 'Telefone sem Fio Industrial' + Roleplay de Passagem de Turno (1→2) aplicando Comunicação Não-Violenta (CNV) + Checklist de Turno (T10).",
    10: "Júri Simulado completo (Acusação, Defesa, Perito NR-12, Júri) diferenciando imprudência, imperícia e negligência + protocolo de recusa segura (T11).",
    11: "NOVA Dinâmica Física 'Fábrica Puxada' (em sala): Kit Massinha (E1→E2→E3) + Mini-Supermercado FIFO + Cartões Kanban/QR + Bandeja Milk Run (Rodada Empurrada × Puxada) + cálculo da Lei de Little (T12).",
    12: "Visita Técnica ao Laboratório de Plásticos (SENAI) EXCLUSIVA para observação e cronoanálise real de Setup de Máquina (troca de molde/preparação) — separação Interno × Externo (SMED) + Relatório T13.",
    13: "Gravação e publicação de áudio/vídeo educativo 'Rádio da Fábrica' (1m30s–2m00s) sobre CONAMA 275, NR-25, contaminação cruzada e 5Rs (T14).",
    14: "Mapeamento SIPOC da célula, priorização na Matriz Impacto × Esforço sob teto orçamentário de R$ 5.000,00 e Plano de Ação 5W2H (T15).",
    15: "Visita orientada ao Lab. Smart 4.0 (SENAI): identificação de sensores, variáveis de instrumentação (pressão/temp./nível), CLP, Andon e governança LGPD (T16).",
    16: "Simulado de Crise Total em sala (CCO — 3 falhas simultâneas) + elaboração de POP Visual Acessível de 1 página (NBR 9050 / Lei 13.146/2015) + teste cruzado (T17).",
    17: "Avaliação Prática Individual (50 min 3D + 90 min Relatório Técnico T18) + Recuperação Paralela MSEP imediata (45 min) para critérios críticos pendentes.",
    18: "Hackathon Inova+: Sprints cronometrados de ideação de melhoria real para a planta ou indústria de Joinville e preenchimento do Canvas de Viabilidade (T19).",
    19: "Prototipagem tangível (SENAI LAB / sala), gravação de vídeo pitch (2–3 min) e ensaio sob pressão na Sabatina dos Tubarões (T19 Final).",
    20: "Apresentação Pitch Final (Shark Tank — 5 a 10 min) para banca, autoavaliação/coavaliação CS1–CS8, fechamento do Dossiê Operacional e Currículo/Portfólio (T20).",
}


# ============================================================================
# GERAÇÃO DO CONTEÚDO COMPLETO DO PLANO DE ENSINO
# ============================================================================

def build_document_body(data):
    parts = []

    # ------------------------------------------------------------------------
    # BANNER DE TÍTULO & IDENTIFICAÇÃO OFICIAL (FM-NP-220-SESI-SENAI-004)
    # ------------------------------------------------------------------------
    parts.append(
        w_para(
            "PLANO DE ENSINO — METODOLOGIA SENAI DE EDUCAÇÃO PROFISSIONAL (MSEP)",
            bold=True,
            size_pt=13.5,
            color=NAVY,
            align="center",
            space_before=40,
            space_after=20,
        )
    )
    parts.append(
        w_para(
            "Situação de Aprendizagem Integradora & Planos de Aula Detalhados (20 Encontros • 80h) — Oferta 2027/01",
            italic=True,
            size_pt=10,
            color=MUTED_C,
            align="center",
            space_before=0,
            space_after=120,
        )
    )

    parts.append(w_h1("1. IDENTIFICAÇÃO INSTITUCIONAL (FM-NP-220-SESI-SENAI-004)"))
    parts.append(
        w_table(
            ["Campo Institucional", "Especificação Oficial", "Campo Institucional", "Especificação Oficial"],
            [
                ["Unidade Operativa", "SENAI/SC — Joinville Norte I", "Semestre / Ano Letivo", "2027/01 (Início Jan/2027)"],
                ["Endereço da Unidade", "R. Arno Waldemar Döhler, 957 — Zona Ind. Norte, Joinville/SC", "Turno / Horário", "Manhã (4h por encontro)"],
                ["Modalidade / Curso", "Aprendizagem Industrial — Assistente de Produção (AIAP)", "Código da Turma", "AI AIAP 2026/2 M1"],
                ["Classificação Oficial", "CONAP 409 (Alimentador de Linha) • CBO 7842-05", "PPC de Referência", "FM-NP-207-SENAI-001 Rev. 04 (Out/2024)"],
                ["Área / Eixo Tecnológico", "Metalmecânica — Mecânica • Controle e Processos Industriais", "Carga Horária do Curso", "516h (Fase Escolar) + 900h (Fase Empresa)"],
                ["Unidade Curricular (UC)", "Aprimoramento Profissional (Módulo Específico — UC Final)", "Carga Horária da UC", "80 horas (20 encontros de 4h)"],
                ["Docente Responsável", "Fabio Almeida de Aguiar", "Ecossistema Digital", "Portal SENAI + PraxisVirtual Pro 3D + Mentor JOTA + AVA"],
            ],
            col_widths_dxa=[1950, 3153, 1950, 3153],
            header_bg=NAVY,
            font_pt=8.4,
            bold_first_col=True,
        )
    )

    parts.append(
        w_callout(
            "DESTAQUE DE REVISÃO PEDAGÓGICA E OPERACIONAL (AIAP 2027 — BLOCO 4)",
            "Este Plano de Ensino 2027 consolida integralmente o PPC Oficial (out/2024) com o ecossistema PraxisVirtual Pro + Mentor JOTA, eliminando qualquer referência legada e aplicando o ajuste operacional validado para o Bloco 4:\n"
            "• Encontro 11 (Fábrica Puxada — Em Sala): Nova dinâmica prática física dedicada a Kanban, Supermercado FIFO, Milk Run e Lei de Little (Kit Massinha + Cartões Kanban/QR + Mini-Supermercado FIFO + Bandeja Milk Run), sincronizada com a simulação 8h no PraxisVirtual (B4_KANBAN) e o Template T12 atualizado.\n"
            "• Encontro 12 (Visita Técnica ao Laboratório de Plásticos — Exclusivo Setup/SMED): A visita ao Laboratório de Plásticos do SENAI é dedicada EXCLUSIVAMENTE à observação cronometrada e análise real de Setup de Máquina (troca de molde/preparação — Setup Interno × Externo), conectada à otimização SMED da Linha B (150 s → ≤ 55 s) e ao Template T13 atualizado.",
            bg=SOFT_OK,
            border_col="059669",
        )
    )

    # ------------------------------------------------------------------------
    # SEÇÃO 2 — INFORMAÇÕES DA UC E ALINHAMENTO AO PPC (OUT/2024)
    # ------------------------------------------------------------------------
    parts.append(w_h1("2. INFORMAÇÕES DA UNIDADE CURRICULAR & ALINHAMENTO AO PPC (OUT/2024)"))

    parts.append(
        w_kv_para(
            "Competência Geral / Função Oficial (PPC, págs. 2, 8 e 40): ",
            "Realizar operações básicas de alimentação de linhas de produção industrial, de acordo com a legislação vigente, procedimentos internos, normas técnicas, ambientais, de qualidade e de segurança e saúde no trabalho.",
        )
    )
    parts.append(
        w_kv_para(
            "Objetivo Geral da UC Aprimoramento Profissional (PPC, pág. 40): ",
            "Complementar a formação profissional, propiciando ao aprendiz atuar na identificação e resolução de problemas relacionados ao contexto da indústria local (conforme a ocupação) e ampliar as competências de gestão e inovação, por estarem relacionadas à qualidade do trabalho, às relações no trabalho e à condição do trabalhador de responder a situações novas e imprevistas de forma integrada.",
        )
    )

    parts.append(w_h2("2.1 Mobilização Integrada das 436h Anteriores do Curso (Elevação na Taxonomia de Bloom)"))
    parts.append(
        w_para(
            "Como última UC da Fase Escolar (após 436h de formação básica, introdutória e específica), Aprimoramento Profissional (80h) não revisa conteúdos básicos no nível de memorização; ela eleva a aplicação aos níveis Analisar, Avaliar e Criar (Bloom), mobilizando em conjunto as competências prévias do curso:",
            size_pt=9.2,
        )
    )
    parts.append(
        w_table(
            ["UCs Prévias da Matriz AIAP (436h)", "Como a UC Aprimoramento Profissional (80h) Eleva a Aplicação em 2027"],
            [
                [
                    "Desenho Técnico (40h) + Eletromecânica e Metrologia (60h)",
                    "Confronto real de desenho técnico simplificado (cotas e tolerâncias M6×20 ±0,2 mm, Rev. 03), classificação de materiais (ferroso, não-ferroso, polímero PA66) nos Encontros 05–06 e Bloqueio Elétrico LOTO NR-10/NR-12 no Painel 380V (Encontros 10 e 17).",
                ],
                [
                    "Fundamentos de Instrumentação (40h) + Indústria 4.0 (24h)",
                    "Leitura e controle de variáveis de processo (pressão, temperatura, nível), sinais digitais/analógicos, sensores industriais (indutivo, óptico, capacitivo), lógica CLP, supervisório SCADA/OEE ao vivo e governança de dados LGPD no Lab. Smart 4.0 e Bloco 5 (Encontros 15–16).",
                ],
                [
                    "Processos de Produção (60h) + Abastecimento da Linha (80h) + Qualidade (28h)",
                    "Operação integrada com OEE (Disponibilidade × Performance × Qualidade), Pareto 80/20, Ishikawa 6M, 5 Porquês, Poka-Yoke físico/digital, Fábrica Puxada (Kanban/FIFO/Milk Run + Lei de Little), Cronoanálise Real de Setup (SMED no Lab. Plásticos), SIPOC, Impacto × Esforço sob orçamento e 5W2H/PDCA.",
                ],
                [
                    "SST (12h) + Sustentabilidade (16h) + Socioprofissional & Projetos (48h)",
                    "Hierarquia EPC antes de EPI (NR-06), APR, NR-11/NR-17, NR-23/NR-26, CONAMA 275 / NR-25 e Logística Reversa, Comunicação Não-Violenta (CNV) na passagem de turno, Júri Simulado ético, POP Visual Acessível (NBR 9050 / Lei 13.146/2015), Hackathon Inova+ e Portfólio/Currículo.",
                ],
            ],
            col_widths_dxa=[3100, 7106],
            header_bg=DARK,
            font_pt=8.5,
            bold_first_col=True,
        )
    )

    parts.append(w_h2("2.2 Capacidades Técnicas (CT1–CT5) e 4 Eixos Estruturantes BNCC / Capacidades Integradoras (CI1–CI7)"))
    parts.append(
        w_table(
            ["Código", "Tipo / Eixo BNCC (PPC pág. 40)", "Descrição da Capacidade Mobilizada na UC (80h)"],
            [
                ["CT1", "Capacidade Técnica", "Executar e auditar operações de abastecimento de linhas respeitando normas de SST (NR-01, NR-06, NR-10, NR-11, NR-12, NR-17, NR-23, NR-26), 5S e procedimentos operacionais."],
                ["CT2", "Capacidade Técnica", "Conferir documentação produtiva (OP, desenho técnico, revisão, lote, materiais) e aplicar controle de qualidade (inspeção por atributos, RNC, Quarentena, Ishikawa, 5 Porquês e Poka-Yoke)."],
                ["CT3", "Capacidade Técnica", "Operar e otimizar fluxos enxutos de abastecimento (Kanban/e-Kanban, Supermercado FIFO, Milk Run, Lei de Little, Setup Rápido SMED e indicadores OEE/Takt-Time)."],
                ["CT4", "Capacidade Técnica", "Aplicar gestão ambiental industrial (CONAMA 275, NR-25, logística reversa, prevenção de contaminação cruzada) e ferramentas de gestão (SIPOC, Impacto×Esforço, 5W2H, PDCA)."],
                ["CT5", "Capacidade Técnica", "Integrar tecnologias da Indústria 4.0 e Instrumentação (sensores, variáveis de processo, CLP, Andon/SCADA, proteção de dados LGPD) e padronização visual acessível (NBR 9050)."],
                ["CI1", "Eixo: Investigação Científica", "Aplicar procedimentos de investigação científica e diagnóstica para identificar causas raiz e solucionar problemas do contexto produtivo local."],
                ["CI2", "Eixo: Investigação Científica", "Analisar criticamente dados e resultados (CSV, Pareto 80/20, OEE, Lei de Little, cronoanálise SMED) para tomada de decisão fundamentada em evidências."],
                ["CI3", "Eixo: Processos Criativos", "Propor soluções técnicas inovadoras, seguras e economicamente viáveis para gargalos reais de abastecimento, qualidade e ergonomia."],
                ["CI4", "Eixo: Processos Criativos", "Criar experimentos, modelos, dispositivos Poka-Yoke, POPs acessíveis e protótipos tangíveis validados em bancada e no simulador."],
                ["CI5", "Eixo: Empreendedorismo", "Estabelecer mecanismos, critérios orçamentários e estratégias para conceber, priorizar e defender soluções inovadoras (5W2H e Hackathon/Shark Tank)."],
                ["CI6", "Eixo: Mediação e Interv. Sociocultural", "Propor ações para promover ambiente de trabalho seguro, saudável, ético e inclusivo, considerando diversidades humanas e acessibilidade (NBR 9050 / Lei 13.146/2015)."],
                ["CI7", "Eixo: Mediação e Interv. Sociocultural", "Demonstrar empatia, escuta ativa, Comunicação Não-Violenta (CNV) e diálogo respeitoso na passagem de turno e na resolução de conflitos operacionais."],
            ],
            col_widths_dxa=[950, 2650, 6606],
            header_bg=NAVY,
            font_pt=8.4,
            bold_first_col=True,
        )
    )

    parts.append(w_h2("2.3 Capacidades Socioemocionais (CS1–CS8 — PPC págs. 40–41) e Rodízio de Papéis no Squad"))
    parts.append(
        w_table(
            ["Código", "Capacidade Socioemocional (PPC Oficial)", "Mecanismo Pedagógico de Desenvolvimento"],
            [
                ["CS1", "Adotar postura crítica e argumentativa diante de situações-problema técnicas e éticas.", "Defesas de Pareto, Júri Simulado (ENC 10), Sabatina dos Tubarões (ENC 19–20)."],
                ["CS2", "Demonstrar postura profissional aberta a diferentes ideias, críticas e feedbacks.", "Auditorias cruzadas Squad×Squad (5S, Poka-Yoke, POP Acessível) e Mentor JOTA."],
                ["CS3", "Adotar comportamentos profissionais com iniciativa, criatividade e foco em inovação.", "Protótipo físico Poka-Yoke (ENC 08), Rádio da Fábrica (ENC 13) e Hackathon (ENC 18–19)."],
                ["CS4", "Demonstrar postura proativa na antecipação de falhas e resolução de problemas imprevistos.", "Simulado de Crise Total CCO (ENC 16) e diagnóstico autônomo na planta 3D."],
                ["CS5", "Contribuir de forma colaborativa para os resultados da equipe respeitando prazos e papéis.", "Rodízio obrigatório dos 5 papéis (LT, RT, SST, F4, PV) a cada bloco."],
                ["CS6", "Reconhecer suas emoções e praticar autogestão sob pressão operacional ou prazos curtos.", "Negociação sob pressão de meta com Carlos (JOTA), Crise CCO e Prova Individual."],
                ["CS7", "Praticar o diálogo, a empatia e a escuta ativa nas relações interpessoais no trabalho.", "Passagem de turno com CNV (ENC 09) e elaboração de POP inclusivo (ENC 16)."],
                ["CS8", "Comprometer-se com comportamentos éticos, segurança em 1º lugar e conformidade normativa.", "Bloqueio de lote NOK, protocolo LOTO NR-10/12, recusa segura e conformidade LGPD."],
            ],
            col_widths_dxa=[850, 4856, 4500],
            header_bg=CYAN,
            font_pt=8.3,
            bold_first_col=True,
        )
    )

    parts.append(w_h2("2.4 Objetos de Conhecimento Integrados (Edição AIAP 2027)"))
    conhecimentos_uc = [
        ("Segurança, Saúde e Ergonomia", "NR-01 (GRO), NR-06 (CA, hierarquia EPC antes de EPI), Mapa de Riscos, APR, NR-10 e NR-12 (LOTO — Bloqueio e Etiquetagem de Energias Perigosas), NR-11 e NR-17 (Ergonomia e Zona Neutra), NR-23 (Combate a Incêndio) e NR-26 (Sinalização)."),
        ("Qualidade, Metrologia e Causa Raiz", "Conferência documental (OP × Desenho Técnico com cotas/tolerâncias × Lote), classificação de materiais (ferroso, não-ferroso, polímero PA66), inspeção por atributos (Golden Sample), RNC, Quarentena, 5S, Folha de Verificação, Pareto 80/20, Ishikawa 6M, 5 Porquês e Poka-Yoke (controle × advertência)."),
        ("Lean Manufacturing e Logística Interna", "Fluxo Empurrado × Puxado, Supermercado FIFO (PEPS), endereçamento logístico, Kanban / e-Kanban QR Code, rota cíclica Milk Run, Lei de Little (W = WIP / λ), Troca Rápida de Ferramenta (SMED — Setup Interno × Externo), Takt-Time, Cycle Time, Gargalo e OEE (Disponibilidade × Performance × Qualidade)."),
        ("Meio Ambiente, Gestão e Projetos", "Resolução CONAMA 275, NR-25 (Resíduos Industriais Classe I), prevenção de contaminação cruzada, 5Rs e logística reversa (KLT/paletes), SIPOC, Matriz Impacto × Esforço sob restrição orçamentária, 5W2H, PDCA e Pitch de viabilidade."),
        ("Indústria 4.0, Instrumentação, Ética e Inclusão", "Sensores industriais (indutivo, óptico, capacitivo), variáveis de instrumentação (pressão, temperatura, nível), lógica CLP, Andon/SCADA, governança e privacidade de dados (LGPD), CNV na passagem de turno, ética profissional (imprudência, imperícia, negligência) e acessibilidade industrial (ABNT NBR 9050 / Lei 13.146/2015)."),
    ]
    for k, v in conhecimentos_uc:
        parts.append(w_bullet(v, prefix=k, size_pt=8.9))

    # ------------------------------------------------------------------------
    # SEÇÃO 3 — SITUAÇÃO DE APRENDIZAGEM & ELENCO MENTOR JOTA
    # ------------------------------------------------------------------------
    parts.append(w_page_break())
    parts.append(w_h1("3. SITUAÇÃO DE APRENDIZAGEM: \"LEVEL UP INDUSTRIAL — PLANTA PRAXISVIRTUAL PRO\""))

    parts.append(
        w_kv_para(
            "Estratégia Pedagógica Desafiadora (MSEP): ",
            "Situação-Problema Integradora articulada com Estudos de Caso reais (oficina, Lab. de Plásticos, Lab. Smart 4.0, Júri Simulado) e Projeto Aplicado (Hackathon Inova+ / Shark Tank).",
        )
    )
    parts.append(
        w_kv_para(
            "Contextualização: ",
            "Os aprendizes atuam em Squads multidisciplinares de Assistentes de Produção na Planta Industrial PraxisVirtual Pro (Joinville/SC), uma manufatura didática de 68 m × 44 m com 6 setores interligados (Vestiário NR-06, Expedição/Qualidade, Almoxarifado Central FIFO/Kanban, Produção Linhas A/B/C com célula SMED e Ergonomia, Ala Oeste/Sul com Painel LOTO 380V + Lab. Smart 4.0 e Ala Leste com Docas + Central CONAMA 275). A fábrica enfrenta paradas críticas na transição do 1º para o 2º turno, erros de abastecimento, desgaste ergonômico, superestoque sem fluxo puxado, setups demorados e baixa visibilidade de indicadores 4.0.",
        )
    )
    parts.append(
        w_kv_para(
            "Desafio Central: ",
            "Ao longo de 5 Blocos (20 encontros de 4h), cada Squad deverá diagnosticar desvios reais, reduzir em pelo menos 30% as paradas críticas de abastecimento, zerar escapes de qualidade com Poka-Yoke, adequar ergonomia e bloqueio LOTO, implantar fluxo puxado (Kanban/FIFO/Milk Run) e SMED (≤ 55 s na Linha B), integrar sensores/CLP/OEE, conduzir resposta a crises com POP acessível (NBR 9050) e apresentar um projeto inovador viável em banca final.",
        )
    )
    parts.append(
        w_kv_para(
            "Resultados Esperados e Governança LGPD/Antifraude: ",
            "Dossiê Operacional completo protocolado no AVA (Templates T01 a T20), evidências numéricas exportadas do PraxisVirtual Pro (CSVs de paradas/RNC/fluxo, Planta 2D, Diagrama Espaguete) e pacotes .simlab assinados com selo SHA-256 auditados em lote no Consolidador Docente. Em conformidade integral com a LGPD, todos os registros no simulador utilizam exclusivamente códigos de Squad (ex.: Squad_01) ou pseudônimos individuais (A1–A5), sem exposição de nomes pessoais em arquivos públicos.",
        )
    )

    parts.append(w_h2("3.1 Elenco Recorrente de Chefias no Mentor JOTA (Simulação de Hierarquia e Dilemas Reais)"))
    parts.append(
        w_table(
            ["Personagem (Rádio JOTA)", "Cargo & Setor na Planta", "Postura Pedagógica (Socrática — Sem Respostas Prontas)", "Blocos / Encontros de Atuação"],
            [
                ["Fernanda", "Eng. de SST & Meio Ambiente (Vestiário S1 & Ecoponto S6B)", "Exige fundamentação normativa rigorosa (NR-06, NR-10/12 LOTO, NR-23/26, CONAMA 275, NR-25) e hierarquia EPC antes de EPI.", "ENC 01, 02, 04, 07, 10, 13"],
                ["Carlos", "Supervisor de Produção & Logística (Chão de Fábrica S4 & S3)", "Pressiona por meta, prazo e volume — provoca dilemas reais de qualidade, segurança, fluxo puxado (Kanban/FIFO) e troca rápida (SMED).", "ENC 03, 05, 07, 11, 12"],
                ["Helena", "Analista de PCP, Qualidade & 4.0 (Qualidade S2 & Lab. Sul S5C)", "Só aprova decisões sustentadas por dados (OEE, Pareto 80/20, cotas de desenho técnico, Ishikawa 6M, Poka-Yoke, orçamento 5W2H e CLP/LGPD).", "ENC 04, 05, 06, 07, 08, 14, 15"],
                ["Roberto", "Líder do 2º Turno (Célula Ergonômica S4)", "Herda os problemas do 1º turno — ideal para depoimento no CSI, treino de Comunicação Não-Violenta (CNV) e teste de clareza do POP Acessível.", "ENC 07, 09, 16"],
                ["Banca / CCO / Carreira", "Diretoria Industrial, Auditoria MSEP e Mentoria", "Conduz resposta sob pressão no CCO (Crise Total), sabatina dos Tubarões no Hackathon e mentoria de currículo/LinkedIn no encerramento.", "ENC 16, 17, 18, 19, 20"],
            ],
            col_widths_dxa=[1650, 2250, 4456, 1850],
            header_bg=DARK,
            font_pt=8.4,
            bold_first_col=True,
        )
    )

    parts.append(w_h2("3.2 Arquitetura Padrão do Encontro de 4 Horas (220 min líquidos + 20 min intervalo)"))
    parts.append(
        w_table(
            ["Bloco Horário", "Duração", "Ambiente Principal", "Finalidade Pedagógica MSEP"],
            [
                ["1. DDS & Briefing de Turno", "20–25 min", "Portal do Aluno (Ordem de Serviço)", "Alinhar meta do dia, normas, papéis rotativos no Squad (LT/RT/SST/F4/PV) e critérios críticos."],
                ["2. Vivência Prática / Coleta", "45–65 min", "PraxisVirtual 3D e/ou Oficina/Lab. SENAI", "Gerar vivência técnica segura e dados objetivos (CSV, cronoanálise, inspeção real) sem ficar 4h apenas no PC."],
                ["Intervalo Institucional", "20 min", "Área de convivência SENAI", "Pausa regulamentar entre blocos de atividade."],
                ["3. Engenharia & Entregável Real", "65–95 min", "Templates AVA (T01–T20) + Mentor JOTA", "Transformar dados em artefato profissional real (planilha, mapa, APR, RNC, Ishikawa, protótipo, POP) sob revisão socrática."],
                ["4. Defesa, Auditoria e AVA", "35–50 min", "Plenária / Auditoria Cruzada + AVA", "Socializar evidências, conferir critérios críticos/desejáveis e protocolar entregáveis + .simlab no AVA."],
            ],
            col_widths_dxa=[2100, 1100, 2700, 4306],
            header_bg=CYAN,
            font_pt=8.4,
            bold_first_col=True,
        )
    )

    # ------------------------------------------------------------------------
    # SEÇÃO 4 — ARQUITETURA DOS 5 BLOCOS & CONTRATO COM O SIMULADOR (FASE 2)
    # ------------------------------------------------------------------------
    parts.append(w_page_break())
    parts.append(w_h1("4. ARQUITETURA DOS 5 BLOCOS (80h) & MATRIZ DE CONTRATO COM O SIMULADOR (FASE 2)"))

    bloco_rows = []
    for temp in data["temporadas"]:
        encs = [e for e in data["encontros"] if e["temporada"] == temp["id"]]
        enc_range = f"ENC {encs[0]['id']:02d} a {encs[-1]['id']:02d}"
        ch = f"{len(encs) * 4}h"
        tpls = ", ".join(
            sorted({t["id"] for e in encs for t in e.get("templatesAva", [])})
        )
        bloco_rows.append([f"Bloco {temp['id']}", temp["nome"].split(": ", 1)[-1], f"{enc_range} ({ch})", tpls, temp["meta"]])

    parts.append(
        w_table(
            ["Bloco", "Eixo Narrativo na Planta PraxisVirtual Pro", "Carga", "Templates AVA", "Ambientes e Recursos Articulados"],
            bloco_rows,
            col_widths_dxa=[850, 2850, 1250, 1450, 3806],
            header_bg=NAVY,
            font_pt=8.3,
            bold_first_col=True,
        )
    )

    parts.append(w_h2("4.1 Matriz Resumo dos 20 Encontros & Requisitos Exigidos do Simulador PraxisVirtual Pro (Fase 2)"))
    matrix_rows = []
    for enc in data["encontros"]:
        eid = enc["id"]
        tpls = " + ".join(t["id"] for t in enc.get("templatesAva", [])) or "—"
        chefia = enc.get("jotaConfig", {}).get("chefia", "JOTA").split(" (")[0]
        matrix_rows.append([
            f"B{enc['temporada']}·{eid:02d}",
            enc["titulo"],
            PRACTICE_BY_ENC.get(eid, enc.get("formato", "")),
            SIM_CONTRACT_BY_ENC.get(eid, enc.get("simulador", {}).get("ambiente", "—")),
            f"{tpls}\n({chefia})",
        ])

    parts.append(
        w_table(
            ["Enc.", "Título do Encontro (4h)", "Atividade Prática Real (Sala / Lab / Oficina)", "Exigência Exata do Simulador PraxisVirtual Pro (Fase 2)", "AVA / JOTA"],
            matrix_rows,
            col_widths_dxa=[700, 1950, 2950, 3456, 1150],
            header_bg=DARK,
            font_pt=7.8,
            bold_first_col=True,
        )
    )

    # ------------------------------------------------------------------------
    # SEÇÃO 5 — PLANOS DE AULA DETALHADOS DOS 20 ENCONTROS (SINCRONIA JSON)
    # ------------------------------------------------------------------------
    parts.append(w_page_break())
    parts.append(w_h1("5. PLANOS DE AULA DETALHADOS — 5 BLOCOS E 20 ENCONTROS DE 4 HORAS (80h)"))
    parts.append(
        w_para(
            "Os 20 Planos de Aula abaixo são sincronizados diretamente com a fonte oficial do Portal do Aluno (aprimoramento-profissional.json) e com o Kit de Templates AVA (T01 a T20), garantindo coerência integral entre planejamento institucional, execução em sala/laboratório e evidências avaliadas na MSEP.",
            italic=True,
            size_pt=9.0,
            color=MUTED_C,
        )
    )

    for temp in data["temporadas"]:
        parts.append(w_h2(f"{temp['nome'].upper()}  |  {temp['meta']}"))
        encs = [e for e in data["encontros"] if e["temporada"] == temp["id"]]
        for enc in encs:
            eid = enc["id"]
            sim = enc.get("simulador", {})
            sim_tag = f"Ativo — Cenário {sim.get('cenario', 'N/A')} ({sim.get('ambiente', '')})" if sim.get("ativo") else "Opcional / Apoio à análise de dados"
            tpl_str = "; ".join(f"{t['id']} — {t['titulo']} ({t['arquivo']})" for t in enc.get("templatesAva", [])) or "Dossiê / AVA"
            chefia_full = enc.get("jotaConfig", {}).get("chefia", "Mentor JOTA")

            etapas_txt = "\n".join(
                f"• {et['tempo']} — {et['titulo']}: {et['texto']}"
                for et in enc.get("etapasTurno", [])
            )
            crit_txt = "\n".join(f"• [CRÍTICO] {c}" for c in enc.get("criteriosCriticos", []))
            des_txt = "\n".join(f"• [DESEJÁVEL] {d}" for d in enc.get("criteriosDesejaveis", []))
            aval_txt = f"{crit_txt}\n{des_txt}".strip()
            cap_con_txt = (
                "Capacidades: " + "; ".join(enc.get("capacidades", []))
                + "\nConhecimentos: " + "; ".join(enc.get("conhecimentos", []))
            )

            parts.append(
                w_h3(f"Encontro {eid:02d}/20 ({enc.get('duracao', '4h')}) — {enc['titulo']}  [{enc.get('nr', '')} • Bloom: {enc.get('bloom', '')}]")
            )
            parts.append(
                w_table(
                    ["Dimensão do Plano de Aula", "Detalhamento Pedagógico e Operacional (Turno 4h = 220 min + 20 min intervalo)"],
                    [
                        ["Objetivo de Aprendizagem", enc.get("objetivo", "")],
                        ["Cenário & Dinâmica Ativa", f"{enc.get('cenario', '')}\n\nDinâmica: {enc.get('dinamica', '')}"],
                        ["Roteiro Cronometrado (4 Etapas)", etapas_txt],
                        ["Simulador 3D + Contrato Fase 2", f"Uso atual: {sim_tag}\nRequisito Técnico (Fase 2): {SIM_CONTRACT_BY_ENC.get(eid, '')}"],
                        ["Chefia / Mentor JOTA", f"{chefia_full} — {enc.get('jota', '')}"],
                        ["Entregável AVA & Template", f"{enc.get('entrega', '')}\nModelo Padronizado: {tpl_str}"],
                        ["Capacidades & Conhecimentos", cap_con_txt],
                        ["Critérios de Avaliação MSEP", aval_txt],
                    ],
                    col_widths_dxa=[2300, 7906],
                    header_bg=NAVY if eid not in (11, 12) else "065F46",
                    font_pt=8.2,
                    bold_first_col=True,
                )
            )

    # ------------------------------------------------------------------------
    # SEÇÃO 6 — PROTOCOLO OFICIAL DE AVALIAÇÃO MSEP & RECUPERAÇÃO PARALELA
    # ------------------------------------------------------------------------
    parts.append(w_page_break())
    parts.append(w_h1("6. PROTOCOLO OFICIAL DE AVALIAÇÃO MSEP, AUDITORIA E RECUPERAÇÃO PARALELA"))

    parts.append(
        w_para(
            "Em conformidade com a Metodologia SENAI de Educação Profissional (MSEP), a avaliação é contínua, baseada em evidências de desempenho e estruturada em Critérios Críticos (obrigatórios — o não atendimento impede a certificação da capacidade até que seja superado em Recuperação Paralela) e Critérios Desejáveis (qualificadores de excelência técnica e socioemocional).",
            size_pt=9.2,
        )
    )

    parts.append(w_h2("6.1 Matriz de Critérios Críticos (C1–C6) × Critérios Desejáveis (D1–D9)"))
    parts.append(
        w_table(
            ["Código", "Natureza", "Descrição do Critério Avaliativo MSEP", "Instrumentos / Evidências Principais"],
            [
                ["C1", "CRÍTICO", "SST e Integridade Física: Seleciona/usa EPIs com CA válido (NR-06), prioriza EPC, cumpre NR-23/NR-26, APR e bloqueio LOTO (NR-10/NR-12) sem burlas.", "T01, T02, T05, T11, T13, T18 + .simlab (violacoesEPI = 0)"],
                ["C2", "CRÍTICO", "Qualidade e Rastreabilidade: Confronta OP × Desenho Técnico × Lote, bloqueia desvios via RNC/Quarentena, aplica Ishikawa/5P e Poka-Yoke com 0% escape.", "T06, T07, T08, T09, T18 + CSV RNC"],
                ["C3", "CRÍTICO", "Fluxo Enxuto e Setup (SMED): Opera Supermercado FIFO (PEPS), Kanban/Milk Run sem ruptura/superestoque e reduz setup Linha B (150 s → ≤ 55 s) com trava NR-12.", "T12, T13, T18 + CSV Fluxo & SMED (B4)"],
                ["C4", "CRÍTICO", "Meio Ambiente e Ergonomia: Segrega 100% resíduos conforme CONAMA 275 / NR-25 (sem contaminação cruzada) e aplica ergonomia NR-11/NR-17 (meta ≥ 30%).", "T10, T14, T18 + B3_ERGO / B4_RESIDUOS"],
                ["C5", "CRÍTICO", "Análise de Dados, 4.0 e Padronização: Constrói Pareto 80/20 comprovando ganho ≥ 30% no OEE/paradas, aplica lógica CLP/Sensores/LGPD e cria POP acessível NBR 9050.", "T03, T04, T15, T16, T17, T18 + CSVs Antes/Depois"],
                ["C6", "CRÍTICO", "Ética Profissional, Comunicação e Inclusão: Rejeita burla sob pressão por meta (recusa segura), pratica CNV na passagem de turno e respeita LGPD nos registros.", "T10, T11, T17, T18, T20 + Logs JOTA"],
                ["D1–D3", "DESEJÁVEL", "Excelência Técnica: EPC na fonte, planos 5S sustentáveis (Shitsuke), análise quantitativa de Lei de Little e ganho de Disponibilidade OEE via SMED.", "T01, T02, T12, T13, T15"],
                ["D4–D6", "DESEJÁVEL", "Criatividade e Prototipagem: Protótipo físico Poka-Yoke robusto, mídia educativa 'Rádio da Fábrica' clara, POP testado por pares e protótipo Hackathon.", "T09, T14, T17, T19"],
                ["D7–D9", "DESEJÁVEL", "Socioemocional e Empreendedorismo: Rodízio efetivo de papéis no Squad, defesa persuasiva baseada em dados (Shark Tank) e portfólio/currículo qualificado.", "T15, T19, T20 (Autoavaliação CS1–CS8)"],
            ],
            col_widths_dxa=[900, 1150, 5206, 2950],
            header_bg=NAVY,
            font_pt=8.2,
            bold_first_col=True,
        )
    )

    parts.append(w_h2("6.2 Auditoria Digital Antifraude (.simlab SHA-256) e Recuperação Paralela MSEP"))
    parts.append(w_bullet("Cada sessão concluída no PraxisVirtual Pro gera um pacote .simlab contendo telemetria real da planta, tentativas por estação, violações NR-06 e assinatura criptográfica SHA-256.", prefix="Rastreabilidade Técnica"))
    parts.append(w_bullet("O docente utiliza o Consolidador de Auditoria em Lote (docente-auditoria.html) para importar simultaneamente os arquivos .simlab de toda a turma, validando integridade SHA-256, comparativo Antes × Depois, atendimento de C1–C6 e exportando planilha CSV para lançamento no diário.", prefix="Auditoria Docente em Lote"))
    parts.append(w_bullet("Ponto de Checagem 1 (pós-Bloco 2 / ENC 08): revisão dirigida de C1, C2 e C5 com reexecução orientada da estação pendente e reenvio no AVA antes de avançar ao Bloco 3.", prefix="Recuperação Paralela — Ciclo 1"))
    parts.append(w_bullet("Ponto de Checagem 2 (ENC 17 — 45 min protegidos + plano individual até ENC 19): aprendizes com critério crítico pendente na Prova Individual (T18 / B5_AUDIT) recebem devolutiva imediata, micro-roteiro corretivo no simulador (com nova seed) e oportunidade formal de comprovação antes do encerramento da UC.", prefix="Recuperação Paralela — Ciclo 2"))

    # ------------------------------------------------------------------------
    # SEÇÃO 7 — AMBIENTES, BIBLIOGRAFIA E ASSINATURAS INSTITUCIONAIS
    # ------------------------------------------------------------------------
    parts.append(w_h1("7. AMBIENTES PEDAGÓGICOS, RECURSOS, BIBLIOGRAFIA E VALIDAÇÃO"))

    parts.append(
        w_table(
            ["Ambiente / Recurso", "Finalidade Específica na UC (80h)", "Encontros de Uso"],
            [
                ["Sala de Aula + Laboratório de Informática", "Operação do Portal SENAI, Simulador PraxisVirtual Pro 3D (navegador), Mentor JOTA, planilhas Excel/Editor Web AVA e Dinâmica Física 'Fábrica Puxada' (Kit Massinha + Cartões Kanban + FIFO + Milk Run).", "ENC 01 a 20 (especialmente ENC 11 em sala)"],
                ["Oficina Mecânica / Área Produtiva SENAI", "Auditoria fotográfica real de 5S/NR-23/NR-26 e ensaio físico de inspeção por atributos com Amostra-Padrão (Golden Sample).", "ENC 02 e ENC 06"],
                ["Laboratório de Plásticos (SENAI)", "Visita técnica EXCLUSIVA para observação cronometrada e análise real de Setup de Máquina (troca de molde/preparação — SMED Interno × Externo).", "ENC 12 (exclusivo Setup/SMED)"],
                ["Laboratório Smart 4.0 / SENAI LAB", "Vivência prática de sensores industriais, variáveis de instrumentação, CLP/Andon/SCADA e prototipagem física do Hackathon Inova+.", "ENC 15 e ENC 19"],
                ["AVA Institucional (SENAI)", "Protocolo oficial do Dossiê Operacional (Templates T01 a T20), arquivos .simlab, CSVs, áudios/vídeos e devolutivas de Recuperação Paralela.", "Contínuo (ENC 01 a 20)"],
            ],
            col_widths_dxa=[2600, 5606, 2000],
            header_bg=DARK,
            font_pt=8.3,
            bold_first_col=True,
        )
    )

    parts.append(w_h2("7.1 Referências Técnicas, Normativas e Bibliográficas (Básica e Complementar)"))
    bibs = [
        "SENAI. Departamento Nacional. Metodologia SENAI de Educação Profissional (MSEP). Brasília: SENAI/DN, 2019.",
        "SENAI/SC — Joinville Norte I. Projeto Pedagógico de Curso (PPC) — Aprendizagem Industrial de Assistente de Produção (AIAP — CONAP 409 / CBO 7842-05). FM-NP-207-SENAI-001 Rev. 04. Joinville, out. 2024.",
        "BRASIL. Ministério do Trabalho e Emprego. Normas Regulamentadoras vigentes: NR-01 (GRO), NR-06 (EPI), NR-10 (Eletricidade), NR-11 (Movimentação de Materiais), NR-12 (Segurança em Máquinas), NR-17 (Ergonomia), NR-23 (Incêndios), NR-25 (Resíduos Industriais) e NR-26 (Sinalização).",
        "BRASIL. Conselho Nacional do Meio Ambiente. Resolução CONAMA nº 275/2001 (Código de cores para coleta seletiva de resíduos). Brasília, 2001.",
        "BRASIL. Lei nº 13.709/2018 — Lei Geral de Proteção de Dados Pessoais (LGPD); Lei nº 13.146/2015 (Estatuto da Pessoa com Deficiência) e ABNT NBR 9050 (Acessibilidade).",
        "SHINGO, Shigeo. Sistema de Troca Rápida de Ferramentas (SMED): uma revolução nos sistemas produtivos. Porto Alegre: Bookman, 2000.",
        "LIKER, Jeffrey K. O Modelo Toyota: 14 princípios de gestão do maior fabricante do mundo. Porto Alegre: Bookman, 2021.",
        "OHNO, Taiichi. O Sistema Toyota de Produção: além da produção em larga escala. Porto Alegre: Bookman, 1997.",
        "ROSENBERG, Marshall B. Comunicação Não-Violenta: técnicas para aprimorar relacionamentos pessoais e profissionais. São Paulo: Ágora, 2021.",
    ]
    for b in bibs:
        parts.append(w_bullet(b, size_pt=8.6))

    parts.append(w_h2("7.2 Aprovação e Assinaturas Institucionais"))
    parts.append(
        w_table(
            ["Docente Responsável", "Coordenação Pedagógica / Técnica (SENAI/SC Joinville Norte I)"],
            [
                [
                    "\n\n_____________________________________________\nFabio Almeida de Aguiar\nDocente — SENAI/SC Joinville Norte I\nData: ____/____/2027",
                    "\n\n_____________________________________________\nCoordenação Pedagógica / Supervisão Educacional\nSENAI/SC Joinville Norte I\nData: ____/____/2027",
                ]
            ],
            col_widths_dxa=[5103, 5103],
            header_bg=NAVY,
            font_pt=8.8,
        )
    )

    return "".join(parts)


def generate_docx():
    with open(JSON_PATH, "r", encoding="utf-8") as f:
        data = json.load(f)

    body_xml = build_document_body(data)
    document_xml = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
            xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
  <w:body>
    {body_xml}
    <w:sectPr>
      <w:headerReference w:type="default" r:id="rId2"/>
      <w:footerReference w:type="default" r:id="rId3"/>
      <w:pgSz w:w="11906" w:h="16838"/>
      <w:pgMar w:top="1080" w:right="850" w:bottom="1020" w:left="850" w:header="420" w:footer="420" w:gutter="0"/>
    </w:sectPr>
  </w:body>
</w:document>"""

    with zipfile.ZipFile(OUT_PATH, "w", zipfile.ZIP_DEFLATED) as zf:
        zf.writestr("[Content_Types].xml", CONTENT_TYPES_XML)
        zf.writestr("_rels/.rels", RELS_XML)
        zf.writestr("word/_rels/document.xml.rels", DOC_RELS_XML)
        zf.writestr("word/styles.xml", STYLES_XML)
        zf.writestr("word/header1.xml", make_header_xml())
        zf.writestr("word/footer1.xml", make_footer_xml())
        zf.writestr("word/document.xml", document_xml)

    size_kb = os.path.getsize(OUT_PATH) / 1024.0
    print(f"Plano de Ensino oficial gerado com sucesso: {OUT_PATH} ({size_kb:.1f} KB)")


if __name__ == "__main__":
    generate_docx()
