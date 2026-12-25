# BlockchainStarter — Programmer's Guide

> Part of a six-project .NET 10 starter suite: **MicroserviceStarter**, **RagStarter**, **BlockchainStarter**, **McpStarter**, **TunnelStarter**, **FileStudioStarter**.
> This copy is self-contained (project chapter first, shared conventions after) so it travels with the repository.

**Path:** `D:\BlockchainStarter` · **Type:** blockchain node from scratch (education /
ledger patterns) · **Ports:** API `:5090`, UI `:5091` · **Infra:** none (SQLite)

Use it to learn or demonstrate how a chain actually works — hashing, Merkle proofs,
signatures, PoW, consensus — or as a reference for tamper-evident, append-only ledgers.
**It is not audited cryptography and not a production chain.**

---

## 1. Solution map

```
src/
  SharedKernel/     Result/Error, Entity, IDateTimeProvider
  Domain/           Cryptography/  Hash256 (double SHA-256), MerkleTree + MerkleProof (SPV),
                                   WalletCrypto (ECDSA P-256, address derivation, sign/verify)
                    Transactions/  Transaction (canonical payload, id, coinbase, nonce)
                    Blocks/        Block (header hash, merkle root, genesis), ProofOfWork,
                                   BlockchainValidator (full state transition), BlockchainErrors
  Application/      Wallets/{Create,Sign} · Accounts/GetAccount
                    Transactions/{Submit,ListPending}
                    Blocks/{Mine,List,GetByIndex,VerifyChain,GetMerkleProof}
                    Peers/{Register,Sync}
                    Abstractions: IBlockchainNode, IPeerClient
  Infrastructure/   Blockchain (MempoolState, PersistentBlockchainNode, HttpPeerClient)
                    Database (EF Core 10 + SQLite, InitialCreate migration)
  Api/              all endpoints, /health, Scalar
  Web/              Blazor: Explorer.razor, Wallet.razor
```

All cryptographic code uses **BCL primitives only** (`System.Security.Cryptography`,
`SHA256`, `ECDsa`) — no third-party crypto packages.

---

## 2. Trace one transaction end to end

```
POST /api/wallets            → WalletCrypto.GenerateKeyPair()
                               address = "0x" + SHA256(SPKI pubkey)[12..32]

POST /api/blocks/mine        → PersistentBlockchainNode.MinePendingBlockAsync
                                 ├─ load chain, next index, difficulty
                                 ├─ coinbase = 50 + sum(fees)
                                 ├─ assign PositionInBlock (Merkle order!)
                                 ├─ MerkleRoot = MerkleTree.ComputeRoot(tx ids)
                                 ├─ ProofOfWork.Mine (leading zero hex digits)
                                 ├─ BlockchainValidator.ValidateChainAndBuildState(candidate)
                                 └─ persist block + txs, drop them from mempool

POST /api/wallets/sign       → SignAndSubmitTransactionCommand
                                 ├─ derive sender from private key
                                 ├─ resolve nonce (confirmed + pending from same sender)
                                 ├─ sign SHA256(canonical payload), id = SHA256(payload|sig)
                                 └─ mempool submit

GET  /api/transactions/{id}/merkle-proof
                             → MerkleTree.BuildProof + VerifyProof against block.MerkleRoot

GET  /api/chain/verify       → validate EVERY block from genesis:
                               index links, previous-hash links, merkle roots,
                               PoW, signatures, address↔pubkey match, coinbase cap,
                               nonces, non-negative balances
```

### The security properties that are actually implemented

| Property | Where |
|---|---|
| Signature can't be reused for a different amount | canonical payload is signed; any field change invalidates it |
| Attacker can't claim someone else's address | `DeriveAddress(SenderPublicKey) == SenderAddress` is checked |
| Transaction can't be replayed | account `Nonce` must equal confirmed + pending count |
| No double-spend in the mempool | pending spends are subtracted before accepting a new tx |
| Coinbase can't inflate | `amount ≤ BaseBlockReward + sum(fees)`, exactly one per block |
| History can't be silently rewritten | header hash chains to `PreviousHash`; validator re-checks from genesis |
| Light-client verification | SPV Merkle inclusion proof |

