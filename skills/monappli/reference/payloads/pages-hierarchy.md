# MonAppli payloads: pages, pages.signatures, pages.templates, hierarchy, artifacts, attachment-groups, spreadsheets, whiteboards

Sources: `index-DRkQTnLe.js` (services LG, rM, s9, xA, nK, SK, TK, DK) plus lazy chunks in `site/assets/` (`PageEditor-D38kVjEC.js`, `extensions-BG550_De.js`, `SpreadsheetEditor-DEIRRn2k.js`, `WhiteboardRoom-dIk602tE.js`, `client-Bnlu03oF.js`).
Confidence: **traced** = read from the call site or helper. **inferred** = guessed from UI or optimistic-update code; the server was not observed.
Base URL `/api`. Every request sends `X-Client-Id: <crypto.randomUUID() per tab>` and `Authorization: Bearer <accessToken>`. Types: `uuid` = string GUID (v7 style), `iso` = ISO-8601 UTC string, `b64` = standard base64.

## 0. Notes
- `PUT /pages/{id}/spreadsheet-references` is called from the editor (see below).

## 1. Page content: how it works (answers Q1)

- Editor is **TipTap v3 (ProseMirror) with Yjs real-time collaboration** (Collaboration + CollaborationCaret). No HTML or markdown is saved as the document, and **there is no `PUT /pages/{id}`**. It does not use Lexical or BlockNote.
- Y.Doc layout: `Y.XmlFragment` named **`default`** (TipTap Collaboration default field), in y-prosemirror format.
- TipTap node and mark names found:
  - StarterKit: paragraph, heading, bulletList, orderedList, listItem, blockquote, codeBlock, hardBreak, horizontalRule, bold, italic, strike, code, underline, link.
  - Added extensions: highlight (multicolor), textAlign (heading, paragraph), taskList and taskItem (nested), table, tableRow, tableCell, tableHeader (resizable), image, textStyle with color / fontSize / fontFamily / lineHeight / backgroundColor, `small`, `spreadsheetTable` (custom node, `attrs.source.spreadsheetId`), commentHighlights (decoration only).
- Transport is **SignalR on `/hubs/notifications`** (JSON protocol, `accessTokenFactory` = bearer token) plus two REST calls.
- **traced**. Provider class `qr` in PageEditor chunk.

### Hub methods (client to server)
```
invoke  JoinPage(pageId: uuid)                         -> void   (throws if no access)
invoke  PushPageUpdate(pageId: uuid, clientId: uuid, update: b64)   -> void
send    PageAwareness(pageId: uuid, awareness: b64)    (y-protocols awareness update, fire-and-forget)
invoke  LeavePage(pageId: uuid)
```
- `clientId` is the per-tab UUID (same value as the `X-Client-Id` header).
- `update` is a Yjs v1 update (`Y.encodeStateAsUpdate` or a merged diff). Batches are merged with `Y.mergeUpdates`.
- The client caps one batch at 524288 bytes (512 KB). The server limit is unknown.
- Flush runs 100 ms after a local change, with retries at 1/2/5/10 s. After 3 failures it re-joins.

### Hub events (server to client)
```
PageUpdateReceived  {pageId, clientId, update: b64, seq: int}   // ignore if clientId == own
PagePresenceChanged {pageId, participants:[{userId, name, color}]}
PageAwarenessReceived {pageId, userId, awareness: b64}
PageUpdated  {pageId, deleted: bool, actorUserId}               // metadata/comments/signature changed
PageVersionsChanged {pageId}
```

### GET /pages/{id}/content[?afterSeq=n]
Response (**traced** from `applyContent`; field types inferred):
```json
{ "state": "b64 | null",                    // compacted Yjs state (full doc), applied first
  "updates": [ { "data": "b64" , "seq": 0 } ],   // incremental Yjs updates after the state; only `.data` is read by the client
  "lastSeq": 0 }                             // int; pass as afterSeq on rejoin
```
- The client calls it right after `JoinPage`, without `afterSeq` on first load.
- `Y.applyUpdate(doc, update)` is used for state and each update.
- Compaction is requested by the client when `updates.length > 200` or the sum of update bytes `> 2 MiB`.

