# Payloads: messages, notifications, calendar, parties, members, facilities, me, home

Source: static read of `index-DRkQTnLe.js` (+ `client-Bnlu03oF.js` for the fetch wrapper). Base `/api`. All bodies JSON (`Content-Type: application/json`) unless noted. Auth `Authorization: Bearer <accessToken>`; every request also sends `X-Client-Id: <per-tab uuid>` (used by the server to suppress echo in `CalendarChanged`/`PageCommentsChanged`). 204 = no body.
Types: `uuid`=string (UUIDv7), `date`=`"yyyy-MM-dd"`, `time`=`"HH:mm"` (24h, 5-min steps in UI, max 23:55), instants in responses are ISO-8601 UTC. `?` = optional (omitted when undefined). Confidence: **traced** = literal body built in the bundle; **inferred** = shape deduced from usage/response, server validation unknown.

---------------------------------------------------------------------------
## MESSAGES

### POST /messages   (send; both "new DM/group" and "reply in existing conversation")
Two variants, same endpoint. Response contains `conversationId` (new-message UI navigates to `res.conversationId`).

New conversation (compose screen "Nova mensagem"):
```json
{ "recipientUserIds": ["uuid", "..."],   // >=1 user ids (from GET /messages/recipients)
  "subject": "string",                   // trimmed; may be "" (optional in UI, maxLength 200)
  "body": "string|undefined",            // trimmed; omitted if empty; maxLength 10000
  "attachmentIds": ["uuid"] }            // ids from POST /messages/attachments; [] if none
```
- 1 recipient => `kind:"Direct"` conversation (find-or-create for the pair; the sample list shows Direct convs with 2 participants). >1 recipients => group: UI text says "the most recent group with exactly these people + you, or a new group created by you". So a DM/group is started implicitly - there is NO separate "create conversation" endpoint.
- Valid if body non-empty OR >=1 attachment, and >=1 recipient.

Reply / post in existing conversation:
```json
{ "conversationId": "uuid",
  "subject": "string",                   // pre-filled from replied message subject (voe(subject), "Re:"-style helper) or ""; trimmed
  "body": "string|undefined",
  "replyToMessageId": "uuid|undefined",  // set when replying to a specific message (quote); response messages carry replyTo{messageId,...}
  "attachmentIds": ["uuid"] }
```
Confidence: traced (both literals in `Ase` / conversation composer).

### PUT /messages/{messageId}   (edit)
```json
{ "subject": "string", "body": "string|undefined" }   // both trimmed; body omitted if empty
```
- Disabled when `body` empty AND message has attachments==0 (text required unless it has attachments). On error UI just refetches (edit window/permission enforced server-side). Message then shows `editedAt`. Traced.

### PUT /messages/{messageId}/reaction
```json
{ "emoji": "string" }     // single emoji glyph; UI toggles: react if you have none with that emoji, else DELETE
```
### DELETE /messages/{messageId}/reaction   (no body; removes caller's reaction)
Traced. `recentReactions: string[]` lives in GET /me/preferences (client-managed MRU emoji).

### POST /messages/conversations/{id}/read   (no body) — called automatically when the open conversation has `unreadCount>0` (once per `id:lastMessageAt`). Traced.
### PATCH /messages/conversations/{id}   (rename group)
```json
{ "name": "string" }     // "" => reverts to participant-name display; creator only (isCreator)
```
### POST /messages/conversations/{id}/participants/{userId} / DELETE same   (no body)  — group only; new member sees full history; removed member keeps history up to then.
### POST /messages/conversations/{id}/leave  (no body)
### GET /messages/conversations/{id}/export  -> binary text, default filename `Conversa.txt` (Content-Disposition honoured)
### GET /messages/recipients?q=<text>  (UI trims; response items: {userId, displayName, fullName, email})
### GET /messages/settings  -> {maxAttachmentsPerMessage:number, attachments:[{kind:"Image|Audio|Video|Document", allowed:bool, extensions:[".png",..], contentTypes:[..], maxSizeBytes:number}]}  (inferred from client validation code)
### GET /messages/unread-count -> {"total": n}  (probe)

