# MCP request and response samples

This companion document to [admin-mcp.md](../admin-mcp.md) provides realistic `tools/call` inputs and structured JSON payloads across discovery, querying, validation errors, direct writes, staged approvals, operational insights, and promoted domain actions.

> [!NOTE]
> In the MCP protocol, tool results return inside `content: [{ type: "text", text: "..." }]` (and optionally `structuredContent`). For readability, the samples below show the decoded JSON payload directly alongside `isError` when an error occurs.

## 1. Progressive discovery (`list_resources` -> `describe_resource`)

### `list_resources`

**Request:**

```json
{
  "name": "list_resources",
  "arguments": {}
}
```

**Response (`isError: false`):**

```json
{
  "resources": [
    {
      "slug": "products",
      "singularLabel": "product",
      "pluralLabel": "products",
      "description": "Storefront catalog products, SKUs, inventory levels, and pricing.",
      "capabilities": {
        "read": true,
        "create": false,
        "update": "approval_required",
        "delete": "approval_required"
      },
      "scopes": ["all", "active", "low-stock", "under-50"],
      "defaultScope": "all",
      "searchEnabled": true
    },
    {
      "slug": "orders",
      "singularLabel": "order",
      "pluralLabel": "orders",
      "description": "Customer orders. Use the 'sla-at-risk' scope for delayed shipments and 'high-value-open' for orders over $500 awaiting fulfillment.",
      "capabilities": {
        "read": true,
        "create": false,
        "update": false,
        "delete": false
      },
      "actions": ["refund_order"],
      "scopes": ["all", "open", "sla-at-risk", "high-value-open"],
      "defaultScope": "open",
      "searchEnabled": true
    },
    {
      "slug": "customers",
      "singularLabel": "customer",
      "pluralLabel": "customers",
      "description": "External CRM customer records synchronized from the billing provider.",
      "capabilities": {
        "read": true,
        "create": false,
        "update": false,
        "delete": false
      },
      "scopes": ["all", "vip"],
      "defaultScope": "all",
      "searchEnabled": true
    },
    {
      "slug": "tags",
      "singularLabel": "tag",
      "pluralLabel": "tags",
      "description": "Storefront merchandising tags applied to products.",
      "capabilities": {
        "read": true,
        "create": true,
        "update": true,
        "delete": false
      },
      "scopes": [],
      "searchEnabled": true
    },
    {
      "slug": "users",
      "singularLabel": "user",
      "pluralLabel": "users",
      "description": "Application user accounts, departments, and assigned roles.",
      "capabilities": {
        "read": true,
        "create": "approval_required",
        "update": false,
        "delete": false
      },
      "scopes": [],
      "searchEnabled": true
    },
    {
      "slug": "webhook-deliveries",
      "singularLabel": "webhook delivery",
      "pluralLabel": "webhook deliveries",
      "description": "Outbound webhook delivery attempts, HTTP status codes, and retry diagnostics.",
      "capabilities": {
        "read": true,
        "create": false,
        "update": false,
        "delete": false
      },
      "scopes": ["failed-24h", "retrying", "all"],
      "defaultScope": "failed-24h",
      "searchEnabled": true
    }
  ]
}
```

### `describe_resource` (shared scopes & search + staged writes: `products`)

**Request:**

```json
{
  "name": "describe_resource",
  "arguments": {
    "resource": "products"
  }
}
```

**Response (`isError: false`):**

