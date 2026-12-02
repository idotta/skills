import { createHash, randomUUID } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { createReadStream } from 'node:fs';
import { link, readFile, readdir, unlink, writeFile } from 'node:fs/promises';
import { join, resolve } from 'node:path';

const filename = 'artifact-manifest.json';

async function inventory(root, directory = '') {
  const files = [];
  for (const entry of await readdir(join(root, directory), { withFileTypes: true })) {
    const relative = directory ? directory + '/' + entry.name : entry.name;
    if (relative === filename) continue;
    if (entry.isDirectory()) {
      files.push(...await inventory(root, relative));
    } else if (entry.isFile()) {
      const digest = createHash('sha256');
      for await (const chunk of createReadStream(join(root, relative))) digest.update(chunk);
      files.push({ path: relative, sha256: digest.digest('hex') });
    } else {
      throw new Error('Unexpected non-regular entry: ' + relative);
    }
  }
  return files.sort((a, b) => a.path < b.path ? -1 : a.path > b.path ? 1 : 0);
}

function git(args) {
  return execFileSync('git', args, { encoding: 'utf8' }).trim();
}

async function main() {
  const [command, directory, expectedCommit, channel, version, runtime] = process.argv.slice(2);
  if (!directory || !/^[a-f0-9]{40}(?:[a-f0-9]{24})?$/.test(expectedCommit ?? '')) {
    throw new Error('Use create <payload> <full-commit> <QA|Production> <version> <RID>, or verify <payload> <full-commit> <manifest-sha256>.');
  }
  const root = resolve(directory);
  const path = join(root, filename);
  if (command === 'verify') {
    const expectedHash = process.argv[5];
    const bytes = await readFile(path);
    const hash = createHash('sha256').update(bytes).digest('hex');
    if (!/^[a-f0-9]{64}$/i.test(expectedHash ?? '') || hash !== expectedHash.toLowerCase()) {
      throw new Error('Manifest digest differs from the independently recorded build digest.');
    }
    const saved = JSON.parse(bytes.toString('utf8'));
    if (saved.commit !== expectedCommit || saved.schema !== 1 ||
        JSON.stringify(saved.files) !== JSON.stringify(await inventory(root))) {
      throw new Error('Commit or payload inventory mismatch.');
    }
    console.log('Verified ' + saved.channel + ' ' + saved.version + ' at ' + saved.commit);
    return;
  }
  if (command !== 'create' || !['QA', 'Production'].includes(channel) || !version || !runtime) {
    throw new Error('Supply a channel, version and runtime when creating the manifest.');
  }
  const commit = git(['rev-parse', 'HEAD']);
  if (commit !== expectedCommit) throw new Error('Build commit differs from current checkout.');
  const dirty = Boolean(git(['status', '--porcelain=v1', '--untracked-files=normal']));
  if (dirty && channel === 'Production') throw new Error('Production build requires a clean source tree.');
  const files = await inventory(root);
  if (!files.length) throw new Error('Payload is empty.');
  const manifest = { schema: 1, commit, dirty, channel, version, runtime,
    sdk: execFileSync('dotnet', ['--version'], { encoding: 'utf8' }).trim(),
    createdUtc: new Date().toISOString(), files };
  const temporary = join(root, '.manifest-' + randomUUID());
  await writeFile(temporary, JSON.stringify(manifest, null, 2) + '\n', { flag: 'wx' });
  try {
    // Atomic create-if-absent on the local staging volume. Published identities are immutable.
    await link(temporary, path);
    console.log(JSON.stringify({ commit, channel, version, runtime, dirty,
      manifestSha256: createHash('sha256').update(await readFile(path)).digest('hex') }));
  } finally {
    await unlink(temporary);
  }
}

main().catch(error => {
  console.error(error.message);
  process.exitCode = 1;
});
