import { readFileSync } from 'node:fs';
import { basename, dirname, extname, join } from 'node:path';

// Restricted JSON parser for objects containing only objects and strings.
// Each key is checked before insertion, including JSON-escaped duplicates.
function readCatalog(path) {
  const source = readFileSync(path, 'utf8').replace(/^\uFEFF/, '');
  const stringToken = /"(?:[^"\\\u0000-\u001f]|\\(?:["\\/bfnrt]|u[0-9a-fA-F]{4}))*"/y;
  const space = /[ \t\r\n]*/y;
  const leaves = new Map();
  let offset = 0;

  function fail(message) {
    throw new Error(path + ' at offset ' + offset + ': ' + message);
  }

  function peek() {
    space.lastIndex = offset;
    space.exec(source);
    offset = space.lastIndex;
    return source[offset];
  }

  function take(token) {
    if (peek() !== token) {
      fail('expected ' + token);
    }
    offset++;
  }

  function readString() {
    peek();
    stringToken.lastIndex = offset;
    const match = stringToken.exec(source);
    if (!match) {
      fail('expected a JSON string');
    }
    offset = stringToken.lastIndex;
    return JSON.parse(match[0]);
  }

  function readObject(prefix) {
    take('{');
    if (peek() === '}') {
      fail('empty catalog object: ' + (prefix || '(root)'));
    }
    const keys = new Set();
    while (true) {
      const segment = readString();
      if (!/^[A-Za-z][A-Za-z0-9]*$/.test(segment)) {
        fail('key must be an ASCII identifier segment: ' + segment);
      }
      const key = prefix ? prefix + '.' + segment : segment;
      if (keys.has(segment)) {
        fail('duplicate key: ' + key);
      }
      keys.add(segment);
      take(':');

      if (peek() === '{') {
        readObject(key);
      } else {
        const value = readString();
        if (!value.trim()) {
          fail('empty string: ' + key);
        }
        leaves.set(key, value);
      }

      if (peek() === '}') {
        take('}');
        return;
      }
      take(',');
    }
  }

  readObject('');
  if (peek() !== undefined) {
    fail('unexpected content after root object');
  }
  return leaves;
}

function placeholders(text, label) {
  const identifiers = new Set();
  for (let i = 0; i < text.length; i++) {
    if (text.startsWith('{{', i) || text.startsWith('}}', i)) {
      i++;
      continue;
    }
    if (text[i] !== '{' && text[i] !== '}') {
      continue;
    }
    const match = text.slice(i).match(/^\{(0|[1-9]\d*)(?:,\s*[+-]?\d+)?(?::[^{}]+)?\}/);
    if (!match) {
      throw new Error(label + ': malformed composite placeholder or unescaped brace');
    }
    identifiers.add(match[1]);
    i += match[0].length - 1;
  }
  return [...identifiers].sort().join(',');
}

try {
  const [basePath, ...locales] = process.argv.slice(2);
  if (!basePath || locales.length === 0 || new Set(locales).size !== locales.length) {
    throw new Error('Usage: node scripts/check-catalogs.mjs <base.json> <locale> [<locale> ...]');
  }
  const extension = extname(basePath);
  if (extension !== '.json') {
    throw new Error('Base catalog must use the .json extension');
  }
  const base = readCatalog(basePath);
  const expectedFormats = new Map(
    [...base].map(([key, value]) => [key, placeholders(value, basePath + ': ' + key)])
  );

  const issues = [];
  for (const locale of locales) {
    if (!/^[A-Za-z]{2,8}(?:-[A-Za-z0-9]{1,8})*$/.test(locale)) {
      throw new Error('Invalid locale identifier: ' + locale);
    }
    const path = join(dirname(basePath), basename(basePath, extension) + '.' + locale + extension);
    const catalog = readCatalog(path);
    for (const [key, expected] of expectedFormats) {
      if (!catalog.has(key)) {
        issues.push(locale + ': missing ' + key);
      } else if (placeholders(catalog.get(key), path + ': ' + key) !== expected) {
        issues.push(locale + ': incompatible placeholders in ' + key);
      }
    }
    for (const key of catalog.keys()) {
      if (!base.has(key)) {
        issues.push(locale + ': unexpected ' + key);
      }
    }
  }
  if (issues.length) {
    throw new Error(issues.join('\n'));
  }
  console.log('Catalogs match: ' + base.size + ' keys across ' + (locales.length + 1) + ' files.');
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