### POST /messages/attachments   multipart/form-data
- `file`: File (required)
- `durationSeconds`: string(int, `Math.round`) only for voice notes (audio recorded in-browser: webm/opus, ogg, m4a)
- Response: attachment object with `id` (uuid) -> goes in `attachmentIds`. Traced.
### GET /messages/attachments/{id}  -> binary

### Listing: query builder `pT(params)` (used by /messages/conversations and /messages)
`pT` emits only non-default params, URLSearchParams order: direction, unread, field, q, cursor, take.
| param | when emitted | values |
|---|---|---|
| `direction` | if set and != `All` | `Received` \| `Sent` (UI options: All/Received/Sent) |
| `unread` | if truthy | literal `true` |
| `field` | if set (UI only sets when q non-empty and field != `All`) | search scope: `Sender`,`Recipient`,`Subject`,`Body` (+`All`, not sent). UI list: Received => All,Sender,Subject,Body; Sent => All,Recipient,Subject,Body; All-direction => All,Sender,Recipient,Subject,Body |
| `q` | if non-empty after trim | free text |
| `cursor` | on page 2+ | opaque string = previous page `nextCursor` |
| `take` | if truthy | UI always 30 (`_T=30`) |
- `GET /messages/conversations?...` -> `{items:[Conversation], nextCursor:string|null}`. Conversation = `{id, kind:"Direct"|"Group", name:string|null, displayName, createdByUserId, isCreator, lastMessageAt, isActive, canSend, unreadCount, participants:[{userId,name,isActive,joinedAt,leftAt}], lastMessage:{id,senderUserId,senderName,subject,snippet,sentAt}, createdAt}` (probe-confirmed).
- `GET /messages?...` ("recent" = flat message feed across conversations; same `pT` params, same `{items,nextCursor}` envelope, infinite-query on `nextCursor`).
- `GET /messages/conversations/{id}?take=30[&before=<cursor>]` -> `{conversation, messages:[Message], nextBefore:string|null}`; pagination goes BACKWARDS in time: pass the previous page's `nextBefore` as `before`. Pages are reversed client-side. Message (from UI usage) = `{id, conversationId?, senderUserId, senderName, subject, body, sentAt, editedAt|null, replyTo:{messageId,...}|null, attachments:[...], reactions:[{emoji,...}]}` (inferred).
Confidence: pT traced; response shapes inferred except conversations (probe).

---------------------------------------------------------------------------
## NOTIFICATIONS
- `GET /notifications[?cursor=<enc>]` -> `{items:[{id,type,title,body,link,subjectType,subjectId,createdAt,readAt|null}], nextCursor}` (probe). No take param.
- `GET /notifications/unread-count` -> `{"unreadCount": n}`
- `POST /notifications/{id}/read`, `POST /notifications/read-all` — no body. Traced.

---------------------------------------------------------------------------
## CALENDAR
`collaboratorPartyId` = Party id of the person whose agenda it is (from `GET /calendar/collaborators` -> `{me:{partyId,displayName,fullName,hasUser,isMe}, collaborators:[...]}`).
Enums: kind `Commitment|Client|Group` (Group UI-disabled, "em breve"); status `Scheduled|Confirmed|CancelledByCollaborator|CancelledByClient|NoShow`.

### GET /calendar/agenda?collaboratorPartyId=<uuid>&from=yyyy-MM-dd&to=yyyy-MM-dd
-> `{appointments:[Appointment], blocks:[Block], ...}`. Range = visible days (day/week/custom 2-7/month grid/agenda 30 days). Traced for params.
Appointment (from usage): `{id, kind, date, startTime, endTime, status, description|null, client:{partyId|null,name,contact|null,isRegistered}|null, rooms:[{id,name,isRetired}], equipments:[{id,name,isObsolete}], batchId|null, batchCode|null, collaboratorPartyId}`.
Block (from usage): `{id, kind:"Day"|"Period", startDate, endDate, displayReason, ...}`.
### GET /calendar/clients?search=<>= 2 chars   ;  GET /calendar/facilities/availability?date=yyyy-MM-dd&start=HH:mm&end=HH:mm[&excludeAppointmentId=uuid] -> `{rooms:[{id,name..}], equipments:[...]}` (available ones)

