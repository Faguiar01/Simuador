# Portal Docente SENAI — Cursos, UCs & Mentor JOTA

Arquitetura escalável em **5 níveis** pronta para **GitHub Pages** (100% estática, sem backend obrigatório):

1. `index.html` — Portal das 3 Etapas (**Aprendizagem**, **Técnico**, **Qualificação**)
2. `curso.html` — Página do Curso com módulos e cards das UCs
3. `uc.html` — Página de Apresentação da Unidade Curricular (Objetivo, Capacidades, Conhecimentos, BNCC, Socioemocionais e Recursos)
4. `trilha.html` — Tabuleiro interativo com todos os encontros da UC
5. `encontro.html` — Página individual de cada encontro (com link direto copiável, critérios de avaliação e Prompt do Mentor JOTA)

## Regras de Nomenclatura (para evitar erro 404 no GitHub Pages)
- Use sempre **letras minúsculas**, **sem acentos** e **hífen no lugar de espaços** (ex.: `assistente-producao`, `aprimoramento-profissional.json`).

## Como adicionar um novo curso ou UC
1. Cadastre o curso em `dados/catalogo.json`.
2. Crie a pasta `dados/<etapa>/<id-do-curso>/curso.json` seguindo o modelo de `assistente-producao`.
3. Quando criar a trilha de encontros de uma UC, salve o JSON na mesma pasta e coloque o nome do arquivo no campo `"trilhaArquivo"` dentro de `curso.json`.

## Como testar localmente
- No VS Code, use a extensão **Live Server** clicando com o botão direito em `index.html` > **Open with Live Server**.
