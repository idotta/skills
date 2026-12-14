# Response shapes (observed live, 2026-12-11)

Skeletons of real responses: values replaced by types (`uuid`, `datetime`, `date`, `string`, `number`, `bool`, `null`). Arrays show the first element only. `[]` means the sample was empty, so the element shape is unknown. `null` means the sample value was null; the real type may differ.

## GET /access/catalog

```json
{
 "modules": [
  {
   "key": "string",
   "name": "string",
   "areas": [
    {
     "key": "string",
     "name": "string",
     "features": [
      {
       "key": "string",
       "name": "string"
      }
     ],
     "planned": "bool",
     "grantRequiredForAll": "bool"
    }
   ]
  }
 ]
}
```

## GET /artifacts/context

```json
{
 "linkType": "string",
 "link": {
  "type": "string",
  "id": "uuid",
  "name": "string",
  "path": "string"
 },
 "siblings": {
  "whiteboards": [
   {
    "id": "uuid",
    "name": "string",
    "canEdit": "bool",
    "createdByName": "string",
    "linkType": "string",
    "linkLabel": "null",
    "isCreator": "bool",
    "canUnlink": "bool",
    "canDelete": "bool"
   }
  ],
  "pages": [],
  "spreadsheets": [
   {
    "id": "uuid",
    "name": "string",
    "canEdit": "bool",
    "canComment": "bool",
    "createdByName": "string",
    "lastEditedAt": "datetime",
    "linkType": "string",
    "linkLabel": "null",
    "isCreator": "bool",
    "canUnlink": "bool",
    "canDelete": "bool"
   }
  ],
  "attachmentGroups": [],
  "canCreate": "bool",
  "pair": "null"
 },
 "isCreator": "bool",
 "canChangeLink": "bool",
 "canUnlink": "bool"
}
```

## GET /boards

```json
[
 {
  "id": "uuid",
  "name": "string",
  "ownerUserId": "uuid",
  "ownerName": "string",
  "isOwner": "bool",
  "myPermission": "string",
  "isArchived": "bool",
  "memberCount": "number",
  "checklistRunId": "null",
  "createdAt": "datetime",
  "openCards": "number",
  "overdueCards": "number",
  "completedCards": "number"
 }
]
```

## GET /boards/cards/{id}

```json
{
 "card": {
  "id": "uuid",
  "listId": "uuid",
  "position": "number",
  "title": "string",
  "hasDescription": "bool",
  "dueDate": "null",
  "completionRule": "string",
  "isCompleted": "bool",
  "startedAt": "null",
  "completedAt": "null",
  "isArchived": "bool",
  "isBlocked": "bool",
  "isChecklistItem": "bool",
  "sourceMessageId": "null",
  "labelIds": [],
  "assignees": [
   {
    "userId": "uuid",
    "name": "string",
    "isDone": "bool",
    "completedAt": "null"
   }
  ],
  "completedParts": "number",
  "subtaskCount": "number",
  "subtasksDone": "number",
  "attachmentCount": "number",
  "whiteboardCount": "number",
  "artifactCount": "number",
  "canMove": "bool",
  "canComplete": "bool",
  "isMine": "bool",
  "myPartDone": "bool",
  "createdAt": "datetime"
 },
 "boardId": "uuid",
 "description": "string(long)",
 "createdByUserId": "uuid",
 "createdByName": "string",
 "canEdit": "bool",
 "canComment": "bool",
 "subtasks": [],
 "comments": [],
 "attachments": [],
 "sourceMessage": "null"
}
```

## GET /boards/cards/{id}/activities

```json
[
 {
  "id": "uuid",
  "type": "string",
  "actorUserId": "uuid",
  "actorName": "string",
  "fromListId": "null",
  "fromListName": "null",
  "toListId": "null",
  "toListName": "null",
  "targetUserId": "uuid",
  "targetName": "string",
  "detail": "null",
  "createdAt": "datetime"
 }
]
```

## GET /boards/people

```json
[
 {
  "userId": "uuid",
  "name": "string",
  "displayName": "string",
  "email": "string"
 }
]
```

## GET /boards/{id}

