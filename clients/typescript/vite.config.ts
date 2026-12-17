import { defineConfig } from "vite-plus";

export default defineConfig({
  fmt: {
    tabWidth: 2,
    sortImports: true,
    jsdoc: true,
    ignorePatterns: ["CHANGELOG.md", "pnpm-workspace.yaml"],
  },
  lint: {
    jsPlugins: [{ name: "vite-plus", specifier: "vite-plus/oxlint-plugin" }],
    rules: {
      "vite-plus/prefer-vite-plus-imports": "error",
    },
    options: { typeAware: true, typeCheck: true },
  },
  test: {
    include: ["**/*.test.ts"],
    // Contract read tests assert the seed counts, so the write test must run after them.
    fileParallelism: false,
  },
  pack: {
    entry: {
      index: "src/index.ts",
      "tanstack-query": "src/tanstack-query.ts",
    },
    dts: true,
    format: ["esm", "cjs"],
  },
});