```json
{
  "slug": "products",
  "singularLabel": "product",
  "pluralLabel": "products",
  "description": "Storefront catalog products, SKUs, inventory levels, and pricing.",
  "keyField": "id",
  "defaultSort": { "field": "name", "direction": "asc" },
  "paging": { "defaultPageSize": 25, "maxPageSize": 100 },
  "scopes": [
    { "id": "all", "title": "All products", "description": "Every catalog product regardless of status.", "default": true },
    { "id": "active", "title": "Active", "description": "Published products available for purchase." },
    { "id": "low-stock", "title": "Low stock", "description": "Active products with fewer than 10 units in stock." },
    { "id": "under-50", "title": "Under 50", "description": "Products priced below 50.00." }
  ],
  "search": {
    "enabled": true,
    "hint": "Search by product name or SKU..."
  },
  "fields": [
    {
      "name": "id",
      "type": "integer",
      "nullable": false,
      "filterable": true,
      "operators": ["eq", "neq", "gt", "gte", "lt", "lte", "in", "not_in"],
      "sortable": true,
      "includeInListByDefault": true
    },
    {
      "name": "details.sku",
      "type": "string",
      "nullable": false,
      "description": "Unique warehouse SKU in AAA-000 format (e.g. WDG-001).",
      "filterable": true,
      "operators": ["eq", "neq", "contains", "starts_with", "in", "not_in"],
      "sortable": true,
      "includeInListByDefault": true
    },
    {
      "name": "name",
      "type": "string",
      "nullable": false,
      "filterable": true,
      "operators": ["eq", "neq", "contains", "starts_with"],
      "sortable": true,
      "includeInListByDefault": true
    },
    {
      "name": "status",
      "type": "string",
      "nullable": false,
      "values": ["Draft", "Active", "Discontinued"],
      "filterable": true,
      "operators": ["eq", "neq", "in", "not_in"],
      "sortable": true,
      "includeInListByDefault": true
    },
    {
      "name": "price",
      "type": "number",
      "nullable": false,
      "description": "Customer-facing unit price in USD.",
      "filterable": true,
      "operators": ["eq", "neq", "gt", "gte", "lt", "lte"],
      "sortable": true,
      "includeInListByDefault": true
    },
    {
      "name": "stockQuantity",
      "type": "integer",
      "nullable": false,
      "filterable": true,
      "operators": ["eq", "neq", "gt", "gte", "lt", "lte"],
      "sortable": true,
      "includeInListByDefault": true
    },
    {
      "name": "categoryId",
      "type": "integer",
      "nullable": true,
      "referenceResource": "categories",
      "filterable": true,
      "operators": ["eq", "neq", "in", "not_in", "is_null"],
      "sortable": true,
      "includeInListByDefault": true
    },
    {
      "name": "category",
      "type": "reference",
      "nullable": true,
      "referenceResource": "categories",
      "description": "Shallow { key, title } reference. Filter using 'categoryId'.",
      "filterable": false,
      "sortable": false,
      "includeInListByDefault": true
    },
    {
      "name": "tags",
      "type": "reference_array",
      "nullable": false,
      "referenceResource": "tags",
      "filterable": false,
      "sortable": false,
      "includeInListByDefault": true
    },
    {
      "name": "longDescription",
      "type": "string",
      "nullable": true,
      "description": "Full storefront marketing copy (HTML stripped).",
      "filterable": false,
      "sortable": false,
      "includeInListByDefault": false
    }
  ],
  "mutations": {
    "create": { "enabled": false },
    "update": {
      "enabled": true,
      "approval": "always",
      "requireReason": true,
      "fields": [
        { "name": "price", "type": "number", "required": false, "description": "New unit price in USD. Cannot drop by more than 50% in one change." },
        { "name": "stockQuantity", "type": "integer", "required": false, "description": "Updated warehouse stock count." },
        { "name": "tags", "type": "array<integer>", "required": false, "referenceResource": "tags", "description": "Replacement list of tag IDs." }
      ]
    },
    "delete": {
      "enabled": true,
      "approval": "always",
      "requireReason": true
    }
  }
}
```

### `describe_resource` (MCP-overridden scopes/search + promoted action: `orders`)

**Request:**

```json
{
  "name": "describe_resource",
  "arguments": {
    "resource": "orders"
  }
}
```

**Response (`isError: false`, excerpt showing MCP overrides and actions):**