```json
{
 "id": "uuid",
 "name": "string",
 "ownerUserId": "uuid",
 "isArchived": "bool",
 "checklistRunId": "null",
 "isOwner": "bool",
 "canEdit": "bool",
 "lists": [
  {
   "id": "uuid",
   "name": "string",
   "color": "string",
   "position": "number",
   "wipLimit": "null",
   "isCompletion": "bool",
   "isInitial": "bool",
   "cardCount": "number",
   "isOverWipLimit": "bool"
  }
 ],
 "labels": [],
 "members": [
  {
   "userId": "uuid",
   "name": "string",
   "permission": "string",
   "isOwner": "bool"
  }
 ],
 "cards": [
  {
   "id": "uuid",
   "listId": "uuid",
   "position": "number",
   "title": "string",
   "hasDescription": "bool",
   "dueDate": "null",
   "completionRule": "string",
   "isCompleted": "bool",
   "startedAt": "null",
   "completedAt": "null",
   "isArchived": "bool",
   "isBlocked": "bool",
   "isChecklistItem": "bool",
   "sourceMessageId": "null",
   "labelIds": [],
   "assignees": [
    {
     "userId": "uuid",
     "name": "string",
     "isDone": "bool",
     "completedAt": "null"
    }
   ],
   "completedParts": "number",
   "subtaskCount": "number",
   "subtasksDone": "number",
   "attachmentCount": "number",
   "whiteboardCount": "number",
   "artifactCount": "number",
   "canMove": "bool",
   "canComplete": "bool",
   "isMine": "bool",
   "myPartDone": "bool",
   "createdAt": "datetime"
  }
 ]
}
```

## GET /boards/{id}/message-cards

```json
[]
```

## GET /calendar/agenda

```json
{
 "appointments": [],
 "blocks": [],
 "tickets": []
}
```

## GET /calendar/collaborators

```json
{
 "me": {
  "partyId": "uuid",
  "displayName": "string",
  "fullName": "string",
  "hasUser": "bool",
  "isMe": "bool"
 },
 "collaborators": [
  {
   "partyId": "uuid",
   "displayName": "string",
   "fullName": "string",
   "hasUser": "bool",
   "isMe": "bool"
  }
 ]
}
```

## GET /calendar/preferences

```json
{
 "version": "number",
 "panel": {
  "open": "bool",
  "width": "number",
  "fill": "bool",
  "split": "number",
  "dualOpen": "bool"
 },
 "agendas": [
  {
   "view": "string",
   "customDays": "number",
   "showWeekends": "bool",
   "showLateDemands": "bool",
   "showCompletedDemands": "bool",
   "fitToScreen": "bool",
   "collaboratorPartyId": "null",
   "topHeight": "null",
   "collapsed": "string",
   "anchorOffsetDays": "number"
  }
 ],
 "dragMode": "string"
}
```

## GET /checklists/runs

```json
[]
```

## GET /hierarchy

```json
{
 "spaceId": "uuid",
 "rootId": "uuid",
 "nodes": [
  {
   "id": "uuid",
   "parentId": "null",
   "kind": "string",
   "sortOrder": "number",
   "name": "string",
   "itemType": "null",
   "itemTypeName": "null",
   "itemId": "null",
   "status": "null",
   "hasAlias": "bool",
   "path": "null",
   "context": "null",
   "attachmentId": "null",
   "fileName": "null",
   "attachmentKind": "null",
   "size": "null",
   "contentType": "null",
   "createdByName": "string",
   "createdAt": "datetime",
   "spaceId": "uuid",
   "isShared": "bool",
   "permission": "string",
   "sharedBadge": "null",
   "mountId": "null",
   "itemSubtype": "null",
   "archived": "bool"
  }
 ],
 "workspaces": [
  {
   "id": "uuid",
   "kind": "string",
   "spaceId": "uuid",
   "rootId": "uuid",
   "name": "string",
   "originalName": "string",
   "position": "number",
   "isOwner": "bool",
   "permission": "string",
   "sharedBadge": "null",
   "ownerName": "null",
   "participantCount": "number",
   "orphaned": "bool",
   "canReceiveDirectories": "bool",
   "archived": "bool",
   "archivedAt": "null"
  }
 ],
 "maxWorkspaces": "number"
}
```

## GET /hierarchy/invites

```json
[
 {
  "kind": "string",
  "id": "uuid",
  "name": "string",
  "fromUserId": "uuid",
  "fromName": "string",
  "permission": "string",
  "createdAt": "datetime",
  "type": "string",
  "suspended": "bool"
 }
]
```

## GET /home

