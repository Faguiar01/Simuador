#!/usr/bin/env python3
"""
Gerador do Kit de Templates AVA — Portal SENAI / MSEP / PraxisVirtual
Gera 4 planilhas .xlsx (com formulas vivas via openpyxl) e 16 documentos .docx
padronizados (OOXML valido via stdlib zipfile) em templates-ava/arquivos/.
"""

import os
import zipfile
from xml.sax.saxutils import escape as xml_escape
import openpyxl
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter
from openpyxl.chart import BarChart, Reference

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT_DIR, "templates-ava", "arquivos")
os.makedirs(OUT_DIR, exist_ok=True)


# ============================================================================
# GERADOR DOCX PADRONIZADO (OOXML PURO — SEM DEPENDENCIAS EXTERNAS)
# ============================================================================

CONTENT_TYPES_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
</Types>"""

RELS_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
</Relationships>"""

DOC_RELS_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
</Relationships>"""

STYLES_XML = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:docDefaults>
    <w:rPrDefault>
      <w:rPr>
        <w:rFonts w:ascii="Segoe UI" w:hAnsi="Segoe UI" w:cs="Segoe UI"/>
        <w:sz w:val="20"/>
        <w:color w:val="1E293B"/>
      </w:rPr>
    </w:rPrDefault>
  </w:docDefaults>
  <w:style w:type="paragraph" w:default="1" w:styleId="Normal">
    <w:name w:val="Normal"/>
    <w:pPr><w:spacing w:after="100" w:line="260" w:lineRule="auto"/></w:pPr>
  </w:style>
</w:styles>"""


def w_para(text, bold=False, italic=False, size_pt=10, color="1E293B", bg=None, space_before=60, space_after=100, align="left"):
    sz = int(size_pt * 2)
    shd = f'<w:shd w:val="clear" w:color="auto" w:fill="{bg}"/>' if bg else ""
    b_tag = "<w:b/>" if bold else ""
    i_tag = "<w:i/>" if italic else ""
    jc = f'<w:jc w:val="{align}"/>' if align != "left" else ""
    lines = str(text).split("\n")
    runs = []
    for idx, line in enumerate(lines):
        br = "<w:br/>" if idx > 0 else ""
        runs.append(
            f'<w:r><w:rPr>{b_tag}{i_tag}<w:color w:val="{color}"/><w:sz w:val="{sz}"/></w:rPr>{br}<w:t xml:space="preserve">{xml_escape(line)}</w:t></w:r>'
        )
    return f'<w:p><w:pPr>{jc}{shd}<w:spacing w:before="{space_before}" w:after="{space_after}"/></w:pPr>{"".join(runs)}</w:p>'


def w_heading(title):
    return w_para(title, bold=True, size_pt=11.5, color="0F172A", bg="E0F2FE", space_before=180, space_after=100)


def w_table(headers, rows, col_widths_dxa=None, header_bg="0F172A"):
    total_w = 9360
    ncols = len(headers)
    if not col_widths_dxa:
        w = total_w // ncols
        col_widths_dxa = [w] * ncols

    grid = "".join(f'<w:gridCol w:w="{cw}"/>' for cw in col_widths_dxa)
    borders = """<w:tblBorders>
      <w:top w:val="single" w:sz="6" w:space="0" w:color="94A3B8"/>
      <w:left w:val="single" w:sz="6" w:space="0" w:color="94A3B8"/>
      <w:bottom w:val="single" w:sz="6" w:space="0" w:color="94A3B8"/>
      <w:right w:val="single" w:sz="6" w:space="0" w:color="94A3B8"/>
      <w:insideH w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>
      <w:insideV w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>
    </w:tblBorders>"""

    def make_cell(txt, width, is_head=False, alt=False):
        fill = header_bg if is_head else ("F8FAFC" if alt else "FFFFFF")
        txt_col = "FFFFFF" if is_head else "1E293B"
        p = w_para(txt, bold=is_head, size_pt=9.5, color=txt_col, space_before=40, space_after=40)
        return (
            f'<w:tc><w:tcPr><w:tcW w:w="{width}" w:type="dxa"/>'
            f'<w:shd w:val="clear" w:color="auto" w:fill="{fill}"/>'
            f'<w:tcMar><w:top w:w="70" w:type="dxa"/><w:bottom w:w="70" w:type="dxa"/>'
            f'<w:left w:w="100" w:type="dxa"/><w:right w:w="100" w:type="dxa"/></w:tcMar></w:tcPr>{p}</w:tc>'
        )

    tr_head = "<w:tr><w:trPr><w:tblHeader/></w:trPr>" + "".join(
        make_cell(h, col_widths_dxa[i], is_head=True) for i, h in enumerate(headers)
    ) + "</w:tr>"

    tr_rows = []
    for r_idx, row in enumerate(rows):
        cells = "".join(
            make_cell(row[i] if i < len(row) else "", col_widths_dxa[i], is_head=False, alt=(r_idx % 2 == 1))
            for i in range(ncols)
        )
        tr_rows.append(f"<w:tr>{cells}</w:tr>")

    return f'<w:tbl><w:tblPr><w:tblW w:w="{total_w}" w:type="dxa"/>{borders}</w:tblPr><w:tblGrid>{grid}</w:tblGrid>{tr_head}{"".join(tr_rows)}</w:tbl>'


def write_docx(filename, code, title, bloco, encontro, objetivo, instrucoes, sections, criticos, desejaveis):
    parts = []
    # Cabecalho institucional SENAI
    parts.append(w_table(
        ["SENAI/SC — JOINVILLE NORTE • MSEP", f"TEMPLATE AVA • {code}"],
        [[f"Curso: Aprendizagem Industrial — Assistente de Produção (CBO 7842-05)\nUC: Aprimoramento Profissional (80h) • {bloco} • Encontro {encontro}", f"Planta Simulada:\nPraxisVirtual 3D"]],
        col_widths_dxa=[6200, 3160],
        header_bg="0284C7"
    ))
    parts.append(w_para(title, bold=True, size_pt=14, color="0F172A", space_before=180, space_after=80))
    parts.append(w_para(f"Objetivo da Entrega: {objetivo}", italic=True, size_pt=10, color="334155", space_before=20, space_after=120))

    # Identificacao LGPD do Squad
    parts.append(w_table(
        ["Código do Squad / Individual (LGPD)", "Data / Turno", "Papéis Rotativos (LT / RT / SST / F4 / PV)"],
        [["Ex.: Squad_01 (sem nomes pessoais nos arquivos públicos)", "___/___/2027 • Manhã", "LT:___ | RT:___ | SST:___ | F4:___ | PV:___"]],
        col_widths_dxa=[3300, 2100, 3960],
        header_bg="1E293B"
    ))
    parts.append(w_para(f"Orientação de Execução & Protocolo AVA: {instrucoes}", size_pt=9.5, color="0F172A", bg="FEF3C7", space_before=140, space_after=140))

    for sec in sections:
        parts.append(w_heading(sec["titulo"]))
        if sec.get("texto"):
            parts.append(w_para(sec["texto"], size_pt=9.5, color="334155"))
        if sec.get("tabela"):
            t = sec["tabela"]
            parts.append(w_table(t["headers"], t["rows"], col_widths_dxa=t.get("widths")))
            parts.append(w_para("", space_before=20, space_after=40))

    # Critérios MSEP
    parts.append(w_heading("Conferência Final MSEP (Antes de Postar no AVA)"))
    crit_rows = [[f"[  ] CRÍTICO — {c}", "Obrigatório (gera recuperação paralela se não atendido)"] for c in criticos]
    crit_rows += [[f"[  ] DESEJÁVEL — {d}", "Qualificador de excelência técnica"] for d in desejaveis]
    parts.append(w_table(["Critério de Avaliação MSEP", "Natureza"], crit_rows, col_widths_dxa=[6460, 2900], header_bg="065F46"))

    body_xml = "".join(parts)
    doc_xml = f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:body>
    {body_xml}
    <w:sectPr>
      <w:pgSz w:w="11906" w:h="16838"/>
      <w:pgMar w:top="1000" w:right="1000" w:bottom="1000" w:left="1000"/>
    </w:sectPr>
  </w:body>