### POST /calendar/appointments   (create single appointment; repeat == "none")
```json
{ "collaboratorPartyId": "uuid",
  "date": "yyyy-MM-dd", "startTime": "HH:mm", "endTime": "HH:mm",   // end > start, same day
  "status": "Scheduled|Confirmed",                                   // create form only offers these two
  "kind": "Commitment|Client",
  "description": "string|null",                    // trimmed, null if empty, max 1000; REQUIRED when kind=Commitment
  "partyId": "uuid|null",                          // kind=Client, registered client; else null
  "guestName": "string|null", "guestContact": "string|null",   // kind=Client unregistered ("Cliente sem cadastro"), both required, max 150 each; else null
  "facilities": { "reserveRooms": false, "roomIds": [], "reserveEquipments": false, "equipmentIds": [] } }
```
(`roomIds`/`equipmentIds` forced to `[]` when the matching reserve flag is false.) Response contains `batchId` (cache invalidation). 409 => body message lists conflict reasons separated by newlines. Traced (`Mle`/`GL`/`Ale`/`jle`).

### POST /calendar/batches/preview[?excludeAppointmentId=uuid]   (conflict check; used also for single-slot checks)
Same body as POST /calendar/batches (below). Single-slot checks send `batchKind:"SpecificDates"` with one date and `skipConflicts:false`. Response `{occurrences:[{available:bool, conflictReason:string|null,...}], conflicts:number, total:number, facilitySummary:[{id, conflictDates:[date]}], ...}`; 400 => invalid, 409 => conflict. Traced (body), inferred (response).

### POST /calendar/batches   (recurring / multi-date create)
```json
{ "collaboratorPartyId": "uuid",
  "status": "Scheduled|Confirmed",
  "skipConflicts": false,                          // true => conflicting dates are skipped (response `skipped[]`)
  "template": { "kind": "Commitment|Client", "description": "string|null",
                "partyId": "uuid|null", "guestName": "string|null", "guestContact": "string|null",
                "facilities": { "reserveRooms": bool, "roomIds": [uuid], "reserveEquipments": bool, "equipmentIds": [uuid] } },
  "batchKind": "Weekly|Monthly|SpecificDates",
  // Weekly:
  "startDate": "date", "endDate": "date",          // endDate <= startDate + 1 year, >= startDate, startDate >= today
  "weekDays": ["Sunday","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday"],  // >=1, English names, Sunday-first order
  "startTime": "HH:mm", "endTime": "HH:mm",
  // Monthly: startDate,endDate,startTime,endTime (no weekDays; same day-of-month as startDate, months lacking the day are skipped)
  // SpecificDates: "dates": [{ "date": "date", "startTime": "HH:mm", "endTime": "HH:mm" }]  // 1..200, sorted asc by date, none in the past
}
```
Response `{batch:{id,code,...}, createdCount:number, skipped:[...]}`. Traced (`KL`, `GL`).

### GET /calendar/batches/{id} -> `{id, code, appointments:[Appointment], ...}`

### PUT /calendar/appointments/{id}   (edit description / client only)
```json
{ "description": "string|null", "partyId": "uuid|null", "guestName": "string|null", "guestContact": "string|null" }
```
For kind=Commitment partyId/guest* are all null; for kind=Client same registered/guest rule as create. Date/time/status are NOT editable here. Only sent if description/client changed. Traced.

### PUT /calendar/appointments/{id}/facilities   (sent first, only if rooms/equipment changed)
```json
{ "reserveRooms": bool, "roomIds": [uuid], "reserveEquipments": bool, "equipmentIds": [uuid] }
```
Traced (`cR`).

### PATCH /calendar/appointments/{id}/reschedule   (also used by drag-move; undo sends old values)
```json
{ "date": "yyyy-MM-dd", "startTime": "HH:mm", "endTime": "HH:mm" }
```
Only for status Scheduled/Confirmed. Keeps batch membership. Traced.

