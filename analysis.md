# IT Asset Management System — Analysis

## 1. Understanding the business problem

The company uses spreadsheets to track laptops, monitors, phones, and other IT equipment. It can be hard to tell who has a device, whether it is available, or what happened to it before.

I propose one system where IT can look up a device, see its current status and who has it, and review its handover, return, and maintenance history.

## 2. Users and responsibilities

| Role | Responsibilities |
|---|---|
| Employee | View the devices currently assigned to them. |
| IT Support | Register devices, record handovers and returns, and track maintenance. |
| IT Supervisor | Monitor devices, review their history, approve transfers, and retire devices. |
| Administrator | Manage accounts, roles, and reference data such as asset types and tags. |

## 3. Core entities and relationships

| Entity | What it stores | Main fields |
|---|---|---|
| AssetType | A category such as Laptop or Monitor | Id, Name |
| Asset | One physical device and its current status | Id, AssetTag, SerialNumber, Manufacturer, Model, PurchaseDate, PurchaseCost, Status, AssetTypeId |
| Employee | A person who can hold a device | Id, FullName, Email, IsActive, UserId (optional link to a login account) |
| Assignment | One period when an employee was responsible for a device | Id, AssetId, EmployeeId, AssignedAt, ReturnedAt, Notes |
| MaintenanceRecord | One maintenance job and its outcome | Id, AssetId, IssueDescription, StartedAt, CompletedAt, Notes, Outcome |
| AssetStatusHistory | One change to a device's status | Id, AssetId, OldStatus, NewStatus, ChangedAt, ChangedBy, Reason |
| Tag | A label used to classify devices (for example Remote-Work) | Id, Name (unique) |
| AssetTagLink | Join table between Asset and Tag | AssetId, TagId (composite key) |

I chose a separate Assignment table because the same laptop can go to different people over time. Each handover gets its own record, so IT can see who had the device before.

I keep the current status on Asset so IT can filter the device list easily. AssetStatusHistory records how the status changed. AssetType is a table so an administrator can add a category without changing the code.

I added Tag because the instructor asked for a many-to-many relationship. One device can have several labels, and one label can mark many devices. Tags help with searching and filtering without adding many type-specific fields to the model.

## 4. ERD

```mermaid
erDiagram
    AssetType ||--o{ Asset : categorizes
    Asset ||--o{ Assignment : has
    Employee ||--o{ Assignment : receives
    Asset ||--o{ MaintenanceRecord : has
    Asset ||--o{ AssetStatusHistory : has
    Asset ||--o{ AssetTagLink : labelled
    Tag ||--o{ AssetTagLink : used
```

Asset to Assignment and Employee to Assignment are both one-to-many relationships. Together, they represent a many-to-many relationship between employees and assets over time. An employee can hold different devices, and a device can go to different employees. Each Assignment links one employee to one device and stores the handover dates.

Asset and Tag are many-to-many through AssetTagLink, which has a composite key (AssetId, TagId).

An asset can have several assignments in its history and only one open assignment at a time.

## 5. Asset lifecycle and valid status transitions

| From | To | When |
|---|---|---|
| Available | Assigned | IT hands the device to an active employee and opens an assignment. |
| Assigned | Available or Damaged | IT receives the device, closes the assignment, and records its condition. |
| Assigned | Assigned | A transfer is approved and the handover is confirmed. The system closes the old assignment and opens the new one in a single operation. |
| Available | Damaged | IT finds damage on a device already in its custody. |
| Available or Damaged | Under Maintenance | IT has the device and starts a maintenance job. |
| Under Maintenance | Available or Damaged | IT finishes the job and records whether the device can be used. |
| Available or Assigned | Lost | IT reports the device missing. Any open assignment stays open during the review. |
| Lost | Assigned, Available, or Damaged | If the device is found with the same employee and their assignment is still open, it goes back to Assigned. If IT receives it, IT closes any open assignment and records its condition. |
| Available or Damaged | Retired | The supervisor approves retirement after any open assignment or maintenance job is closed. |

A return is an event. The status after the return depends on the device's condition.

If an employee leaves while holding a device, their assignment stays pending return. The device stays linked to that employee until IT records what actually happened to it. For the first version, I would identify a pending return by an open assignment for an inactive employee.

## 6. How the system keeps history