```json
{
 "periods": {
  "fut": "string",
  "pri": "string",
  "past": "string",
  "timeZone": "string"
 },
 "kpis": {
  "openCards": "number",
  "myChecklists": "number",
  "openTickets": "number",
  "unreadMessages": "number",
  "unreadNotifications": "number"
 },
 "priorities": {
  "available": "bool",
  "isEmpty": "bool",
  "fromUtc": "datetime",
  "toUtc": "datetime",
  "items": []
 },
 "agenda": {
  "available": "bool",
  "isEmpty": "bool",
  "from": "date",
  "to": "date",
  "truncated": "bool",
  "collaboratorPartyId": "uuid",
  "items": []
 },
 "tickets": {
  "available": "bool",
  "isEmpty": "bool",
  "fromUtc": "datetime",
  "toUtc": "datetime",
  "opened": "number",
  "closed": "number",
  "byStatus": [],
  "weeks": [
   {
    "weekStart": "date",
    "opened": "number",
    "closed": "number"
   }
  ]
 },
 "boards": {
  "available": "bool",
  "isEmpty": "bool",
  "items": [
   {
    "id": "uuid",
    "name": "string",
    "openCards": "number",
    "overdueCards": "number",
    "completedCards": "number",
    "link": "string"
   }
  ]
 },
 "checklists": {
  "available": "bool",
  "isEmpty": "bool",
  "items": []
 },
 "recent": {
  "available": "bool",
  "isEmpty": "bool",
  "items": [
   {
    "kind": "string",
    "id": "uuid",
    "name": "string",
    "changedAt": "datetime",
    "changedByName": "string",
    "link": "string"
   }
  ]
 },
 "notifications": {
  "available": "bool",
  "isEmpty": "bool",
  "unreadCount": "number",
  "items": [
   {
    "id": "uuid",
    "type": "string",
    "title": "string",
    "body": "string",
    "link": "string",
    "subjectType": "string",
    "subjectId": "uuid",
    "createdAt": "datetime",
    "readAt": "null"
   }
  ]
 }
}
```

## GET /me/access

```json
{
 "role": "string",
 "modules": [
  {
   "key": "string",
   "name": "string",
   "active": "bool",
   "areas": [
    {
     "key": "string",
     "name": "string",
     "granted": "bool",
     "canView": "bool",
     "canEdit": "bool",
     "planned": "bool"
    }
   ]
  }
 ],
 "features": {
  "messages": "bool",
  "calendar": "bool"
 }
}
```

## GET /me/home-preferences

```json
{
 "version": "number",
 "blocks": [
  {
   "key": "string",
   "visible": "bool"
  }
 ],
 "rows": [
  [
   "string"
  ]
 ],
 "width": {
  "pri": "number",
  "ag": "number",
  "tk": "number",
  "bd": "number",
  "ck": "number",
  "rec": "number",
  "ntf": "number",
  "usr": "number"
 },
 "height": {
  "pri": "number",
  "ag": "number",
  "tk": "number",
  "bd": "number",
  "ck": "number",
  "rec": "number",
  "ntf": "number",
  "usr": "number"
 },
 "periods": {
  "fut": "string",
  "pri": "string",
  "past": "string"
 },
 "autoHideEmpty": "bool"
}
```

## GET /me/preferences

```json
{
 "formulaLanguage": "string",
 "showOtherOrganizationsBar": "bool",
 "recentReactions": [],
 "showPageOutline": "bool"
}
```

## GET /messages/conversations

```json
{
 "items": [
  {
   "id": "uuid",
   "kind": "string",
   "name": "null",
   "displayName": "string",
   "createdByUserId": "uuid",
   "isCreator": "bool",
   "lastMessageAt": "datetime",
   "isActive": "bool",
   "canSend": "bool",
   "unreadCount": "number",
   "participants": [
    {
     "userId": "uuid",
     "name": "string",
     "isActive": "bool",
     "joinedAt": "datetime",
     "leftAt": "null"
    }
   ],
   "lastMessage": {
    "id": "uuid",
    "senderUserId": "uuid",
    "senderName": "string",
    "subject": "string",
    "snippet": "string",
    "sentAt": "datetime"
   },
   "createdAt": "datetime"
  }
 ],
 "nextCursor": "null"
}
```

## GET /messages/recipients

```json
[
 {
  "userId": "uuid",
  "fullName": "string",
  "displayName": "string",
  "email": "string"
 }
]
```

## GET /messages/unread-count

```json
{
 "total": "number"
}
```

## GET /notifications

```json
{
 "items": [
  {
   "id": "uuid",
   "type": "string",
   "title": "string",
   "body": "string",
   "link": "string",
   "subjectType": "string",
   "subjectId": "uuid",
   "createdAt": "datetime",
   "readAt": "null"
  }
 ],
 "nextCursor": "null"
}
```

## GET /notifications/unread-count

```json
{
 "unreadCount": "number"
}
```

## GET /pages

