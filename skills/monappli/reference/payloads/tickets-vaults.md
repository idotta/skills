# Payloads: tickets + vaults (static analysis of index-DRkQTnLe.js)

All bodies are JSON (`Content-Type: application/json` via R). Dates are plain `YYYY-MM-DD` strings
(from `<input type=date>`; `OE()` = local today as `YYYY-MM-DD`), NOT ISO datetimes. IDs are strings (GUID-like; UI never parses them).
Ticket-action bodies are built by `_re(id,{kind,...rest})`: `kind` is stripped, the rest is the body.
Composer base `S()` = `{text: string|null (trimmed, null if empty), attachmentIds: string[]}`.

## tickets

### POST /ticket-areas   (tickets.createArea; hook dre -> `mutate({id: undefined, input})`)
```json
{ "name": "string (trimmed, required, max 100)",
  "code": "string, exactly 2 letters A-Z uppercase (UI strips accents/non-letters; auto from name initials)",
  "description": "string|null (trimmed, null if empty, max 500)",
  "responsibleUserId": "string (userId, required; from GET /ticket-areas/people)",
  "isActive": true }
```
Traced (component wV). All 5 fields always sent.

### PUT /ticket-areas/{areaId}   (tickets.updateArea)
Same body as create. Traced.

### POST /ticket-areas/{areaId}/team   (addMember)
`{ "userId": "string", "permission": "Read"|"Update" }` (UI default `Read`). Traced.

### PUT /ticket-areas/{areaId}/team/{userId}   (changePermission)
`{ "permission": "Read"|"Update" }`. Traced.

### POST /tickets   (tickets.open; hook hre, component gV)
```json
{ "title": "string (trimmed, required, max 150)",
  "description": "string (trimmed, required, max 4000)",
  "priority": "Low|Medium|High|Urgent",           // default "Medium"
  "expectedDate": "YYYY-MM-DD",                   // required, >= today (client check)
  "attachmentIds": ["string"],                    // ids from POST /tickets/attachments; [] if none
  "areaId": "string (required)",
  "watchers": [ { "userId": "string", "permission": "Comment"|"View" } ] }   // optional list, [] default; max 20 (UI limit)
```
Traced. `watchers` permission values come from component dV (same enum as watcher perms, see Enums).

### PUT /tickets/{id}   (tickets.edit; hook gre; same form gV in edit mode)
```json
{ "title": "string", "description": "string",
  "priority": "Low|Medium|High|Urgent",
  "expectedDate": "YYYY-MM-DD",
  "attachmentIds": ["string"],          // newly uploaded
  "keepAttachmentIds": ["string"] }     // existing Created-event attachments to retain
```
Traced. No areaId/watchers on edit. Only allowed while status=Open (UI text).

### POST /tickets/{id}/delivery   (setDelivery)
`{ "deliveryDate": "YYYY-MM-DD", "text": string|null, "attachmentIds": string[] }` — Traced. Moves Triage -> InProgress. Comment optional.

### POST /tickets/{id}/delivery/reschedule   (rescheduleDelivery)
`{ "deliveryDate": "YYYY-MM-DD" (must differ from current), "text": string (required, justification; client-enforced, "Escreva o motivo"), "attachmentIds": string[] }` — Traced.

### POST /tickets/{id}/approval-request   (requestApproval)
`{ "approverUserId": "string (from GET /ticket-areas/people, excludes self)", "text": string|null, "attachmentIds": string[] }` — Traced. Status -> PendingApproval.

### POST /tickets/{id}/approve   (approve)
`{ "text": string|null, "attachmentIds": string[] }` — Traced.

### POST /tickets/{id}/deny-approval   (denyApproval)
`{ "text": string (required reason, client-enforced), "attachmentIds": string[] }` — Traced.

### POST /tickets/{id}/reject   (reject)
`{ "text": string (required reason, client-enforced), "attachmentIds": string[] }` — Traced.

### POST /tickets/{id}/close-no-feedback   (closeNoFeedback)
`{ "text": string|null, "attachmentIds": string[] }` — Traced. Only after 72h without requester reply (allowedActions gate).

### POST /tickets/{id}/feedback-request   (requestFeedback)
`{ "text": string|null, "attachmentIds": string[] }` — Traced. Status -> PendingUser.

### POST /tickets/{id}/answer   (answer; requester)
`{ "text": string|null, "attachmentIds": string[] }` — Traced.