---

## 3. Configuration

| Key | Default | Notes |
|---|---|---|
| `Blockchain:GenesisAddress` | `0x…0001` | receives the genesis coinbase |
| `Blockchain:DefaultDifficulty` | `3` | leading hex zeros; 1–5 clamped |
| `Blockchain:MaxTransactionsPerBlock` | `100` | |
| `ConnectionStrings:Database` | `Data Source=blockchain.db` | delete to reset the chain |

Difficulty is exponential: each extra digit is ~16× more work. `3` is fine to start;
the test suite uses `2`.

---

## 4. Run

```powershell
cd D:\BlockchainStarter
& 'D:\dotnet\dotnet.exe' run --project src/Api    # :5090, Scalar at /scalar/v1
& 'D:\dotnet\dotnet.exe' run --project src/Web    # :5091
```

In the UI: **Wallet Studio** → generate wallet → mine to fund it → sign & broadcast;
**Block Explorer** → watch the mempool, mine a block, verify any transaction's Merkle proof.

Two nodes on one machine (P2P demo):

```powershell
$env:ASPNETCORE_URLS='http://localhost:5090'; $env:ConnectionStrings__Database='Data Source=nodeA.db'
& 'D:\dotnet\dotnet.exe' run --project src/Api --no-launch-profile
# second shell
$env:ASPNETCORE_URLS='http://localhost:5092'; $env:ConnectionStrings__Database='Data Source=nodeB.db'
& 'D:\dotnet\dotnet.exe' run --project src/Api --no-launch-profile
```

Then `POST /api/peers {"peerUrl":"http://localhost:5092"}` on node A and
`POST /api/peers/sync` to adopt the heavier chain.

---

## 5. Extending it

**New transaction type** — add a `Type` discriminator to `Transaction`, include it in
`BuildCanonicalSigningPayload()`, and handle it in `BlockchainValidator`.

**New consensus rule** — change `ProofOfWork.MeetsDifficulty` (e.g. target-based) and
`ComputeCumulativeWork`; the validator picks it up automatically.

**Persist more state** — today state is recomputed from scratch by
`ValidateChainAndBuildState`. For long chains, cache a UTXO/account snapshot per block.

**P2P broadcast** — `IPeerClient` only pulls chains. Add a push endpoint
(`POST /api/blocks/announce`) and call it from mining.

**Merkle proofs for account state** — reuse `MerkleTree` over a state snapshot root.

---

## 6. Tests

```powershell
& 'D:\dotnet\dotnet.exe' test          # 16 tests, no Docker, no network
```

- **Architecture (4):** layer rules (Domain must not know EF Core or ASP.NET).
- **Unit (10):** Merkle proofs (odd leaf counts, tampering), ECDSA sign/verify,
  tampered amount rejection, **address spoofing rejection**, PoW difficulty,
  chain validation with balances/nonces, replay-nonce rejection, broken parent hash.
- **Integration (2):** health, and a full lifecycle —
  wallets → mine → sign → overspend rejection → mine → balance assertions →
  SPV proof verification → `chain/verify`.

---

## 7. Known limits — read before using for anything real

1. **Not audited, not constant-time in all paths, not a real blockchain.**
   `ECDsa` from the BCL is sound, but the surrounding protocol is a teaching model.
2. **No consensus finality, no fork choice beyond "heaviest cumulative work"**, no
   difficulty retargeting, no block-time rules, no peer authentication/encryption.
3. **Double-spend analysis is single-node**: the mempool is per-process. Two mining nodes
   can produce conflicting blocks; only the heaviest chain survives after sync.
4. **`ValidateChainAndBuildState` recomputes the whole chain** on every account query —
   `O(chain length)` per request. Fine for demos, not for growth.