```json
[
 {
  "id": "uuid",
  "name": "string",
  "linkType": "string",
  "linkId": "uuid",
  "linkName": "string",
  "linkPath": "string",
  "previewText": "string(long)",
  "createdByUserId": "uuid",
  "createdByName": "string",
  "isCreator": "bool",
  "canEdit": "bool",
  "canComment": "bool",
  "openCommentCount": "number",
  "shares": [
   {
    "userId": "uuid",
    "name": "string",
    "permission": "string"
   }
  ],
  "lastEditedAt": "datetime",
  "lastEditedByName": "string",
  "createdAt": "datetime",
  "updatedAt": "datetime",
  "status": "string",
  "hasPendingReopen": "bool",
  "isTemplate": "bool",
  "createdFromTemplateId": "null",
  "createdFromTemplateName": "null"
 }
]
```

## GET /pages/presence

```json
[]
```

## GET /pages/signatures/pending

```json
{
 "signatures": [],
 "reopens": []
}
```

## GET /pages/{id}

```json
{
 "id": "uuid",
 "name": "string",
 "linkType": "string",
 "linkId": "uuid",
 "linkName": "string",
 "linkPath": "string",
 "previewText": "string(long)",
 "createdByUserId": "uuid",
 "createdByName": "string",
 "isCreator": "bool",
 "canEdit": "bool",
 "canComment": "bool",
 "openCommentCount": "number",
 "shares": [
  {
   "userId": "uuid",
   "name": "string",
   "permission": "string"
  }
 ],
 "lastEditedAt": "datetime",
 "lastEditedByName": "string",
 "createdAt": "datetime",
 "updatedAt": "datetime",
 "status": "string",
 "hasPendingReopen": "bool",
 "isTemplate": "bool",
 "createdFromTemplateId": "null",
 "createdFromTemplateName": "null"
}
```

## GET /pages/{id}/comments

```json
[]
```

## GET /pages/{id}/content

```json
{
 "state": "string(long)",
 "upToSeq": "number",
 "updates": [
  {
   "seq": "number",
   "data": "string"
  }
 ],
 "lastSeq": "number"
}
```

## GET /pages/{id}/signatures

```json
{
 "pageId": "uuid",
 "status": "string",
 "request": "null",
 "reopen": "null",
 "permissions": {
  "canRequest": "bool",
  "canSign": "bool",
  "canRefuse": "bool",
  "canCancel": "bool",
  "canExtend": "bool",
  "canRemind": "bool",
  "canManageSigners": "bool",
  "canRequestReopen": "bool",
  "canCancelReopen": "bool",
  "canDecideReopen": "bool"
 },
 "events": []
}
```

## GET /pages/{id}/versions

```json
{
 "currentNumber": "number",
 "versions": [
  {
   "id": "uuid",
   "number": "number",
   "kind": "string",
   "name": "null",
   "previewText": "string(long)",
   "authors": [
    {
     "userId": "uuid",
     "name": "string"
    }
   ],
   "createdByUserId": "uuid",
   "createdByName": "string",
   "createdAt": "datetime",
   "canDelete": "bool",
   "signatureStatus": "null"
  }
 ]
}
```

## GET /tasks/summary

```json
{
 "openCardCount": "number",
 "openCards": [],
 "checklistCount": "number",
 "checklists": []
}
```

## GET /ticket-areas

```json
[
 {
  "id": "uuid",
  "name": "string",
  "code": "string",
  "description": "null",
  "isActive": "bool",
  "responsible": {
   "userId": "uuid",
   "name": "string"
  },
  "memberCount": "number",
  "myRole": "null"
 }
]
```

## GET /ticket-areas/people

```json
[
 {
  "userId": "uuid",
  "name": "string",
  "email": "string",
  "role": "string"
 }
]
```

## GET /tickets/mine

```json
{
 "items": [],
 "total": "number"
}
```

## GET /tickets/notifications

```json
{
 "forMe": {
  "unread": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "withNews": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "open": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "servesAnyArea": "bool",
  "attention": "number"
 },
 "byMe": {
  "waitingForYou": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "updates": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "open": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "attention": "number"
 },
 "approvals": {
  "pending": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "attention": "number"
 },
 "watching": {
  "withNews": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "open": {
   "title": "string",
   "items": [],
   "total": "number"
  },
  "attention": "number"
 },
 "total": "number"
}
```

## GET /tickets/watching

```json
{
 "items": [],
 "total": "number"
}
```

## GET /vaults

```json
[]
```

## GET /whiteboards

```json
[
 {
  "id": "uuid",
  "name": "string",
  "linkType": "string",
  "linkId": "uuid",
  "linkName": "string",
  "linkPath": "string",
  "createdByUserId": "uuid",
  "createdByName": "string",
  "isCreator": "bool",
  "canEdit": "bool",
  "shares": [
   {
    "userId": "uuid",
    "name": "string",
    "permission": "string"
   }
  ],
  "createdAt": "datetime",
  "updatedAt": "datetime"
 }
]
```