```json
{
  "slug": "orders",
  "description": "Customer orders. Use the 'sla-at-risk' scope for delayed shipments and 'high-value-open' for orders over $500 awaiting fulfillment.",
  "keyField": "id",
  "defaultSort": { "field": "createdAtUtc", "direction": "desc" },
  "scopes": [
    { "id": "all", "title": "All orders", "description": "Every order including completed and cancelled." },
    { "id": "open", "title": "Open", "description": "Paid or processing orders not yet shipped.", "default": true },
    { "id": "sla-at-risk", "title": "SLA at risk", "description": "Unshipped orders older than 48 hours." },
    { "id": "high-value-open", "title": "High-value open", "description": "Unshipped paid orders with total >= $500." }
  ],
  "search": {
    "enabled": true,
    "hint": "Matches order number (e.g. ORD-1042), customer email, or carrier tracking number."
  },
  "mutations": {
    "create": { "enabled": false },
    "update": { "enabled": false },
    "delete": { "enabled": false }
  },
  "actions": [
    {
      "name": "refund",
      "toolName": "refund_order",
      "description": "Issues a full or partial payment refund for a paid order via the payment gateway.",
      "approval": "conditional"
    }
  ]
}
```

## 2. Layered querying (`list_records`) and full inspection (`get_record`)

### `list_records` with scope, search, flat filters, sort, and field projection

**Request:**

```json
{
  "name": "list_records",
  "arguments": {
    "resource": "products",
    "scope": "low-stock",
    "search": "backpack",
    "filters": [
      { "field": "price", "op": "gte", "value": 50 },
      { "field": "categoryId", "op": "in", "value": [3, 5] }
    ],
    "sort": { "field": "price", "direction": "desc" },
    "fields": ["id", "details.sku", "name", "price", "stockQuantity", "category"],
    "page": 1,
    "pageSize": 10
  }
}
```

**Response (`isError: false`):**

```json
{
  "resource": "products",
  "scope": "low-stock",
  "page": 1,
  "pageSize": 10,
  "totalCount": 2,
  "hasMore": false,
  "records": [
    {
      "key": "42",
      "title": "Outdoor Gear / Alpine 40L Backpack",
      "data": {
        "id": 42,
        "details.sku": "OUT-042",
        "name": "Alpine 40L Backpack",
        "price": 129.00,
        "stockQuantity": 4,
        "category": { "key": "3", "title": "Outdoor Gear" }
      }
    },
    {
      "key": "58",
      "title": "Travel Packs / Weekender Carry-On Backpack",
      "data": {
        "id": 58,
        "details.sku": "TRV-058",
        "name": "Weekender Carry-On Backpack",
        "price": 89.50,
        "stockQuantity": 7,
        "category": { "key": "5", "title": "Travel Packs" }
      }
    }
  ]
}
```

### `get_record` (includes fields omitted from default list projection)

**Request:**

```json
{
  "name": "get_record",
  "arguments": {
    "resource": "products",
    "key": "42"
  }
}
```

**Response (`isError: false`):**

```json
{
  "resource": "products",
  "key": "42",
  "title": "Outdoor Gear / Alpine 40L Backpack",
  "data": {
    "id": 42,
    "details.sku": "OUT-042",
    "name": "Alpine 40L Backpack",
    "status": "Active",
    "price": 129.00,
    "stockQuantity": 4,
    "categoryId": 3,
    "category": { "key": "3", "title": "Outdoor Gear" },
    "tags": [
      { "key": "1", "title": "Bestseller" },
      { "key": "6", "title": "Carry-On" }
    ],
    "longDescription": "Weather-resistant 40-liter alpine pack with aluminum frame stay and hydration sleeve."
  }
}
```

## 3. Self-correcting error responses (`isError: true`)

Every error returns a structured machine-readable code and actionable valid options so the agent fixes its call in a single turn without guessing.

### Invalid scope, unknown field, or unsupported operator

**Request:**

```json
{
  "name": "list_records",
  "arguments": {
    "resource": "products",
    "scope": "out-of-stock",
    "filters": [
      { "field": "longDescription", "op": "contains", "value": "waterproof" },
      { "field": "price", "op": "contains", "value": "50" }
    ]
  }
}
```

**Response (`isError: true`):**

```json
{
  "error": "invalid_query",
  "message": "The query for 'products' contains invalid parameters. Call describe_resource('products') for the full contract.",
  "details": [
    {
      "parameter": "scope",
      "reason": "Unknown scope 'out-of-stock'.",
      "validValues": ["all", "active", "low-stock", "under-50"]
    },
    {
      "parameter": "filters[0]",
      "field": "longDescription",
      "reason": "Field 'longDescription' is not filterable.",
      "filterableFields": ["id", "details.sku", "name", "status", "price", "stockQuantity", "categoryId"]
    },
    {
      "parameter": "filters[1]",
      "field": "price",
      "reason": "Operator 'contains' is not supported for numeric field 'price'.",
      "validOperators": ["eq", "neq", "gt", "gte", "lt", "lte"]
    }
  ]
}
```

