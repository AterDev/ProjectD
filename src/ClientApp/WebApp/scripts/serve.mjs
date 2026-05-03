import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const __filename = fileURLToPath(import.meta.url);
const __dirname = dirname(__filename);
const workspaceRoot = join(__dirname, '..');
const ngCli = join(workspaceRoot, 'node_modules', '@angular', 'cli', 'bin', 'ng.js');
const port = process.env.PORT || '4200';

const child = spawn(
  process.execPath,
  [
    ngCli,
    'serve',
    '--proxy-config',
    'proxy.conf.cjs',
    '--host',
    '0.0.0.0',
    '--port',
    port,
  ],
  {
    cwd: workspaceRoot,
    stdio: 'inherit',
    env: process.env,
  }
);

child.on('exit', (code, signal) => {
  if (signal) {
    process.kill(process.pid, signal);
    return;
  }

  process.exit(code ?? 0);
});