### POST /pages/{id}/content/compact
```json
{ "state": "b64",            // Y.encodeStateAsUpdate(doc), full doc
  "upToSeq": 123,            // int: the lastSeq the client has applied
  "html": "<p>…</p>",        // editor.getHTML()
  "previewText": "plain text" }   // editor.getText()
```
- 409 means stale (client treats it as "done"). Not sent if `state` is larger than 18874368 bytes.
- Only sent when `canEdit`. **traced**.

### PUT /pages/{id}/preview
```json
{ "html": "string", "previewText": "string" }
```
- Debounced after local edits so list cards show `previewText`. **traced**.

### POST /pages/{id}/images (multipart)
- Form field `file`. Response `{ "url": "string" }`.
- The client then inserts a TipTap node `{type:"image", attrs:{src: url}}`. **traced**.

### PUT /pages/{id}/spreadsheet-references
```json
{ "spreadsheetIds": ["uuid"] }   // sorted, deduped ids found in spreadsheetTable nodes (attrs.source.spreadsheetId)
```
- Sent debounced by the editor when the set of embedded spreadsheets changes. **traced**.

### Writing a page without a browser (inferred recipe)
1. Open the hub, `JoinPage`, then `GET /content` to load state and updates.
2. Build the doc with Yjs plus `y-prosemirror` (`prosemirrorToYXmlFragment`, field `default`) against the TipTap schema above.
3. `PushPageUpdate` with the diff update.
4. Optionally `PUT /preview` and `POST /content/compact`, so lists and exports (`html`) stay current.
- Without step 4 the server only has the Yjs ops. `html` and `previewText` are only supplied by clients.

## 2. Pages (LG)

### POST /pages
```json
{ "name": "string (<=150 chars, UI limit)", "linkType": "None|Board|Card|ChecklistRun", "linkId": "uuid | null" }
```
- A standalone page is `linkType:"None", linkId:null`. **traced** (`LG.create(name,'None',null)`; linked: `LG.create('Página · '+itemName, linkType, linkId)`).
- Response is the page object (see GET /pages/{id}). Fields seen in the list probe: `id, name, linkType, linkId, linkName, linkPath, previewText, createdByUserId, createdByName, isCreator, canEdit, canComment, openCommentCount, shares[{userId,name,permission}], lastEditedAt, lastEditedByName, createdAt, updatedAt, status, hasPendingReopen, isTemplate, createdFromTemplateId, createdFromTemplateName`.
- `GET /pages/{id}` content is not in this response; use `/content`. **traced**.

### GET /pages?q=&status=closed&editable=true
- All params optional (`status=closed` only when asked, `editable=true` only when asked). **traced**.
- Linked: `GET /pages?linkType={enum}&linkId={uuid}`.
- Presence: `GET /pages/presence?ids=a,b,c`.
- People: `GET /pages/people?q=`.

### PATCH /pages/{id}
`{ "name": "string" }`. **traced**.

### PUT /pages/{id}/link
```json
{ "linkType": "None|Board|Card|ChecklistRun", "linkId": "uuid | null" }   // null iff None
```
**traced** (dialog `bX`). Pages in signature or closed state can only be unlinked (`None`).

### POST /pages/{id}/shares
`{ "userId": "uuid", "permission": "Edit|Comment|View" }`. **traced**.

### PUT /pages/{id}/shares/{userId}
`{ "permission": "Edit|Comment|View" }`. **traced**.

### DELETE /pages/{id}/shares/{userId}
No body.

### DELETE /pages/{id}
No body. Blocked by status (PendingSignature / Closed / has signature history) unless admin.

### DELETE /pages/{id}/admin
`{ "confirmName": "string" }`: the page name typed to confirm. **traced** (body on a DELETE).

### PUT /pages/{id}/owner
`{ "newOwnerUserId": "uuid" }`: for orphan pages (`GET /pages/orphans`). **traced**.

## 3. Page comments (pages have no mentions)

