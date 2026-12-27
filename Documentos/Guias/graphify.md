# Grafo de código con Graphify

Este repositorio usa [Graphify CLI](https://docs.graphify.com/open-source/quickstart) para mantener un grafo de conocimiento del código en `graphify-out/`. El agente de Grok Build/Cursor está guiado por `.cursor/rules/graphify.mdc` para consultar el grafo antes de explorar el repo con búsquedas amplias.

## Qué va en git y qué queda en local

Siguimos el flujo de equipo descrito en [Share a code graph with your team using git](https://docs.graphify.com/guides/team-workflows):

| En git | Solo local (ignorado) |
|--------|------------------------|
| `graphify-out/graph.json` | Caché AST, `manifest.json`, `GRAPH_REPORT.md`, `graph.html`, carpetas fechadas de backup, etc. |

Reglas en el repo:

- **`.gitignore`**: `graphify-out/*` con excepción `!graphify-out/graph.json`
- **`.gitattributes`**: merge driver `graphify`, `linguist-generated=true`, `-diff`

El resto de `graphify-out/` se regenera en cada máquina con `graphify update` o con los hooks de git.

## Configuración inicial (cada clone)

1. Instalar Graphify (el paquete PyPI es **`graphifyy`**, dos «y»; el comando sigue siendo `graphify`):

   ```bash
   uv tool install graphifyy
   uv tool update-shell   # y abrir terminal nueva
   ```

2. Desde la raíz del repositorio, activar hooks compartidos y merge driver:

   **Windows (PowerShell):**

   ```powershell
   .\scripts\setup-graphify-git.ps1
   ```

   **Linux / macOS / Git Bash:**

   ```sh
   sh scripts/setup-graphify-git.sh
   ```

   Eso hace:

   - `git config --local core.hooksPath .githooks`
   - `graphify hook install` (merge driver + hooks post-merge / post-checkout / post-rewrite)
   - Elimina `post-commit` si Graphify lo creara (en este proyecto el rebuild va en **pre-commit**).

3. Si aún no existe grafo en el clone:

   ```bash
   graphify extract . --code-only
   ```

   Solo código (AST, sin LLM). Luego puedes commitear `graphify-out/graph.json` cuando toque.

## Comportamiento al hacer commit (pre-commit)

El hook `.githooks/pre-commit`:

1. Se salta si `GRAPHIFY_SKIP_HOOK=1` o si estás en medio de rebase/merge.
2. No hace nada si lo único en staging es `graphify-out/graph.json` (evita bucles).
3. Si hay **cambios staged en código u otros archivos** (fuera de `graphify-out/graph.json`):
   - Ejecuta `graphify update .` si ya existe `graph.json`, o `graphify extract . --code-only` en el primer build.
   - Ejecuta `git add graphify-out/graph.json`.

El grafo queda **en el mismo commit** que el código; no hace falta un commit extra después del rebuild.

`PYTHONHASHSEED=0` en el hook para clustering determinista entre máquinas.

## Después de pull / merge / checkout

Los hooks en `.githooks/post-merge`, `post-checkout` y `post-rewrite` (instalados por Graphify) reconstruyen el grafo local cuando cambia el árbol de trabajo. Eso mantiene caché e informes alineados con el `graph.json` versionado; los artefactos locales no se commitean.

## Merge de ramas con `graph.json`

En cada clone debe estar registrado el merge driver (lo hace `setup-graphify-git` vía `graphify hook install`). Git une nodos y aristas de ambas ramas en lugar de conflictos línea a línea. Si falla un merge del grafo, la [guía oficial](https://docs.graphify.com/guides/team-workflows#when-it-goes-wrong) sugiere regenerar:

```bash
rm graphify-out/graph.json
graphify update .
git add graphify-out/graph.json
```

## CI y commits sin Graphify

En pipelines que no tengan `graphify` instalado:

```bash
GRAPHIFY_SKIP_HOOK=1 git commit -m "..."
```

## Comandos útiles

```bash
graphify update .                    # incremental, solo AST (sin coste LLM)
graphify query "autenticación JWT"   # consulta amplia
graphify def NombreClase             # definición (file:line)
graphify callers NombreClase         # quién llama
graphify outline ruta/al/archivo.cs  # símbolos del archivo
graphify hook status                 # estado de hooks y merge driver
```

## Referencias

- [Graphify para Grok Build](https://docs.graphify.com/open-source/agents/cursor)
- [Troubleshooting](https://docs.graphify.com/open-source/troubleshooting)
- Regla del agente: `.cursor/rules/graphify.mdc`