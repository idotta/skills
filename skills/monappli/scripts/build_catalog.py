#!/usr/bin/env python3
"""Regenerate reference/catalog.md from the live MonAppli web bundle.

    python3 -I build_catalog.py [--url https://pssolucoes.app.br] [--out ../reference/catalog.md]

The bundle is minified and its identifiers change with every deploy, so this script finds
the API client's request helpers by what they do, then reads every service object
(`name:(args)=>helper(`/path`,{method,body})`) in the main chunk. The bundle is only read,
never executed.
"""
import argparse
import collections
import re
import urllib.request
from pathlib import Path


def fetch(url):
    with urllib.request.urlopen(url, timeout=60) as r:
        return r.read().decode("utf-8", "replace")


def scan_tpl(s, i):
    i += 1
    while s[i] != "`":
        if s[i] == "\\":
            i += 2
            continue
        if s[i] == "$" and s[i + 1] == "{":
            i += 2
            d = 0
            while True:
                c = s[i]
                if c == "`":
                    i = scan_tpl(s, i)
                    continue
                if c in "\"'":
                    i = scan_str(s, i)
                    continue
                if c == "{":
                    d += 1
                elif c == "}":
                    if d == 0:
                        break
                    d -= 1
                i += 1
        i += 1
    return i + 1


def scan_str(s, i):
    q = s[i]
    i += 1
    while s[i] != q:
        i += 2 if s[i] == "\\" else 1
    return i + 1


def scan(s, i, stop_comma=True):
    """End index (exclusive) of the expression at i: stops at a top-level ',' or closer."""
    d = 0
    while i < len(s):
        c = s[i]
        if c == "`":
            i = scan_tpl(s, i)
            continue
        if c in "\"'":
            i = scan_str(s, i)
            continue
        if c in "([{":
            d += 1
        elif c in ")]}":
            if d == 0:
                return i
            d -= 1
        elif c == "," and d == 0 and stop_comma:
            return i
        i += 1
    return i


def block_end(s, i):
    """s[i] is an opener; return the index of its closer."""
    return scan(s, i + 1, stop_comma=False)


def split_top(s):
    parts, i = [], 0
    while i < len(s):
        j = scan(s, i)
        parts.append(s[i:j])
        i = j + 1
    return parts


def client_helpers(base, index_js):
    """Map local helper names in the main chunk to json/upload/blob/download."""
    m = re.search(r'import\{([^}]*)\}from"\./(client-[\w-]+\.js)"', index_js)
    imports = dict(reversed(p.split(" as ")) for p in m.group(1).split(",") if " as " in p)
    client = fetch(f"{base}/assets/{m.group(2)}")
    exports = dict(p.split(" as ")[::-1] for p in re.search(r"export\{([^}]*)\}", client).group(1).split(","))
    kinds = {}
    for fn in re.finditer(r"async function ([\w$]+)\(", client):
        open_brace = client.index("{", block_end(client, fn.end() - 1))
        body = client[fn.end():block_end(client, open_brace) + 1]
        name = fn.group(1)
        if "XMLHttpRequest" in body:
            kinds[name] = "upload"
        elif "status!==204" in body and ".json()" in body:
            kinds[name] = "json"
        elif "Content-Disposition" in body:
            kinds[name] = "download"
        elif re.match(r"[^{]*\{return\(await [\w$]+\([\w$]+,\{\}\)\)\.blob\(\)\}", body):
            kinds[name] = "blob"
    out = {}
    for local, exported in imports.items():
        inner = exports.get(exported)
        if inner in kinds:
            out[local] = kinds[inner]
    return out


def service_ops(src, helpers):
    # option builders with a fixed method, e.g. nM=e=>({method:`POST`,body:e})
    fixed_helpers = dict(re.findall(r"(?<![\w$])([\w$]+)=(?:\([\w$,]*\)|[\w$]+)=>\(\{method:`(\w+)`", src))
    call_re = re.compile(r"(?<![\w$.])(" + "|".join(re.escape(h) for h in helpers) + r")\(")
    ops = []
    for m in re.finditer(r"(?:var |let |const |,)([\w$]+)=\{(?=[\w$]+:(?:\([^)]*\)|[\w$]+)=>)", src):
        start = m.end() - 1
        body = src[start:block_end(src, start) + 1]
        if not call_re.search(body):
            continue
        for member in split_top(body[1:-1]):
            mm = re.match(r"([\w$]+):(\([^)]*\)|[\w$]+)=>(.*)$", member, re.S)
            if not mm:
                continue
            name, params, impl = mm.groups()
            cm = call_re.search(impl)
            if not cm:
                continue
            kind = helpers[cm.group(1)]
            path = impl[cm.end():scan(impl, cm.end())]
            fixed = None
            after = impl[cm.end() + len(path):]
            fm = re.match(r",([\w$]+)\(", after)
            if fm and fm.group(1) in fixed_helpers:
                fixed = fixed_helpers[fm.group(1)]
                arg_start = cm.end() + len(path) + fm.end()
                arg = impl[arg_start:scan(impl, arg_start)]
            meth = (fixed and re.match(r"(.*)", fixed)) or re.search(r"method:[`\"'](\w+)", impl) or \
                re.search(r"(?<![\w$])[\w$]+\(`(GET|POST|PUT|PATCH|DELETE)`", impl)
            method = meth.group(1) if meth else ("POST" if kind == "upload" else "GET")
            payload = None
            if fixed:
                payload = arg or None
            bm = None if fixed else re.search(r"\(`(?:POST|PUT|PATCH|DELETE)`,", impl) or re.search(r"method:`\w+`,body:", impl)
            if bm:
                st = bm.end()
                if impl[st:st + 1] == "{":
                    payload = impl[st:block_end(impl, st) + 1]
                else:
                    w = re.match(r"[\w$]+", impl[st:])
                    payload = w.group(0) if w else None
            ops.append(dict(obj=m.group(1), op=name, params=params.strip("()"), method=method, kind=kind,
                            path=path, body=payload, form="FormData" in impl or "form:" in impl))
    return ops