Thread shape returned by `GET /pages/{id}/comments?status=all|open|resolved` (**inferred** from optimistic updates and render code):
```json
{ "id": "uuid", "status": "Open|Resolved", "anchorStart": "b64", "anchorEnd": "b64", "quote": "string|null",
  "createdAt": "iso", "resolvedAt": "iso|null", "resolvedByUserId": "uuid|null", "resolvedByName": "string|null",
  "canResolve": true,
  "comments": [ { "id":"uuid", "authorUserId":"uuid", "authorName":"string", "text":"string", "isDeleted":false,
                  "createdAt":"iso", "editedAt":"iso|null", "canEdit":true, "canDelete":true } ] }
```

### POST /pages/{id}/comments (new thread anchored to a text range)
```json
{ "anchorStart": "b64", "anchorEnd": "b64", "quote": "string (selection text, whitespace-collapsed, <=300 chars)",
  "createdAt": "iso", "text": "string (trimmed)" }
```
- `anchorStart` and `anchorEnd` are **Yjs relative positions**. Each is `base64(Y.encodeRelativePosition(absolutePositionToRelativePosition(pmPos, yXmlFragment, mapping)))`.
- They are anchored in the `default` XmlFragment, so they survive concurrent edits. `from < to` is required.
- `createdAt` is spread in from the draft object, so it is sent. The server probably ignores it.
- No mention field. Response is the thread. **traced** (`ai`/`Te` mutate `{...draft, text}`; `Bu` builds the anchors).

### POST /pages/{id}/comments/{threadId}/replies
`{ "text": "string" }`. **traced**. Response is the thread (the client replaces it in cache).

### PATCH /pages/{id}/comments/{threadId}/replies/{commentId}
`{ "text": "string" }`. **traced**.

### DELETE /pages/{id}/comments/{threadId}/replies/{commentId}
No body. Soft-delete: shows as "Comentário removido"; if it was the last one, the thread disappears.

### POST /pages/{id}/comments/{threadId}/resolve  and  /reopen
No body. **traced**.

## 4. Page versions

### POST /pages/{id}/versions
```json
{ "kind": "automatic|leave|named", "name": "string (only for named)",
  "state": "b64", "html": "string", "previewText": "string" }
```
- `automatic` is sent every 30 min while changed (`18e5` ms). `leave` is sent on unload, with `keepalive` if the body is <=61440 bytes. `named` is a user save, also used as "Antes de restaurar a versão N" and "Antes de abrir o modelo X". **traced**.

### PATCH /pages/{id}/versions/{versionId}
`{ "name": "string" }`.

### POST /pages/{id}/versions/{versionId}/restored
```json
{ "state": "b64", "html": "string", "previewText": "string" }   // the doc state after the client applied the restore
```
- The client restores via `editor.setContent(...)` (a normal Yjs update), then registers it. **traced**.

### GET /pages/{id}/versions, GET /pages/{id}/versions/{versionId}, DELETE /pages/{id}/versions/{versionId}
- The version GET returns `{..., state: b64}`. **traced** (`vt(state, schema)` decodes it).

## 5. Page signatures (rM). All POST unless noted

| Op | Body | Notes |
|----|------|-------|
| `POST /pages/{id}/signatures` (request) | `{ "signerIds": ["uuid"], "deadline": "iso \| null", "message": "string \| null", "state": "b64", "contentJson": "string", "contentHtml": "string" }` | `signerIds` is 1..20, and the requester's own id is included if they sign. `deadline` is null for the 72h default, otherwise 1 h to 30 d ahead. `message` is <=500 chars. `contentJson` is `JSON.stringify(editor.getJSON())`, i.e. a ProseMirror JSON doc string. `state` is the Yjs state. The server hashes and freezes this content. Spreadsheet tables are refreshed first. **traced** |
| `POST .../signatures/current/sign` | `{ "password": "string", "accepted": true }` | Password re-entry. **traced** |
| `POST .../current/refuse` | `{ "reason": "string" }` | Document goes back to Draft. **traced** |
| `POST .../current/cancel` | none | **traced** |
| `POST .../current/extend` | `{ "deadline": "iso" }` | Once, at most `yZ` past the current deadline. **traced** |
| `POST .../current/remind` | `{ "userId": "uuid" }` or `{}` | `{}` reminds everyone pending. **traced** |
| `POST .../current/signers` | `{ "userId": "uuid" }` | One call per signer. **traced** |
| `DELETE .../current/signers/{userId}` | none | |
| `POST /pages/{id}/reopen` | `{ "reason": "string" }` | **traced** |
| `POST .../reopen/current/decide` | `{ "allow": bool, "comment": "string \| undefined" }` | **traced** |
| `POST .../reopen/current/cancel` | none | |
| `GET /pages/{id}/signatures`, `/signatures/{requestId}/content`, `/pages/signatures/pending`, `/pages/{id}/closures` | | |