5. **Private keys are returned by the API and shown in the UI.** That is a *demo*
   affordance for local learning; never do it in a real wallet.
6. **No mempool eviction policy** (no fee market, no TTL). Unmined transactions stay
   forever until mined or the DB is reset.
7. **SQLite is single-writer** — concurrent mining requests serialize on `MempoolState.Gate`.

---

## 8. The shared architecture

All six use the same five layers and the same dependency rule:

```
Web / Api  →  Infrastructure  →  Application  →  Domain  →  SharedKernel
```

Dependencies **only** point inward. This is not a suggestion: each project has an
architecture test that fails the build if someone violates it.

### What lives where

| Layer | Contains | Must NOT contain |
|---|---|---|
| `SharedKernel` | `Result`, `Error`, `ValidationError`, `Entity`, `IDateTimeProvider` | anything else |
| `Domain` | entities, value objects, domain errors, pure algorithms, domain events | EF Core, HTTP, DI, logging |
| `Application` | use cases (vertical slices), abstractions (`I*`), validators, decorators | EF Core queries against provider types, HTTP, SDKs |
| `Infrastructure` | EF Core `DbContext`, external clients, provider SDKs, background services | business rules |
| `Api` / `Web` | endpoints, DI wiring, middleware, UI | business rules |

### The `Result` pattern (read this first)

No exceptions for expected failures. Every use case returns `Result` or `Result<T>`:

```csharp
Result<Product> result = await handler.Handle(command, cancellationToken);

if (result.IsFailure)
{
    // result.Error.Code / .Description / .Type
}

var product = result.Value; // throws if the result is a failure
```

`Error.Type` maps directly to HTTP in `CustomResults.Problem`:

| `ErrorType` | HTTP |
|---|---|
| `Validation`, `Problem` | 400 |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Failure` | 500 |

`ValidationError` additionally serialises to a problem-details `errors` array.

### Vertical slices, not layers-in-folders

Every use case is one folder:

```
Application/Products/Create/
    CreateProductCommand.cs          ← the request (record)
    CreateProductCommandHandler.cs   ← the logic
    CreateProductCommandValidator.cs ← FluentValidation rules
```

Handlers are **auto-registered by Scrutor** — you never edit `DependencyInjection.cs`
when adding a use case. Every handler is wrapped, in order, with:

1. `ValidationDecorator` — runs validators, short-circuits into a `ValidationError`
2. `LoggingDecorator` — logs start/finish and failures

Registrations use `TryDecorate` (not `Decorate`) so an interface with **zero**
implementations does not crash startup at design time.

---

## 9. Shared conventions

| Topic | Convention |
|---|---|
| Use case naming | `<Verb><Noun>Command` / `<Verb><Noun>Query` |
| Handler visibility | `internal sealed class` + `InternalsVisibleTo` the test projects |
| Validation | FluentValidation in a separate `Validator` class, never in the handler |
| Errors | static `XxxErrors` class returning `Error.Xxx(...)` with a stable code like `Products.NotFound` |
| Time | inject `IDateTimeProvider`, never call `DateTime.UtcNow` directly |
| Endpoints | one `MapXxxEndpoints` static class per area, called from `Program.cs` |
| HTTP errors | `result.Match(Results.Ok, CustomResults.Problem)` — never hand-roll responses |
| Tests | one folder per concern: `UnitTests`, `ArchitectureTests`, `IntegrationTests` |

---

## 10. Toolchain: build it correctly

The machine has **.NET SDK 8.0.203 on `PATH`**, which cannot target `net10.0`.
The working SDK is installed at `D:\dotnet` (10.0.403).

Set these for every shell session:

```powershell
$env:DOTNET_ROOT='D:\dotnet'
$env:DOTNET_CLI_HOME='D:\dotnet-cli-home'
$env:NUGET_PACKAGES='D:\nuget-packages'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1'
$env:TMP='D:\dotnet-tmp'; $env:TEMP='D:\dotnet-tmp'
```

Then always invoke the explicit binary:

```powershell
& 'D:\dotnet\dotnet.exe' build <project>.slnx
& 'D:\dotnet\dotnet.exe' test <project>.slnx
& 'D:\dotnet\dotnet.exe' run --project src/Api
```

**EF Core tooling:** the globally installed `dotnet-ef` is **7.0.5** and cannot touch
EF Core 10 projects. RagStarter and BlockchainStarter ship a local manifest
(`dotnet-tools.json`) pinning `dotnet-ef` 10.0.9:

```powershell
& 'D:\dotnet\dotnet.exe' tool restore
& 'D:\dotnet\dotnet.exe' tool run dotnet-ef migrations add <Name> `
    --project src/Infrastructure --startup-project src/Api --output-dir Database/Migrations
```

