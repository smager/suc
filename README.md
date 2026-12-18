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
`AddComponentResourceSequence.sql`, and `AddComponentIncludeSequence.sql`
before installing the component actions.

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

Sync generates an `ActionCode` only when it is empty; existing generated codes
are retained. After registration, read the six `ComponentStudio` action codes
from each database and update `componentActionCodes` in
`client-web/ui/site/js/su-api.js`. Codes differ between databases, so each
deployed UI must use the codes for its SUC and SUS databases.

Component save requests pass fields directly in `parameters`. The `resources`
and `includes` parameters are arrays; `BuildParameters` serializes each array
for the stored procedure, which saves the component and its lists atomically.
Resource and include sequence numbers are optional; lower numbers appear first
and unnumbered entries follow.

For a non-local site, `client-web/config.site.local.json` can override
`config.json` with site-specific `ApiUrl` and `ApiKey` values. This file is
gitignored but is readable by browsers; do not put server secrets in it.
Localhost continues to use `config.local.json` when present.

## Standalone resource database actions

Resources can also be managed independently of components through
`ResourceActions.sql` and `RegisterResourceActions.sql` using the same SQLCMD
variables (`Prefix`, `HasPrice`, and `SyncUserId`) as component actions.
After registration, update `resourceActionCodes` in
`client-web/ui/site/js/su-api.js` with the four `ResourceStudio` action codes
for each database.