### POST /tickets/{id}/resolve   (resolve)
`{ "text": string|null, "attachmentIds": string[] }` — Traced.

### POST /tickets/{id}/close   (close = rate and conclude; requester)
`{ "rating": 1..5 (integer, required), "comment": string|null, "attachmentIds": string[] }` — Traced. NOTE `comment` (not `text`) here.

### POST /tickets/{id}/reopen   (reopen; requester)
`{ "text": string (required reason, client-enforced), "attachmentIds": string[] }` — Traced.

### POST /tickets/{id}/comments   (comment)
`{ "text": string|null, "attachmentIds": string[] }` — Traced. Client requires text OR >=1 attachment.

### POST /tickets/{id}/watchers   (addWatchers; hook yre kind `add`)
`{ "watchers": [ { "userId": "string (from GET /ticket-areas/{areaId}/watcher-candidates)", "permission": "Comment"|"View" } ] }` — Traced. UI sends 1 element per call; max 20 watchers per ticket (UI).

### PUT /tickets/{id}/watchers/{userId}   (changeWatcherPermission)
`{ "permission": "Comment"|"View" }` — Traced.

### PUT /tickets/{id}/events/{eventId}   (editEvent; hook xre, component oV)
```json
{ "text": "string|null (trimmed; required non-empty for event types Reopened, ApprovalDenied, DeliveryRescheduled, Rejected; Commented needs text or an attachment; max 4000)",
  "keepAttachmentIds": ["string"],      // existing attachments retained
  "attachmentIds": ["string"] }         // newly uploaded
```
Traced.

### Bodyless writes (for completeness)
`DELETE /ticket-areas/{id}/team/{userId}`, `DELETE /tickets/{id}/watchers/{userId}`, `POST /tickets/{id}/watchers/leave` — no body.

### POST /tickets/attachments   (uploadAttachment)
multipart/form-data, single part named `file` (`FormData.append("file", file)`, no explicit filename arg, so browser File name). Called once per file immediately on pick (not on submit). Response object `attachment` is stored; UI uses `attachment.id` -> collected into `attachmentIds` (string[]) in later JSON bodies. Constraints from `GET /tickets/attachment-settings` (`maxAttachmentsPerMessage`, per-kind `allowed`/`extensions`/`maxSizeBytes`); empty files rejected client-side. Traced. Download: `GET /tickets/{ticketId}/attachments/{attachmentId}`.

## vaults

### POST /vaults   (create; hook pH `mutate({name, description})`)
`{ "name": string (trimmed, required), "description": string|null (trimmed; null if empty) }` — Traced (component PU).

### PUT /vaults/{id}   (update; hook mH)
`{ "name": string (trimmed), "description": string|null (passes through the vault's current description unchanged on rename) }` — Traced.

### POST /vaults/{id}/archive, POST /vaults/{id}/restore, POST /vaults/lock
No body (archive vs restore chosen by hook hH boolean).

### POST /vaults/{id}/members   (addMember)
`{ "userId": string (from GET /vaults/people), "role": "Read"|"Edit"|"Owner" }` — default `Read`. Traced.

### PATCH /vaults/{id}/members/{userId}   (changeRole)
`{ "role": "Read"|"Edit"|"Owner" }` — Traced.

### POST /vaults/{id}/items   (createItem)  and  PUT /vaults/{id}/items/{itemId}   (updateItem)
Same builder `Le()` in component cU (hook yH `mutate({itemId?, input})`):
```json
{ "kind": "Site|Email|Wifi|Server|Bank|Document|Other",
  "category": "Corporate|Client|Personal",
  "name": "string (trimmed, required, max 150)",
  "url": "string|null (max 500; null unless kind != Document)",
  "validUntil": "YYYY-MM-DD|null",
  "markedExpired": false,
  "email": "string|null (max 256; null if kind==Document)",
  "username": "string|null (max 200; null if kind==Document)",
  "password": "string|null (max 500)",
  "secondaryLabel": "string|null (max 60; e.g. Token, PIN, ...)",
  "secondarySecret": "string|null (max 500)",
  "notes": "string|null (max 4000)",
  "responsibleUserId": "string|null (default: current user)",
  "restricted": false,
  "allowedUserIds": ["string"] }          // [] unless restricted; when restricted = selected users + all vault Owners (deduped)
```
Secret semantics (traced, `F()` + ternaries): field not touched on edit -> `null` = keep existing; touched -> new string; `""` (empty string) on `password`/`secondarySecret` = clear it (sent when editing an item that has one and the kind is non-Document, or secondary disabled). On create: value or null. For kind=Document, `password`/`secondarySecret`: `""` if item had one else `null`. Notes: untouched edit -> null; no explicit clear path seen.
Traced.

