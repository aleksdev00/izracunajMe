# V1 Navigation and Workflow Map

This map records the production flow audited during the real-device navigation correctness pass. IDs are stable `Guid` query values; saved domain objects are never passed through Shell navigation.

| Source | Action | Destination | Required context | Back / success destination | Refresh after return |
|---|---|---|---|---|---|
| Projects | Create | New Project | none | cancel: Projects; success: Project Details | Projects reloads on appearance |
| Projects | Open project | Project Details | `projectId` | Projects | Project Details and Projects reload |
| Projects | Rename/delete | same page | project ID from selected card | same page | command reloads collection |
| Project Details | Rename | same page | current `projectId` | same page | title updates immediately |
| Project Details | Delete | Projects root | current `projectId` | Projects | root reloads |
| Project Details | Manage materials | Project Materials | `projectId` | Project Details | both pages reload on appearance |
| Project Materials | Add | Material Catalog (project mode) | `projectId` | Project Materials | catalog and project materials reload |
| Material Catalog (project) | Assign existing | Project Materials | `projectId`, material ID from item | Project Materials | project materials reloads |
| Material Catalog | Create custom | Material Editor | optional `projectId` | same catalog instance/mode | catalog reloads |
| Material Editor | Save | caller catalog | stack retains project mode | caller catalog | catalog reloads and new item is selectable |
| Global Materials tab | browse/create | Global catalog / Material Editor | no project ID | Global Materials | catalog reloads |
| Project Details | Add element | Element Editor | `projectId` | success: Element Details; cancel: Project Details | details load; project reloads later |
| Project Details | Open element | Element Details | `elementId` | Project Details | both reload on appearance |
| Element Details | Edit element | Element Editor | `elementId` | Element Details | element details reloads |
| Element Details | Delete element | Project Details | current element/project relation | Project Details | project reloads |
| Element Details | Add part | Part Editor | `elementId` | Element Details | element details reloads SQLite parts |
| Element Details | Edit part | Part Editor | `partId` | Element Details | element details reloads |
| Final Parts List | Edit part | Part Editor | `partId` | Final Parts List | final list recomposes on appearance |
| Part Editor | Select project material | existing picker | project derived from element | same editor | editor state remains in its ViewModel |
| Part Editor | Manage missing materials | Project Materials | derived `projectId` | same Part Editor after backing through material flow | editor fields remain; material list refreshes |
| Part Editor (saved part) | Edge banding | Edge Banding | `partId` | same Part Editor | edge summary refreshes |
| Edge Banding | Create custom band | Edge Band Editor | current picker remains on stack | same edge picker | picker reloads on appearance |
| Part Editor | Save/duplicate/delete | actual caller | `elementId`/`partId` retained in editor | Element Details or Final Parts List caller | caller reloads current database state |
| Project Details | Final list | Final Parts List | `projectId` | Project Details | final list recomposes; project reloads on return |
| Projects / Materials tabs | switch root | selected Shell root | none | independent root | root page reloads on appearance |

Android system Back and Shell Back both pop exactly one logical child. Only project/element creation replace their editor with the newly created details page. Root navigation (`//projects`, tab selection) is reserved for deleted or missing top-level context.
