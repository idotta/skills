# Boards ("Demandas"), Checklists, Tasks: write payloads

Source: service objects in the bundle (wG=boards, Ij=checklists, oT=tasks), traced to the UI mutate calls. "traced" = UI call site read; "inferred" = service only, no UI caller.
All ids are UUID strings (v7). Date-only fields are `YYYY-MM-DD` strings (local date from `<input type=date>`, helper `dM()`); timestamps in responses are ISO-8601 UTC.
Bodies are JSON via `R(path,{method,body})`. Ops with no body send none.

- `tasks` has no write operations (only `GET /tasks/summary`, `GET /tasks/completed?from&to`).

## Boards

### POST /boards   (create board)
```json
{ "name": "string (trim, 1-100)", "template": "SimpleKanban | ReviewFlow" }
```
`template` = list preset (see Enums). Returns the board detail. Traced.

### PATCH /boards/{boardId}   (rename)
```json
{ "name": "string (trim, 1-100)" }
```
Traced.

### POST /boards/{id}/archive, POST /boards/{id}/restore
No body. Traced.

### DELETE /boards/{id}
```json
{ "confirmName": "string (must equal board name; UI sends the typed text trimmed)" }
```
Traced (cascade-delete dialog; name compared server-side, inferred).

### DELETE /boards/{id}/orphan   and   PUT /boards/{id}/manager
```json
{ "confirmName": "string" }          // removeOrphan
{ "newOwnerUserId": "uuid" }         // transferOrphan (generic transfer dialog, passed as callback)
```
Admin orphan flows. removeOrphan traced; transferOrphan inferred.

### POST /boards/{boardId}/lists   (create list)
```json
{ "name": "string (1-60)", "color": "Gray|Blue|Cyan|Green|Amber|Orange|Red|Purple|Pink",
  "wipLimit": "integer 1-999 | null", "isCompletion": "boolean" }
```
UI "Nova lista" sends all four (default `{name:"",color:"Gray",wipLimit:null,isCompletion:false}`). "Aplicar modelo" sends only `{name,color,isCompletion}` (no wipLimit). Only one completion list per board. Traced.

### PUT /boards/{boardId}/lists/{listId}   (update list)
```json
{ "name": "string", "color": "<Color>", "wipLimit": "int|null", "isCompletion": "boolean (only in edit dialog)" }
```
Colour quick-pick sends `{name,color,wipLimit}` without isCompletion; edit dialog sends the form state including `isCompletion`. Traced.

### POST /boards/{boardId}/lists/{listId}/move
```json
{ "index": 0 }   // integer, zero-based target position among lists (current index +/- 1)
```
Traced.

### PUT /boards/{boardId}/lists/{listId}/completion
```json
{ "isCompletion": true }
```
Only allowed on an empty list that is not index 0 and when no other completion list exists (UI rule). Traced.

### DELETE /boards/{boardId}/lists/{listId}
No body. Only empty lists (archived cards count). Traced.

### POST /boards/{boardId}/members
```json
{ "userId": "uuid", "permission": "Edit | View" }
```
userId comes from `GET /boards/people?q=` (min 2 chars). Traced.