### POST /calendar/appointments/{id}/duplicate   (drag-duplicate / "Duplicar")
```json
{ "date": "yyyy-MM-dd", "startTime": "HH:mm" }     // end = start + original duration (computed server side; UI computes same, must be < 24:00)
```
Result: new appointment status `Scheduled`, outside the batch. Response has `batchId`. Traced.

### PATCH /calendar/appointments/{id}/status
```json
{ "status": "Scheduled|Confirmed|CancelledByCollaborator|CancelledByClient|NoShow" }
```
Allowed per kind (UI table `Sle`): Commitment => Scheduled, Confirmed, CancelledByCollaborator. Client/Group => all five. "Cancel confirmation" = status `Scheduled`. Errors 409 => reasons (conflict on reactivation). Traced.

### DELETE /calendar/appointments/{id}?scope=this|following|all    (no body)
- `this` (default): only this appointment. `following`: this + later ones in the batch (date/startTime >= this). `all`: whole batch. Non-batch appointments always use `this`.
- UI defers the call 6 s (undo toast); on pagehide/beforeunload it flushes with `fetch(keepalive)`. Traced.

### POST /calendar/blocks/preview  and  POST /calendar/blocks   (reserve a day / period; same body, preview ignores flags)
```json
{ "collaboratorPartyId": "uuid",
  "kind": "Day|Period",
  "startDate": "yyyy-MM-dd",                       // >= today
  "endDate": "yyyy-MM-dd|null",                    // Period: >= startDate, <= +1 year; Day: null (preview sends endDate=startDate)
  "reason": "Vacation|Leave|ExternalTraining|Other|null",   // Period only; Day => null
  "description": "string|null",                    // max 200; REQUIRED for Day and for Period+Other
  "cancelActiveAppointments": false }              // create only; true needed (user checkbox) when preview lists activeAppointments
```
Preview body is `{collaboratorPartyId,kind,startDate,endDate}` only (no reason/description/cancel flag). Preview response includes `activeAppointments:[...]` that would be cancelled. Traced.
### DELETE /calendar/blocks/{id}

### PUT /calendar/preferences   (per-user UI prefs, debounced 800 ms; also flushed on pagehide with keepalive fetch)
```json
{ "version": 1,
  "panel": { "open": bool, "width": 300..1100, "fill": bool, "split": 20..80, "dualOpen": bool },
  "agendas": [ { "view": "day|week|month|custom|agenda", "customDays": 2..7, "showWeekends": bool,
                 "showLateDemands": bool, "showCompletedDemands": bool, "fitToScreen": bool,
                 "collaboratorPartyId": "uuid|null", "topHeight": 56..560|null,
                 "collapsed": "none|top|bottom", "anchorOffsetDays": -366..366 } ],   // 1..2 entries
  "dragMode": "move|duplicate" }
```
GET /calendar/preferences returns the same. Traced (normaliser `rD`/`Xre`).

---------------------------------------------------------------------------
## PARTIES (Pessoas)
### GET /parties?search=&role=&isActive=&sortBy=&sortDirection=asc|desc&page=1&pageSize=  (empty/undefined params dropped; role in Client|Employee|Supplier|Partner; list page size ZU, picker uses 20)  -> `{items,total,page,pageSize}`

### POST /parties   (create) and PUT /parties/{id} (update, same body minus `kind`)
```json
{ "kind": "Individual|Company",                    // POST only
  "name": "string",                                // trimmed, required
  "nickName": "string|undefined", "document": "string|undefined",   // CPF/CNPJ; form state holds the MASKED string (hC/mC) and it is sent trimmed as-is, i.e. likely with punctuation - unverified whether server strips it
  // kind=Individual:
  "birthDate": "yyyy-MM-dd|undef", "gender": "Male|Female|undef", "nationality": "", "rg": "", "occupation": "",
  "civilStatus": "Single|Married|Divorced|Widowed|StableUnion|undef",
  // kind=Company:
  "municipalRegistration": "", "stateRegistration": "",
  "address": { "street","number","complement","neighborhood","city","state":"UF 2-letter","zipCode" } | undefined,   // omitted if all blank
  "bankDetails": { "bankName","agency","account","pixType":"Cpf|Cnpj|Phone|Email|Random","pixKey" } | undefined,
  "phones": [ { "number": "string", "type": "Mobile|Residential|Commercial", "description": "string|undef", "isWhatsApp": bool } ],  // blank numbers filtered
  "email","instagram","facebook": "string|undefined",
  "lgpdConsent": bool, "emailOptOut": bool, "notes": "string|undefined" }
```
All optional strings: blank -> `undefined` (key dropped). Response = Party (`{id,name,kind,isActive,client?,employee?,supplier?,partner?,...}`); the create form then chains the role calls. 409 on delete if referenced. Traced (`GW`).

