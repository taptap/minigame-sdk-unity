import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import test from 'node:test';
import { verifyPackageIntegrity } from '../../.github/scripts/verify-package-integrity.mjs';

function createValidPackageFixture() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'taptap-upm-test-'));
  const writeWithMeta = (relPath, content, guid) => {
    const full = path.join(dir, relPath);
    fs.mkdirSync(path.dirname(full), { recursive: true });
    fs.writeFileSync(full, content);
    fs.writeFileSync(`${full}.meta`, `fileFormatVersion: 2\nguid: ${guid}\n`);
  };
  const mkdirWithMeta = (relPath, guid) => {
    const full = path.join(dir, relPath);
    fs.mkdirSync(full, { recursive: true });
    fs.writeFileSync(`${full}.meta`, `fileFormatVersion: 2\nguid: ${guid}\nfolderAsset: yes\n`);
  };

  writeWithMeta(
    'package.json',
    JSON.stringify({ name: 'com.taptap.minigame', version: '2.0.22', unity: '2019.4' }, null, 2),
    '11111111111111111111111111111111'
  );
  writeWithMeta('CHANGELOG.md', '# Changelog\n\n## [2.0.22] - 2026-12-09\n', '22222222222222222222222222222222');
  mkdirWithMeta('Editor', '33333333333333333333333333333333');
  writeWithMeta('Editor/Test.asmdef', JSON.stringify({ name: 'TapTapMiniGame' }), '44444444444444444444444444444444');
  // Tests~ 应被 Unity 与校验脚本忽略，无需 .meta
  fs.mkdirSync(path.join(dir, 'Tests~'), { recursive: true });
  fs.writeFileSync(path.join(dir, 'Tests~', 'README.md'), 'ignored');
  return dir;
}

test('valid UPM fixture passes all integrity checks', () => {
  const dir = createValidPackageFixture();
  try {
    const result = verifyPackageIntegrity(dir);
    assert.equal(result.failed, 0);
  } finally {
    fs.rmSync(dir, { recursive: true, force: true });
  }
});

test('missing .meta file fails integrity check', () => {
  const dir = createValidPackageFixture();
  try {
    fs.writeFileSync(path.join(dir, 'Editor', 'NoMeta.cs'), 'class A {}');
    const result = verifyPackageIntegrity(dir);
    assert.equal(result.failed, 1);
    assert.match(result.checks[0][2], /Editor\/NoMeta\.cs/);
  } finally {
    fs.rmSync(dir, { recursive: true, force: true });
  }
});

test('dangling .meta file fails integrity check', () => {
  const dir = createValidPackageFixture();
  try {
    fs.writeFileSync(
      path.join(dir, 'Editor', 'Ghost.cs.meta'),
      'fileFormatVersion: 2\nguid: 55555555555555555555555555555555\n'
    );
    const result = verifyPackageIntegrity(dir);
    assert.equal(result.failed, 1);
    assert.match(result.checks[1][2], /Editor\/Ghost\.cs\.meta/);
  } finally {
    fs.rmSync(dir, { recursive: true, force: true });
  }
});

test('duplicate GUID fails integrity check', () => {
  const dir = createValidPackageFixture();
  try {
    fs.writeFileSync(path.join(dir, 'Editor', 'Dup.cs'), 'class Dup {}');
    fs.writeFileSync(
      path.join(dir, 'Editor', 'Dup.cs.meta'),
      'fileFormatVersion: 2\nguid: 44444444444444444444444444444444\n'
    );
    const result = verifyPackageIntegrity(dir);
    assert.equal(result.failed, 1);
    assert.match(result.checks[3][2], /44444444444444444444444444444444/);
  } finally {
    fs.rmSync(dir, { recursive: true, force: true });
  }
});

test('malformed .asmdef JSON fails integrity check', () => {
  const dir = createValidPackageFixture();
  try {
    fs.writeFileSync(path.join(dir, 'Editor', 'Test.asmdef'), '{ invalid json');
    const result = verifyPackageIntegrity(dir);
    assert.equal(result.failed, 1);
    assert.match(result.checks[5][2], /Editor\/Test\.asmdef/);
  } finally {
    fs.rmSync(dir, { recursive: true, force: true });
  }
});

test('missing CHANGELOG version heading fails integrity check', () => {
  const dir = createValidPackageFixture();
  try {
    fs.writeFileSync(path.join(dir, 'CHANGELOG.md'), '# Changelog\n\n## [Unreleased]\n');
    const result = verifyPackageIntegrity(dir);
    assert.equal(result.failed, 1);
    assert.match(result.checks[6][2], /2\.0\.22/);
  } finally {
    fs.rmSync(dir, { recursive: true, force: true });
  }
});