Page `status` enum: `Draft | PendingSignature | Closed`. Signer `status`: `Pending | Signed | Refused | Removed`. Reopen approval `decision`: `Allowed | Denied | (pending)`.

## 6. Page templates (s9)

| Op | Body |
|----|------|
| `POST /pages/templates` | `{ "name": "string", "description": "string \| null" }`; response `{id,...}`; the template is itself a page: `/pages/{id}/content` etc. |
| `PATCH /pages/templates/{id}` | `{ "name": "string", "description": "string \| null" }` |
| `DELETE /pages/templates/{id}` | none |
| `POST /pages/templates/{id}/shares` | `{ "userId": "uuid", "permission": "Use\|Update" }` |
| `PUT /pages/templates/{id}/shares/{userId}` | `{ "permission": "Use\|Update" }` |
| `DELETE /pages/templates/{id}/shares/{userId}` | none |
| `POST /pages/templates/{id}/transfer` | `{ "newOwnerUserId": "uuid" }` |
| `POST /pages/templates/{id}/new-page` | none; creates a page from the template; response is the page |
| `POST /pages/{pageId}/save-as-template` | `{ "name": "string", "description": "string \| null" }`; response is the template |
| `POST /pages/{pageId}/copy-from/{templateId}` | none; replaces the page content server-side and returns the new content, which the client applies (`Vve`). The client first creates a `named` version "Antes de abrir o modelo ..." |

All **traced**. `GET /pages/templates?q=` returns `{createdByMe:[...], sharedWithMe:[...]}`. Template `status` can be `Closed` (signed).

## 7. Artifacts (nK): generic link/unlink for simple artifacts

### POST /artifacts/link
```json
{ "artifactType": "Whiteboard|Page|Spreadsheet|AttachmentGroup", "artifactId": "uuid",
  "linkType": "Board|Card|ChecklistRun", "linkId": "uuid" }
```
**traced**. An artifact has at most one link.

### POST /artifacts/unlink
`{ "artifactType": same enum, "artifactId": "uuid", "delete": bool }`. `delete:true` also deletes the artifact. **traced**.

### GET /artifacts?linkType=&linkId=
Returns `{whiteboards[], pages[], spreadsheets[], attachmentGroups[], pair, canCreate}`.
`GET /artifacts/linkable?linkType=&linkId=` has the same lists.
`GET /artifacts/context?artifactType=&artifactId=`.

## 8. Whiteboards (DK). Excalidraw-based

| Op | Body |
|----|------|
| `POST /whiteboards` | `{ "name": "string (<=100)", "linkType": "None\|Board\|Card\|ChecklistRun", "linkId": "uuid \| null" }` |
| `PATCH /whiteboards/{id}` | `{ "name": "string" }` |
| `PUT /whiteboards/{id}/link` | `{ "linkType": enum, "linkId": "uuid \| null" }` |
| `POST /whiteboards/{id}/shares` | `{ "userId": "uuid", "permission": "Edit\|View" }` |
| `PUT /whiteboards/{id}/shares/{userId}` | `{ "permission": "Edit\|View" }` |
| `PUT /whiteboards/{id}/owner` | `{ "newOwnerUserId": "uuid" }` |
| `POST /whiteboards/{id}/elements` | `{ "clientId": "uuid", "elements": [ { "elementId": "string", "version": int, "isDeleted": bool, "data": <Excalidraw element JSON> } ] }`; response `{ accepted:[{elementId, version}], rejected:[<Excalidraw element>] }`; 409 is tolerated; batches of `PK` elements |
| `GET /whiteboards/{id}/scene[?since=asOf]` | `{ asOf: string, elements: [<Excalidraw element>] }` |
| `POST /whiteboards/{id}/files` (multipart) | fields `fileId` (content hash string) + `file` (blob, filename) |