### Roles (called sequentially after create/update by `JW`)
- `PUT /parties/{id}/roles/client` body (`KW`): `{ "acquisitionChannel": "ClientReferral|EmployeeReferral|OwnerReferral|InPlace|Website|Instagram|Facebook|Whatsapp|Google|LinkedIn|Twitter|Pinterest|Outdoor|Flyer|Tv|Radio|Other|undef", "referredByPartyId": "uuid|undef", "origin": "Private|Company|EducationInstitution|undef", "originPartyId": "uuid|undef" /* only when origin is Company/EducationInstitution */, "originNotes": "string|undef", "responsibles": ["partyId", ...] }`
- `PUT /parties/{id}/roles/employee` body (`qW`): `{ "categories": ["Commissioned|Operational|ThirdParty"], "commissionPercent": number, "monthlyHours": number, "individualSessionRate": number, "groupSessionRate": number, "listedInCalendar": bool, "userId": "uuid|null" }` (numbers: "1.234,56"->1234.56; blank -> 0)
- `PUT /parties/{id}/roles/supplier` and `/partner`  — no body (ensure role exists)
- `PATCH /parties/{id}/roles/{client|employee|supplier|partner}/status` body `{ "isActive": bool }` (reactivate/deactivate role; HU map below)
- `PATCH /parties/{id}/status` body `{ "isActive": bool }`; `DELETE /parties/{id}`; `POST /parties/{id}/lgpd-consent-request` (no body); `GET /parties/linkable-users[?partyId=]`.
Confidence: traced.

---------------------------------------------------------------------------
## MEMBERS (org users)
### POST /members   (invite/link) ; PUT /members/{userId} (update)
Create:
```json
{ "fullName": "string", "nickName": "string|undef", "email": "string", "phone": "string|undef", "document": "string|undef",
  "role": "Admin|Manager|User|Client",
  "modules": ["ERP","LMS"],
  "messagingEnabled": bool|undefined,              // only sent if tenant resources.messages is true
  "calendarEnabled": bool|undefined,               // only if resources.calendar
  "erpAreas": [string]|undefined,                  // [] for Admin; areas from GET /access/catalog
  "orgAreas": [string]|undefined, "artifactAreas": [string]|undefined }
```
Update: `{ role, modules, messagingEnabled?, calendarEnabled?, erpAreas?, orgAreas?, artifactAreas?, profile: {fullName,nickName,email,phone,document}|undefined /* only if member.canEditProfile */ }`. Blank profile strings -> undefined. Response (create) includes `invitationPending`, `email`, `fullName`. Traced.
### PATCH /members/{userId}/status  `{ "status": "Active|Inactive" }` (UI only sends these two; Blocked/Unlinked exist as display values).
### DELETE /members/{userId} (unlink), POST /members/{id}/invitation, POST /members/{id}/password-reset — no body. GET /members?area=<key>, /members/modules, /members/resources ({messages:bool, calendar:bool}).

