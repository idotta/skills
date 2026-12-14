---
name: monappli
description: Use MonAppli (pssolucoes.app.br), PS Soluções' in-house work app, through its REST API. Covers tickets (chamados), boards/cards (Demandas, Kanban), checklists, pages (páginas), spreadsheets, whiteboards, messages (mensagens), notifications, calendar (agenda), hierarchy/workspaces, vaults (cofres), parties (pessoas), members and facilities. Use whenever the user mentions MonAppli, monappli, pssolucoes.app.br, or asks about their tickets, chamados, demandas, cards, boards, mensagens, agenda, páginas or notifications at work.
---

# MonAppli

MonAppli is a React SPA over an ASP.NET API at `https://pssolucoes.app.br/api`. There is no
official API documentation: everything here was recovered from the shipped JS bundle and
checked against live traffic on 2026-12-11. The app is in active development. If a call fails
in a way the reference doesn't explain, the API may have changed since then; see
"When the reference is wrong".

## The CLI

`scripts/monappli` (Python 3 stdlib, no install). It logs in, picks the tenant, caches the
token (~1 h) in `~/.cache/monappli/session.json` and logs in again when the token expires or
the API returns 401. Output is JSON on stdout. On an API error it prints
`{"error": status, "detail": <ProblemDetails>}` to stderr and exits 1.

```bash
M=~/.claude/skills/monappli/scripts/monappli    # or wherever this skill lives
$M whoami                                       # user, tenant, permissions
$M get /tickets/mine -q pageSize=50
$M get /boards --jq 0.id                        # dot path into the result
$M post /boards/cards/{cardId}/comments -d '{"body":"Feito."}'
$M put /boards/cards/{cardId} -d @card.json     # body from a file; "-" reads stdin
$M post /tickets/{id}/resolve -d '{"text":"ok","attachmentIds":[]}' --dry-run
$M upload /tickets/attachments ./print.png      # multipart, field "file"
$M download /boards/cards/{id}/attachments/{attId} -o out.pdf
$M page {pageId}                                # a page's text (see "Pages" below)
$M ops ticket close                             # search the operation catalog
$M tenants                                      # orgs this login can use
```

Credentials: `MONAPPLI_LOGIN` and `MONAPPLI_PASSWORD`, or a two-line file (login, then
password) at `$MONAPPLI_CREDS`, which defaults to `~/.config/monappli/creds`. Set
`MONAPPLI_TENANT` (an id, or part of the organization name) to choose a tenant other than the
first one.

## Rules for agents

- **Read freely, write only when asked.** Everything here is production data that coworkers
  see. Run POST/PUT/PATCH/DELETE only when the user asked for that change. For anything
  destructive or visible to others (delete, archive, close, reject, send a message, share),
  run it with `--dry-run` first and show the user what will be sent.
- Messages and notifications go to real people. Never send test messages.
- Find ids by listing first: `get /boards`, `get /boards/{id}`, `get /ticket-areas`,
  `get /messages/recipients?q=name`, or `get /boards/people?q=name`. Don't guess UUIDs.
- The API's user-facing text (errors, titles, enum labels) is in Portuguese. Report it to the
  user as it is.

## Map of the API