### Non-allowlisted write field or read-only resource

**Request:**

```json
{
  "name": "update_record",
  "arguments": {
    "resource": "products",
    "key": "42",
    "data": {
      "price": 119.00,
      "internalCostPrice": 10.00
    },
    "reason": "Seasonal discount."
  }
}
```

**Response (`isError: true`):**

```json
{
  "error": "field_not_writable",
  "message": "Field 'internalCostPrice' cannot be updated via MCP on 'products'.",
  "writableFields": ["price", "stockQuantity", "tags"]
}
```

### Business rule validation failure BEFORE staging

When `OnUpdating` or `DataAnnotations` fails, the server rejects immediately without creating a broken proposal in the Admin Panel Approvals inbox.

**Request:**

```json
{
  "name": "update_record",
  "arguments": {
    "resource": "products",
    "key": "42",
    "data": {
      "price": 40.00
    },
    "reason": "Clearance sale."
  }
}
```

**Response (`isError: true`):**

```json
{
  "error": "validation_failed",
  "message": "The proposed update to product #42 failed validation and was not applied or staged.",
  "validationErrors": [
    {
      "field": "price",
      "message": "The price cannot drop by more than 50% in a single change."
    }
  ]
}
```

### Missing mandatory `reason`

**Response (`isError: true`):**

```json
{
  "error": "reason_required",
  "message": "Updating 'products' via MCP requires a non-empty 'reason' explaining why this change is needed."
}
```

### Record not found / Authorization denied

```json
{
  "error": "not_found",
  "message": "No 'products' record exists with key '9999'."
}
```

```json
{
  "error": "forbidden",
  "message": "Your account is not authorized to perform 'delete' on resource 'products'."
}
```

## 4. Direct mutations (`status: "applied"`)

### Direct `create_record` on `tags` (Scenario 8)

**Request:**

```json
{
  "name": "create_record",
  "arguments": {
    "resource": "tags",
    "data": {
      "name": "Winter Clearance",
      "slug": "winter-clearance"
    }
  }
}
```

**Response (`isError: false`):**

```json
{
  "status": "applied",
  "resource": "tags",
  "key": "14",
  "title": "Winter Clearance",
  "data": {
    "id": 14,
    "name": "Winter Clearance",
    "slug": "winter-clearance"
  }
}
```

### Conditional `update_record` that passes without staging (Scenario 10)

When an `OperationsLead` adjusts `stockQuantity` on `products`, `RequireApprovalWhen` returns `false` and the update applies immediately.

**Request:**

```json
{
  "name": "update_record",
  "arguments": {
    "resource": "products",
    "key": "42",
    "data": {
      "stockQuantity": 24
    },
    "reason": "Received warehouse restock shipment PO-8821."
  }
}
```

**Response (`isError: false`):**

```json
{
  "status": "applied",
  "resource": "products",
  "key": "42",
  "title": "Outdoor Gear / Alpine 40L Backpack",
  "changes": [
    { "field": "stockQuantity", "before": 4, "after": 24 }
  ]
}
```

Note: `key` always reflects `ResourceOperationResult.Key`. For append-only versioned resources that call `EfCoreSaveContext.ReplaceWith(next)` in `OnUpdating`, `key` returns the newly created version's key rather than the superseded key.

## 5. Staged mutations and Approval Queue lifecycle

### Staged `update_record` returning a non-blocking receipt

**Request:**

```json
{
  "name": "update_record",
  "arguments": {
    "resource": "products",
    "key": "42",
    "data": {
      "price": 109.00,
      "tags": [1, 6, 14]
    },
    "reason": "Match competitor winter promo while keeping margin above threshold."
  }
}
```

**Response (`isError: false`):**