- **Assignment and return.** When IT hands over a device, the system creates an Assignment with an `AssignedAt` date. When IT confirms the return, the system fills in `ReturnedAt`. An empty `ReturnedAt` means the assignment is still open.
- **Transfer.** If a laptop moves from Ahmed to Sara, the system closes Ahmed's assignment and opens Sara's assignment together. Ahmed's record stays in the history, and the laptop stays Assigned.
- **Maintenance.** Each job gets its own record with the issue and start date. When the work finishes, IT adds the completion date, notes, and outcome.
- **Status changes.** The system records the old status, the new status, who changed it, when, and why. If the status stays Assigned during a transfer, the two Assignment records still show what happened.

## 7. Main business rules

1. Each device has a unique asset tag and serial number. The database should enforce both.
2. A device can have only one open assignment. The system checks this before handover, and the database enforces it.
3. A normal handover requires an Available device and an active employee.
4. When an employee leaves, any outstanding assignment stays pending until IT records the actual return or confirmed transfer.
5. A transfer closes the current assignment and opens the next one in the same database transaction. If one change fails, neither change is saved.
6. IT must have the device before starting maintenance. A device can have only one open maintenance job.
7. Retirement requires supervisor approval and a device with no open assignment or maintenance job.
8. Tag names are unique. A device can have many tags, and a tag can be used on many devices.

## 8. Proposed API operations

The internal web pages would let staff look up devices, record handovers and returns, track maintenance, and see a small dashboard.

| Method and route | Purpose |
|---|---|
| `GET /api/assets` | Search by tag, serial number, model, or employee. Filter by type, status, tag, or assignment state. Support sorting and pagination. |
| `GET /api/assets/{id}` | View a device, who has it, and its history. |
| `POST /api/assets` | Register a device. |
| `POST /api/assets/{id}/assignments` | Record a handover. |
| `POST /api/assets/{id}/return` | Record a return and the device's condition. |
| `POST /api/assets/{id}/transfer` | Record an approved transfer as one operation. |
| `POST /api/assets/{id}/maintenance` | Start a maintenance job. |
| `POST /api/assets/{id}/maintenance/{recordId}/complete` | Finish a maintenance job and record its outcome. |
| `POST /api/assets/{id}/status` | Report a device lost or damaged, or record its recovery. |
| `POST /api/assets/{id}/retire` | Retire a device after supervisor approval. |
| `POST /api/assets/{id}/tags` | Add a tag to a device. |
| `GET /api/tags` | List tags. |
| `GET /api/me/assets` | Show the signed-in employee their current assignments. |
| `GET /api/dashboard` | Show counts by status and type, plus recent handovers and returns. |
| `GET /api/asset-types` | List asset categories. |
| `POST /api/asset-types` | Add an asset category. |
| `PUT /api/users/{id}/roles` | Update a user's roles. |

I would return `400` for invalid input, `404` when a record cannot be found, and `409` when the request conflicts with the current state. For example, trying to assign a device that already has an open assignment would return `409`.

## 9. Authentication and authorization

I would use ASP.NET Core Identity to manage accounts and roles. The internal web pages would use cookie login, and the Web API would use JWT bearer authentication. This is the setup I practiced during training.

- An employee can view their own assignments. The system finds the employee record using the signed-in account ID.
- IT Support can look up devices and record handovers, returns, and maintenance.
- The supervisor can review devices, approve transfers, and retire devices. I would use a named policy for retirement so the same rule applies to the web page and the API.
- The administrator manages accounts, roles, asset types, and tags.

The API returns `401` when the request has no valid authentication. It returns `403` when the user is authenticated but lacks permission for the action.

## 10. Questions, instructor answers, and working assumptions

### Instructor answers

| Question | Answer | Design decision |
|---|---|---|
| Employee leaves while holding a device | The custody stays pending | The assignment stays open until IT records the return. The employee is marked inactive. |
| Transfer between employees | One operation | Close the old assignment and open a new one in a single transaction. |
| Type-specific details such as RAM | Not needed; focus on useful relations | Keep only the fields devices have in common for now. |
| Relationship types | One-to-many and many-to-many | Asset to Assignment is one-to-many. Asset to Tag is many-to-many. |

### Working assumptions

- I assume the company disables the login when an employee leaves. The asset assignment stays pending until IT records what happened to the device.
- The first version uses the fields that devices have in common. For example, laptop RAM can be added later if needed.
- An unrecovered device stays Lost while IT reviews the case.
- Retirement is final in the first version.
- The dashboard shows the latest ten handover and return events.