- Hub: `JoinWhiteboard`, `LeaveWhiteboard`, `MoveCursor`. Events: `ElementsChanged {whiteboardId, clientId, elements}`, `CursorMoved`, `PresenceChanged`, `WhiteboardUpdated`.
- **traced** for element ops. Excalidraw element JSON fields were not enumerated.

## 9. Spreadsheets (TK). Brief

- Editor is a fortune-sheet/luckysheet fork. Persistence is an **ops log over SignalR** plus periodic snapshots.
- Hub: `JoinSpreadsheet(id)` returns `{participants, canEdit, currentSeq}`. `SubmitOps(spreadsheetId, lastSeq:int, clientBatchId:uuid, opsJson:string)` takes `JSON.stringify(ops[])`, each op `{op: string, path: [...], value?...}`. Structural ops are `insertRowCol|deleteRowCol|addSheet|deleteSheet`. Also `UpdateSelection`, `RecheckSpreadsheet`, `LeaveSpreadsheet`.
- Events: `SpreadsheetOpsApplied {spreadsheetId, seq, clientBatchId, ops}`, `SpreadsheetOpsRejected {spreadsheetId, message}`, `SpreadsheetContentReset`, `SpreadsheetPresenceChanged`, `SpreadsheetSelectionChanged`, `SpreadsheetAccessLost`, `SpreadsheetDeleted`, `SpreadsheetCommentThreadChanged`, `SpreadsheetCommentAnchorsChanged`, `SpreadsheetVersionsChanged`, `SpreadsheetRangesChanged`. **traced**.

| Op | Body |
|----|------|
| `POST /spreadsheets` | `{ "name": "string", "description": "string \| null" }` |
| `POST /spreadsheets/linked` | `{ "name": "string (<=150)", "linkType": enum, "linkId": "uuid" }` |
| `PUT /spreadsheets/{id}/name` | `{ "name": "string", "description": "string \| null" }` |
| `PUT /spreadsheets/{id}/link` | `{ "linkType": enum, "linkId": "uuid \| null" }` |
| `PUT /spreadsheets/{id}/shares/{userId}` | `{ "permission": "View\|Comment\|Edit" }` (PUT creates or updates; DELETE removes) |
| `PUT /spreadsheets/{id}/owner` | `{ "newOwnerUserId": "uuid" }` |
| `GET /spreadsheets/{id}/content` | snapshot plus seq (`{snapshot: string, seq: int,...}` inferred) |
| `PUT /spreadsheets/{id}/content` | `{ "snapshot": "string", "expectedVersion": int }` (replace; no UI caller found) |
| `GET /spreadsheets/{id}/ops?after=seq` | `{ batches:[{seq, clientBatchId, kind, ops}], hasMore: bool, compacted: bool }`; a `kind==="Reset"` batch forces reload |
| `PUT /spreadsheets/{id}/snapshot` | `{ "snapshot": "string(JSON of sheets array)", "seq": int }` (every 30 s if changed; `keepalive` on leave if <=60000 chars) |
| `POST /spreadsheets/{id}/versions` | `{ "kind": "automatic\|leave\|named", "name": "string (named)", "snapshot": "string", "seq": int }` |
| `POST /spreadsheets/{id}/versions/{vid}/restore` | `{ "snapshot": "string (current, pre-restore)", "seq": int }` |
| `POST /spreadsheets/{id}/comments` | `{ "sheetId": "string", "startRow": int, "endRow": int, "startCol": int, "endCol": int, "text": "string", "mentions": ["userId"] }` |
| `POST .../comments/{tid}/replies` | `{ "text": "string", "mentions": ["userId"] }` |
| `PATCH .../comments/{tid}/replies/{cid}` | `{ "text": "string", "mentions": ["userId"] }` |
| `POST .../comments/{tid}/resolve` and `/reopen` | none |
| `GET /spreadsheets/{id}/export?scope=all\|sheet\|range&sheetId=&range=` | xlsx blob |
| `POST /spreadsheets/import/analyze` (multipart `file`), `POST /spreadsheets/import` (multipart `file`, `name`) | |
| `GET /spreadsheets/{id}/range?sheetId=&range=[&pageId=]` | values for the page `spreadsheetTable` nodes |

