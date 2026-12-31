import { execFileSync, spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { describe, expect, it } from 'vitest';

const FRONTEND_ROOT = path.resolve(import.meta.dirname, '..');
const SCRIPT_PATH = path.join(
  FRONTEND_ROOT,
  'nginx',
  'docker-entrypoint.d',
  '40-runtime-config.sh',
);
const RUNTIME_CONFIG_PATH = path.join(FRONTEND_ROOT, 'src', 'runtimeConfig.ts');
const VITE_ENV_PATH = path.join(FRONTEND_ROOT, 'src', 'vite-env.d.ts');

function extractRuntimeConfigKeys(): string[] {
  const source = fs.readFileSync(RUNTIME_CONFIG_PATH, 'utf8');
  const match = source.match(/RUNTIME_CONFIG_KEYS\s*=\s*\[([\s\S]*?)\]\s*as const/);
  if (!match) throw new Error('RUNTIME_CONFIG_KEYS not found in runtimeConfig.ts');
  return [...match[1].matchAll(/'(VITE_\w+)'/g)].map((m) => m[1]);
}

function hasShellTools(): boolean {
  const shCheck = spawnSync('sh', ['-c', 'command -v awk >/dev/null 2>&1']);
  return shCheck.status === 0;
}

describe('40-runtime-config.sh', () => {
  it('keeps KEYS in parity with RUNTIME_CONFIG_KEYS and vite-env.d.ts', () => {
    const runtimeKeys = extractRuntimeConfigKeys();
    const script = fs.readFileSync(SCRIPT_PATH, 'utf8');
    const keysMatch = script.match(/^KEYS="([^"]+)"/m);
    expect(keysMatch).not.toBeNull();
    const scriptKeys = keysMatch![1].split(/\s+/).filter(Boolean);
    expect(scriptKeys).toEqual(runtimeKeys);

    const viteEnv = fs.readFileSync(VITE_ENV_PATH, 'utf8');
    const viteEnvKeys = [...viteEnv.matchAll(/readonly (VITE_\w+)\?:/g)].map((m) => m[1]);
    expect(viteEnvKeys).toEqual(runtimeKeys);
  });

  it.skipIf(!hasShellTools())(
    'emits escaped config.js with all keys, html-escapes placeholders, and normalizes CSP logo origin',
    () => {
      const tmpRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'cm-rt-'));
      try {
        const runtimeDir = path.join(tmpRoot, 'runtime');
        const htmlDir = path.join(tmpRoot, 'html');
        const confDir = path.join(tmpRoot, 'conf');
        fs.mkdirSync(htmlDir, { recursive: true });
        fs.mkdirSync(confDir, { recursive: true });

        fs.copyFileSync(path.join(FRONTEND_ROOT, 'index.html'), path.join(htmlDir, 'index.html'));
        const initialCsp = `add_header Content-Security-Policy "default-src 'self'; img-src 'self' data:; form-action 'self'" always;\n`;
        fs.writeFileSync(path.join(confDir, 'security-headers.inc'), initialCsp);

        const runtimeKeys = extractRuntimeConfigKeys();
        execFileSync('sh', [SCRIPT_PATH], {
          env: {
            PATH: process.env.PATH,
            RUNTIME_CONFIG_DIR: runtimeDir,
            RUNTIME_HTML_ROOT: htmlDir,
            RUNTIME_NGINX_CONF_DIR: confDir,
            VITE_APP_NAME: 'City & "Hub" <1> \'x\' \\__THEME_COLOR__',
            VITE_LOCALITY_NAME: 'A&B',
            VITE_THEME_PRIMARY_COLOR: 'not-a-hex\\',
            VITE_CURRENCY: '123',
            VITE_APP_LOGO_URL: 'HTTPS://CDN.EXAMPLE.ORG:443/assets/logo.png',
          },
        });

        const configJs = fs.readFileSync(path.join(runtimeDir, 'config.js'), 'utf8');
        expect(configJs).toContain('\\u0026');
        expect(configJs).toContain('\\u003c1\\u003e');
        expect(configJs).toContain('\\"Hub\\"');
        expect(configJs).toContain('\\\\__THEME_COLOR__');
        const jsonMatch = configJs.match(/^window\.__APP_CONFIG__ = ([\s\S]+);\s*$/);
        expect(jsonMatch).not.toBeNull();
        const parsedConfig = JSON.parse(jsonMatch![1]) as Record<string, string>;
        expect(Object.keys(parsedConfig)).toEqual(runtimeKeys);
        expect(parsedConfig.VITE_APP_NAME).toBe('City & "Hub" <1> \'x\' \\__THEME_COLOR__');

        const htmlOut = fs.readFileSync(path.join(runtimeDir, 'index.html'), 'utf8');
        expect(htmlOut).toContain(
          '<title>City &amp; &quot;Hub&quot; &lt;1&gt; &#39;x&#39; \\__THEME_COLOR__</title>',
        );
        expect(htmlOut).toContain('A&amp;B');
        expect(htmlOut).toContain('content="#8c52ff"');
        expect(htmlOut).toContain('"priceCurrency": "USD"');

        const cspOut = fs.readFileSync(path.join(confDir, 'security-headers.inc'), 'utf8');
        expect(cspOut).toContain("img-src 'self' data: https://cdn.example.org;");

        // Idempotent second run
        execFileSync('sh', [SCRIPT_PATH], {
          env: {
            PATH: process.env.PATH,
            RUNTIME_CONFIG_DIR: runtimeDir,
            RUNTIME_HTML_ROOT: htmlDir,
            RUNTIME_NGINX_CONF_DIR: confDir,
            VITE_APP_LOGO_URL: 'https://cdn.example.org/assets/logo.png',
          },
        });
        const cspOut2 = fs.readFileSync(path.join(confDir, 'security-headers.inc'), 'utf8');
        expect(cspOut2.match(/https:\/\/cdn\.example\.org/g)).toHaveLength(1);
      } finally {
        fs.rmSync(tmpRoot, { recursive: true, force: true });
      }
    },
    20_000,
  );

  it.skipIf(!hasShellTools())(
    'leaves CSP unchanged for invalid or malicious VITE_APP_LOGO_URL values',
    () => {
      const tmpRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'cm-rt-bad-'));
      try {
        const runtimeDir = path.join(tmpRoot, 'runtime');
        const htmlDir = path.join(tmpRoot, 'html');
        const confDir = path.join(tmpRoot, 'conf');
        fs.mkdirSync(htmlDir, { recursive: true });
        fs.mkdirSync(confDir, { recursive: true });
        fs.writeFileSync(path.join(htmlDir, 'index.html'), '<title>__APP_NAME__</title>');
        const initialCsp = `add_header Content-Security-Policy "default-src 'self'; img-src 'self' data:; form-action 'self'" always;\n`;

        for (const badLogo of [
          'javascript:alert(1)',
          '/logo.png',
          'https://evil.com; script-src *',
          'https://example.org:99999/logo.png',
        ]) {
          fs.writeFileSync(path.join(confDir, 'security-headers.inc'), initialCsp);
          execFileSync('sh', [SCRIPT_PATH], {
            env: {
              PATH: process.env.PATH,
              RUNTIME_CONFIG_DIR: runtimeDir,
              RUNTIME_HTML_ROOT: htmlDir,
              RUNTIME_NGINX_CONF_DIR: confDir,
              VITE_APP_LOGO_URL: badLogo,
            },
          });
          expect(fs.readFileSync(path.join(confDir, 'security-headers.inc'), 'utf8')).toBe(
            initialCsp,
          );
        }
      } finally {
        fs.rmSync(tmpRoot, { recursive: true, force: true });
      }
    },
    20_000,
  );
});
