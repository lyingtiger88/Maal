# MAAL ↔ Zarr Integration

## Purpose

MAAL can connect to a Zarr company and receive a read-only snapshot of its product catalog and one selected warehouse's stock. This is intended for a retail store that operates as a branch or subsidiary of a larger company.

## Setup

1. In Zarr Settings → Ecosystem, create a **Maal** connection.
2. Select the store's parent warehouse.
3. Grant `catalog.read`, `inventory.read` and `warehouse.read`.
4. Grant `sales.write` only if MAAL is allowed to post store sales into Zarr; this also requires the selected warehouse.
5. Grant purchase-cost and inventory-valuation scopes only when the store is allowed to see them.
6. Copy the one-time token and the reachable HTTPS API URL into MAAL Settings → اتصال به زر.
7. Save and run a synchronization.

The Zarr company-level Mobile Companion policy (allowing or revoking Android/iOS companion sessions) remains managed in Zarr Settings; it is separate from this MAAL connector token. The token is stored using MAUI SecureStorage. The API URL and sync metadata are stored in MAAL's local SQLite settings table. While MAAL is running and its subscription permits writes, it pulls the catalog/stock snapshot and refreshes it every 15 minutes. A manual sync is also available in Settings.

## Imported data

The local `ZarrProductSnapshots` table stores:

- external product ID, SKU, name, barcode and unit;
- sales price and optional purchase cost;
- linked warehouse identity and name;
- warehouse quantity, minimum stock and low-stock status;
- source company and last synchronization time.

This snapshot is separate from MAAL's local POS product and stock tables. It does not silently overwrite local stock. MAAL automatically maps a remote product only when there is exactly one local product with the same SKU; if no SKU match exists, it tries an exact unique barcode match. Ambiguous or missing matches remain unmapped.

## Sale write-back

After the first successful snapshot confirms that the token has the separate `sales.write` permission, MAAL records each subsequent completed sale in the local `ZarrSaleOutbox` table in the same SQLite transaction as the sale. A read-only catalog/inventory connection does not create sales outbox rows. Each queued row has a stable external sale ID. MAAL tries to send it immediately after checkout and retries during its 15-minute synchronization cycle while the app is running.

For a sale to post:

- the connection must include `sales.write` and remain pinned to the correct Zarr warehouse;
- every local sale item must have a unique SKU/barcode mapping to a Zarr product;
- MAAL's selected currency label must match the name, symbol or code of Zarr's base currency;
- the payment method must be Cash or POS;
- Zarr must have an open fiscal year and sufficient stock in the linked warehouse.

Zarr creates and posts the sales invoice through its own domain service. Posting generates stock issues and the accounting journal. POS settlement uses the POS account configured in Zarr Sales/Inventory Settings; legacy companies initially use the cash account until a separate POS clearing account is selected.

The external reference is unique per company and linked warehouse, so token rotation does not cause a second posting for the same sale. Zarr also stores a hash of the sale payload: an identical retry returns the original invoice, while reuse of the same ID with different sale data is rejected.

Only product-based cart checkout sales are eligible for write-back. Manual customer invoices and standalone customer-ledger payments remain local because they do not carry a complete mapped product-line payload. Sales that cannot be mapped, whose currency differs, or that are rejected by Zarr remain in the local outbox with a visible Needs Attention status. They are not silently discarded. Credit sales are kept local until customer/detail-account mapping is implemented. Returns and stock adjustments are not yet sent to Zarr.

## Data ownership

- Zarr remains the source of truth for the parent company's catalog, warehouse stock, posted sales invoices and accounting journals.
- MAAL remains the source of truth for local cashier shifts and the original local POS sale record.
- A completed local sale is never deleted just because the network is unavailable; the outbox retries later.
- MAAL never writes a stock quantity directly into Zarr. Zarr validates and posts the stock movement itself.

## Network and security

- Only an explicitly created Maal connection can call the snapshot or sales endpoints.
- The token is company-scoped, warehouse-pinned, hashed in Zarr and revocable by an Owner/Administrator.
- `sales.write` is a separate, opt-in permission; read-only connections cannot post sales.
- Purchase costs and inventory valuation are opt-in.
- Cross-device use requires a reachable HTTPS API host. The Zarr desktop UI may be closed, but the API host must remain reachable during synchronization.

## Current implementation boundary

Implemented:

- secure token storage in MAAL;
- read-only catalog and selected-warehouse snapshot pull;
- local SQLite snapshot cache;
- exact unique SKU/barcode auto-mapping;
- manual mapping controls for catalog products that could not be matched automatically;
- durable local sales outbox created atomically with the local sale;
- immediate best-effort sale posting and periodic retry while MAAL is running;
- idempotent Zarr invoice creation/posting with payload-hash verification;
- explicit sales.write capability returned by Zarr snapshot and enforced before MAAL queues local sales;
- POS settlement account configuration in Zarr;
- connection, base-currency, last-sync and pending-sale status in Settings.

Follow-up:

- bulk mapping, safe reassignment of existing mappings and remote-catalog cashier workflow;
- customer/detail-account mapping for credit sales;
- returns, refunds, and stock adjustments write-back;
- offline stock reservation and multi-device conflict reconciliation;
- branch/company hierarchy management and per-store permissions.
