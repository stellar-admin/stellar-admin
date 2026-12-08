# MCP tool catalog, annotations, and schemas

This companion document to [admin-mcp.md](../admin-mcp.md) shows the actual MCP protocol surface generated from the sample configurations in [host-setup-and-security.md](host-setup-and-security.md), [resource-configs-cascading-and-reads.md](resource-configs-cascading-and-reads.md), and [resource-configs-mutations-and-approvals.md](resource-configs-mutations-and-approvals.md).

## 1. Server `initialize` result

When an MCP client connects to `/stellaradmin/mcp`, the server advertises its capabilities and injects operational `instructions` guiding the model to discover schemas before querying or mutating records.

```json
{
  "protocolVersion": "2025-06-18",
  "capabilities": {
    "tools": {
      "listChanged": true
    },
    "resources": {
      "subscribe": false,
      "listChanged": false
    }
  },
  "serverInfo": {
    "name": "Voyager Travel Admin",
    "version": "1.0.0"
  },
  "instructions": "You are connected to the Voyager Travel operations admin server. Always call describe_resource before querying or modifying a resource for the first time in a session. Prefer named scopes and insights over paginating raw records. Some writes and deletes return status 'pending_approval' with a reviewUrl for a human admin to approve in the StellarAdmin UI."
}
```

## 2. Dynamic per-user tool pruning

Via `WithListToolsHandler`, `StellarAdmin.Mcp` computes `tools/list` dynamically for the authenticated `ClaimsPrincipal` and endpoint mode. Tools with zero authorized resources are omitted completely, and every `resource` argument's `enum` contains only the slugs the caller can actually use for that specific operation.

| Caller / Endpoint | Tools advertised in `tools/list` | `resource` enum on `list_records` | `resource` enum on `update_record` | `resource` enum on `delete_record` |
| --- | --- | --- | --- | --- |
| **`/stellaradmin/mcp/readonly`** | `list_resources`, `describe_resource`, `list_records`, `get_record`, `list_insights`, `get_insight` | `["products", "orders", "customers", "tags"]` | *(tool omitted)* | *(tool omitted)* |
| **Support Analyst** (no write roles) | `list_resources`, `describe_resource`, `list_records`, `get_record`, `list_insights`, `get_insight` | `["products", "orders", "customers", "tags", "webhook-deliveries"]` | *(tool omitted)* | *(tool omitted)* |
| **Operations Operator** (can edit products & tags, invite users, refund orders) | Discovery + Read + `create_record`, `update_record`, `get_change_request`, `cancel_change_request`, Insights + `refund_order` | `["products", "orders", "customers", "tags", "users"]` | `["products", "tags"]` | *(tool omitted)* |
| **Administrator** (full access) | Full catalog below (12 tools total) | `["products", "orders", "customers", "tags", "users", "webhook-deliveries"]` | `["products", "tags"]` | `["products"]` |

Notice that even with approvals enabled, there is intentionally **no** `approve_change_request` or `decline_change_request` MCP tool. Approvals can only be executed by an authenticated human reviewer inside the StellarAdmin UI.

## 3. Complete `tools/list` response (Administrator session)

Every tool sets all four `annotations` explicitly (`readOnlyHint`, `destructiveHint`, `idempotentHint`, `openWorldHint`) so MCP clients never default read tools to `destructiveHint: true`.