- Spreadsheet comments use mentions: the `text` contains literal `@Name`, and `mentions` is the array of userIds. The response comment has `mentions: [{userId, name}]`. Roster: `GET /spreadsheets/{id}/mentionable`.
- Comment anchor fields are **traced** from the thread sort and select code. The anchor-removed flag is `isAnchorRemoved`.

## 10. Attachment groups (SK)

| Op | Body |
|----|------|
| `POST /attachment-groups` | `{ "name": "string", "description": "string \| null" }` |
| `POST /attachment-groups/linked` | `{ "name": "string (<=150)", "linkType": "Board\|Card\|ChecklistRun", "linkId": "uuid" }` |
| `PUT /attachment-groups/{id}/name` | `{ "name": "string", "description": "string \| null" }` |
| `PUT /attachment-groups/{id}/link` | `{ "linkType": enum, "linkId": "uuid \| null" }` |
| `PUT /attachment-groups/{id}/shares/{userId}` | `{ "permission": "View\|Edit" }` (PUT creates or updates) |
| `POST /attachment-groups/{id}/files` | multipart: `file`, optional `name`, optional `description` |
| `PUT /attachment-groups/{id}/files/{fileId}` | `{ "name": "string", "description": "string \| null" }` |
| `PUT /attachment-groups/{id}/owner` | `{ "newOwnerUserId": "uuid" }` |
| `DELETE /attachment-groups/{id}`, `.../files/{fileId}`, `.../shares/{userId}`, `/orphan` | none |
| `GET .../files/{fileId}/download` and `/view` | binary |

All **traced**.

## 11. Hierarchy (xA)

Tree node `kind`: `Root` (workspace root), `Directory`, `Attachment`, otherwise an item node (has `itemType`). Node fields seen: `id, kind, name, isShared, mountId, attachmentKind, itemType, itemTypeName, itemSubtype`. Tree response: `{workspaces[], rootIds, maxWorkspaces, ...}`, with per-workspace `canReceiveDirectories`.

