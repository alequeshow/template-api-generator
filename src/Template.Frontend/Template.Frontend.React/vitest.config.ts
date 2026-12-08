import path from "node:path";

import { defineConfig } from "vitest/config";

export default defineConfig({
  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src"),
    },
  },
  test: {
    environment: "jsdom",
    globals: true,
    setupFiles: ["./tests/setup/vitest.setup.ts"],
    include: ["src/**/*.test.ts", "src/**/*.test.tsx", "tests/**/*.test.ts", "tests/**/*.test.tsx"],
    coverage: {
      include: ["app/**/*.{ts,tsx}", "src/**/*.{ts,tsx}", "proxy.ts"],
      reporter: ["text", "json-summary", "lcov"],
      thresholds: {
        lines: 80,
      },
    },
  },
});