### PUT /boards/{boardId}/members/{userId}
```json
{ "permission": "Edit | View" }
```
Traced. `DELETE /boards/{id}/members/{userId}` has no body (UI's "remove" pseudo-value `"remove"` maps to this call and is never sent as permission).

### POST /boards/{boardId}/labels, PUT /boards/{boardId}/labels/{labelId}, DELETE .../labels/{labelId}
```json
{ "name": "string", "color": "<Color>" }
```
Service only; no UI caller in this bundle (inferred). Colors = same 9 as lists. Labels are only assigned to cards.

### POST /boards/{boardId}/cards   (create card)
```json
{ "listId": "uuid (non-completion list)", "title": "string (trim, <=200)",
  "createArtifacts": { "page": false, "whiteboard": false, "spreadsheet": false, "attachmentGroup": false } }
```
Dialog "Nova demanda" sends all four flags (true only if the user may see that area). Inline "Adicionar demanda" in a list column calls `createCard(boardId,listId,title)` so `createArtifacts` is omitted (undefined). New card goes at the end of the list (no index field). Traced.

### POST /boards/{boardId}/cards/from-message
```json
{ "messageId": "uuid|string (message.messageId)", "listId": "uuid (non-completion)", "index": 0 }
```
`index` = position of drop within list (or list length). 409 = message already has a card. Traced.

### PUT /boards/cards/{cardId}   (update card: title / description / due date)
```json
{ "title": "string", "description": "string (<=10000, \"\" when empty)", "dueDate": "YYYY-MM-DD | null" }
```
Always the full triple: each editor resends the other two fields from current card detail (`card.title`, `detail.description`, `card.dueDate`). No priority/status/assignee fields exist here. Title edit sends trimmed title (UI field limit not seen). Traced (3 call sites).

### POST /boards/cards/{cardId}/move
```json
{ "listId": "uuid", "index": 0 }
```
Drag-and-drop: zero-based index in target list. Dropdown in card detail and the left/right arrow buttons use `index = 2147483647` (append). Response has `outcome: "Completed" | "Reopened" | "PartCompleted" | ...` and `card`. Traced.

### POST /boards/cards/{cardId}/complete-my-part, POST .../reopen-my-part
No body. Response `outcome` `Completed` or other. Traced.

### POST /boards/cards/{cardId}/assignees/{userId}, DELETE same
No body (userId in path; must be a board member with `Edit`). Traced.

### PUT /boards/cards/{cardId}/completion-rule
```json
{ "completionRule": "All | Any" }
```
UI shown only when card has >1 assignee. Traced.

### PUT /boards/cards/{cardId}/labels
```json
{ "labelIds": ["uuid", "..."] }   // full replacement set
```
Traced.

### POST /boards/cards/{cardId}/archive, POST .../restore
No body. Traced.

### POST /boards/cards/{cardId}/subtasks
```json
{ "title": "string (trimmed)" }
```
Traced.

### PUT /boards/cards/{cardId}/subtasks/{subtaskId}
```json
{ "title": "string", "assigneeUserId": "uuid|null", "dueDate": "YYYY-MM-DD|null", "done": "boolean" }
```
Always the full four, merged from the existing subtask. UI only ever changes `title` (rename) or `done` (toggle); `assigneeUserId`/`dueDate` are passed through unchanged (server accepts them; format of dueDate assumed same as card, inferred). Traced.

### POST /boards/cards/{cardId}/subtasks/{subtaskId}/move
```json
{ "index": 0 }   // zero-based new position (dnd-kit arrayMove target index)
```
Traced. `DELETE .../subtasks/{id}` no body.

### POST /boards/cards/{cardId}/comments
```json
{ "body": "string (trim, 1-5000)" }
```
Traced (`wG.addComment` wraps the string in `{body}`).

### PUT /boards/cards/{cardId}/comments/{commentId}
```json
{ "body": "string (trim)" }
```
Own comments only. Traced. `DELETE` same path: no body.

### POST /boards/cards/{cardId}/attachments   (multipart)
`FormData` with a single part `file` = File. No JSON. `DELETE .../attachments/{id}` no body. Traced.

## Checklists

### POST /checklists/templates   (create template)
```json
{ "name": "string (trim, <=100)", "description": null, "type": "OneOff | Recurring",
  "dayCounting": "BusinessDays", "referenceDateLabel": null,
  "onlyAssigneeChecks": true, "enforceDependencies": true, "showGantt": true,
  "recurringRunsCreateBoard": true,
  "recurrence": null }
```
For `Recurring`, `recurrence` = default `{frequency:"Monthly", daysOfWeek:["Monday"], dayOfMonth:1, month:1, startsOn:"<today YYYY-MM-DD>", leadDays:3, weekendRule:"Postpone", endRule:"Never", endDate:null, maxOccurrences:null}`. Traced (the literals above are what the UI sends).

### PUT /checklists/templates/{id}   (update template settings)
```json
{ "name": "string (trim, <=100)", "description": "string|null", "dayCounting": "BusinessDays | CalendarDays",
  "referenceDateLabel": "string|null", "onlyAssigneeChecks": "boolean",
  "enforceDependencies": "boolean", "showGantt": "boolean", "recurringRunsCreateBoard": "boolean" }
```
Sent only when those fields changed (no `type`, no `recurrence`). Traced.

### PUT /checklists/templates/{id}/recurrence
```json
{ "frequency": "Weekly | Monthly | Yearly",
  "daysOfWeek": ["Sunday|Monday|Tuesday|Wednesday|Thursday|Friday|Saturday"],
  "dayOfMonth": "int 1-31 | null (Monthly/Yearly)",
  "month": "int 1-12 | null (Yearly)",
  "startsOn": "YYYY-MM-DD",
  "leadDays": "int 0-365",
  "weekendRule": "Anticipate | Postpone | Keep",
  "endRule": "Never | OnDate | AfterCount",
  "endDate": "YYYY-MM-DD | null (OnDate)",
  "maxOccurrences": "int>=1 | null (AfterCount)" }
```
Whole object resent when anything in it changed; the form keeps unused fields (e.g. `daysOfWeek` stays set when switching to Monthly). Traced.

### POST /checklists/templates/{id}/activate | /deactivate
No body (path chosen by boolean). Traced.

### POST /checklists/templates/{id}/period-occurrence/start
```json
{ "occurrenceDate": "YYYY-MM-DD" }
```
Starts a missed occurrence of a recurring template. 409 = run already exists in period. Traced.

### POST /checklists/templates/{id}/stages
```json
{ "name": "string" }   // UI sends "Etapa N" (N = stages.length+1)
```
Traced. `PUT .../stages/{stageId}` `{ "name": "string" }` (inferred; service only). `POST .../stages/{stageId}/move` `{ "index": 0 }` traced. `POST .../stages/{stageId}/copy` and `DELETE .../stages/{stageId}`: no body.

### POST /checklists/templates/{id}/items   (add item)
```json
{ "stageId": "uuid", "title": "string (trim, <=200)",
  "assigneeUserIds": ["uuid"] ,
  "roleName": null,
  "offsetDays": 0, "offsetFrom": "Start | Dependency",
  "dependsOnItemId": "uuid | null", "durationDays": 1 }
```
Exactly one of `assigneeUserIds` (array, >=1) or `roleName` (string <=60, matches a template role) is set; the other is `null`. `offsetDays` int, range -365..365 when `Start`, 0..365 when `Dependency`. `durationDays` int 1-365. `offsetFrom=Dependency` requires `dependsOnItemId`. Traced.

### PUT /checklists/templates/{id}/items/{itemId}   (update item)
Same body as add item, but `stageId` is `undefined` (omitted from JSON). Traced.

### POST /checklists/templates/{id}/items/{itemId}/move
```json
{ "stageId": "uuid", "index": 0 }
```
Traced (dnd). `DELETE .../items/{itemId}`: no body.

### PUT /checklists/templates/{id}/roles/{roleName}   (roleName URL-encoded)
```json
{ "userIds": ["uuid", "..."] }
```
Sent when the list is non-empty; `DELETE` same path when it is emptied. Traced.

### POST /checklists/templates/{id}/shares, PUT .../shares/{userId}, DELETE .../shares/{userId}
```json
{ "userId": "uuid", "permission": "Use | Update" }   // POST; PUT sends only { "permission": ... }
```
Traced. `POST /checklists/templates/{id}/transfer` `{ "newOwnerUserId": "uuid" }` traced. `DELETE /checklists/templates/{id}` no body.

### POST /checklists/runs   (start run)
```json
{ "templateId": "uuid", "referenceDate": "YYYY-MM-DD (default today)",
  "name": "string|null (null when blank; UI default label is \"<template name> . dd/mm/yyyy\")",
  "roleAssignments": { "<roleName>": ["userId", "..."] },
  "createBoard": true,
  "createArtifacts": { "page": false, "whiteboard": false, "spreadsheet": false, "attachmentGroup": false } }
```
`roleAssignments` only includes roles that have >=1 person (UI blocks start if a role is empty). `createBoard` defaults true. Response is the run (`id`, `boardId`, `items[]`, ...). Traced.

### POST /checklists/runs/{runId}/items/{itemId}/complete | /reopen
No body (path switches on boolean). Traced.

### POST /checklists/runs/{runId}/cancel, POST /checklists/runs/{runId}/board
No body. Traced (`/board` creates the board afterwards for a run that has none).

### PUT /checklists/runs/{runId}/name
```json
{ "name": "string (<=150)" }
```
Traced.

### DELETE /checklists/runs/{runId}
```json
{ "confirmName": "string (run name)" }
```
Traced.

### POST /checklists/runs/{runId}/shares
```json
{ "userId": "uuid" }
```
Read-only share (only permission is `View`, not sent). `DELETE .../shares/{userId}` no body. Traced.

## Tasks
No write operations. `GET /tasks/summary`, `GET /tasks/completed?from=&to=` (query strings only).

## Enums
- Board template (create): `SimpleKanban` (To do/Red, Doing/Amber, Done/Green+completion), `ReviewFlow` (Backlog/Gray, Não iniciado/Red, Iniciado/Amber, Em revisão/Green, Concluída/Blue+completion).
- Colour (lists, labels): `Gray, Blue, Cyan, Green, Amber, Orange, Red, Purple, Pink`.
- Board member permission: `Edit` (can edit cards), `View`. Board list `myPermission` returns the same. Card assignees must be `Edit` members.
- Card completion rule: `All` (all assignees complete their part), `Any` (one is enough).
- Card move `outcome` (response): `Completed`, `Reopened`, `PartCompleted` (others possible).
- Card activity kinds (response): `Created, Moved, Updated, AssigneeAdded, AssigneeRemoved, PartCompleted, PartReopened, Completed, Reopened, Archived, Restored, CompletionRuleChanged, ...`.
- Card fields: no priority or status field; completion = card sits in the `isCompletion` list (or all/any parts done).
- Card sort view params (client-only, not sent): `manual|due|created`, `asc|desc`.
- Checklist template `type`: `OneOff`, `Recurring`.
- `dayCounting`: `BusinessDays`, `CalendarDays`.
- Item `offsetFrom`: `Start` (from reference date / occurrence date), `Dependency` (from due date of the item it depends on).
- Recurrence `frequency`: `Weekly`, `Monthly`, `Yearly`. `weekendRule`: `Anticipate` (to Friday), `Postpone` (to Monday), `Keep`. `endRule`: `Never`, `OnDate`, `AfterCount`. `daysOfWeek`: English day names, Sunday..Saturday.
- Template share permission: `Use` ("Apenas uso"), `Update` ("Pode atualizar"); template `role` in responses: `None, Owner, Update, Use`.
- Run share permission: `View` only (not sent).
- Run status: `InProgress`, `Completed`, `Canceled` (query `GET /checklists/runs?status=`; UI also sends none for "all").
- Run item state: derived from `completedAt` (set = done), `isBlocked`, `canComplete`, `canReopen`; no enum.

## Unknowns
- Server-side validation limits (title length, name max) beyond UI `maxLength`s: card title UI maxLength is 200 on the inline list form only.
- Exact response shape for board member `permission` strings beyond `Edit` seen in the sample (`View` taken from UI).
- `PUT .../stages/{id}` and label endpoints have no UI caller (inferred from service).
- Whether `createArtifacts: undefined` and `{all false}` behave identically server-side.