```json
{
  "status": "pending_approval",
  "changeRequestId": "cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0",
  "operation": "update",
  "resource": "products",
  "key": "42",
  "summary": "Update product OUT-042 (Alpine 40L Backpack)",
  "reason": "Match competitor winter promo while keeping margin above threshold.",
  "changes": [
    { "field": "price", "before": 129.00, "after": 109.00 },
    { "field": "tags", "before": [1, 6], "after": [1, 6, 14] }
  ],
  "reviewUrl": "https://admin.voyager.example.com/stellaradmin/approvals/cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0",
  "expiresAtUtc": "2026-12-08T21:30:00Z",
  "nextStep": "Share the reviewUrl with a human admin to approve or decline this change. You can check its status later with get_change_request."
}
```

### Staged `delete_record` returning a non-blocking receipt

**Request:**

```json
{
  "name": "delete_record",
  "arguments": {
    "resource": "products",
    "key": "19",
    "reason": "Discontinued seasonal SKU with zero open orders."
  }
}
```

**Response (`isError: false`):**

```json
{
  "status": "pending_approval",
  "changeRequestId": "cr_01JFK9Z0P4K7M1R2C8D9E3F5A1",
  "operation": "delete",
  "resource": "products",
  "key": "19",
  "summary": "Delete product SUM-019 (Canvas Beach Tote)",
  "reason": "Discontinued seasonal SKU with zero open orders.",
  "reviewUrl": "https://admin.voyager.example.com/stellaradmin/approvals/cr_01JFK9Z0P4K7M1R2C8D9E3F5A1",
  "expiresAtUtc": "2026-12-09T09:30:00Z",
  "nextStep": "A human admin must approve this deletion in the Admin Panel before the record is removed."
}
```

### Checking status with `get_change_request` across outcomes

**Request:**

```json
{
  "name": "get_change_request",
  "arguments": {
    "changeRequestId": "cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0"
  }
}
```

**Outcome A — Still awaiting review (`pending`):**

```json
{
  "changeRequestId": "cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0",
  "status": "pending",
  "operation": "update",
  "resource": "products",
  "key": "42",
  "summary": "Update product OUT-042 (Alpine 40L Backpack)",
  "reviewUrl": "https://admin.voyager.example.com/stellaradmin/approvals/cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0",
  "submittedAtUtc": "2026-12-08T09:30:00Z",
  "expiresAtUtc": "2026-12-08T21:30:00Z"
}
```

**Outcome B — Approved and applied by a human admin (`approved`):**

```json
{
  "changeRequestId": "cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0",
  "status": "approved",
  "operation": "update",
  "resource": "products",
  "key": "42",
  "reviewedBy": "Sarah Chen",
  "reviewerComment": "Confirmed margin is healthy at $109.",
  "reviewedAtUtc": "2026-12-08T09:41:12Z",
  "appliedAtUtc": "2026-12-08T09:41:12Z"
}
```

When an approved edit replaces the record key via `EfCoreSaveContext.ReplaceWith(next)`, this response also includes `"appliedRecordKey"` alongside the original `"key"`.

**Outcome C — Declined by a human admin (`declined`):**

```json
{
  "changeRequestId": "cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0",
  "status": "declined",
  "operation": "update",
  "resource": "products",
  "key": "42",
  "reviewedBy": "Sarah Chen",
  "reviewerComment": "Hold off on discounting Outdoor Gear until Friday's campaign launch.",
  "reviewedAtUtc": "2026-12-08T09:41:12Z"
}
```

**Outcome D — Stale record conflict detected when reviewer attempted to apply (`conflict`):**

```json
{
  "changeRequestId": "cr_01JFK9X4M2T8V7Q1N3W6B5Z9H0",
  "status": "conflict",
  "operation": "update",
  "resource": "products",
  "key": "42",
  "message": "Product #42 was modified after this change request was staged (price changed from 129.00 to 115.00). Inspect the latest record with get_record and submit a new update if still needed."
}
```

### Withdrawing a pending proposal (`cancel_change_request`)

**Request:**

```json
{
  "name": "cancel_change_request",
  "arguments": {
    "changeRequestId": "cr_01JFK9Z0P4K7M1R2C8D9E3F5A1",
    "reason": "Found 2 pending replacement claims referencing SKU SUM-019."
  }
}
```

**Response (`isError: false`):**