### POST /vaults/{id}/items/{itemId}/reveal   (reveal)
`{ "field": "Password"|"Secondary"|"Notes", "purpose": "Reveal"|"Copy" }` — Traced. Response `{ value }`. Requires prior unlock.

### POST /vaults/{id}/items/{itemId}/documents   (uploadDocument)
multipart/form-data, part `file` with explicit filename (`append("file", file, file.name)`). Client limit 10 MB; accept `application/pdf,image/jpeg,image/png,image/gif,image/webp`. For new items the files are uploaded after the item POST succeeds (using returned `id`), sequentially. Traced.

### POST /vaults/unlock
`{ "password": string }` — account password; response `{ expiresAt }`. Traced.

### POST /vaults/orphans/{vaultId}/transfer
`{ "newOwnerUserId": string (from GET /vaults/people) }` — Traced.

### Bodyless writes
`DELETE /vaults/{id}/members/{userId}`, `DELETE /vaults/{id}/items/{itemId}`, `DELETE /vaults/{id}/items/{itemId}/documents/{docId}`.

## Enums

- Ticket status (CE map keys): `Open`, `Triage`, `PendingApproval`, `InProgress`, `PendingUser`, `Resolved`, `Closed`, `ApprovalDenied`, `ClosedWithoutRating`, `Rejected`, `ClosedNoFeedback`.
- Ticket priority (Cre): `Low`, `Medium`, `High`, `Urgent`.
- Area team permission (IB/TE): `Read`, `Update`.
- Ticket watcher permission (sV/DE): `Comment`, `View` (UI order Comment, View; default `Comment`).
- Ticket `allowedActions` strings seen (gate buttons, from ticket detail): `comment`, `setDelivery`, `rescheduleDelivery`, `requestFeedback`, `requestApproval`, `approve`, `denyApproval`, `reject`, `closeNoFeedback`, `answer`, `resolve`, `close`, `reopen`, `manageWatchers` (list may be incomplete).
- Ticket event types (Tre): `Created`, `Edited`, `Read`, `DeliverySet`, `DeliveryRescheduled`, `FeedbackRequested`, `Answered`, `Resolved`, `Reopened`, `Closed`, `Commented`, `ApprovalRequested`, `Approved`, `ApprovalDenied`, `AutoClosed`, `WatcherAdded`, `WatcherPermissionChanged`, `WatcherRemoved`, `WatcherLeft`, `Rejected`, `ClosedNoFeedback`.
- `addedBySide` on watchers: `Requester`, `Team`-like (only `Requester` literal seen; other value unknown).
- Ticket my-role (EE): `Responsible`, `MemberUpdate`, `MemberRead`.
- Dashboard period default `30d` (other values not enumerated here).
- Area code: 2 letters; ticket number format `TKT-{CODE}-00001`. Limits: title 150, description/text 4000, area name 100, area description 500, watchers max 20, auto-close 72h.
- Vault member role (kH): `Read`, `Edit`, `Owner` (UI labels Leitura/Edição/Dono; vault `myRole` same set).
- Vault item kind (jH): `Site`, `Email`, `Wifi`, `Server`, `Bank`, `Document`, `Other`.
- Vault item category (NH): `Corporate`, `Client`, `Personal`.
- Vault reveal field: `Password`, `Secondary`, `Notes`; purpose: `Reveal`, `Copy`.
- Vault audit actions (LH): `Revealed`, `Copied`, `DocumentDownloaded`, `ItemCreated`, `ItemUpdated`, `ItemDeleted`, `MemberAdded`, `MemberRoleChanged`, `MemberRemoved`, `OwnershipTransferred`, `VaultCreated`, `VaultArchived`, `VaultRestored`. Audit paging: page 1-based, pageSize 50.
- Secondary label suggestions (free text): Token, PIN, Senha de transação, Assinatura eletrônica, Código de recuperação.

## Unknowns
- Exact server validation / error codes; whether server rejects extra/missing keys.
- Shape of the upload response beyond `.id` (also used: fileName/size likely); `addedBySide` full enum; full allowedActions list.
