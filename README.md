# BlockchainStarter — .NET 10 Blockchain Node & Block Explorer

A clean-architecture **blockchain node from scratch** on **.NET 10**: double-SHA256
hashing, binary **Merkle trees with SPV inclusion proofs**, **ECDSA (NIST P-256)**
wallets & transaction signatures with address-derivation verification, account/nonce
replay protection, thread-safe mempool, **Proof-of-Work** mining, full-chain state
validator, heaviest-chain P2P sync, REST API + Scalar OpenAPI, and a **Blazor Interactive
Server Block Explorer & Wallet Studio**.

---

## Stack & Cryptographic Primitives

| Concern | Implementation |
|---|---|
| Runtime | **.NET 10** (`net10.0`) |
| Architecture | Clean Architecture + vertical-slice CQRS (`Result`/`Error` → RFC 7807) |
| Hashing | **Double SHA-256** (`SHA256(SHA256(data))`) via `System.Security.Cryptography` |
| Merkle Tree | Binary Merkle root + **SPV Merkle inclusion proof** builder & verifier |
| Signatures & Wallets | **ECDSA NIST P-256** (`PKCS#8` private / `SPKI` public) + `0x` 20-byte address derived from `SHA256(pubKey)[12..32]` |
| State Model | Account/Nonce model (prevents transaction replay & double-spending across mempool + chain) |
| Consensus | Configurable **Proof-of-Work** + heaviest valid chain (`sum(16^Difficulty)`) P2P sync |
| Persistence | **EF Core 10 + SQLite** with migrations applied on startup |
| API & UI | ASP.NET Core 10 Minimal APIs (`:5090`) + Blazor Block Explorer & Wallet Studio (`:5091`) |

---

## Quick Start

```bash
# 1. Start the blockchain node API (port 5090, Scalar UI at /scalar/v1)
dotnet run --project src/Api

# 2. Start the Blazor Block Explorer & Wallet Studio (port 5091)
dotnet run --project src/Web
```

Open `http://localhost:5091`:
1. Go to **Wallet Studio** → click **Generate New ECDSA Wallet**.
2. Click **Mine Block to Fund Wallet (+50 COIN)** to mine a Proof-of-Work block and collect the coinbase reward.
3. Fill in a recipient `0x...` address and click **Sign with ECDSA & Submit to Mempool**.
4. Switch to **Block Explorer** → see your pending transaction in the mempool → click **Mine Pending Block** to confirm it into a block, and click **Verify Merkle Proof** on any transaction to verify its SPV Merkle path.

---

## Endpoints (`http://localhost:5090`)

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/wallets` | Generate a new ECDSA P-256 keypair and `0x` address |
| `POST` | `/api/wallets/sign` | Sign a transaction with a private key and submit to the mempool |
| `GET` | `/api/accounts/{address}` | Confirmed balance, pending outgoing, available balance, next nonce, history |
| `GET` | `/api/transactions/pending` | List unconfirmed mempool transactions |
| `POST` | `/api/transactions` | Submit a pre-signed transaction to the mempool |
| `GET` | `/api/transactions/{id}/merkle-proof` | Generate & verify an SPV Merkle inclusion proof |
| `GET` | `/api/blocks` | List all blocks in chain order |
| `GET` | `/api/blocks/{index}` | Get block by height |
| `POST` | `/api/blocks/mine` | Mine a Proof-of-Work block from pending mempool transactions |
| `GET` | `/api/chain/verify` | Full cryptographic & balance validation from Genesis |
| `POST` | `/api/peers` | Register a peer node URL |
| `POST` | `/api/peers/sync` | Sync with peers and adopt the heaviest valid chain |
| `GET` | `/health` | Node + SQLite health check |

---

## Tests

```bash
dotnet test
```