```json
{
  "changeRequestId": "cr_01JFK9Z0P4K7M1R2C8D9E3F5A1",
  "status": "cancelled",
  "cancelledAtUtc": "2026-12-08T09:34:05Z"
}
```

## 6. Tier 2 operational insights (`list_insights` & `get_insight`)

### `list_insights`

**Request:**

```json
{
  "name": "list_insights",
  "arguments": {}
}
```

**Response (`isError: false`):**

```json
{
  "insights": [
    {
      "slug": "catalog-stats",
      "title": "Catalog",
      "source": "home-widget",
      "description": "High-level catalog counts: total products, active categories, low-stock count, and average unit price.",
      "parameters": {}
    },
    {
      "slug": "top-categories",
      "title": "Top categories",
      "source": "home-widget",
      "description": "Top categories ranked by product count and average price. Accepts optional 'count' (1-20).",
      "parameters": {
        "count": { "type": "integer", "default": 5, "minimum": 1, "maximum": 20 }
      }
    },
    {
      "slug": "product-price-summary",
      "title": "Price summary",
      "source": "resource-widget",
      "resource": "products",
      "description": "Min, max, average, and count of product prices for an optional scope and search term.",
      "parameters": {
        "scope": { "type": "string", "required": false },
        "search": { "type": "string", "required": false }
      }
    },
    {
      "slug": "category-summary",
      "title": "Category summary",
      "source": "resource-data-layout",
      "resource": "products",
      "description": "Per-category product counts and average prices, optionally filtered by product scope and search.",
      "parameters": {
        "scope": { "type": "string", "required": false },
        "search": { "type": "string", "required": false }
      }
    }
  ]
}
```

### `get_insight`

**Request:**

```json
{
  "name": "get_insight",
  "arguments": {
    "insight": "category-summary",
    "parameters": {
      "scope": "low-stock"
    }
  }
}
```

**Response (`isError: false`):**

```json
{
  "insight": "category-summary",
  "parameters": { "scope": "low-stock" },
  "data": [
    { "categoryId": 3, "category": "Outdoor Gear", "products": 5, "average": 114.20 },
    { "categoryId": 5, "category": "Travel Packs", "products": 3, "average": 79.83 },
    { "categoryId": 2, "category": "Accessories", "products": 2, "average": 24.50 }
  ]
}
```

## 7. Tier 3 promoted domain action (`refund_order`)

### Case A — Below approval threshold ($35.00 < $100.00): executes directly

**Request:**

```json
{
  "name": "refund_order",
  "arguments": {
    "key": "1042",
    "amount": 35.00,
    "reason": "Partial goodwill credit for 2-day carrier delay.",
    "restockItems": false
  }
}
```

**Response (`isError: false`):**

```json
{
  "status": "applied",
  "action": "refund_order",
  "resource": "orders",
  "key": "1042",
  "result": {
    "refundId": "re_3Q8x9L2eZvKYlo2C0kR4f8a1",
    "orderNumber": "ORD-1042",
    "refundedAmount": 35.00,
    "remainingBalance": 214.00
  }
}
```

### Case B — At or above approval threshold ($214.00 >= $100.00): staged for approval

**Request:**

```json
{
  "name": "refund_order",
  "arguments": {
    "key": "1042",
    "amount": 214.00,
    "reason": "Customer returned remaining items in undamaged condition.",
    "restockItems": true
  }
}
```

**Response (`isError: false`):**

```json
{
  "status": "pending_approval",
  "changeRequestId": "cr_01JFKA2B8V9C4D6E1F3G5H7J9K",
  "operation": "action:refund",
  "toolName": "refund_order",
  "resource": "orders",
  "key": "1042",
  "summary": "Refund $214.00 on Order #ORD-1042 (Customer returned remaining items in undamaged condition.)",
  "input": {
    "amount": 214.00,
    "reason": "Customer returned remaining items in undamaged condition.",
    "restockItems": true
  },
  "reviewUrl": "https://admin.voyager.example.com/stellaradmin/approvals/cr_01JFKA2B8V9C4D6E1F3G5H7J9K",
  "expiresAtUtc": "2026-12-09T09:45:00Z",
  "nextStep": "Refunds of $100.00 or more require human approval. Share the reviewUrl with an administrator or check status with get_change_request."
}
```