---------------------------------------------------------------------------
## FACILITIES
- `GET /facilities/rooms|equipments?filter=Active|Listed|Unlisted|Retired|All[&search=]` (UI "Inactive" maps to `Retired`).
- `POST /facilities/rooms`, `PUT /facilities/rooms/{id}`: `{ "name": "string"(<=120), "notes": "string"(<=1000), "listedForScheduling": bool }`
- `POST /facilities/equipments`, `PUT /facilities/equipments/{id}`: `{ "name": "string"(<=120), "description": "string"(<=1000), "listedForScheduling": bool }`
- `PATCH .../{id}/listed` `{ "listed": bool }`; `POST rooms/{id}/retire|reactivate`; `POST equipments/{id}/make-obsolete|reactivate`; `DELETE .../{id}`.
Room/equipment response: `{id,name,notes|description,listedForScheduling,isRetired|isObsolete,totalAppointments,futureAppointments,canDelete}`. Traced.

---------------------------------------------------------------------------
## ME / HOME
- `GET /me/preferences` -> `{showOtherOrganizationsBar, showPageOutline, formulaLanguage:"Pt"|..., recentReactions:[emoji]}; session also carries `preferences.messagesPanelPosition``
- `PATCH /me/preferences` `{ "messagesPanelPosition": "Right|..."}` where value is `Left|Right|Hidden` (Hidden = floating; default `Right`). Body is partial (PATCH).
- `PUT /me/preferences/formula-language` `{ "formulaLanguage": "Pt"|... }` (default `Pt`; full set not enumerated in the bundle)
- `PUT /me/preferences/other-organizations-bar` `{ "show": bool }`; `PUT /me/preferences/page-outline` `{ "show": bool }`
- `GET /home?fut=<period>&pri=<period>&past=<period>&tz=<IANA tz>` (tz from `Intl`, e.g. America/Sao_Paulo). No `PUT /home` exists in the bundle; home customisation is `PUT /me/home-preferences`.
- `GET /me/home-preferences`, `DELETE /me/home-preferences` (reset; returns defaults), `GET /home/organization-users`
- `PUT /me/home-preferences` (debounced 500 ms):
```json
{ "version": 1,
  "blocks": [ { "key": "pri|ag|tk|bd|ck|rec|ntf|usr", "visible": bool } ],        // all 8 keys
  "rows": [ ["pri","ag"], ["tk","bd","ck"], ["rec","ntf"], ["usr"] ],              // layout, each key at most once
  "width":  { "<key>": 1.0..6.0 },                                                  // 0.1 steps, defaults pri5 ag4 tk3 bd3 ck3 rec3 ntf3 usr6
  "height": { "<key>": 80..720 },                                                   // defaults pri330 ag330 tk150 bd250 ck250 rec290 ntf290 usr300
  "periods": { "fut": "<future period>", "pri": "<future period>", "past": "<past period>" },  // defaults next7Days / today / last30Days
  "autoHideEmpty": bool }
```
Traced (`JT` normaliser).

---------------------------------------------------------------------------
## ENUMS
- Conversation.kind: `Direct`, `Group`
- Message list direction: `All`(not sent), `Received`, `Sent`; search field: `All`, `Sender`, `Recipient`, `Subject`, `Body`
- Attachment kind: `Image`, `Audio`, `Video`, `Document`
- Appointment.kind: `Commitment`, `Client`, `Group`(UI-disabled)
- Appointment.status: `Scheduled`, `Confirmed`, `CancelledByCollaborator`, `CancelledByClient`, `NoShow`. "active" (occupies slot): Scheduled, Confirmed. Create-form statuses: Scheduled, Confirmed only.
- Batch kind: `Weekly`, `Monthly`, `SpecificDates` (UI repeat: none/weekly/monthly/dates)
- weekDays: `Sunday`..`Saturday` (English)
- Delete scope (`?scope=`): `this` (default), `following`, `all`
- Block kind: `Day`, `Period`; Period reason: `Vacation`, `Leave`, `ExternalTraining`, `Other`
- Calendar prefs: view `day|week|month|custom|agenda`; collapsed `none|top|bottom`; dragMode `move|duplicate`
- Party kind: `Individual`, `Company`; Gender `Male|Female`; CivilStatus `Single|Married|Divorced|Widowed|StableUnion`; Phone type `Mobile|Residential|Commercial`; Pix type `Cpf|Cnpj|Phone|Email|Random`
- Party roles (HU map, role enum -> URL segment): `Client`->`client`, `Employee`->`employee`, `Supplier`->`supplier`, `Partner`->`partner`
- Client origin: `Private|Company|EducationInstitution`; Employee category: `Commissioned|Operational|ThirdParty`; acquisitionChannel: ClientReferral, EmployeeReferral, OwnerReferral, InPlace, Website, Instagram, Facebook, Whatsapp, Google, LinkedIn, Twitter, Pinterest, Outdoor, Flyer, Tv, Radio, Other
- Member role: `Admin|Manager|User|Client`; member status: `Active|Blocked|Inactive|Unlinked` (PATCH sends Active/Inactive); module keys `ERP|LMS`
- Facility filter: `Active|Listed|Unlisted|Retired|All`
- Home future periods: today, tomorrow, next24Hours, thisWeekAhead, next7Days, thisMonthAhead, next30Days, thisQuarterAhead, next3Months, thisSemesterAhead, next6Months, thisYearAhead, next12Months. Past: today, yesterday, last24Hours, thisWeekSoFar, last7Days, thisMonthSoFar, last30Days, thisQuarterSoFar, last3Months, thisSemesterSoFar, last6Months, thisYearSoFar, last12Months.