**Packages:** all six use Central Package Management (`Directory.Packages.props`).
Add a version there once, then reference it by name only. Never put a version in a
`.csproj`.

---

## 11. Recipe: add a new feature (works in all six)

1. **Domain** — add the entity + a `XxxErrors` class (+ a domain event if other code cares).
2. **Infrastructure** — add `IEntityTypeConfiguration<T>` in `Database/Configurations`
   (or `Database/XxxConfiguration.cs` in MicroserviceStarter).
3. **Application** — create `Application/<Area>/<UseCase>/` with request, handler and
   validator. No DI edits: Scrutor finds it.
4. **Api** — add the endpoint to `Endpoints/<Area>Endpoints.cs` and confirm
   `Map<Area>Endpoints()` is called in `Program.cs`.
5. **Migration** — `dotnet-ef migrations add <Name>` (see above). RagStarter and
   BlockchainStarter apply migrations on startup.
6. **Tests** — unit test for the handler + validator, integration test for the HTTP
   round-trip. The architecture tests need no changes and will catch layering mistakes.
7. **Docs** — update `requests.http` and the project `README.md`.

> Rule of thumb: if you find yourself editing `DependencyInjection.cs` for a normal
> use case, something is off — only new *infrastructure* belongs there.

---

## 12. Gotchas we already hit (save yourself the debugging)

| # | Symptom | Cause / fix |
|---|---|---|
| 1 | `NETSDK1045: does not support net10.0` | You used the system `dotnet` 8.0.203. Use `D:\dotnet\dotnet.exe`. |
| 2 | `NU1605: detected package downgrade` | A transitive package needs a newer `Microsoft.Extensions.*`. Bump the pin in `Directory.Packages.props`. |
| 3 | `Could not find registered services for ICommandHandler<TCommand>` at `dotnet ef` time | Scrutor `Decorate` throws when an interface has zero implementations. Use `TryDecorate`. |
| 4 | Integration tests silently use the wrong provider/connection | Config read at registration time is too early for `WebApplicationFactory`. Read config **inside** the factory lambda. |
| 5 | Hashes change after saving to SQLite | SQLite returns `DateTimeKind.Unspecified`; `"O"` format then drops the `Z`. Normalize with `DateTime.SpecifyKind(x, DateTimeKind.Utc)`. |
| 6 | `Block #0 Hash or Proof-of-Work is invalid` after reload | Same as #5, or transaction order lost. Persist an explicit `PositionInBlock` and sort by it. |
| 7 | SSE test fails on a phrase that is clearly present | Tokens stream separately; parse the `data:` frames and concatenate `Delta` texts. |
| 8 | `HybridCache` throws when a cached factory returns `null` | It does not cache nulls. Catch `InvalidOperationException` and return `default`. |
| 9 | Health check for RabbitMQ won't compile | `AspNetCore.HealthChecks.Rabbitmq` 9.x takes a connection factory, and RabbitMQ.Client 7 is async (`CreateConnectionAsync`). |
| 10 | `AddRabbitMQ`/versioning build errors | MassTransit 9 and `Asp.Versioning` 10 changed APIs (`Asp.Versioning.Builder`). Copy the working calls from the project. |

---