```json
{
  "tools": [
    {
      "name": "list_resources",
      "description": "Lists all admin resources available to the current user, including slugs, descriptions, allowed MCP operations, and available scope IDs. Call this first to orient yourself.",
      "annotations": {
        "title": "List admin resources",
        "readOnlyHint": true,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {},
        "additionalProperties": false
      }
    },
    {
      "name": "describe_resource",
      "description": "Returns the full MCP contract for a resource: scopes, search hint, readable fields (types, enum values, related resources, supported filter operators, sortable flags), and write/delete field schemas and approval rules if enabled.",
      "annotations": {
        "title": "Describe resource schema",
        "readOnlyHint": true,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "resource": {
            "type": "string",
            "enum": ["products", "orders", "customers", "tags", "users", "webhook-deliveries"],
            "description": "Resource slug from list_resources."
          }
        },
        "required": ["resource"],
        "additionalProperties": false
      }
    },
    {
      "name": "list_records",
      "description": "Queries records for a resource with optional named scope, keyword search, flat AND-ed field filters, sorting, field projection, and bounded pagination. Call describe_resource first to inspect valid scopes, filterable fields, operators, and sortable fields.",
      "annotations": {
        "title": "List resource records",
        "readOnlyHint": true,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "resource": {
            "type": "string",
            "enum": ["products", "orders", "customers", "tags", "users", "webhook-deliveries"],
            "description": "Resource slug to query."
          },
          "scope": {
            "type": "string",
            "description": "Optional named scope ID from describe_resource. Defaults to the resource's default scope."
          },
          "search": {
            "type": "string",
            "description": "Optional free-text search query when search is enabled on the resource."
          },
          "filters": {
            "type": "array",
            "description": "Optional list of field predicates combined with logical AND.",
            "items": {
              "type": "object",
              "properties": {
                "field": {
                  "type": "string",
                  "description": "Filterable field name from describe_resource (dot-notation for owned types, e.g. 'details.sku')."
                },
                "op": {
                  "type": "string",
                  "enum": ["eq", "neq", "gt", "gte", "lt", "lte", "contains", "starts_with", "in", "not_in", "is_null"],
                  "description": "Filter operator supported by this field's type."
                },
                "value": {
                  "description": "Comparison value matching the field type. Use an array for 'in'/'not_in' and boolean true/false for 'is_null'.",
                  "anyOf": [
                    { "type": "string" },
                    { "type": "number" },
                    { "type": "boolean" },
                    { "type": "null" },
                    {
                      "type": "array",
                      "items": {
                        "anyOf": [
                          { "type": "string" },
                          { "type": "number" }
                        ]
                      }
                    }
                  ]
                }
              },
              "required": ["field", "op", "value"],
              "additionalProperties": false
            }
          },
          "sort": {
            "type": "object",
            "description": "Optional sort order on a sortable field.",
            "properties": {
              "field": {
                "type": "string",
                "description": "Sortable field name from describe_resource."
              },
              "direction": {
                "type": "string",
                "enum": ["asc", "desc"],
                "default": "asc"
              }
            },
            "required": ["field"],
            "additionalProperties": false
          },
          "fields": {
            "type": "array",
            "items": { "type": "string" },
            "description": "Optional subset of readable field names to return. Omit to use the resource's default list projection."
          },
          "page": {
            "type": "integer",
            "minimum": 1,
            "default": 1,
            "description": "1-based page number."
          },
          "pageSize": {
            "type": "integer",
            "minimum": 1,
            "maximum": 100,
            "default": 25,
            "description": "Items per page, capped by the server maximum."
          }
        },
        "required": ["resource"],
        "additionalProperties": false
      }
    },
    {
      "name": "get_record",
      "description": "Fetches a single record by its key, returning all MCP-configured fields including long text fields omitted from list defaults and shallow { id, title } references for related records.",
      "annotations": {
        "title": "Get single record",
        "readOnlyHint": true,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "resource": {
            "type": "string",
            "enum": ["products", "orders", "customers", "tags", "users", "webhook-deliveries"],
            "description": "Resource slug."
          },
          "key": {
            "type": "string",
            "description": "Record primary key as a string (e.g. '42' or a GUID)."
          }
        },
        "required": ["resource", "key"],
        "additionalProperties": false
      }
    },
    {
      "name": "create_record",
      "description": "Creates a new record on a resource that explicitly allows MCP creation. Call describe_resource first to check required create fields and whether the resource stages creates for human approval.",
      "annotations": {
        "title": "Create record",
        "readOnlyHint": false,
        "destructiveHint": false,
        "idempotentHint": false,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "resource": {
            "type": "string",
            "enum": ["tags", "users"],
            "description": "Resource slug that allows MCP creation."
          },
          "data": {
            "type": "object",
            "description": "Field values for the new record matching the resource's create schema from describe_resource."
          },
          "reason": {
            "type": "string",
            "description": "Human-readable justification for the change. Required when the resource enforces requireReason or stages changes for approval."
          }
        },
        "required": ["resource", "data"],
        "additionalProperties": false
      }
    },
    {
      "name": "update_record",
      "description": "Partially updates (patches) an existing record on a resource that explicitly allows MCP edits. Only supplied allowlisted fields are changed. Depending on resource policy, the edit either applies immediately or returns status 'pending_approval' with a reviewUrl for human approval.",
      "annotations": {
        "title": "Update record",
        "readOnlyHint": false,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "resource": {
            "type": "string",
            "enum": ["products", "tags"],
            "description": "Resource slug that allows MCP edits."
          },
          "key": {
            "type": "string",
            "description": "Primary key of the record to update."
          },
          "data": {
            "type": "object",
            "description": "Map of allowlisted field names to their new values (patch semantics)."
          },
          "reason": {
            "type": "string",
            "description": "Human-readable justification for the edit. Required when requireReason is true or approval is triggered."
          }
        },
        "required": ["resource", "key", "data"],
        "additionalProperties": false
      }
    },
    {
      "name": "delete_record",
      "description": "Deletes an existing record on a resource that explicitly allows MCP deletion. Depending on resource policy, deletion either runs immediately or stages a pending change request for human approval in the Admin UI.",
      "annotations": {
        "title": "Delete record",
        "readOnlyHint": false,
        "destructiveHint": true,
        "idempotentHint": false,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "resource": {
            "type": "string",
            "enum": ["products"],
            "description": "Resource slug that allows MCP deletion."
          },
          "key": {
            "type": "string",
            "description": "Primary key of the record to delete."
          },
          "reason": {
            "type": "string",
            "description": "Human-readable justification for deleting this record."
          }
        },
        "required": ["resource", "key"],
        "additionalProperties": false
      }
    },
    {
      "name": "get_change_request",
      "description": "Checks the current review status of a staged mutation submitted via MCP (pending, approved, declined, cancelled, expired, or conflict). Agents cannot approve or decline change requests.",
      "annotations": {
        "title": "Get change request status",
        "readOnlyHint": true,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "changeRequestId": {
            "type": "string",
            "description": "Change request identifier returned by create_record, update_record, delete_record, or a staged action (e.g. 'cr_01J...')."
          }
        },
        "required": ["changeRequestId"],
        "additionalProperties": false
      }
    },
    {
      "name": "cancel_change_request",
      "description": "Cancels a pending change request previously submitted by the current caller before a human admin acts on it.",
      "annotations": {
        "title": "Cancel pending change request",
        "readOnlyHint": false,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "changeRequestId": {
            "type": "string",
            "description": "Change request identifier to cancel."
          },
          "reason": {
            "type": "string",
            "description": "Optional note explaining why the proposal was withdrawn."
          }
        },
        "required": ["changeRequestId"],
        "additionalProperties": false
      }
    },
    {
      "name": "list_insights",
      "description": "Lists read-only operational summaries, dashboard widgets, and aggregated reports exposed via MCP. Use these instead of paginating raw rows to answer aggregate questions.",
      "annotations": {
        "title": "List operational insights",
        "readOnlyHint": true,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {},
        "additionalProperties": false
      }
    },
    {
      "name": "get_insight",
      "description": "Executes a read-only operational insight or summary handler and returns its typed JSON payload.",
      "annotations": {
        "title": "Run operational insight",
        "readOnlyHint": true,
        "destructiveHint": false,
        "idempotentHint": true,
        "openWorldHint": false
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "insight": {
            "type": "string",
            "enum": ["catalog-stats", "top-categories", "product-price-summary", "category-summary"],
            "description": "Insight slug from list_insights."
          },
          "parameters": {
            "type": "object",
            "description": "Optional insight parameters matching the schema returned by list_insights (e.g. { \"scope\": \"low-stock\" } or { \"count\": 5 })."
          }
        },
        "required": ["insight"],
        "additionalProperties": false
      }
    },
    {
      "name": "refund_order",
      "description": "Issues a full or partial payment refund for a paid or fulfilled order via the payment gateway. Refunds of $100.00 or more are staged for human approval in the StellarAdmin UI.",
      "annotations": {
        "title": "Issue order refund",
        "readOnlyHint": false,
        "destructiveHint": true,
        "idempotentHint": false,
        "openWorldHint": true
      },
      "inputSchema": {
        "type": "object",
        "properties": {
          "key": {
            "type": "string",
            "description": "Order primary key."
          },
          "amount": {
            "type": "number",
            "minimum": 0.01,
            "description": "Refund amount in USD. Must not exceed the order's refundableBalance."
          },
          "reason": {
            "type": "string",
            "description": "Customer-service or operational reason for the refund."
          },
          "restockItems": {
            "type": "boolean",
            "default": true,
            "description": "Whether returned items should be added back to inventory."
          }
        },
        "required": ["key", "amount", "reason"],
        "additionalProperties": false
      }
    }
  ]
}
```