---------------------------------------------------------------------------
## SIGNALR (@microsoft/signalr JS client, default transports, automatic reconnect)
Hub URLs are ROOT-relative, NOT under `/api`: `/hubs/notifications` and `/hubs/watch`. `new HubConnectionBuilder().withUrl(url, {accessTokenFactory}).withAutomaticReconnect()`; no `skipNegotiation` -> `POST /hubs/<hub>/negotiate?negotiateVersion=1` with `Authorization: Bearer`, then WebSocket (token as `?access_token=` query + `id=` connection token), SSE/long-poll fallback.
- `/hubs/notifications`: `accessTokenFactory` = current session access token, else refresh (`Nt()`); on close with 401 it refreshes and restarts. Started once per logged-in session (shared via `MT` store; `generation` increments on each (re)connect so views refetch).
- `/hubs/watch` (cross-organisation alerts): one connection per OTHER organisation in `POST /auth/watch-tokens` (first 10 are `live`), each with that org's own token (`org.token`). Receive-only.

Server -> client events, `/hubs/notifications` (payload fields used by client):
`UserConnected{userName,connectedAt}`, `ModuleExpiring[{moduleKey,tenantName,tenantId,daysLeft,expiresAt}]`, `OrganizationPresenceChanged{...}`, `access-changed`, `tickets-changed{ticketId,actorUserId,summary,number,title}`, `NotificationReceived{id,type,title,body,link,subjectType,subjectId,...}`, `NotificationRemoved`, `MessageReceived{message:{senderName,subject,snippet,...}}` (only if session.messaging), `MessageSent`, `MessageEdited`, `ConversationUpdated`, `ConversationRead`, `ReactionsChanged{messageId,reactions}`, `CalendarChanged{clientId?}` (ignored if clientId == own X-Client-Id), `TasksSummaryChanged{boardId?}`, `ChecklistRunChanged{runId}`, `ChecklistRunDeleted`, `CardCreated|CardMoved|CardUpdated|ListsUpdated|MembersUpdated{boardId,cardId?}`, `BoardArtifactsChanged{boardId}`, `HierarchyChanged`, `VaultChanged{vaultId?}`, `MyPagesChanged`, `MyWhiteboardsChanged`, `PageUpdated{pageId,deleted?,actorUserId}`, `PageCommentsChanged{pageId,clientId}`, `PageVersionsChanged{pageId}`, `TemplatesChanged{templateId?}`.
Server -> client, `/hubs/watch`: `WatchNotification{title,body,link}`, `WatchTicket{ticketId,actorUserId,summary,number,title}`, `WatchMessage{senderName,subject,conversationName}`, `WatchCountersChanged`.
Client -> server invocations (all on `/hubs/notifications`, fire-and-forget, `.catch(()=>{})`): `JoinCalendar()`, `LeaveCalendar()`, `JoinBoard(boardId:uuid)`, `LeaveBoard(boardId)`. No streaming, no `send`.
