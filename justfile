set dotenv-load := false

sample := "samples/ContractApi"
ts := "clients/typescript"

# List available recipes
default:
    @just --list

# ---------------------------------------------------------------------------
# Setup
# ---------------------------------------------------------------------------

# Full bootstrap: dotnet tools/packages, TypeScript deps, git hooks
[group('setup')]
setup: tools restore hooks setup-ts
    @echo "Setup complete. Run 'just test' to verify everything works."

# Restore local dotnet tools (csharpier)
[group('setup')]
tools:
    dotnet tool restore

# Restore NuGet packages
[group('setup')]
restore:
    dotnet restore

# Install lefthook git hooks
[group('setup')]
hooks:
    lefthook install

# Install TypeScript client dependencies
[group('setup')]
setup-ts:
    cd {{ts}} && mise exec -- pnpm install

# Install TypeScript client dependencies when missing (e.g. a new worktree)
[group('setup')]
deps-ts:
    @test -x {{ts}}/node_modules/.bin/vp || (cd {{ts}} && mise exec -- pnpm install --frozen-lockfile)

# ---------------------------------------------------------------------------
# Docs
# ---------------------------------------------------------------------------

# Serve the docs locally with live reload (generates the API reference, installs deps first)
[group('docs')]
docs:
    #!/usr/bin/env bash
    set -euo pipefail
    dotnet build JsonApiToolkit/JsonApiToolkit.csproj -c Release --framework net10.0 -o JsonApiToolkit/bin/docs
    dotnet tool install -g Intility.DotnetApiDocs --version 0.1.5
    dotnet-api-docs --input JsonApiToolkit/bin/docs --output docs/api --strict
    uv venv --allow-existing
    uv pip install -r docs/requirements.txt
    uv run zensical serve

# ---------------------------------------------------------------------------
# Quality
# ---------------------------------------------------------------------------

# Format all code (.NET + TypeScript) in parallel
[group('quality')]
format: deps-ts
    #!/usr/bin/env bash
    set -uo pipefail
    pids=()
    dotnet csharpier format . & pids+=($!)
    (cd {{ts}} && mise exec -- vp fmt) & pids+=($!)
    code=0
    for pid in "${pids[@]}"; do wait "$pid" || code=1; done
    exit $code

# Format .NET only (CSharpier)
[group('quality')]
format-dotnet:
    dotnet csharpier format .

# Format the TypeScript client only (Oxfmt)
[group('quality')]
format-ts: deps-ts
    cd {{ts}} && mise exec -- vp fmt

# Lint and type-check the TypeScript client (Oxlint + tsgo)
[group('quality')]
lint: deps-ts
    cd {{ts}} && mise exec -- vp check --no-fmt

# Type-check and format-check everything, no fixes (.NET + TypeScript) in parallel
[group('quality')]
check: deps-ts
    #!/usr/bin/env bash
    set -uo pipefail
    pids=()
    dotnet csharpier check . & pids+=($!)
    (cd {{ts}} && mise exec -- vp check) & pids+=($!)
    code=0
    for pid in "${pids[@]}"; do wait "$pid" || code=1; done
    exit $code

# Run .NET + TypeScript unit tests in parallel (excludes the contract suite; see test-contract)
[group('quality')]
test: deps-ts
    #!/usr/bin/env bash
    set -uo pipefail
    pids=()
    dotnet test --configuration Release & pids+=($!)
    (cd {{ts}} && mise exec -- vp test src/) & pids+=($!)
    code=0
    for pid in "${pids[@]}"; do wait "$pid" || code=1; done
    exit $code

# .NET tests only (JsonApiToolkit.Tests)
[group('quality')]
test-dotnet:
    dotnet test --configuration Release

# TypeScript client unit tests only
[group('quality')]
test-ts: deps-ts
    cd {{ts}} && mise exec -- vp test src/

# Build the TypeScript client (dist/)
[group('quality')]
build-ts: deps-ts
    cd {{ts}} && mise exec -- vp pack

# Build & run ContractApi (default + all-strict-opt-ins), run the Vitest contract suite, then stop the servers
[group('quality')]
test-contract: deps-ts
    #!/usr/bin/env bash
    set -euo pipefail
    dotnet build {{sample}} --configuration Release --framework net10.0
    ASPNETCORE_URLS=http://localhost:5198 \
        dotnet run --project {{sample}} --configuration Release --framework net10.0 --no-build &
    default_pid=$!
    JSONAPI_STRICT=true ASPNETCORE_URLS=http://localhost:5199 \
        dotnet run --project {{sample}} --configuration Release --framework net10.0 --no-build &
    strict_pid=$!
    trap 'kill $default_pid $strict_pid 2>/dev/null || true' EXIT

    for url in http://localhost:5198/articles http://localhost:5199/articles; do
        timeout 60 bash -c "until curl -sf -o /dev/null $url; do sleep 1; done"
    done

    cd {{ts}} && mise exec -- vp test contract/

# Upgrade Vite+, pnpm and Node for the TypeScript client; Dependabot can't (vite-plus#2356)
[group('quality')]
upgrade-ts:
    cd {{ts}} && mise exec -- pnpm dlx --package=vite-plus@latest vp migrate --no-interactive --no-hooks --no-agent --no-editor
    cd {{ts}} && mise exec -- pnpm self-update 11
    node=$(mise latest node@$(cut -d. -f1 {{ts}}/.node-version)) && echo "$node" > {{ts}}/.node-version

# Regenerate api-types.gen.ts for the ContractApi sample from its [JsonApiResource] types.
# Pass "--check" to verify instead of regenerating (what CI runs).
[group('quality')]
typegen *args:
    #!/usr/bin/env bash
    set -euo pipefail
    dotnet build JsonApiToolkit.TypeGen --configuration Release
    dotnet build {{sample}} --configuration Release --framework net10.0
    dotnet run --project JsonApiToolkit.TypeGen --configuration Release --no-build -- \
        --assembly {{sample}}/bin/Release/net10.0/ContractApi.dll \
        --out {{sample}}/api-types.gen.ts \
        --client-import ../../clients/typescript/src/index.ts {{args}}

# Everything CI runs: format check, unit tests, the contract suite, and typegen drift
[group('quality')]
test-all: check test test-contract (typegen "--check")

# ---------------------------------------------------------------------------
# Clean
# ---------------------------------------------------------------------------

# Remove build artifacts (.NET bin/obj)
[group('clean')]
clean:
    #!/usr/bin/env bash
    set -uo pipefail
    dotnet clean JsonApiToolkit.slnx > /dev/null 2>&1 || true
    find . -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
    echo "Cleaned build artifacts."
