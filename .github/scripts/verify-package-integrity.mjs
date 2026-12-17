// UPM 包结构与 .meta 完整性校验
//
// 校验内容：
// 1. 所有非隐藏、非 `~` 结尾的文件与目录均存在成对 `.meta` 文件
// 2. 不存在指向缺失目标的悬空 `.meta` 文件
// 3. 每个 `.meta` 均包含合法的 32 位十六进制 `guid:` 且全仓唯一
// 4. `package.json` 与所有 `.asmdef` 均为合法 JSON 且具备必要字段
// 5. `CHANGELOG.md` 包含与 `package.json` 对应的版本段落（`## [<version>]`）
//
// 用法：node .github/scripts/verify-package-integrity.mjs [repoRoot]

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const SKIP_DIRS = new Set(['.git', '.github', '.codex', '.Babel', 'node_modules']);
const GUID_PATTERN = /^guid:\s*([0-9a-fA-F]{32})\s*$/m;

function isUnityIgnoredEntry(name) {
  return name.startsWith('.') || name.endsWith('~') || name === 'cvs';
}

export function verifyPackageIntegrity(repoRoot) {
  const guids = new Map();
  const duplicateGuids = [];
  const invalidGuids = [];
  const missingMeta = [];
  const danglingMeta = [];
  const asmdefFiles = [];
  const invalidJson = [];

  function walk(dir, relBase = '') {
    const entries = fs.readdirSync(dir, { withFileTypes: true });
    const allNames = new Set(entries.map((entry) => entry.name));

    for (const entry of entries) {
      const name = entry.name;
      if (name === '.DS_Store') continue;

      const fullPath = path.join(dir, name);
      const relPath = relBase ? `${relBase}/${name}` : name;

      if (name.endsWith('.meta')) {
        const targetName = name.slice(0, -5);
        if (!allNames.has(targetName)) {
          danglingMeta.push(relPath);
        }
        const metaContent = fs.readFileSync(fullPath, 'utf8');
        const match = metaContent.match(GUID_PATTERN);
        if (!match) {
          invalidGuids.push(relPath);
        } else {
          const guid = match[1].toLowerCase();
          if (guids.has(guid)) {
            duplicateGuids.push({ guid, first: guids.get(guid), duplicate: relPath });
          } else {
            guids.set(guid, relPath);
          }
        }
        continue;
      }

      if (SKIP_DIRS.has(name) || isUnityIgnoredEntry(name)) {
        continue;
      }

      if (!allNames.has(`${name}.meta`)) {
        missingMeta.push(relPath);
      }

      if (entry.isDirectory()) {
        walk(fullPath, relPath);
      } else if (name.endsWith('.asmdef')) {
        asmdefFiles.push({ relPath, fullPath });
      }
    }
  }

  walk(repoRoot);

  // 校验 package.json
  const packageJsonPath = path.join(repoRoot, 'package.json');
  let packageMeta = null;
  let packageJsonError = null;
  try {
    const parsed = JSON.parse(fs.readFileSync(packageJsonPath, 'utf8'));
    const requiredFields = ['name', 'version', 'unity'];
    const missingFields = requiredFields.filter(
      (field) => typeof parsed[field] !== 'string' || parsed[field].trim().length === 0
    );
    if (missingFields.length > 0) {
      packageJsonError = `缺少必要字段: ${missingFields.join(', ')}`;
    } else {
      packageMeta = parsed;
    }
  } catch (error) {
    packageJsonError = error.message;
  }

  // 校验所有 .asmdef
  for (const { relPath, fullPath } of asmdefFiles) {
    try {
      const parsed = JSON.parse(fs.readFileSync(fullPath, 'utf8'));
      if (typeof parsed.name !== 'string' || parsed.name.trim().length === 0) {
        invalidJson.push(`${relPath}: 缺少非空 name 字段`);
      }
    } catch (error) {
      invalidJson.push(`${relPath}: ${error.message}`);
    }
  }

  // 校验 CHANGELOG.md 包含当前 package.json 版本
  let changelogOk = false;
  let changelogEvidence = '';
  const changelogPath = path.join(repoRoot, 'CHANGELOG.md');
  if (!packageMeta) {
    changelogEvidence = 'package.json 无效，跳过版本核对';
  } else if (!fs.existsSync(changelogPath)) {
    changelogEvidence = '缺少 CHANGELOG.md';
  } else {
    const changelogText = fs.readFileSync(changelogPath, 'utf8');
    const escapedVersion = packageMeta.version.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
    const headingRegex = new RegExp(`^##\\s+\\[${escapedVersion}\\]`, 'm');
    changelogOk = headingRegex.test(changelogText);
    changelogEvidence = changelogOk
      ? `包含 ## [${packageMeta.version}]`
      : `未找到 ## [${packageMeta.version}] 章节`;
  }

  const checks = [
    [
      '所有非忽略文件与目录均有成对 .meta',
      missingMeta.length === 0,
      missingMeta.length === 0 ? `已扫描 ${guids.size} 个 GUID` : `缺失: ${missingMeta.join(', ')}`,
    ],
    [
      '不存在悬空 .meta 文件',
      danglingMeta.length === 0,
      danglingMeta.length === 0 ? '0 悬空' : `悬空: ${danglingMeta.join(', ')}`,
    ],
    [
      '所有 .meta 均含合法 32 位十六进制 GUID',
      invalidGuids.length === 0,
      invalidGuids.length === 0 ? '全部合法' : `非法: ${invalidGuids.join(', ')}`,
    ],
    [
      '全仓 .meta GUID 无重复',
      duplicateGuids.length === 0,
      duplicateGuids.length === 0
        ? `${guids.size} 个唯一 GUID`
        : duplicateGuids.map((d) => `${d.guid}(${d.first} vs ${d.duplicate})`).join('; '),
    ],
    [
      'package.json 为合法 JSON 且含必要 UPM 字段',
      packageJsonError === null,
      packageJsonError === null ? `${packageMeta.name}@${packageMeta.version}` : packageJsonError,
    ],
    [
      '所有 .asmdef 为合法 JSON 且含有效 name',
      invalidJson.length === 0,
      invalidJson.length === 0 ? `${asmdefFiles.length} 个 .asmdef 合法` : invalidJson.join('; '),
    ],
    ['CHANGELOG.md 包含当前 package.json 版本记录', changelogOk, changelogEvidence],
  ];

  const failed = checks.filter(([, ok]) => !ok).length;
  return { checks, failed };
}

function runCli() {
  const scriptDir = path.dirname(fileURLToPath(import.meta.url));
  const repoRoot = process.argv[2]
    ? path.resolve(process.argv[2])
    : path.resolve(scriptDir, '../..');

  const { checks, failed } = verifyPackageIntegrity(repoRoot);
  for (const [name, ok, evidence] of checks) {
    console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${evidence ? `   [${evidence}]` : ''}`);
  }
  console.log(`\nRESULT: ${failed ? `${failed} FAILED` : 'ALL_PASS'}`);
  process.exit(failed ? 1 : 0);
}

const isMain = process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) {
  runCli();
}
