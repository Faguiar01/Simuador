# Guia Prático de Setup & Migração — PraxisVirtual Pro (Unity 6 LTS Personal · R$ 0)

Este guia acompanha a fundação já criada em `unity-praxisvirtual/` para evoluir o simulador do **AIAP 2027** ao padrão visual de realismo industrial (iluminação *Baked GI* com claraboias, operadores *rigged* Mixamo, esteiras PhysX reais e empilhadeira detalhada), **mantendo 100% de compatibilidade `.simlab` v3 SHA-256 com o `docente-auditoria.html`**.

---

## 1. Pré-requisitos 100% Gratuitos
1. **Unity Hub** + **Unity 6 LTS (6000.x)** com módulo **Windows Build Support (IL2CPP/Mono)** (e opcional **WebGL Build Support**) sob licença **Unity Personal (Grátis)**.
2. **Visual Studio Community** ou **VS Code** (extensão *C# Dev Kit*).

---

## 2. Abrir o Projeto em 3 Passos (Dia 1)
1. No **Unity Hub**, clique em **New Project → Universal 3D (URP)** e crie temporariamente em uma pasta auxiliar (ou abra `c:\Projetos\Simuador\unity-praxisvirtual` diretamente via **Add project from disk** após copiar `Packages/manifest.json` e `ProjectSettings/` gerados pelo template URP do Unity 6).
2. No menu **Window → Package Manager** (aba *Unity Registry*), confirme/instale gratuitamente:
   * `ProBuilder` (blockout rápido `68 m × 44 m`)
   * `AI Navigation` (*NavMesh* para Milk Run, Empilhadeira e Operadores)
   * `Cinemachine` + `Input System`
   * `Newtonsoft Json` (`com.unity.nuget.newtonsoft-json`)
   * `Test Framework` (para rodar `SimEngineParityTests.cs` no **Window → General → Test Runner → EditMode**!)
3. Importe gratuitamente da **Unity Asset Store** (*Window → Package Manager → My Assets* — esses packs ficam no `.gitignore` para não sobrecarregar o GitHub/Vercel):
   * **Warehouse Pack (Free) — Low-Poly Warehouse Essentials** *(URP nativo: racks, docas seccionais, luminárias High-Bay LED, paleteira manual, caixas KLT)*
   * **Unity Warehouse** (`Assets/UnityWarehouseSceneHDRP`: *texturas PBR de piso/paredes/painéis CLP, Empilhadeira Forklift, Reachlift, AGV Palletrobot e Worker humanoide animado*)
4. No menu superior do Unity 6, clique em **`PraxisVirtual → 2. Gerar Galpão Realista 68x44m (1 Clique)`** (converte automaticamente os 112 materiais HDRP para URP PBR, cria SSAO/ACES/Reflection Probes e monta a cena jogável!).
   * *Nota Windows 11:* caso o Smart App Control bloqueie DLLs locais do Burst, desmarque **Jobs → Burst → Enable Compilation**.

---

## 3. O Que Já Está Pronto em `Assets/_Project/`
* **`Scripts/Core/` (`PraxisVirtual.Core.asmdef` — C# Puro sem dependência do Unity):**
  * `DeterministicRng.cs` (`xmur3` + `Mulberry32`)
  * `SimModels.cs` e `FactorySimEngine.cs` (Linhas A/B/C, Buffers `0..6`, MTBF/MTTR, Fadiga, OEE `D×P×Q`, Lei de Little, Gargalo, Instrumentação e *Failure Injection*)
  * `CriteriaEvaluator.cs` (Critérios Críticos `C1–C6` + resumo `Antes × Depois`)
  * `SimlabSerializer.cs` (Assinatura **SHA-256 v3 bit-a-bit idêntica** ao `simulador/js/dataEngine.js` e `docente-auditoria.html` + `Telemetria_Turno.csv`)
* **`Scripts/UnityBridge/` (`PraxisVirtual.Unity.asmdef`):**
  * `SimulationRunner.cs` (arraste para um GameObject `SimulationManager` na cena)
  * `ConveyorBeltPhysX.cs` (arraste nos 3 objetos `Linha_A`, `Linha_B`, `Linha_C`)
  * `MilkRunNavAgent.cs` (arraste no Rebocador Milk Run / Empilhadeira com `NavMeshAgent`)
  * `JotaRadioClient.cs` (conecta ao proxy `https://portal-ensino.vercel.app/api/jota` + fallback offline)
* **`StreamingAssets/`:** cópia sincronizada de `cenario.json` e `plant.json`.
* **`Tests/EditMode/SimEngineParityTests.cs`:** rode no *Test Runner* para validar que toda a lógica compila e passa em verde antes de montar a cena!

---

## 4. Checklist do MVP Funcional → Salto Visual AAA (100% Grátis)

### Fase A — MVP Greybox (Semanas 1–2)
- [ ] Montar a planta `68 m × 44 m` em `ProBuilder` seguindo as coordenadas de `StreamingAssets/plant.json`.
- [ ] Adicionar `PlayerArmature` (*Starter Assets Third Person*) no spawn `(-12, 0, -17.6)`.
- [ ] Conectar `SimulationRunner`, 3 `ConveyorBeltPhysX` (`Linha_A`, `Linha_B`, `Linha_C`) e `MilkRunNavAgent` após dar *Bake* no `NavMeshSurface`.
- [ ] Testar exportação `.simlab` v3 (`ExportSimlabToFolder()`) e arrastar o arquivo gerado no `docente-auditoria.html` para ver o selo **`VÁLIDO v3`** acender em verde!

### Fase B — Assets Gratuitos & Iluminação Realista (Semanas 3–5)
- [ ] **Texturas PBR 2K CC0:** baixar em [Poly Haven](https://polyhaven.com/textures) e [AmbientCG](https://ambientcg.com):
  * Concreto epóxi industrial (`Concrete Floor`), aço escovado (`Brushed Metal`), chapa corrugada (`Corrugated Iron`), madeira de palete (`Wood Planks`) e HDRI de galpão industrial (`Warehouse` / `Machine Shop`).
- [ ] **Avatares & Animações Realistas (Mixamo):** baixar em [Mixamo](https://www.mixamo.com) (FBX for Unity, Humanoid Rig) 4 personagens distintos para Fernanda, Helena, Carlos e Roberto + operadores com animações *Idle*, *Walking*, *Carrying Box* e *Pushing*.
- [ ] **Assets Gratuitos Unity Asset Store** (filtrar por `Free` e aplicar `Edit → Rendering → Materials → Convert Selected Built-in Materials to URP`):
  * Racks porta-paletes, caixas de papelão, paletes de madeira, tambores, tubulações/válvulas industriais, paleteira manual e empilhadeira contrabalançada.
- [ ] **Iluminação Cinematográfica de Galpão (URP):**
  * Abrir claraboias no teto + 1 `Directional Light (Mixed)` entrando inclinado;
  * Marcar estrutura fixa como `Contribute GI` → *Window → Rendering → Lighting → Generate Lighting*;
  * Adicionar `Reflection Probe (Box Projection)` por setor + `Global Volume` com `ACES Tonemapping`, `SSAO` e `Bloom` sutil.
- [ ] **Otimização Laboratório Escolar (60 FPS em Intel UHD):**
  * Ativar `Static Batching`, `GPU Instancing` nos materiais de caixas/paletes, `Occlusion Culling` e `LOD Groups` na empilhadeira e avatares;
  * Compilar em **File → Build Profiles → Windows x64** (pasta portátil `.zip` sem precisar de permissão de administrador nos PCs do SENAI).
