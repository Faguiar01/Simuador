/* Proxy Serverless do Mentor JOTA (Vercel) — Protege a GEMINI_API_KEY */
async function descobrirModelosTexto(apiKey) {
  const url = `https://generativelanguage.googleapis.com/v1beta/models?key=${encodeURIComponent(apiKey)}`;
  const resp = await fetch(url);
  if (!resp.ok) return [];
  const data = await resp.json();

  const ignorar = ["omni", "audio", "tts", "image", "vision", "embedding", "aqa", "robotics", "computer-use"];

  const lista = (data.models || [])
    .filter(
      (m) =>
        m.name &&
        m.name.includes("gemini") &&
        Array.isArray(m.supportedGenerationMethods) &&
        m.supportedGenerationMethods.includes("generateContent")
    )
    .map((m) => m.name.replace(/^models\//, ""))
    .filter((nome) => !ignorar.some((termo) => nome.toLowerCase().includes(termo)));

  // Prioriza flash-lite e flash padrão (mais rápidos e ideais para sala de aula)
  const lite = lista.filter((n) => n.includes("flash-lite")).sort().reverse();
  const flash = lista.filter((n) => n.includes("flash") && !n.includes("flash-lite")).sort().reverse();
  return [...new Set([...lite, ...flash, ...lista])];
}

module.exports = async function handler(req, res) {
  res.setHeader("Access-Control-Allow-Origin", "*");
  res.setHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
  res.setHeader("Access-Control-Allow-Headers", "Content-Type");

  if (req.method === "OPTIONS") {
    return res.status(200).end();
  }

  const apiKey = (process.env.GEMINI_API_KEY || "").trim();
  const parsedUrl = new URL(req.url || "/", "http://localhost");
  const isTeste = parsedUrl.searchParams.get("teste") === "1";
  const isListar = parsedUrl.searchParams.get("listar") === "1";

  if (req.method === "GET" && isListar) {
    if (!apiKey) return res.status(500).json({ ok: false, error: "Sem GEMINI_API_KEY" });
    const disponiveis = await descobrirModelosTexto(apiKey);
    return res.status(200).json({ ok: true, modelos: disponiveis });
  }

  if (req.method === "GET" && !isTeste) {
    return res.status(200).json({
      ok: true,
      status: "Mentor JOTA API ativa",
      hasKey: Boolean(apiKey)
    });
  }

  if (req.method !== "POST" && !isTeste) {
    return res.status(405).json({ error: "Método não permitido" });
  }

  if (!apiKey) {
    return res.status(500).json({ error: "GEMINI_API_KEY não configurada na Vercel" });
  }

  try {
    let contents = [];
    let systemPrompt = "Você é o Mentor JOTA do SENAI/SC. Responda em 1 frase curta de teste.";

    if (isTeste) {
      contents = [{ role: "user", parts: [{ text: "Olá Mentor JOTA, confirme se você está online." }] }];
    } else {
      const body = typeof req.body === "string" ? JSON.parse(req.body) : (req.body || {});
      const { historico = [], systemPrompt: sp = "" } = body;
      if (sp) systemPrompt = String(sp);

      for (const m of historico.slice(-12)) {
        const role = m.role === "user" ? "user" : "model";
        const text = String(m.text || "").trim();
        if (!text) continue;
        if (contents.length === 0 && role === "model") continue;

        const last = contents[contents.length - 1];
        if (last && last.role === role) {
          last.parts[0].text += "\n" + text;
        } else {
          contents.push({ role, parts: [{ text }] });
        }
      }
    }

    if (contents.length === 0) {
      return res.status(400).json({ error: "Mensagem vazia" });
    }

    const candidatosIniciais = [
      process.env.GEMINI_MODEL,
      "gemini-3.5-flash-lite",
      "gemini-3.8-flash"
    ].filter(Boolean);

    const tentarModelo = async (modelo) => {
      const url = `https://generativelanguage.googleapis.com/v1beta/models/${modelo}:generateContent?key=${encodeURIComponent(apiKey)}`;
      const upstream = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          systemInstruction: { parts: [{ text: systemPrompt }] },
          contents,
          generationConfig: { temperature: 0.55, maxOutputTokens: 1024 }
        })
      });

      if (!upstream.ok) {
        return { ok: false, status: upstream.status, detail: (await upstream.text()).slice(0, 260) };
      }

      const data = await upstream.json();
      const parts = data?.candidates?.[0]?.content?.parts || [];
      const resposta = parts
        .filter((p) => p && typeof p.text === "string" && !p.thought)
        .map((p) => p.text)
        .join("\n")
        .trim();

      if (resposta) return { ok: true, modelo, resposta };
      return { ok: false, status: 502, detail: "Resposta vazia do modelo" };
    };

    const erros = [];
    const jaTestados = new Set();

    for (const modelo of candidatosIniciais) {
      jaTestados.add(modelo);
      const r = await tentarModelo(modelo);
      if (r.ok) return res.status(200).json(r);
      erros.push({ modelo, status: r.status, detail: r.detail });
    }

    const descobertos = await descobrirModelosTexto(apiKey);
    for (const modelo of descobertos.slice(0, 4)) {
      if (jaTestados.has(modelo)) continue;
      jaTestados.add(modelo);
      const r = await tentarModelo(modelo);
      if (r.ok) return res.status(200).json(r);
      erros.push({ modelo, status: r.status, detail: r.detail });
    }

    return res.status(erros[0]?.status || 500).json({
      ok: false,
      error: "Nenhum modelo respondeu",
      erros
    });
  } catch (err) {
    return res.status(500).json({ ok: false, error: "Erro interno no proxy", detail: err.message });
  }
};