</w:document>"""

    path = os.path.join(OUT_DIR, filename)
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as zf:
        zf.writestr("[Content_Types].xml", CONTENT_TYPES_XML)
        zf.writestr("_rels/.rels", RELS_XML)
        zf.writestr("word/_rels/document.xml.rels", DOC_RELS_XML)
        zf.writestr("word/styles.xml", STYLES_XML)
        zf.writestr("word/document.xml", doc_xml)
    return path


# ============================================================================
# UTILITARIOS EXCEL (OPENPYXL)
# ============================================================================

THIN_SIDE = Side(style="thin", color="CBD5E1")
BORDER_ALL = Border(left=THIN_SIDE, right=THIN_SIDE, top=THIN_SIDE, bottom=THIN_SIDE)
FILL_DARK = PatternFill("solid", fgColor="0F172A")
FILL_CYAN = PatternFill("solid", fgColor="0284C7")
FILL_SUB = PatternFill("solid", fgColor="E0F2FE")
FILL_ALT = PatternFill("solid", fgColor="F8FAFC")
FILL_OK = PatternFill("solid", fgColor="DCFCE7")
FILL_WARN = PatternFill("solid", fgColor="FEF3C7")
FONT_TITLE = Font(name="Segoe UI", size=13, bold=True, color="FFFFFF")
FONT_HEAD = Font(name="Segoe UI", size=10, bold=True, color="FFFFFF")
FONT_SUB = Font(name="Segoe UI", size=10, bold=True, color="0F172A")
FONT_CELL = Font(name="Segoe UI", size=10, color="1E293B")
FONT_BOLD = Font(name="Segoe UI", size=10, bold=True, color="0F172A")


def style_range(ws, row_start, row_end, col_start, col_end, font=FONT_CELL, fill=None, align=None):
    for r in range(row_start, row_end + 1):
        for c in range(col_start, col_end + 1):
            cell = ws.cell(row=r, column=c)
            cell.font = font
            cell.border = BORDER_ALL
            if fill:
                cell.fill = fill
            if align:
                cell.alignment = align


def setup_sheet_banner(ws, title, subtitle, max_col):
    ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=max_col)
    ws["A1"] = f"SENAI/SC JOINVILLE NORTE • {title}"
    ws["A1"].font = FONT_TITLE
    ws["A1"].fill = FILL_DARK
    ws["A1"].alignment = Alignment(horizontal="left", vertical="center", indent=1)
    ws.row_dimensions[1].height = 28

    ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=max_col)
    ws["A2"] = subtitle
    ws["A2"].font = FONT_SUB
    ws["A2"].fill = FILL_SUB
    ws["A2"].alignment = Alignment(horizontal="left", vertical="center", indent=1)
    ws.row_dimensions[2].height = 22

    ws["A3"] = "Código Squad (LGPD):"
    ws["A3"].font = FONT_BOLD
    ws["B3"] = "Squad_01"
    ws["C3"] = "Data:"
    ws["C3"].font = FONT_BOLD
    ws["D3"] = "__/__/2027"
    if max_col >= 6:
        ws["E3"] = "Papéis:"
        ws["E3"].font = FONT_BOLD
        ws["F3"] = "LT/RT/SST/F4/PV"
    style_range(ws, 3, 3, 1, max_col, font=FONT_CELL, fill=FILL_WARN)
    ws.cell(3, 1).font = FONT_BOLD
    ws.cell(3, 3).font = FONT_BOLD
    if max_col >= 6:
        ws.cell(3, 5).font = FONT_BOLD


def build_excel_templates():
    # 1. T03 — Folha de Verificacao de Paradas
    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = "Folha_Verificacao"
    setup_sheet_banner(ws, "T03 — FOLHA DE VERIFICAÇÃO DE PARADAS (BLOCO 1)", "Apontamento cronometrado das Linhas A, B e C — PraxisVirtual (Rodada Antes)", 7)

    headers = ["Evento", "Minuto Turno", "Linha (A/B/C)", "Categoria da Falha", "Tempo Parada (s)", "Corrigível B1?", "Evidência / Observação de Campo"]
    for idx, h in enumerate(headers, 1):
        c = ws.cell(5, idx, h)
        c.font = FONT_HEAD
        c.fill = FILL_CYAN
        c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        c.border = BORDER_ALL
    ws.row_dimensions[5].height = 26

    for r in range(6, 21):
        ws.cell(r, 1, f"EV_{r-5:02d}")
        ws.cell(r, 5, 0)
        style_range(ws, r, r, 1, 7, fill=(FILL_ALT if r % 2 == 1 else None))
        ws.cell(r, 5).number_format = "#,##0"

    ws.cell(21, 1, "TOTAL DE PARADAS APONTADAS (s)")
    ws.merge_cells("A21:D21")
    ws.cell(21, 5, "=SUM(E6:E20)")
    ws.cell(21, 5).number_format = "#,##0"
    style_range(ws, 21, 21, 1, 7, font=FONT_BOLD, fill=FILL_OK)

    ws.cell(23, 1, "RESUMO POR CATEGORIA")
    ws.merge_cells("A23:D23")
    ws.cell(23, 1).font = FONT_HEAD
    ws.cell(23, 1).fill = FILL_DARK
    ws.cell(24, 1, "Categoria")
    ws.cell(24, 2, "Ocorrências")
    ws.cell(24, 3, "Tempo Total (s)")
    ws.cell(24, 4, "% do Total")
    style_range(ws, 24, 24, 1, 4, font=FONT_HEAD, fill=FILL_CYAN)

    cats = ["Desabastecimento", "Obstrucao_5S", "Setup_Lento", "Peca_Fora_Especificacao"]
    for idx, cat in enumerate(cats, 25):
        ws.cell(idx, 1, cat)
        ws.cell(idx, 2, f'=COUNTIF($D$6:$D$20,A{idx})')
        ws.cell(idx, 3, f'=SUMIF($D$6:$D$20,A{idx},$E$6:$E$20)')
        ws.cell(idx, 4, f'=IF($E$21>0,C{idx}/$E$21,0)')
        style_range(ws, idx, idx, 1, 4)
        ws.cell(idx, 4).number_format = "0.0%"

    for col, w in enumerate([14, 15, 15, 25, 18, 15, 38], 1):
        ws.column_dimensions[get_column_letter(col)].width = w
    wb.save(os.path.join(OUT_DIR, "T03_Folha_Verificacao_Paradas.xlsx"))

    # 2. T04 — Planilha Pareto 80/20
    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = "Pareto_80_20"
    setup_sheet_banner(ws, "T04 — GRÁFICO DE PARETO (80/20) E COMPARATIVO ANTES × DEPOIS", "Importe os totais do CSV do PraxisVirtual para priorizar os 80% críticos e validar a meta >= 30%", 8)

    headers = ["Categoria de Parada", "Tempo Antes (s)", "Tempo Depois (s)", "Redução (s)", "% Redução", "% Individual (Antes)", "% Acumulado", "Classificação 80/20"]
    for idx, h in enumerate(headers, 1):
        c = ws.cell(5, idx, h)
        c.font = FONT_HEAD
        c.fill = FILL_CYAN
        c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        c.border = BORDER_ALL
    ws.row_dimensions[5].height = 28

    base_rows = [
        ("Desabastecimento", 480, 0),
        ("Obstrucao_5S", 330, 0),
        ("Setup_Lento", 150, 150),
        ("Peca_Fora_Especificacao", 120, 120),
    ]
    for i, (cat, antes, depois) in enumerate(base_rows, 6):
        ws.cell(i, 1, cat)
        ws.cell(i, 2, antes)
        ws.cell(i, 3, depois)
        ws.cell(i, 4, f"=B{i}-C{i}")
        ws.cell(i, 5, f"=IF(B{i}>0,D{i}/B{i},0)")
        ws.cell(i, 6, f"=IF($B$10>0,B{i}/$B$10,0)")
        ws.cell(i, 7, f"=SUM($F$6:F{i})")
        ws.cell(i, 8, f'=IF(G{i}<=0.805,"Vital (80%)","Demais (20%)")')
        style_range(ws, i, i, 1, 8, fill=(FILL_ALT if i % 2 == 1 else None))
        ws.cell(i, 5).number_format = "0.0%"
        ws.cell(i, 6).number_format = "0.0%"
        ws.cell(i, 7).number_format = "0.0%"

    ws.cell(10, 1, "TOTAL GERAL")
    ws.cell(10, 2, "=SUM(B6:B9)")
    ws.cell(10, 3, "=SUM(C6:C9)")
    ws.cell(10, 4, "=B10-C10")
    ws.cell(10, 5, "=IF(B10>0,D10/B10,0)")
    ws.cell(10, 6, "=SUM(F6:F9)")
    ws.cell(10, 7, 1.0)
    ws.cell(10, 8, '=IF(E10>=0.3,"META ATINGIDA (>=30%)","ABAIXO DA META")')
    style_range(ws, 10, 10, 1, 8, font=FONT_BOLD, fill=FILL_OK)
    ws.cell(10, 5).number_format = "0.0%"
    ws.cell(10, 6).number_format = "0.0%"
    ws.cell(10, 7).number_format = "0.0%"

    ws.cell(12, 1, "CONCLUSÃO TÉCNICA DO SQUAD (Qual é o foco vital 80/20 e por quê?):")
    ws.merge_cells("A12:H12")
    ws.cell(12, 1).font = FONT_BOLD
    ws.merge_cells("A13:H15")
    style_range(ws, 13, 15, 1, 8, fill=FILL_ALT)

    chart = BarChart()
    chart.title = "Paradas por Categoria — Antes x Depois (s)"
    chart.y_axis.title = "Tempo (s)"
    chart.x_axis.title = "Categoria"
    data_ref = Reference(ws, min_col=2, max_col=3, min_row=5, max_row=9)
    cats_ref = Reference(ws, min_col=1, min_row=6, max_row=9)
    chart.add_data(data_ref, titles_from_data=True)
    chart.set_categories(cats_ref)
    chart.width = 18
    chart.height = 9
    ws.add_chart(chart, "A17")

    for col, w in enumerate([26, 16, 16, 14, 14, 18, 15, 24], 1):
        ws.column_dimensions[get_column_letter(col)].width = w
    wb.save(os.path.join(OUT_DIR, "T04_Planilha_Pareto_80_20.xlsx"))

    # 3. T12 — Dinamica Fabrica Puxada (Kit Massinha + Kanban + FIFO + Milk Run + Lei de Little)
    wb = openpyxl.Workbook()
    ws1 = wb.active
    ws1.title = "1_Fabrica_Puxada"
    setup_sheet_banner(ws1, "T12 — DINÂMICA FÁBRICA PUXADA (EMPURRADO × PUXADO · KANBAN · LEI DE LITTLE)", "Apontamento de Takt-Time, Refugo, WIP, Taxa de Saída (λ), Lead Time e Rupturas — Bloco 4 (Encontro 11)", 5)

    h1 = ["Indicador Operacional", "Rodada 1 (Empurrado)", "Rodada 2 (Puxado / Kanban + FIFO)", "Variação / Ganho", "Unidade"]
    for i, h in enumerate(h1, 1):
        c = ws1.cell(5, i, h)
        c.font = FONT_HEAD
        c.fill = FILL_CYAN
        c.border = BORDER_ALL
    rows_km = [
        ("Tempo Disponível da Rodada", 600, 600, "=C6-B6", "segundos"),
        ("Demanda do Cliente", 20, 20, "=C7-B7", "peças"),
        ("Takt-Time (Tempo / Demanda)", "=IF(B7>0,B6/B7,0)", "=IF(C7>0,C6/C7,0)", "=C8-B8", "seg/peça"),
        ("Peças Produzidas (Total)", 0, 0, "=C9-B9", "peças"),
        ("Peças Conformes (Peso/Forma OK)", 0, 0, "=C10-B10", "peças"),
        ("Refugo / Peças Reprovadas", "=B9-B10", "=C9-C10", "=C11-B11", "peças"),
        ("Taxa de Refugo (%)", "=IF(B9>0,B11/B9,0)", "=IF(C9>0,C11/C9,0)", "=C12-B12", "%"),
        ("Estoque Intermediário Médio (WIP)", 0, 0, "=C13-B13", "peças"),
        ("Taxa de Saída (λ = Conformes / Tempo min)", "=IF(B6>0,B10/(B6/60),0)", "=IF(C6>0,C10/(C6/60),0)", "=C14-B14", "peças/min"),
        ("Lead Time — Lei de Little (W = WIP / λ)", "=IF(B14>0,B13/B14,0)", "=IF(C14>0,C13/C14,0)", "=C15-B15", "minutos"),
        ("Rupturas de Abastecimento (Paradas por falta)", 0, 0, "=C16-B16", "eventos"),
        ("Massa Desperdiçada (Balança)", 0, 0, "=C17-B17", "gramas"),
    ]
    for idx, row in enumerate(rows_km, 6):
        for c_i, val in enumerate(row, 1):
            ws1.cell(idx, c_i, val)
        style_range(ws1, idx, idx, 1, 5, fill=(FILL_ALT if idx % 2 == 1 else None))
    ws1.cell(12, 2).number_format = "0.0%"
    ws1.cell(12, 3).number_format = "0.0%"
    ws1.cell(12, 4).number_format = "+0.0%;-0.0%;0.0%"
    for r_dec in [8, 14, 15]:
        ws1.cell(r_dec, 2).number_format = "0.00"
        ws1.cell(r_dec, 3).number_format = "0.00"
        ws1.cell(r_dec, 4).number_format = "+0.00;-0.00;0.00"

    for col, w in enumerate([40, 22, 30, 18, 14], 1):
        ws1.column_dimensions[get_column_letter(col)].width = w

    ws2 = wb.create_sheet("2_Kanban_FIFO_MilkRun")
    setup_sheet_banner(ws2, "T12 — DIMENSIONAMENTO DO SUPERMERCADO FIFO, CARTÕES KANBAN E ROTA MILK RUN", "Preencha após a Dinâmica Física em sala e a simulação 8h no Almoxarifado Central (B4_KANBAN)", 7)
    h2 = ["Linha / Estação", "Endereço FIFO (Rua-Módulo-Nível)", "Cartões Kanban (un)", "Ponto de Pedido (Amarelo)", "Janela Milk Run (min)", "WIP Máximo (Cartões × 3)", "Rupturas no Turno 8h (B4_KANBAN)"]
    for i, h in enumerate(h2, 1):
        c = ws2.cell(5, i, h)
        c.font = FONT_HEAD
        c.fill = FILL_CYAN
        c.border = BORDER_ALL
    kb_seed = [
        ("Linha A — Montagem", "R01-M01-N01", 4, 2, 20, "=C6*3", 0),
        ("Linha B — Acabamento", "R01-M02-N01", 3, 1, 20, "=C7*3", 0),
        ("Linha C — Expedição", "R01-M03-N01", 3, 1, 20, "=C8*3", 0),
        ("Pulmão Auxiliar / Retornáveis", "R02-M01-N02", 2, 1, 20, "=C9*3", 0),
    ]
    for idx, row in enumerate(kb_seed, 6):
        for c_i, val in enumerate(row, 1):
            ws2.cell(idx, c_i, val)
        style_range(ws2, idx, idx, 1, 7, fill=(FILL_ALT if idx % 2 == 1 else None))
    ws2.cell(10, 1, "TOTAL / RESUMO DA PLANTA")
    ws2.cell(10, 2, "Flow Rack FIFO (PEPS)")
    ws2.cell(10, 3, "=SUM(C6:C9)")
    ws2.cell(10, 4, "=SUM(D6:D9)")
    ws2.cell(10, 5, "=AVERAGE(E6:E9)")
    ws2.cell(10, 6, "=SUM(F6:F9)")
    ws2.cell(10, 7, "=SUM(G6:G9)")
    style_range(ws2, 10, 10, 1, 7, font=FONT_BOLD, fill=FILL_OK)
    for col, w in enumerate([26, 28, 18, 22, 20, 22, 26], 1):
        ws2.column_dimensions[get_column_letter(col)].width = w
    wb.save(os.path.join(OUT_DIR, "T12_Dinamica_Fabrica_Puxada_Kanban_FIFO.xlsx"))

    # 4. T15 — SIPOC + Impacto x Esforco (Orcamento) + 5W2H
    wb = openpyxl.Workbook()
    ws_s = wb.active
    ws_s.title = "1_SIPOC"
    setup_sheet_banner(ws_s, "T15 — MAPEAMENTO DE PROCESSO SIPOC", "Visão sistêmica do fluxo crítico de abastecimento da Planta PraxisVirtual", 5)
    for i, h in enumerate(["S — Suppliers (Fornecedores)", "I — Inputs (Entradas)", "P — Process (Etapas)", "O — Outputs (Saídas)", "C — Customers (Clientes)"], 1):
        c = ws_s.cell(5, i, h)
        c.font = FONT_HEAD
        c.fill = FILL_CYAN
        c.border = BORDER_ALL
    for r in range(6, 13):
        ws_s.cell(r, 3, f"Etapa {r-5}: ")
        style_range(ws_s, r, r, 1, 5, fill=(FILL_ALT if r % 2 == 1 else None))
    for col in range(1, 6):
        ws_s.column_dimensions[get_column_letter(col)].width = 26

    ws_m = wb.create_sheet("2_Impacto_Esforco")
    setup_sheet_banner(ws_m, "T15 — MATRIZ IMPACTO × ESFORÇO SOB TETO ORÇAMENTÁRIO", "Priorize melhorias respeitando o teto operacional de R$ 5.000,00", 7)
    ws_m["A4"] = "TETO ORÇAMENTÁRIO (R$):"
    ws_m["A4"].font = FONT_BOLD
    ws_m["B4"] = 5000
    ws_m["B4"].number_format = "R$ #,##0.00"
    ws_m["C4"] = "TOTAL APROVADO:"
    ws_m["C4"].font = FONT_BOLD
    ws_m["D4"] = '=SUMIF(G6:G15,"SIM",F6:F15)'
    ws_m["D4"].number_format = "R$ #,##0.00"
    ws_m["E4"] = "SALDO:"
    ws_m["E4"].font = FONT_BOLD
    ws_m["F4"] = "=B4-D4"
    ws_m["F4"].number_format = "R$ #,##0.00"
    ws_m["G4"] = '=IF(F4>=0,"DENTRO DO TETO","ESTOUROU TETO!")'
    style_range(ws_m, 4, 4, 1, 7, font=FONT_BOLD, fill=FILL_OK)

    hm = ["ID", "Proposta de Melhoria", "Impacto (1-5)", "Esforço (1-5)", "Quadrante Automático", "Custo Estimado (R$)", "Aprovado (SIM/NAO)"]
    for i, h in enumerate(hm, 1):
        c = ws_m.cell(5, i, h)
        c.font = FONT_HEAD
        c.fill = FILL_CYAN
        c.border = BORDER_ALL
    for r in range(6, 16):
        ws_m.cell(r, 1, f"M{r-5:02d}")
        ws_m.cell(r, 3, 0)
        ws_m.cell(r, 4, 0)
        ws_m.cell(r, 5, f'=IF(C{r}=0,"",IF(AND(C{r}>=4,D{r}<=2),"Q1 - Fazer Já",IF(AND(C{r}>=4,D{r}>=3),"Q2 - Projeto",IF(AND(C{r}<=3,D{r}<=2),"Q3 - Ganho Rápido","Q4 - Adiar"))))')
        ws_m.cell(r, 6, 0)
        ws_m.cell(r, 7, "NAO")
        style_range(ws_m, r, r, 1, 7, fill=(FILL_ALT if r % 2 == 1 else None))
        ws_m.cell(r, 6).number_format = "R$ #,##0.00"
    for col, w in enumerate([8, 36, 14, 14, 22, 18, 20], 1):
        ws_m.column_dimensions[get_column_letter(col)].width = w

    ws_w = wb.create_sheet("3_Plano_5W2H")
    setup_sheet_banner(ws_w, "T15 — PLANO DE AÇÃO 5W2H", "Detalhamento das ações aprovadas dentro do orçamento — Bloco 4 (Encontro 14)", 8)
    hw = ["What (O quê)", "Why (Por quê)", "Where (Onde)", "When (Quando)", "Who (Quem - Papel)", "How (Como)", "How Much (R$)", "Status"]
    for i, h in enumerate(hw, 1):
        c = ws_w.cell(5, i, h)
        c.font = FONT_HEAD
        c.fill = FILL_CYAN
        c.border = BORDER_ALL
    for r in range(6, 14):
        ws_w.cell(r, 7, 0)
        style_range(ws_w, r, r, 1, 8, fill=(FILL_ALT if r % 2 == 1 else None))
        ws_w.cell(r, 7).number_format = "R$ #,##0.00"
    ws_w.cell(14, 1, "CUSTO TOTAL DO PLANO 5W2H")
    ws_w.merge_cells("A14:F14")
    ws_w.cell(14, 7, "=SUM(G6:G13)")
    ws_w.cell(14, 7).number_format = "R$ #,##0.00"
    style_range(ws_w, 14, 14, 1, 8, font=FONT_BOLD, fill=FILL_OK)
    for col, w in enumerate([24, 22, 16, 14, 16, 26, 15, 14], 1):
        ws_w.column_dimensions[get_column_letter(col)].width = w
    wb.save(os.path.join(OUT_DIR, "T15_SIPOC_ImpactoEsforco_5W2H.xlsx"))


def build_docx_templates():
    docs = [
        dict(
            filename="T01_Mapa_de_Riscos_e_EPIs.docx",
            code="T01",
            title="Mapa de Riscos da Planta e Justificativa Técnica de EPIs / EPCs (NR-01 / NR-06)",
            bloco="Bloco 1",
            encontro="01",
            objetivo="Mapear os 5 grupos de riscos ocupacionais sobre a Planta Baixa 2D do PraxisVirtual e justificar a hierarquia EPC antes de EPI conforme NR-06.",
            instrucoes="1) Exporte a 'Planta 2D Limpa' no PraxisVirtual (ou use o Editor Web T01); 2) Insira a imagem com os círculos proporcionais (Pequeno/Médio/Grande) nas cores oficiais; 3) Preencha as tabelas abaixo e poste em PDF no AVA.",
            sections=[
                dict(
                    titulo="1. Área da Planta Baixa 2D (Mapa de Riscos — Cole a imagem exportada do Editor Web T01 ou desenhada)",
                    texto="Legenda oficial: Verde = Físico | Vermelho = Químico | Marrom = Biológico | Amarelo = Ergonômico | Azul = Acidentes.",
                    tabela=dict(headers=["Planta Baixa 2D da Planta PraxisVirtual com Círculos de Risco"], rows=[["[ Cole aqui a imagem do Mapa de Riscos desenhado sobre a Planta 2D do PraxisVirtual ]\n\n\n\n"]])
                ),
                dict(
                    titulo="2. Matriz de Riscos por Setor (Perigo × Risco × EPC × EPI)",
                    tabela=dict(
                        headers=["Setor da Planta", "Grupo / Cor", "Intensidade (P/M/G)", "Perigo (Fonte) vs Risco (Exposição)", "EPC Prioritário", "EPI Obrigatório (NR-06)"],
                        rows=[
                            ["Vestiário / Acesso B1", "", "", "", "", ""],
                            ["Linha de Montagem A", "", "", "", "", ""],
                            ["Linha de Montagem B", "", "", "", "", ""],
                            ["Linha de Montagem C", "", "", "", "", ""],
                            ["Corredores / Hidrantes", "", "", "", "", ""],
                        ],
                        widths=[1550, 1150, 1100, 2200, 1680, 1680]
                    )
                ),
                dict(
                    titulo="3. Justificativa Técnica dos EPIs Validados no Vestiário (CA Válido vs Itens Descartados)",
                    tabela=dict(
                        headers=["Item do Vestiário", "Status (Aprovado / Descartado)", "Justificativa Técnica (NR-06 e CA)"],
                        rows=[
                            ["Calçado de segurança com biqueira (CA válido)", "", ""],
                            ["Óculos de proteção incolor (CA válido)", "", ""],
                            ["Protetor auricular plug/concha (CA válido)", "", ""],
                            ["Itens descartados (óculos riscado / luva rasgada / boné)", "", ""],
                        ],
                        widths=[3200, 1860, 4300]
                    )
                )
            ],
            criticos=["Validou apenas os 3 EPIs com CA válido no Vestiário e justificou conforme NR-06 (C1).", "Classificou corretamente os 5 grupos de riscos e suas cores padrão sem confundir Perigo com Risco (C1)."],
            desejaveis=["Priorizou medidas de proteção coletiva (EPC) antes da indicação de EPIs.", "Respeitou a identificação por código de Squad (LGPD)."]
        ),
        dict(
            filename="T02_Relatorio_Fotografico_5S.docx",
            code="T02",
            title="Relatório Fotográfico de Auditoria 5S, NR-23 e NR-26 (Oficina SENAI + PraxisVirtual)",
            bloco="Bloco 1",
            encontro="02",
            objetivo="Registrar conformidades e desvios de 5S, prevenção de incêndio (NR-23) e sinalização de segurança (NR-26) propondo ações viáveis.",
            instrucoes="Combine os registros da auditoria fotográfica na oficina/laboratório real do SENAI com os 8 pontos inspecionados no cenário B1_5S do PraxisVirtual.",
            sections=[
                dict(
                    titulo="1. Conformidades Encontradas na Oficina / Laboratório SENAI (Mínimo 3)",
                    tabela=dict(
                        headers=["#", "Local / Foto", "Senso 5S / Norma (NR-23 / NR-26)", "Por que representa boa prática?"],
                        rows=[["1", "", "", ""], ["2", "", "", ""], ["3", "", "", ""]],
                        widths=[500, 2200, 2260, 4400]
                    )
                ),
                dict(
                    titulo="2. Desvios Identificados e Propostas Práticas de Melhoria (Oficina + Planta PraxisVirtual)",
                    tabela=dict(
                        headers=["#", "Ponto / Evidência", "Senso 5S / NR Violada", "Impacto na Segurança/Fluxo", "Ação Corretiva Proposta"],
                        rows=[["1", "", "", "", ""], ["2", "", "", "", ""], ["3", "", "", "", ""], ["4", "", "", "", ""]],
                        widths=[460, 2000, 1800, 2300, 2800]
                    )
                )
            ],
            criticos=["Identificou obstruções NR-23 (hidrantes/rotas) e desvios de sinalização NR-26 (C1).", "Associou corretamente cada desvio ao senso correspondente do 5S (Seiri, Seiton, Seiso, Seiketsu, Shitsuke)."],
            desejaveis=["Propôs melhorias viáveis, de baixo custo e sustentáveis (Shitsuke)."]
        ),
        dict(
            filename="T05_APR_Abastecimento.docx",
            code="T05",
            title="Análise Preliminar de Risco (APR) — Intervenção 5S e Abastecimento de Linhas",
            bloco="Bloco 1",
            encontro="04",
            objetivo="Avaliar perigos, danos potenciais e medidas preventivas obrigatórias antes de executar a Rodada Depois e desobstruções no chão de fábrica.",
            instrucoes="Preencha antes de realizar a Rodada Depois no PraxisVirtual (B1_DEPOIS). Anexe no AVA junto à Planilha Pareto (T04) e ao arquivo .simlab B1.",
            sections=[
                dict(
                    titulo="1. Identificação da Tarefa e Condições Prévias",
                    tabela=dict(
                        headers=["Atividade Avaliada", "Local / Linhas", "Normas Aplicáveis", "EPIs Obrigatórios"],
                        rows=[["Desobstrução 5S e abastecimento das Linhas A, B e C", "Galpão PraxisVirtual", "NR-01, NR-06, NR-11, NR-17, NR-23", "Calçado seg., Óculos, Protetor auricular"]],
                        widths=[2600, 1800, 2460, 2500]
                    )
                ),
                dict(
                    titulo="2. Matriz de Análise Preliminar de Risco (Etapa a Etapa)",
                    tabela=dict(
                        headers=["Etapa da Atividade", "Perigo / Condição", "Risco / Dano Potencial", "Severidade (B/M/A)", "Medida de Controle (EPC / Adm. / EPI)"],
                        rows=[
                            ["1. Desobstruir hidrante e corredores", "", "", "", ""],
                            ["2. Contenção de óleo no piso (Linha B)", "", "", "", ""],
                            ["3. Retirar/manutenir carrinho travado", "", "", "", ""],
                            ["4. Proteger cabo exposto (passa-cabos)", "", "", "", ""],
                            ["5. Segregar resíduos e abastecer linhas", "", "", "", ""],
                        ],
                        widths=[1900, 1750, 1750, 1060, 2900]
                    )
                ),
                dict(
                    titulo="3. Comparativo Antes × Depois (Ficha Técnica de Solução SP1)",
                    tabela=dict(
                        headers=["Indicador Bloco 1", "Rodada Antes", "Rodada Depois", "Ganho (%)", "Meta (>=30%)"],
                        rows=[
                            ["Tempo Total de Paradas (s)", "1080 s", "", "", ""],
                            ["Distância Percorrida no Espaguete (m)", "", "", "", ""],
                            ["Pontos 5S/NR-23 Corrigidos", "0 / 8", "", "", ""],
                        ],
                        widths=[2860, 1500, 1500, 1500, 2000]
                    )
                )
            ],
            criticos=["Elaborou APR coerente com os riscos reais de movimentação, piso escorregadio, cabos e NR-23 (C1).", "Comprovou redução >= 30% no tempo de paradas entre Antes e Depois (C3/D2)."],
            desejaveis=["Estabeleceu medidas de bloqueio/sinalização antes da movimentação de cargas."]
        ),
        dict(
            filename="T06_Pacote_OPs_e_RNC.docx",
            code="T06",
            title="Pacote de Conferência Documental (OP × Etiqueta × Desenho) e Registro de Não Conformidade (RNC)",
            bloco="Bloco 2",
            encontro="05",
            objetivo="Auditar lotes recebidos confrontando Ordem de Produção (OP), especificação de material/cota simplificada e etiqueta antes de abastecer a linha.",
            instrucoes="Use os 6 lotes do pacote abaixo (junto ao cenário B2_CONF no PraxisVirtual). Decida quais lotes LIBERAR e quais BLOQUEAR, preenchendo a RNC para cada divergência.",
            sections=[
                dict(
                    titulo="1. Ordem de Produção de Referência (OP-2026-408 — Linha de Montagem B)",
                    texto="Produto: Conjunto Eletromecânico CJ-410 | Revisão Vigente: Rev. 03 | Lote Principal: L-882 | Fixador Especificado no Desenho: Parafuso Sextavado M6 × 20 mm (Aço Carbono — Ferroso, tolerância ±0,2 mm) | Suporte: Polímero Técnico PA66 Preto | Quantidade por Contêiner: 120 un | Validade Etiqueta: 12/2027."
                ),
                dict(
                    titulo="2. Pacote de 6 Lotes Recebidos na Doca (Conferência do Squad)",
                    tabela=dict(
                        headers=["Lote / Contêiner", "Dados da Etiqueta & Amostra", "Classificação Material", "Decisão (Liberar / Bloquear)", "Divergência Encontrada"],
                        rows=[
                            ["Lote 01 (CJ-410)", "Rev. 03 | L-882 | Parafuso M6×20 Aço | 120 un | Íntegra", "", "", ""],
                            ["Lote 02 (CJ-410)", "Rev. 02 | L-882 | Parafuso M6×20 Aço | 120 un | Etiqueta OK", "", "", ""],
                            ["Lote 03 (CJ-410)", "Sem etiqueta de lote/revisão | 120 un | Caixa avariada", "", "", ""],
                            ["Lote 04 (FIX-M8)", "Rev. 03 | L-882 | Parafuso M8×20 Aço (diâm. 8,0 mm) | 120 un", "", "", ""],
                            ["Lote 05 (SUP-AL)", "Rev. 03 | L-882 | Suporte Alumínio (Não-ferroso) em vez de PA66", "", "", ""],
                            ["Lote 06 (CJ-410)", "Rev. 03 | L-883 | Parafuso M6×20 Aço | 120 un | Val. 12/2027", "", "", ""],
                        ],
                        widths=[1450, 3150, 1300, 1460, 2000]
                    )
                ),
                dict(
                    titulo="3. Registro de Não Conformidade (RNC) e Protocolo de Bloqueio",
                    tabela=dict(
                        headers=["Nº RNC", "Lotes Bloqueados", "Tipo de Desvio (Doc./Dim./Mat.)", "Ação de Contenção Imediata", "Justificativa frente à pressão por meta"],
                        rows=[["RNC-01", "", "", "", ""], ["RNC-02", "", "", "", ""], ["RNC-03", "", "", "", ""]],
                        widths=[960, 1500, 1800, 2300, 2800]
                    )
                )
            ],
            criticos=["Identificou todos os lotes divergentes (revisão, sem etiqueta, M8×20 e material trocado) sem liberar peça errada para a linha (C2).", "Manteve integridade ética ao recusar liberação irregular mesmo sob pressão de produção (C6)."],
            desejaveis=["Classificou corretamente materiais ferrosos, não-ferrosos e polímeros.", "Redigiu RNC clara, objetiva e rastreável."]
        ),
        dict(
            filename="T07_Folha_Inspecao_Atributos_Quarentena.docx",
            code="T07",
            title="Folha de Inspeção Visual por Atributos, Amostra-Padrão e Etiqueta de Quarentena",
            bloco="Bloco 2",
            encontro="06",
            objetivo="Executar triagem visual por atributos usando amostra-padrão (Golden Sample) e formalizar a segregação de Produto Não Conforme (PNC).",
            instrucoes="Aplique na bancada prática da oficina/laboratório do SENAI, registre os defeitos por atributo e preencha a Etiqueta Vermelha de Quarentena.",
            sections=[
                dict(
                    titulo="1. Critérios da Amostra-Padrão (Aprovação × Reprovação)",
                    tabela=dict(
                        headers=["Atributo Verificado", "Padrão Aceitável (OK)", "Critério de Rejeição (NOK)", "Qtd OK", "Qtd NOK"],
                        rows=[
                            ["Integridade superficial (riscos/trincas/rebarba)", "", "", "", ""],
                            ["Cor / Acabamento / Identificação visual", "", "", "", ""],
                            ["Mistura de componentes no lote (M6 × M8 / suporte)", "", "", "", ""],
                            ["Condição da embalagem e etiqueta de rastreabilidade", "", "", "", ""],
                        ],
                        widths=[2360, 2300, 2500, 1100, 1100]
                    )
                ),
                dict(
                    titulo="2. Etiqueta Vermelha de Quarentena (PNC) e Cuidados NR-11 / NR-12",
                    tabela=dict(
                        headers=["Campo da Etiqueta Vermelha", "Preenchimento do Squad"],
                        rows=[
                            ["Código do Item / Lote / OP", ""],
                            ["Quantidade Segregada na Baia de Quarentena", ""],
                            ["Descrição Objetiva do Defeito Visual", ""],
                            ["Cuidados NR-11 (movimentação) e NR-12 (proteções) aplicados", ""],
                            ["Disposição Recomendada (Retrabalho / Devolução / Sucata)", ""],
                        ],
                        widths=[3600, 5760]
                    )
                )
            ],
            criticos=["Aplicou critérios objetivos da amostra-padrão sem subjetividade na triagem (C2).", "Segregou fisicamente os itens reprovados com Etiqueta Vermelha completa na Quarentena (C2)."],
            desejaveis=["Respeitou integralmente os cuidados NR-11 e NR-12 durante a manipulação do lote."]
        ),
        dict(
            filename="T08_Dossie_CSI_Ishikawa_5Porques.docx",
            code="T08",
            title="Dossiê CSI Chão de Fábrica — Diagrama de Ishikawa (6M) e 5 Porquês",
            bloco="Bloco 2",
            encontro="07",
            objetivo="Investigar a devolução de lotes com peças trocadas/invertidas sem parar na 'culpa do operador', provando a causa raiz sistêmica.",
            instrucoes="Colete pistas do caso CSI, entreviste as testemunhas/chefias (Carlos, Roberto e Helena) no Mentor JOTA e complete o Ishikawa (6M) + 5 Porquês.",
            sections=[
                dict(
                    titulo="1. Evidências Coletadas nas Entrevistas (Mentor JOTA — Testemunhas da Fábrica)",
                    tabela=dict(
                        headers=["Testemunha / Setor", "Pergunta Investigativa Feita", "Fato / Evidência Relevante Obtida"],
                        rows=[
                            ["Operador / Líder 2º Turno (Roberto)", "", ""],
                            ["Almoxarifado / Recebimento (Helena)", "", ""],
                            ["Supervisão de Produção (Carlos)", "", ""],
                        ],
                        widths=[2400, 3260, 3700]
                    )
                ),
                dict(
                    titulo="2. Diagrama de Ishikawa (6M) — Efeito: Montagem com Peça Invertida / Lote Trocado",
                    tabela=dict(
                        headers=["M do Ishikawa", "Causas Prováveis Levantadas pelo Squad (Baseadas em Fatos)"],
                        rows=[
                            ["1. Método (procedimentos, padronização)", ""],
                            ["2. Máquina / Dispositivo (gabaritos, bancada)", ""],
                            ["3. Material (embalagens, peças similares)", ""],
                            ["4. Mão de Obra (treinamento, passagem de turno)", ""],
                            ["5. Meio Ambiente (iluminação, ruído, layout)", ""],
                            ["6. Medição / Inspeção (conferência, amostra-padrão)", ""],
                        ],
                        widths=[3100, 6260]
                    )
                ),
                dict(
                    titulo="3. Cadeia dos 5 Porquês e Contramedida Sistêmica (Ponte para o Poka-Yoke)",
                    tabela=dict(
                        headers=["Nível", "Pergunta 'Por quê?'", "Resposta Baseada em Evidência"],
                        rows=[["1º Por quê?", "", ""], ["2º Por quê?", "", ""], ["3º Por quê?", "", ""], ["4º Por quê?", "", ""], ["5º Por quê? (Causa Raiz)", "", ""], ["Contramedida Bloqueadora", "Qual barreira física/visual impede recorrência?", ""]],
                        widths=[1960, 3200, 4200]
                    )
                )
            ],
            criticos=["Aprofundou os 5 Porquês até a causa raiz sistêmica sem atribuir culpa simplista ao operador (C5).", "Estruturou corretamente os 6M do Diagrama de Ishikawa com base nas evidências (C5)."],
            desejaveis=["Conectou diretamente a causa raiz à proposta de Poka-Yoke do Encontro 08."]
        ),
        dict(
            filename="T09_Ficha_Tecnica_PokaYoke.docx",
            code="T09",
            title="Ficha Técnica de Solução SP2 — Dispositivo Poka-Yoke e Gestão Visual",
            bloco="Bloco 2",
            encontro="08",
            objetivo="Projetar, prototipar fisicamente e validar no PraxisVirtual (B2_POKAYOKE) um dispositivo à prova de erros de baixo custo.",
            instrucoes="Construa o protótipo físico em sala, realize o teste de estresse cruzado com outro Squad, valide na bancada B2 do simulador e anexe foto do protótipo.",
            sections=[
                dict(
                    titulo="1. Especificação do Dispositivo Poka-Yoke",
                    tabela=dict(
                        headers=["Item", "Descrição Técnica do Squad"],
                        rows=[
                            ["Nome do Dispositivo / Posto Aplicado", ""],
                            ["Tipo de Poka-Yoke (Controle/Bloqueio físico ou Advertência/Detecção)", ""],
                            ["Causa Raiz Eliminada (vinda do Dossiê CSI ENC 07)", ""],
                            ["Materiais e Custo Estimado de Implantação (Baixo Custo)", ""],
                            ["Elementos de Gestão Visual Associados (Cores, Amostra-Padrão, KLT OK/NOK)", ""],
                        ],
                        widths=[3660, 5700]
                    )
                ),
                dict(
                    titulo="2. Resultado do Teste de Estresse Cruzado e Ensaio Comparativo",
                    tabela=dict(
                        headers=["Teste Realizado", "Tentativas de Erro Forçado", "Erros Bloqueados", "Ajustes Feitos Após o Teste"],
                        rows=[
                            ["Teste físico em bancada (outro Squad tentando errar)", "", "", ""],
                            ["Validação no PraxisVirtual (B2_POKAYOKE)", "", "", ""],
                        ],
                        widths=[2860, 1700, 1700, 3100]
                    )
                )
            ],
            criticos=["Eliminou a possibilidade de encaixe invertido/troca de lote com bloqueio real, não apenas cartaz de aviso (C2).", "Validou o dispositivo em ensaio comparativo (D1/D2)."],
            desejaveis=["Apresentou protótipo físico funcional simples, replicável e de baixo custo."]
        ),
        dict(
            filename="T10_Relatorio_Ergonomia_e_Checklist_Turno_CNV.docx",
            code="T10",
            title="Relatório de Adequação Ergonômica (NR-11/NR-17) e Checklist de Passagem de Turno (CNV)",
            bloco="Bloco 3",
            encontro="09",
            objetivo="Documentar a redução >= 30% no esforço/distância ergonômica e padronizar a passagem de turno 1 → 2 aplicando Comunicação Não-Violenta (CNV).",
            instrucoes="Execute o cenário B3_ERGO no PraxisVirtual, realize a dinâmica de passagem de turno com CNV e preencha os dois quadros abaixo.",
            sections=[
                dict(
                    titulo="1. Adequação Ergonômica da Linha B (NR-11 / NR-17 — Meta >= 30%)",
                    tabela=dict(
                        headers=["Fator Ergonômico", "Situação Antes", "Melhoria Aplicada (NR-11 / NR-17)", "Redução Obtida (%)"],
                        rows=[
                            ["Altura de pega das caixas (Zona Neutra)", "", "", ""],
                            ["Transporte de cargas (Manual → Carrinho)", "", "", ""],
                            ["Distância do ponto de suprimento", "", "", ""],
                            ["TOTAL COMBINADO", "Sobrecarga lombar", "Posto readequado", "Meta >= 30%"],
                        ],
                        widths=[2360, 1800, 3500, 1700]
                    )
                ),
                dict(
                    titulo="2. Checklist Padrão de Passagem de Turno (Turno 1 → Turno 2) + Roteiro CNV",
                    tabela=dict(
                        headers=["Bloco da Passagem de Turno", "Status / Pendências Objetivas (Sem Ambiguidade)", "Responsável / Ação"],
                        rows=[
                            ["1. Segurança / EPIs / 5S do Posto", "", ""],
                            ["2. Status das Linhas A, B e C (Paradas/Andon)", "", ""],
                            ["3. Lotes em Processo / Quarentena / Qualidade", "", ""],
                            ["4. Integração de Operador Novato / Imprevistos", "", ""],
                        ],
                        widths=[2800, 4260, 2300]
                    )
                ),
                dict(
                    titulo="3. Estrutura CNV Aplicada no Conflito de Turno (Observação → Sentimento → Necessidade → Pedido)",
                    tabela=dict(
                        headers=["Etapa CNV", "Fala Construtiva do Squad na Passagem de Turno"],
                        rows=[["Observação (fato sem julgamento)", ""], ["Sentimento", ""], ["Necessidade operacional", ""], ["Pedido claro e acionável", ""]],
                        widths=[3200, 6160]
                    )
                )
            ],
            criticos=["Atingiu redução >= 30% no esforço/distância respeitando NR-11 e NR-17 sem aumentar carga manual (C1).", "Registrou todas as pendências operacionais com clareza na passagem de turno (D5)."],
            desejaveis=["Aplicou escuta ativa e os 4 passos da CNV na dramatização com o Turno 2."]
        ),
        dict(
            filename="T11_Ata_Veredito_Juri_e_SP3.docx",
            code="T11",
            title="Ata e Veredito do Júri Simulado — Ética, Pressão por Meta e NR-12 (Ficha SP3)",
            bloco="Bloco 3",
            encontro="10",
            objetivo="Analisar juridicamente e tecnicamente o acidente por burla de proteção NR-12, diferenciando imprudência, imperícia e negligência.",
            instrucoes="Durante o Júri Simulado em sala, consulte o Perito Técnico Imparcial no Mentor JOTA e registre a fundamentação do caso e o plano preventivo.",
            sections=[
                dict(
                    titulo="1. Qualificação Técnica das Responsabilidades no Acidente",
                    tabela=dict(
                        headers=["Conceito Legal/Técnico", "Definição Aplicada ao Caso", "Evidências / NRs Envolvidas (NR-06, NR-12, CAT)"],
                        rows=[
                            ["Imprudência", "", ""],
                            ["Imperícia", "", ""],
                            ["Negligência", "", ""],
                            ["Papel do Código de Ética e CIPA (NR-05)", "", ""],
                        ],
                        widths=[2160, 3600, 3600]
                    )
                ),
                dict(
                    titulo="2. Veredito do Conselho de Sentença e Plano Preventivo Anti-Burla",
                    tabela=dict(
                        headers=["Item do Veredito", "Deliberação Fundamentada do Squad"],
                        rows=[
                            ["Responsabilidades Apontadas (Operação / Liderança / Empresa)", ""],
                            ["Medidas Técnicas NR-12 e Administrativas (LOTO / Trava / Cultura)", ""],
                            ["Protocolo de Recusa Segura diante de Pressão por Meta", ""],
                        ],
                        widths=[3460, 5900]
                    )
                )
            ],
            criticos=["Diferenciou corretamente imprudência, imperícia e negligência com base nas NRs e Código de Ética (C6)."],
            desejaveis=["Demonstrou escuta ativa, autocontrole e argumentação baseada em fatos durante o debate."]
        ),
        dict(
            filename="T13_Relatorio_Lab_Plasticos_Setup_SMED.docx",
            code="T13",
            title="Relatório Técnico Lab. de Plásticos — Análise Real de Setup de Máquina e Plano SMED",
            bloco="Bloco 4",
            encontro="12",
            objetivo="Analisar exclusivamente a troca de molde/preparação real de máquina no Laboratório de Plásticos (SENAI), classificar Setup Interno × Externo (SMED) e aplicar a melhoria na Linha B do PraxisVirtual (150 s → ≤ 55 s).",
            instrucoes="Preencha a Seção 1 durante a observação cronometrada de setup no Laboratório de Plásticos (SENAI — foco exclusivo em preparação/troca de máquina) e a Seção 2 após otimizar o SMED da Linha B no PraxisVirtual e exportar o CSV Fluxo & SMED (B4).",
            sections=[
                dict(
                    titulo="1. Cronoanálise Real do Setup de Máquina — Laboratório de Plásticos (SENAI)",
                    tabela=dict(
                        headers=["Etapa Observada no Setup / Troca de Molde", "Tempo Real (s)", "Classificação Atual (Interno/Externo)", "Ação SMED (Converter p/ Externo ou Agilizar Interno + NR-12)", "Tempo Projetado (s)"],
                        rows=[
                            ["1. Separação prévia de molde, ferramentas, resinas e documentação", "", "", "", ""],
                            ["2. Parada segura, bloqueio NR-12 e verificação térmica/proteções", "", "", "", ""],
                            ["3. Retirada e limpeza do molde/ferramental anterior", "", "", "", ""],
                            ["4. Posicionamento, fixação e conexões do novo molde", "", "", "", ""],
                            ["5. Ajuste de parâmetros da máquina (pressão/temperatura/ciclo) e purga", "", "", "", ""],
                            ["6. Inspeção dimensional/visual da 1ª peça aprovada e liberação", "", "", "", ""],
                            ["TOTAL DO SETUP (Máquina Parada — Interno)", "", "—", "Redução Projetada (%):", ""],
                        ],
                        widths=[2800, 1100, 1600, 2660, 1200]
                    )
                ),
                dict(
                    titulo="2. Transferência SMED para a Linha B da Planta PraxisVirtual (150 s → ≤ 55 s)",
                    tabela=dict(
                        headers=["Parâmetro SMED & Confiabilidade (Linha B)", "Registro Técnico Validado pelo Squad"],
                        rows=[
                            ["Setup Interno Antes × Depois na Linha B (meta ≤ 55 s) e Redução %", ""],
                            ["Etapas Convertidas para Setup Externo (preparação antes da parada)", ""],
                            ["Trava de Segurança NR-12 / LOTO mantida como etapa obrigatória", ""],
                            ["Impacto estimado na Disponibilidade (OEE) e confirmação do CSV Fluxo & SMED (B4)", ""],
                        ],
                        widths=[3860, 5500]
                    )
                )
            ],
            criticos=[
                "Classificou corretamente Setup Interno × Externo na análise real do Lab. de Plásticos e converteu etapas na Linha B atingindo ≤ 55 s (C3).",
                "Preservou integralmente travas NR-12, inspeção da 1ª peça e uso de EPIs obrigatórios durante a troca de máquina (C1)."
            ],
            desejaveis=["Quantificou o ganho de Disponibilidade no OEE conectando a visita ao Lab. de Plásticos ao CSV Fluxo & SMED (B4) (D3)."]
        ),
        dict(
            filename="T14_Roteiro_Radio_Fabrica_e_CONAMA275.docx",
            code="T14",
            title="Registro Ambiental CONAMA 275 / NR-25 e Roteiro 'Rádio da Fábrica' (Áudio/Vídeo 2 min)",
            bloco="Bloco 4",
            encontro="13",
            objetivo="Segregar 100% dos resíduos industriais conforme CONAMA 275 / NR-25, aplicar logística reversa e comunicar em mídia educativa curta.",
            instrucoes="Valide o Ecoponto (B4_RESIDUOS) no PraxisVirtual, revise o roteiro com a Engenheira Fernanda (JOTA) e poste o áudio/vídeo + este roteiro no AVA.",
            sections=[
                dict(
                    titulo="1. Matriz de Segregação Ambiental (CONAMA 275 / NR-25) e Logística Reversa",
                    tabela=dict(
                        headers=["Resíduo / Embalagem da Planta", "Cor CONAMA / Classe", "Cuidado Contra Contaminação Cruzada", "Destino / Logística Reversa"],
                        rows=[
                            ["Papelão limpo de fornecedores", "", "", ""],
                            ["Aparas plásticas limpas", "", "", ""],
                            ["Sucata metálica / parafusos refugados", "", "", ""],
                            ["Estopa ou plástico contaminado com óleo (NR-25)", "", "", ""],
                            ["Caixas KLT e paletes retornáveis", "", "", ""],
                        ],
                        widths=[2460, 1700, 2600, 2600]
                    )
                ),
                dict(
                    titulo="2. Roteiro do Boletim 'Rádio da Fábrica / Dica de Turno' (Duração: 1m30s a 2m00s)",
                    tabela=dict(
                        headers=["Bloco do Roteiro (Tempo)", "Fala / Texto / Efeitos Sonoros ou Visuais"],
                        rows=[
                            ["Abertura & Gancho (0:00–0:20)", ""],
                            ["Problema Real do Chão de Fábrica (0:20–0:55)", ""],
                            ["Regra Prática CONAMA 275 / 5Rs / Retornáveis (0:55–1:35)", ""],
                            ["Chamada à Ação no Turno (1:35–2:00)", ""],
                        ],
                        widths=[2860, 6500]
                    )
                )
            ],
            criticos=["Segregou corretamente resíduos comuns e perigosos (NR-25 Laranja) evitando contaminação cruzada (C4).", "Aplicou logística reversa para caixas KLT e paletes retornáveis (C4)."],
            desejaveis=["Produziu mídia clara, engajadora e adequada à linguagem de chão de fábrica dentro de 2 min."]
        ),
        dict(
            filename="T16_Relatorio_Smart40_Sensores_CLP.docx",
            code="T16",
            title="Relatório Técnico Lab. Smart 4.0 — Sensores, CLP, Andon e LGPD",
            bloco="Bloco 5",
            encontro="15",
            objetivo="Relacionar tecnologias observadas no Laboratório Smart 4.0 à configuração de sensores, gatilhos CLP/Andon (3 ciclos PDCA) e segurança digital (LGPD).",
            instrucoes="Preencha durante a visita ao Lab. Smart 4.0 e após validar a estação B5_SMART40 no PraxisVirtual.",
            sections=[
                dict(
                    titulo="1. Mapeamento de Tecnologias Habilitadoras (Lab. Smart 4.0 → PraxisVirtual)",
                    tabela=dict(
                        headers=["Componente 4.0", "Princípio de Funcionamento", "Onde aplicar na Planta PraxisVirtual?", "Ganho Operacional"],
                        rows=[
                            ["Sensor Indutivo", "", "", ""],
                            ["Sensor Óptico / Capacitivo", "", "", ""],
                            ["CLP (Controlador Lógico Programável)", "", "", ""],
                            ["Painel / Torre Andon 4.0", "", "", ""],
                            ["Rastreabilidade Digital / IoT / Nuvem", "", "", ""],
                        ],
                        widths=[2160, 2400, 2400, 2400]
                    )
                ),
                dict(
                    titulo="2. Ciclos de Ajuste PDCA e Diretrizes de Segurança da Informação (LGPD)",
                    tabela=dict(
                        headers=["Dimensão", "Registro do Squad"],
                        rows=[
                            ["Regra Lógica CLP → Andon (Verde / Amarelo / Vermelho)", ""],
                            ["Ajustes realizados nos ciclos PDCA para estabilizar alertas", ""],
                            ["Boas práticas de LGPD e Segurança Digital no chão de fábrica", ""],
                        ],
                        widths=[3560, 5800]
                    )
                )
            ],
            criticos=["Selecionou corretamente sensor indutivo (metal) vs óptico/capacitivo (caixa plástica) e lógica CLP/Andon (D3/CT5).", "Respeitou diretrizes de segurança digital e proteção de dados (LGPD / C6)."],
            desejaveis=["Conectou a telemetria 4.0 à tomada de decisão rápida sem esperar o fim do mês."]
        ),
        dict(
            filename="T17_Diario_Crise_e_POP_Acessivel_NBR9050.docx",
            code="T17",
            title="Diário de Bordo da Crise Total (CCO) e POP Visual Acessível (ABNT NBR 9050 / Lei 13.146/2015)",
            bloco="Bloco 5",
            encontro="16",
            objetivo="Registrar decisões sob crise simultânea (Efeito Dominó) e criar um POP Visual de 1 página claro, inclusivo e validado em teste cruzado.",
            instrucoes="Parte 1: Registre as decisões tomadas no Simulado de Crise com a CCO (JOTA). Parte 2: Crie o POP Visual Acessível para prevenir a recorrência da crise e valide com outro Squad.",
            sections=[
                dict(
                    titulo="1. Diário de Bordo — Simulado de Crise Total (Efeito Dominó • Ficha SP5)",
                    tabela=dict(
                        headers=["Alerta Simultâneo", "Setores Impactados", "Decisão Prioritária do Squad", "Norma Preservada (Sem Burlar)"],
                        rows=[
                            ["1. Ruptura de estoque na Linha A", "", "", ""],
                            ["2. Superaquecimento / Alerta Andon Linha B", "", "", ""],
                            ["3. Risco ergonômico / desvio SST no corredor", "", "", ""],
                        ],
                        widths=[2360, 2000, 2800, 2200]
                    )
                ),
                dict(
                    titulo="2. Procedimento Operacional Padrão (POP) Visual Acessível (NBR 9050 / Lei 13.146/2015)",
                    tabela=dict(
                        headers=["Passo", "Pictograma / Cor de Alerta", "Instrução Curta (Verbo no Infinitivo — Linguagem Simples)", "Ponto Crítico (SST / Qualidade)"],
                        rows=[
                            ["01", "[Ícone EPI]", "", ""],
                            ["02", "[Ícone Conferência]", "", ""],
                            ["03", "[Ícone Execução]", "", ""],
                            ["04", "[Ícone Descarte/5S]", "", ""],
                        ],
                        widths=[760, 1700, 4200, 2700]
                    )
                ),
                dict(
                    titulo="3. Checklist de Acessibilidade (NBR 9050) e Teste Cruzado Entre Squads",
                    tabela=dict(
                        headers=["Requisito de Acessibilidade / Usabilidade", "Atendido? (Sim/Ajustar)", "Feedback do Squad Avaliador"],
                        rows=[
                            ["Alto contraste visual e tipografia legível sem blocos longos de texto", "", ""],
                            ["Altura de fixação e alcance visual adequados (inclusive cadeirantes — NBR 9050)", "", ""],
                            ["Apoio multimodal previsto (pictogramas universais / QR Code áudio ou Libras)", "", ""],
                            ["Compreendido sem ambiguidades em menos de 2 minutos no teste prático", "", ""],
                        ],
                        widths=[4560, 1800, 3000]
                    )
                )
            ],
            criticos=["Tomou decisões de crise preservando integralmente segurança (NRs) e qualidade (C1/C2/C6).", "Estruturou POP completo, claro e acessível conforme NBR 9050 e Lei 13.146/2015 (D4)."],
            desejaveis=["Incorporou feedbacks reais do teste cruzado realizado por outro Squad."]
        ),
        dict(
            filename="T18_Relatorio_Individual_Auditoria_C1_C6.docx",
            code="T18",
            title="Relatório Técnico Individual — Prova Prática no PraxisVirtual Sob Imprevistos (B5_AUDIT)",
            bloco="Bloco 5",
            encontro="17",
            objetivo="Justificar individualmente as decisões operacionais tomadas durante a Auditoria Individual (C1 a C6) comprovando domínio autônomo.",
            instrucoes="Anexe no AVA junto ao seu arquivo individual PraxisVirtual_[CodigoIndividual]_B5.simlab (NÃO edite o .simlab manualmente para preservar o hash SHA-256).",
            sections=[
                dict(
                    titulo="1. Dados da Sessão Individual Auditada",
                    tabela=dict(
                        headers=["Código Individual (LGPD)", "Estações Concluídas (X/8)", "Tempo de Turno", "Arquivo .simlab Anexado"],
                        rows=[["Ex.: Ind_A01", "___ / 8", "___ min", "PraxisVirtual_Ind_A01_B5.simlab"]],
                        widths=[2260, 2100, 1800, 3200]
                    )
                ),
                dict(
                    titulo="2. Justificativa Técnica Individual por Critério Crítico (C1 a C6)",
                    tabela=dict(
                        headers=["Critério Crítico", "Decisão Tomada na Planta", "Fundamentação Técnica / Norma Aplicada"],
                        rows=[
                            ["C1 — SST / EPIs / NR-11 / NR-17", "", ""],
                            ["C2 — Conferência OP × Lote / Poka-Yoke", "", ""],
                            ["C3 — Fluxo / Kanban / Milk Run / SMED", "", ""],
                            ["C4 — Resíduos CONAMA 275 / NR-25", "", ""],
                            ["C5 — Causa Raiz / Sensores & Andon 4.0", "", ""],
                            ["C6 — Ética, Autocontrole e Integridade SHA-256", "", ""],
                        ],
                        widths=[2660, 3100, 3600]
                    )
                )
            ],
            criticos=["Cumpriu integralmente os critérios críticos C1 a C6 na prova prática individual.", "Entregou arquivo .simlab com integridade SHA-256 VÁLIDA (sem adulteração — C6)."],
            desejaveis=["Justificou tecnicamente cada decisão conectando normas, indicadores e prevenção de falhas."]
        ),
        dict(
            filename="T19_Canvas_Hackathon_e_Viabilidade.docx",
            code="T19",
            title="Canvas Hackathon Inova+ — Proposta de Solução, Protótipo e Viabilidade Industrial",
            bloco="Bloco 5",
            encontro="18",
            objetivo="Estruturar uma solução inovadora e tangível para uma dor real da planta PraxisVirtual ou da indústria local de Joinville para defesa no Shark Tank.",
            instrucoes="Preencha durante os sprints do Encontro 18 e valide custos/riscos com o Consultor de Viabilidade no Mentor JOTA.",
            sections=[
                dict(
                    titulo="1. Canvas da Solução Industrial (Hackathon Inova+)",
                    tabela=dict(
                        headers=["Bloco do Canvas", "Definição do Squad"],
                        rows=[
                            ["1. Dor / Problema Real (com dados de perda/risco)", ""],
                            ["2. Solução Proposta (Inovação Incremental ou Tecnológica)", ""],
                            ["3. Protótipo Tangível (Físico no SENAI LAB ou Digital)", ""],
                            ["4. Ganho Operacional Esperado (% paradas, qualidade, ergonomia)", ""],
                            ["5. Estimativa de Custo, Prazo e Retorno (Viabilidade)", ""],
                            ["6. Requisitos de NRs, Acessibilidade e Sustentabilidade", ""],
                        ],
                        widths=[3560, 5800]
                    )
                ),
                dict(
                    titulo="2. Preparação para Sabatina dos Tubarões (Encontro 19)",
                    tabela=dict(
                        headers=["Objeção Provável da Banca", "Resposta Técnica Blindada do Squad"],
                        rows=[
                            ["Custo / Orçamento muito alto?", ""],
                            ["Resistência / adesão dos operadores no chão de fábrica?", ""],
                            ["Risco de segurança (NR) ou impacto ambiental?", ""],
                        ],
                        widths=[3560, 5800]
                    )
                )
            ],
            criticos=["Propôs solução viável respeitando NRs e sustentabilidade.", "Construiu protótipo tangível demonstrando o funcionamento da melhoria."],
            desejaveis=["Apresentou estimativa realista de custo, prazo e ganho quantificável."]
        ),
        dict(
            filename="T20_Dossie_Consolidado_Autoavaliacao_Portfolio.docx",
            code="T20",
            title="Checklist do Dossiê Operacional Consolidado, Autoavaliação/Coavaliação e Portfólio Individual",
            bloco="Bloco 5",
            encontro="20",
            objetivo="Protocolar o pacote completo da UC (Blocos 1 a 5), realizar autoavaliação/coavaliação ética e traduzir competências em currículo/portfólio.",
            instrucoes="Confirme todos os entregáveis dos Blocos 1 a 5, preencha sua autoavaliação e construa o resumo executivo para currículo/LinkedIn com apoio do Mentor de Carreira (JOTA).",
            sections=[
                dict(
                    titulo="1. Conferência do Dossiê Operacional Consolidado (Blocos 1 a 5)",
                    tabela=dict(
                        headers=["Bloco", "Artefatos Obrigatórios no AVA", "Status (OK / Pendente)"],
                        rows=[
                            ["Bloco 1", "Mapa de Riscos (T01) + Rel. 5S (T02) + Pareto/CSV (T03/T04) + APR (T05) + .simlab B1", ""],
                            ["Bloco 2", "RNC/OP (T06) + Triagem (T07) + CSI Ishikawa/5P (T08) + Poka-Yoke (T09)", ""],
                            ["Bloco 3", "Ergonomia & Checklist CNV (T10) + Ata Júri Simulado (T11)", ""],
                            ["Bloco 4", "Fábrica Puxada/Kanban/FIFO (T12) + Lab. Plásticos Setup/SMED (T13) + Rádio/CONAMA (T14) + SIPOC/5W2H (T15)", ""],
                            ["Bloco 5", "Lab. Smart 4.0 (T16) + Crise/POP NBR 9050 (T17) + Prova Individual .simlab (T18) + Hackathon/Pitch (T19)", ""],
                        ],
                        widths=[1160, 6400, 1800]
                    )
                ),
                dict(
                    titulo="2. Autoavaliação e Coavaliação Socioemocional (CS1 a CS8)",
                    tabela=dict(
                        headers=["Dimensão Socioemocional", "Autoavaliação (1-5)", "Evidência Prática da Minha Atuação nos Squads"],
                        rows=[
                            ["Comunicação, empatia e trabalho em equipe (CS2/CS5)", "", ""],
                            ["Autogestão, pontualidade e rodízio de papéis (CS8)", "", ""],
                            ["Ética, segurança em 1º lugar e postura crítica (CS6/CS7)", "", ""],
                            ["Proatividade e resolução de problemas (CS4)", "", ""],
                        ],
                        widths=[3460, 1500, 4400]
                    )
                ),
                dict(
                    titulo="3. Síntese Executiva para Currículo / LinkedIn / Portfólio Profissional",
                    tabela=dict(
                        headers=["Seção do Portfólio Individual", "Redação Final do Aprendiz"],
                        rows=[
                            ["Resumo Profissional (3 linhas com ferramentas e resultados)", ""],
                            ["Principais Projetos & Resultados Quantitativos (Antes × Depois)", ""],
                            ["Competências Técnicas & NRs Dominadas (CBO 7842-05)", ""],
                        ],
                        widths=[3460, 5900]
                    )
                )
            ],
            criticos=["Entregou o Dossiê Operacional completo e auditável dos Blocos 1 a 5.", "Realizou autoavaliação e coavaliação com postura ética e madura (C6)."],
            desejaveis=["Defendeu o Pitch Final com dados concretos e traduziu a trajetória da UC em portfólio profissional."]
        ),
    ]

    for spec in docs:
        write_docx(**spec)


if __name__ == "__main__":
    build_excel_templates()
    build_docx_templates()
    files = sorted(os.listdir(OUT_DIR))
    print(f"Gerados {len(files)} arquivos AVA em {OUT_DIR}:")
    for f in files:
        print(f"  - {f} ({os.path.getsize(os.path.join(OUT_DIR, f))} bytes)")
