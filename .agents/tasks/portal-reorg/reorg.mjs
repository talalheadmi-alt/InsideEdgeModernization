import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';

const DRY = process.argv.includes('--dry');
const root = process.cwd();
const appDir = path.join(root, 'src', 'app');
const norm = (p) => path.normalize(p);

function walk(d, out = []) {
  for (const e of fs.readdirSync(d, { withFileTypes: true })) {
    const p = path.join(d, e.name);
    if (e.isDirectory()) walk(p, out);
    else if (!e.name.endsWith('.spec.ts')) out.push(p);
  }
  return out;
}
const files = walk(path.join(root, 'src'));

const rel = (p) => path.relative(appDir, p).split(path.sep).join('/');
const groupedSetup = ['warehouses','warehouse-bins','manufacturers','menus','operations','roles','vendors','client-shipping-markup','client-site-lookups','employee-login-activity','employee-phone-numbers','employee-skill-assignment','employee-role-details','role-permissions','role-employee-association'].map((n) => 'pages/setup/' + n);
const groupedDirs = [...groupedSetup, 'pages/setup/automated-reports/client-inventory', 'pages/setup/automated-reports/client-receiving'];

const moveMap = new Map();
for (const f of files) {
  if (!f.startsWith(appDir + path.sep)) continue;
  const r = rel(f);
  const dir = path.posix.dirname(r);
  const base = path.posix.basename(r);
  let target = null;
  if (r === 'pages/setup/setup-form.adapter.ts' || r === 'pages/setup/setup-schema.adapter.ts') target = `pages/setup/adapters/${base}`;
  else if (r === 'pages/setup/setup-list-state.ts') target = `pages/setup/state/${base}`;
  else if (r === 'pages/setup/automated-reports/automated-report.shared.ts') target = `pages/setup/automated-reports/shared/${base}`;
  else if (groupedDirs.includes(dir) || dir === 'pages/profile') {
    let sub = null;
    if (/\.component\.(ts|html)$/.test(base)) sub = 'components';
    else if (/-api\.service\.ts$/.test(base)) sub = 'services';
    else if (/\.models\.ts$/.test(base)) sub = 'models';
    else if (/\.rules\.ts$/.test(base)) sub = 'rules';
    if (sub) target = `${dir}/${sub}/${base}`;
    else if (dir !== 'pages/profile') console.log('UNCLASSIFIED', r);
  } else if (dir.startsWith('pages/profile/')) {
    target = `pages/profile/components/${r.slice('pages/profile/'.length)}`;
  }
  if (target) moveMap.set(f, path.join(appDir, ...target.split('/')));
}
const newPath = (f) => moveMap.get(f) ?? f;

const re = /(['"])(\.{1,2}\/[^'"\n]*)\1/g;
let rewrites = 0, unresolved = 0;
const edits = new Map();
for (const f of files) {
  if (!f.endsWith('.ts')) continue;
  const src = fs.readFileSync(f, 'utf8');
  const oldDir = path.dirname(f), newDir = path.dirname(newPath(f));
  const out = src.replace(re, (m, q, spec) => {
    const base = path.resolve(oldDir, spec);
    let target = null;
    for (const c of [base, base + '.ts', base + '.d.ts', path.join(base, 'index.ts')]) {
      if (fs.existsSync(c) && fs.statSync(c).isFile()) { target = c; break; }
    }
    if (!target) { unresolved++; console.log('UNRESOLVED', path.relative(root, f), spec); return m; }
    const nt = newPath(target);
    if (nt === target && newDir === oldDir) return m;
    let np;
    if (/\.(html|css|scss)$/.test(spec)) np = nt;
    else if (target === base) np = nt;
    else if (target === base + '.ts') np = nt.slice(0, -3);
    else if (target === base + '.d.ts') np = nt.slice(0, -5);
    else np = path.dirname(nt);
    let r = path.relative(newDir, np).split(path.sep).join('/');
    if (r === '') r = '.';
    if (!r.startsWith('.')) r = './' + r;
    if (r === spec) return m;
    rewrites++;
    if (DRY) console.log('REWRITE', path.relative(root, f), spec, '->', r);
    return q + r + q;
  });
  if (out !== src) edits.set(f, out);
}

console.log(`moves: ${moveMap.size}, rewrites: ${rewrites}, unresolved: ${unresolved}`);
if (DRY) {
  for (const [a, b] of moveMap) console.log('MOVE', path.relative(root, a), '->', path.relative(root, b));
  process.exit(0);
}
for (const [f, out] of edits) fs.writeFileSync(f, out);
for (const [a, b] of moveMap) {
  fs.mkdirSync(path.dirname(b), { recursive: true });
  execFileSync('git', ['mv', a, b], { stdio: 'inherit' });
}
console.log('done');