| Op | Body | Notes |
|----|------|-------|
| `POST /hierarchy/workspaces` | `{}` or `{ "name": "string" }` | Response includes `rootId`. Limit `maxWorkspaces`. **traced** |
| `PUT /hierarchy/workspaces/{rootId}/name` | `{ "name": "string" }` | |
| `PUT /hierarchy/workspaces/order` | `{ "ids": ["rootId"] }` | |
| `POST /hierarchy/workspaces/{id}/archive` and `/unarchive` | none | `hierarchy.setWorkspaceArchived` picks one by its 2nd arg. |
| `POST /hierarchy/workspaces/{id}/leave` | none | |
| `GET /hierarchy/workspaces/{id}/deletion`, `DELETE /hierarchy/workspaces/{id}` | none | |
| `POST /hierarchy/directories` | `{ "parentId": "uuid (root or directory node)", "name": "string" }` | Response `{id, name,...}`. **traced** |
| `PATCH /hierarchy/nodes/{id}` | `{ "name": "string" }` | |
| `POST /hierarchy/nodes/{id}/move` | `{ "parentId": "uuid", "position": int }` plus optional `"name": "string"` | 409 problem on a name conflict has `{conflictName, conflictType, destination}`. The UI retries with `name` set to a new name (suggestion `"<conflictName> (<n>)"`). **traced** |
| `DELETE /hierarchy/nodes/{id}` | none | |
| `POST /hierarchy/items` | `{ "directoryId": "uuid", "itemType": "<see enum>", "itemId": "uuid" }` | Lists an existing artifact in a directory. Response `{id,...}` (node id). **traced** |
| `POST /hierarchy/attachments` | multipart `directoryId`, `file` | |
| `GET /hierarchy/locations?itemType=&itemId=` | | where an item is listed |
| `GET /hierarchy/people?q=`, `/duplicates`, `/invites`, `/orphaned-spaces` | | |
| `POST /hierarchy/nodes/{id}/sharing` | `{ "people": [ { "userId": "uuid", "permission": "Read\|Update" } ] }` | Only the UI path with one person was seen. **traced** |
| `PUT /hierarchy/nodes/{id}/sharing/{userId}` | `{ "permission": "Read\|Update\|None" }` | `None` is offered only when the share is inherited (override to deny). **traced** |
| `DELETE /hierarchy/nodes/{id}/sharing/{userId}` | none | remove |
| `DELETE /hierarchy/nodes/{id}/sharing/{userId}/override` | none | "Voltar a herdar" |
| `POST /hierarchy/nodes/{id}/copy` | `{ "userIds": ["uuid"] }` | Sends an independent copy (invite of kind `copy`). **traced** |
| `GET /hierarchy/nodes/{id}/sharing` | | `{spaceId, isRoot, people[{userId,name,permission,inheritedFrom,canRevert}]}` |
| `POST /hierarchy/invites/shares/{inviteId}/respond` | decline: `{ "accept": false }`; accept: `{ "accept": true, "destinationDirectoryId": "uuid", "localName": "string \| undefined" }` | 409 on a name clash. The client re-asks with `localName`. **traced** |
| `POST /hierarchy/invites/copies/{inviteId}/respond` | same shape as above | **traced** |
| `POST /hierarchy/mounts/{mountId}/leave` | none | |
| `POST /hierarchy/spaces/{id}/stop-sharing` | none | |
| `POST /hierarchy/orphaned-spaces/{id}/reassign` | `{ "newOwnerId": "uuid" }` | |
| `DELETE /hierarchy/orphaned-spaces/{id}` | none | |

Invite object: `{kind: "share"|"copy", id, type: "workspace"|"directory", name, fromName, permission: "Read"|"Update"}`.

## 12. Enums
- Page/whiteboard/spreadsheet/attachment-group `linkType`: `None | Board | Card | ChecklistRun`. The artifacts API link only accepts the last three (`None` means unlink).
- `artifactType`: `Whiteboard | Page | Spreadsheet | AttachmentGroup`.
- Share `permission`:
  - Pages: `Edit | Comment | View`.
  - Spreadsheets: `Edit | Comment | View`.
  - Whiteboards: `Edit | View`.
  - Attachment groups: `Edit | View`.
  - Page templates: `Use | Update` (owner shown as `Owner`; `None` in list labels).
  - Hierarchy nodes: `Read | Update` (`None` as inherited-override only).
- Page `status`: `Draft | PendingSignature | Closed`. Comment thread `status`: `Open | Resolved`; list filter `all|open|resolved`.
- Version `kind`: `automatic | leave | named` (pages and spreadsheets).
- Hierarchy node `kind`: `Root | Directory | Attachment | (item)`. `attachmentKind` / `itemSubtype`: `Audio | Image | Video | Document | Archive | Other`.
- Hierarchy `itemType` values seen in the UI map (lowercase kebab): `page, whiteboard, spreadsheet, board, card, checklist-template, checklist-run, attachment-group, attachment-file, ticket-area, ticket, vault, vault-item`. Which of these `POST /hierarchy/items` accepts is **not known** (server whitelist). `root` and `directory` are node kinds, not addable items.
- Signature signer `status`: `Pending | Signed | Refused | Removed`.

## Unknown / not traced
- Exact server response shape of `GET /pages/{id}/content` (only `state`, `updates[].data`, `lastSeq` are read). `seq` inside updates is inferred.
- Server size limits (client caps batches at 512 KB).
- Excalidraw element JSON and spreadsheet op payloads (`op`/`path`/`value` vocabulary) were not enumerated.
- Hierarchy `itemType` whitelist.
- Whether `POST /pages/{id}/comments` ignores the client `createdAt`.
- Response bodies for most writes (the client mostly uses the returned page or thread object).
