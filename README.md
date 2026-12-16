# 🧩 SmagerUp Core (SUC)

**SmagerUp Core (SUC)** is the backbone of the **SmagerUp ecosystem**, responsible for managing and licensing modular web components — from JavaScript logic to HTML and CSS content. It powers **SmagerUp Studio (SUS)** by providing secure, versioned, and license-aware content delivery through a unified API.

---

## 🚀 Key Features

- 🔐 **JWT Authentication** — Secure token-based access for SmagerUp Studio clients.  
- 📦 **Modular Content Management** — Hosts JavaScript, HTML, and CSS modules with version control.  
- 🧾 **License Enforcement** — Supports free, paid, and commercial-use licensing per module.  
- ⚙️ **Dapper-based Data Layer** — High-performance and lightweight SQL access.  
- 🌐 **Unified API Response** — Standardized success/fail structure across all endpoints.  
- 🧩 **Integration Ready** — Designed for seamless communication with SmagerUp Studio (SUS).  

---

## ⚙️ Overview

SUC acts as the **engine and license authority** for all modules used in SmagerUp Studio.  
Each module or library hosted in SUC is versioned, licensed (free or paid), and accessible only through authentication.

| System | Code Name | Description |
|---------|------------|--------------|
| **SmagerUp Core** | `SUC` | Backend API that stores, secures, and licenses all JS modules. |
| **SmagerUp Client Studio** | `SUS` | Frontend app builder that connects to SUC for modules and resources. |

---

## Component database actions

Components use `POST /suc/data/execute` or `POST /sus/data/execute`. The old
`/admin` and `/client` API routes are no longer available. Apply
`AddResourceSharing.sql`, `AddExternalTypeToIncludes.sql`, and
`AddComponentResourceSequence.sql` before installing the component actions.

Run the following from the repository root for each database, replacing the
server, database, and audit user ID. For SUC use the variables shown; for SUS
use `Prefix "su_"`, `HasPrice "0"`, and
`PriceExpression "CAST(0 AS decimal(10,2))"`.

```powershell
$vars = @(
    ':setvar Prefix ""',
    ':setvar HasPrice "1"',
    ':setvar PriceExpression "c.Price"',
    ':setvar SyncUserId "<audit-user-guid>"'
)
$sql = $vars + (Get-Content .\backup\scripts\ComponentActions.sql) +
    (Get-Content .\backup\scripts\RegisterComponentActions.sql)
$sql | sqlcmd -S '<server>' -E -C -d '<database>' -b
if ($LASTEXITCODE -ne 0) { throw 'Component action installation failed.' }
```

Registration runs `Actions_sync` or `su_Actions_sync`. Any unrelated procedures
newly registered by sync are disabled so they are not exposed through the data
API. Registration refuses to run if an active action references a missing
procedure, and preserves existing deleted-action audit fields. Run it for each
SUS database as well as the SUC database.

