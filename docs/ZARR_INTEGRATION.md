# MAAL ↔ Zarr Integration

## Purpose

MAAL can connect to a Zarr company and receive a read-only snapshot of its product catalog and one selected warehouse's stock. This is intended for a retail store that operates as a branch or subsidiary of a larger company.

## Setup

1. In Zarr Settings → Ecosystem, create a **Maal** connection.
2. Select the store's parent warehouse.
3. Grant `catalog.read`, `inventory.read` and `warehouse.read`.
4. Grant purchase-cost and inventory-valuation scopes only when the store is allowed to see them.
5. Copy the one-time token and the reachable HTTPS API URL into MAAL Settings → اتصال به زر.
6. Save and run a synchronization.

The token is stored using MAUI SecureStorage. The API URL and sync metadata are stored in MAAL's local SQLite settings table. While MAAL is running and its subscription permits writes, it performs an initial pull and then refreshes the snapshot every 15 minutes. A manual sync is also available in Settings.

## Imported data

The local `ZarrProductSnapshots` table stores:

- external product ID, SKU, name, barcode and unit;
- sales price and optional purchase cost;
- linked warehouse identity and name;
- warehouse quantity, minimum stock and low-stock status;
- source company and last synchronization time.

This snapshot is separate from MAAL's local POS product and stock tables. It does not silently overwrite local stock or make a remote product sellable before product/payment/account mappings exist.

## Data ownership

- Zarr remains the source of truth for the parent company's catalog and warehouse stock.
- MAAL remains the source of truth for its local cashier shifts and local POS records.
- The current connector is read-only. MAAL sales, returns and stock adjustments are not yet posted back to Zarr.
- Future write-back must use a stable external transaction ID, explicit product/warehouse/payment mappings and Zarr-side validation. A sale must create a domain transaction; it must never overwrite a stock quantity directly.

## Network and security

- Only an explicitly created Maal connection can call the Maal snapshot endpoint.
- The token is company-scoped, warehouse-pinned, hashed in Zarr and revocable by an Owner/Administrator.
- Purchase costs and inventory valuation are opt-in.
- Cross-device use requires a reachable HTTPS API host. The Zarr desktop UI may be closed, but the API host must remain reachable during synchronization.

## Current implementation boundary

Implemented:

- secure token storage in MAAL;
- read-only catalog and selected-warehouse snapshot pull;
- local SQLite snapshot cache;
- connection, last-sync and linked-warehouse status in Settings.

Follow-up:

- product mapping and a sellable remote-catalog workflow;
- offline stock reservation and conflict handling;
- idempotent sales/returns write-back to Zarr;
- branch/company hierarchy management and per-store permissions.