| Area (UI name) | UI route | API prefix | Notes |
|---|---|---|---|
| Home / my tasks | `/app` | `/home`, `/tasks/summary`, `/tasks/completed` | open cards and checklists assigned to me |
| Chamados (tickets) | `/app/org/tickets` | `/tickets`, `/ticket-areas` | service desk with a status workflow; see payloads/tickets-vaults.md |
| Demandas (boards) | `/app/artefatos/demandas/:boardId` | `/boards`, `/boards/cards` | Kanban boards; this is the Jira-like part |
| Checklists | `/app/artefatos/checklists` | `/checklists/templates`, `/checklists/runs` | templates, recurring runs, Gantt view |
| Páginas (pages) | `/app/artefatos/paginas/:pageId` | `/pages` | collaborative docs (Yjs); see payloads/pages-hierarchy.md |
| Planilhas (spreadsheets) | `/app/artefatos/planilhas/:id` | `/spreadsheets` | |
| Whiteboards / quadros | `/app/artefatos/whiteboards/:id` | `/whiteboards` | Excalidraw scenes |
| Anexos (attachment groups) | `/app/artefatos/anexos/:groupId` | `/attachment-groups` | |
| Artifacts linking | — | `/artifacts` | links pages, whiteboards etc. to a board or card |
| Hierarquia | `/app/hierarquia` | `/hierarchy` | workspaces, folders, sharing |
| Mensagens | `/app/mensagens` | `/messages` | DMs and groups; `POST /messages` starts a conversation |
| Notificações | bell icon | `/notifications` | |
| Agenda | `/app/erp/servicos/agenda` | `/calendar` | appointments, batches, blocks |
| Cofres (vaults) | `/app/cofres/:vaultId` | `/vaults` | secrets; `reveal` is audited, so don't call it unless asked |
| Pessoas | `/app/pessoas` | `/parties` | people and companies (client, employee, supplier, partner) |
| Usuários / membros | `/app/usuarios` | `/members` | org admin |
| Instalações | `/app/instalacoes` | `/facilities` | rooms and equipment |

A UI link is `https://pssolucoes.app.br` + the UI route. Give the user links when you mention
a specific item.

## Reference files

Read only what the task needs:

- `reference/catalog.md`: all 441 operations the web client calls, as
  `service.op(params) → METHOD path · body`. Params are minified names: `{e}` in the path is
  the 1st param, `{t}` the 2nd, `{n}` the 3rd. Paths that still contain `${...}` are JS
  template literals; read them literally (e.g. `${n?`complete`:`reopen`}`).
  `$M ops <regex>...` searches it.
- `reference/payloads/*.md`: JSON request bodies for the write operations, traced from the UI
  code, with enums (status, priority, permission values). Grouped as tickets-vaults,
  boards-checklists, pages-hierarchy and messages-calendar.
- `reference/shapes.md`: type skeletons of real responses for the main GET endpoints.

## Conventions

- Auth: `POST /auth/login {login,password}` returns a `selectionToken` and `tenants`. Then
  `POST /auth/select-tenant {tenantId}` (Bearer selectionToken) returns the session with
  `accessToken`, `expiresAt`, `permissions` and `modules`. Send `Authorization: Bearer
  <accessToken>` on every call. There is no refresh token, so log in again when it expires.
  The CLI does all of this.
- Every request also sends `X-Client-Id: <uuid>`, one per client. The server uses it to skip
  echoing realtime events back to their sender.
- IDs are UUIDv7 strings. Calendar dates and due dates are `YYYY-MM-DD`, times are `HH:mm`,
  and timestamps are ISO-8601 UTC.
- Errors are RFC 9110 ProblemDetails: `{type,title,status,detail,traceId}`, plus `errors`
  for validation failures. `detail` is the Portuguese message to show the user.
- Lists differ by area: some return bare arrays (`/boards`, `/pages`), some return
  `{items,total}` (`/tickets/mine`), and some return `{items,nextCursor}`, which you page
  with `cursor=` (messages, notifications).
- Uploads are multipart with the part named `file`. The response's `id` goes into the
  `attachmentIds` of the next call (tickets, messages, card attachments).
- Realtime: SignalR hubs at `/hubs/notifications` and `/hubs/watch` (not under `/api`). You
  don't need them for request/response work.

## Common recipes

```bash
# What's on my plate
$M get /tasks/summary
$M get /tickets/notifications          # tickets grouped: for me / by me / approvals / watching
$M get /notifications/unread-count; $M get /notifications

# Board → lists → cards
$M get /boards                          # pick an id
$M get /boards/{boardId}                # lists, labels, members, cards
$M get /boards/cards/{cardId}           # card + description, subtasks, comments, attachments
$M get /boards/cards/{cardId}/activities
$M post /boards/{boardId}/cards -d '{"listId":"…","title":"…","createArtifacts":{"page":false,"whiteboard":false,"spreadsheet":false,"attachmentGroup":false}}'
$M post /boards/cards/{cardId}/move -d '{"listId":"…","index":2147483647}'   # 2147483647 = append to the end

# Open a ticket
$M get /ticket-areas                    # areaId
$M post /tickets -d '{"areaId":"…","title":"…","description":"…","priority":"Medium","expectedDate":"2026-12-20","attachmentIds":[],"watchers":[]}'

# Send a DM (creates or reuses the conversation)
$M get /messages/recipients -q q=carlos
$M post /messages -d '{"recipientUserIds":["…"],"subject":"…","body":"…","attachmentIds":[]}'
```