> [!NOTE]
> **Strict-mode note on `create_record.data`, `update_record.data`, and `get_insight.parameters`:** Standard MCP JSON Schema allows open `"type": "object"` maps for generic dispatch tools. If an implementation needs 100% OpenAI/Anthropic `strict: true` closed-object compatibility on write payloads as well, `data` can alternatively take a closed array of `{ "field": "...", "value": ... }` entries matching the same pattern as `list_records.filters`.

## 4. Optional MCP Resource Templates mirror (`resources/templates/list`)

For MCP clients that support pinning resources into context (such as IDE clients or resource-aware hosts), the same read-only metadata can optionally be mirrored as MCP Resource Templates while keeping `list_resources`, `describe_resource`, and `get_record` as primary Tools.

```json
{
  "resourceTemplates": [
    {
      "uriTemplate": "stellar://resources",
      "name": "Resource catalog",
      "description": "Catalog of all MCP-enabled admin resources authorized for the current user.",
      "mimeType": "application/json"
    },
    {
      "uriTemplate": "stellar://resources/{slug}/schema",
      "name": "Resource schema descriptor",
      "description": "Full MCP schema, scopes, search hint, filter operators, sortable fields, and write/approval rules for a resource.",
      "mimeType": "application/json"
    },
    {
      "uriTemplate": "stellar://records/{slug}/{key}",
      "name": "Resource record",
      "description": "Single MCP-projected record by resource slug and primary key.",
      "mimeType": "application/json"
    }
  ]
}
```