def clean_path(p, consts):
    t = re.fullmatch(r"[\w$]+\?`([^`]*)`:`([^`]*)`", p)
    if t:
        return f"{clean_path('`' + t.group(2) + '`', consts)}  (or with optional arg: {clean_path('`' + t.group(1) + '`', consts)})"
    if p in consts:
        return consts[p]
    p = p.strip("`\"")
    for k, v in consts.items():
        p = p.replace("${" + k + "}", v)
    p = re.sub(r"\$\{encodeURIComponent\(([\w$]+)\)\}", r"{\1}", p)
    p = re.sub(r"\$\{([\w$]+)\}", r"{\1}", p)
    return p


def service_name(ops, consts):
    segs = collections.Counter()
    for o in ops:
        p = clean_path(o["path"], consts)
        s = [x for x in p.split("?")[0].split("/") if x]
        if s:
            segs[s[0]] += 1
    return segs.most_common(1)[0][0] if segs else ops[0]["obj"]


def render(ops, consts, base):
    groups = collections.OrderedDict()
    for o in ops:
        groups.setdefault(o["obj"], []).append(o)
    names = {obj: service_name(g, consts) for obj, g in groups.items()}
    dupes = collections.Counter(names.values())
    for obj, g in groups.items():
        if dupes[names[obj]] > 1:  # e.g. pages / pages.templates / pages.signatures
            second = collections.Counter()
            for o in g:
                s = [x for x in clean_path(o["path"], consts).split("?")[0].split("/") if x]
                second[s[1] if len(s) > 1 and not s[1].startswith("{") else s[2] if len(s) > 2 and not s[2].startswith("{") else ""] += 1
            top = second.most_common(1)[0][0]
            if top and second[top] > len(g) / 2:
                names[obj] = f"{names[obj]}.{top}"
    lines = ["# MonAppli API operation catalog", "",
             f"Generated by scripts/build_catalog.py from the web bundle at {base}. Paths are relative to `{base}/api`.",
             "Format: `service.op(params)` → `METHOD path` · body. Params are minified positional names: `{e}` in a path is "
             "the 1st param, `{t}` the 2nd, `{n}` the 3rd, `{r}` the 4th. Paths still containing `${...}` are JS template "
             "literals; read them literally. `body t` means the whole param is sent as JSON; see reference/payloads/.", ""]
    for obj, g in groups.items():
        lines += ["", f"## {names[obj]}", ""]
        for o in g:
            extra = f" · body `{o['body']}`" if o["body"] else ""
            if o["form"] or o["kind"] == "upload":
                extra += " · multipart `file`"
            if o["kind"] in ("blob", "download"):
                extra += " · binary response"
            lines.append(f"- `{names[obj]}.{o['op']}({o['params']})` → `{o['method']} {clean_path(o['path'], consts)}`{extra}")
    return "\n".join(lines) + "\n"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--url", default="https://pssolucoes.app.br")
    ap.add_argument("--out", default=str(Path(__file__).resolve().parent.parent / "reference" / "catalog.md"))
    a = ap.parse_args()
    base = a.url.rstrip("/")
    html = fetch(base + "/")
    index_name = re.search(r'src="/assets/(index-[\w-]+\.js)"', html).group(1)
    src = fetch(f"{base}/assets/{index_name}")
    helpers = client_helpers(base, src)
    consts = {k: v for k, v in re.findall(r"(?<![\w$])([\w$]+)=`(/[a-z][\w/-]*)`[,;]", src)}
    ops = service_ops(src, helpers)
    Path(a.out).write_text(render(ops, consts, base))
    print(f"{len(ops)} operations from {index_name} -> {a.out}")


if __name__ == "__main__":
    main()