## Pages (páginas)

Page bodies are TipTap/ProseMirror documents stored as Yjs CRDT state. The editor saves
them over SignalR (`/hubs/notifications`, `PushPageUpdate`). There is no REST endpoint that
replaces a page's content.

- **Reading:** `$M page {pageId}` returns the text of the newest saved version (the server
  makes automatic versions a few minutes after edits). If the page was edited after that
  version, the command sets `"stale": true`; tell the user. `--html` prints the HTML.
  `GET /pages/{id}` has only a 500-character `previewText`.
- **What works over REST:** creating a page (`POST /pages {name,linkType,linkId}`),
  renaming it, comments, shares, versions, signatures and templates. See
  payloads/pages-hierarchy.md.
- **Editing body text** needs a Yjs client on the SignalR hub. Don't try it. Tell the user it
  isn't supported, or put the text in a comment or a card instead.

Spreadsheets are edited the same way, through SignalR ops or snapshots; the REST API handles
their metadata, shares and comments.

## Whiteboards (quadros): drawing over REST

Whiteboards are Excalidraw 0.18 scenes, and you **can** draw on them over REST (verified
2026-12-11):

- `POST /whiteboards {name, linkType:"None", linkId:null}` creates one. Its UI link is
  `/app/artefatos/whiteboards/{id}`.
- `POST /whiteboards/{id}/elements {clientId:<uuid>, elements:[{elementId, version,
  isDeleted, data:<full Excalidraw element>}]}` upserts elements. The response is
  `{accepted, rejected}`. Send complete elements with every Excalidraw field: id, type,
  x/y/width/height, angle, strokeColor, backgroundColor, fillStyle, strokeWidth,
  strokeStyle, roughness, opacity, groupIds, frameId, index, roundness, seed, version,
  versionNonce, isDeleted, boundElements, updated, link and locked. Lines also need points,
  lastCommittedPoint, start/endBinding and start/endArrowhead. Text also needs text,
  fontSize, fontFamily (5 = Excalifont), textAlign, verticalAlign, containerId,
  originalText, autoResize and lineHeight.
- `GET /whiteboards/{id}/scene` returns the elements in the same envelope, **sorted by
  elementId**.
- **Z-order:** the first load stacks elements in elementId order. Give elements ids that
  sort in drawing order (`cat000…`, `cat001…`) and `index` keys in the same order (`a0`…`a9`,
  `aA`…`aZ`, `aa`…`az`; plain string compare). Otherwise shapes end up hidden behind others.
- **Versions:** an update or delete is accepted only if its `version` is higher than the
  stored one. If someone opens the board, Excalidraw may re-index elements and bump their
  versions. Read the scene first and send `stored version + 1`.
- To delete, send the element with `isDeleted: true` and a higher version.
- `examples/whiteboard_cat.py` builds a full set of valid elements (ellipses, closed
  filled lines, curved lines and text in one group). It prints the `elements` array; add a
  `clientId` before you POST it.

## When the reference is wrong

The bundle changes with each deploy. If an endpoint returns 404 or 405, or rejects a body
that matches the docs:

1. Read the ProblemDetails `errors`/`detail`. Validation messages name the missing field.
2. Re-derive from the live bundle: fetch `https://pssolucoes.app.br/`, find
   `/assets/index-*.js`, and search for the path (e.g. `/tickets/${e}/close`). The service
   objects look like `name:(e,t)=>R(`/path`,{method:`POST`,body:t})`.
3. `python3 -I scripts/build_catalog.py` regenerates `reference/catalog.md` from the live
   bundle. Do this when many calls fail. The payload docs are hand-traced and are not
   regenerated, so say which parts may be out of date.
