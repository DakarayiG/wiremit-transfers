# Wiremit Transfers Service

First version of a transfers service: customers send USD to recipients they have saved.
Wiremit charges **3% of the amount, minimum USD 2.00**; the customer pays amount + fee.
Amounts must be between **USD 10 and USD 1,000**.

**Author:** Dakarayi Gezana

**Stack:** C# / ASP.NET Core (.NET 10), PostgreSQL 16, Dapper (hand-written SQL), xUnit, React + TypeScript (Vite), nginx, Docker Compose, GitHub Actions.

---

## Where to find each part

| Task | Part | Where it is | More detail |
|---|---|---|---|
| **Task 1: Database** | Schema: customers, recipients, transfers, with keys, types and constraints (status limited to the four values) | [`db/schema.sql`](db/schema.sql) | [Design decisions](#design-decisions) |
| | Seed data: 4 customers, 6 recipients, 13 transfers in every status | [`db/seed.sql`](db/seed.sql) | [Seed data](#seed-data) |
| | Queries (a) PENDING transfers older than 1 hour, (b) amount and fees per customer this month, (c) customers who have never sent a transfer | [`db/queries.sql`](db/queries.sql) | [Run the reporting queries](#run-the-reporting-queries) |
| **Task 2: Fee fix** | The fee function rewritten in C# with every bug fixed | [`FeeCalculator.cs`](src/Wiremit.Transfers.Core/FeeCalculator.cs) | [The fee calculation fix](#the-fee-calculation-fix) |
| | Unit tests, including the five expected cases | [`FeeCalculatorTests.cs`](tests/Wiremit.Transfers.UnitTests/FeeCalculatorTests.cs) | [Tests](#tests) |
| | Used by the API | [`TransferService.cs`](src/Wiremit.Transfers.Core/TransferService.cs) (`POST /transfers`) | |
| **Task 3: API** | The five endpoints | [`src/Wiremit.Transfers.Api/Controllers/`](src/Wiremit.Transfers.Api/Controllers/), business steps in [`TransferService.cs`](src/Wiremit.Transfers.Core/TransferService.cs), SQL in [`TransferRepository.cs`](src/Wiremit.Transfers.Data/TransferRepository.cs) | [API](#api) |
| | Tests | [`tests/Wiremit.Transfers.UnitTests/`](tests/Wiremit.Transfers.UnitTests/) | [Tests](#tests), [Not finished](#not-finished) |
| **Task 4: Run it anywhere** | Dockerfile for the API | [`Dockerfile`](Dockerfile) | [Quick start](#quick-start) |
| | One-command start that loads schema and seed | [`docker-compose.yml`](docker-compose.yml) | [Quick start](#quick-start) |
| | Settings from environment variables | [`.env.example`](.env.example) | [Quick start](#quick-start) |
| | CI on every push | [`.github/workflows/ci.yml`](.github/workflows/ci.yml) | [Tests](#tests) |
| | README: start, test, next steps, focus, assumptions, unfinished, AI | This file | [What I would do next](#what-i-would-do-next), [Assumptions](#assumptions), [Not finished](#not-finished), [Use of AI](#use-of-ai) |
| **Task 5: Presentation** | Live demo from this README | [Quick start](#quick-start) | |
| Extra | Web page | [`web/`](web/) | [Web page](#web-page) |

The commit history follows the same order, one commit per part: database, fee fix, API, Docker, CI, README, web page.

---

## Quick start

You need **Docker** (Docker Desktop on Windows/macOS). Nothing else.

```bash
docker compose up --build
```

That one command builds the API and the web page, starts PostgreSQL, loads `db/schema.sql` and `db/seed.sql`, and starts the API once the database is healthy.

- **Web page: <http://localhost:3000>**: pick a customer, send money with a live fee preview, see and cancel their transfers
- API: <http://localhost:8080>
- Health: <http://localhost:8080/health>
- OpenAPI description: <http://localhost:8080/openapi/v1.json>

Optional: copy `.env.example` to `.env` to change the database name, user, password or ports. Without a `.env`, Compose uses local-only defaults so a fresh clone still starts.

Reset the database to the seed data (the init scripts only run on an empty database):

```bash
docker compose down -v && docker compose up --build
```

### Run the reporting queries

```bash
docker compose exec db psql -U wiremit -d wiremit -P pager=off -f /sql/queries.sql
```

(In Git Bash on Windows, write `//sql/queries.sql`, because Git Bash otherwise rewrites `/sql/...` into a Windows path. PowerShell, macOS and Linux are fine as written.)

---

## API

| Method | Path | Success | Errors |
|---|---|---|---|
| GET | `/health` | 200 `{"status":"ok"}` | 503 if the database can't be reached |
| POST | `/transfers` | 201 + the PENDING transfer, `Location` header | 400 invalid input |
| GET | `/transfers/{id}` | 200 | 404 |
| PATCH | `/transfers/{id}/cancel` | 200 + the CANCELLED transfer | 404, 409 if not PENDING |
| GET | `/customers/{id}/transfers?status=` | 200, newest first | 400 bad status, 404 unknown customer |

Extra read-only endpoints used by the web page:

| Method | Path | Success | Errors |
|---|---|---|---|
| GET | `/customers` | 200, all customers | |
| GET | `/customers/{id}/recipients` | 200, the customer's saved recipients | 404 unknown customer |
| GET | `/fees/quote?amount=` | 200 `{amount, fee, total, currency}` from the same `FeeCalculator` | 400 invalid amount |

Errors use the standard [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) JSON format. Validation errors name the field:

```json
{ "title": "One or more validation errors occurred.", "status": 400,
  "errors": { "amount": ["Amount must be between 10.00 and 1000.00 USD."] } }
```

### Examples

`src/Wiremit.Transfers.Api/Wiremit.Transfers.Api.http` has every request ready to click in VS Code (REST Client extension), Visual Studio or Rider. With curl (on Windows PowerShell, type `curl.exe`):

```bash
# Create a transfer -> 201
curl -i -X POST http://localhost:8080/transfers \
  -H "Content-Type: application/json" \
  -d '{"customerId":1,"recipientId":1,"amount":100}'
# {"id":14,"customerId":1,"recipientId":1,"amount":100.00,"fee":3.00,"total":103.00,
#  "currency":"USD","status":"PENDING","createdAt":"..."}

curl -i http://localhost:8080/transfers/999999                 # 404
curl -i -X PATCH http://localhost:8080/transfers/8/cancel      # 200 (seeded PENDING), then 409 if repeated
curl -i -X PATCH http://localhost:8080/transfers/1/cancel      # 409 (it is PAID)
curl -i "http://localhost:8080/customers/1/transfers?status=paid"
```

### Seed data

| Customer | id | Recipients (id) | Notes |
|---|---|---|---|
| Tendai Moyo | 1 | Chipo Moyo (1), Tatenda Sibanda (2) | most transfers |
| Rudo Chikwanha | 2 | Kudzai Chikwanha (3), Blessing Dube (4) | |
| Farai Ndlovu | 3 | Tsitsi Ndlovu (5) | |
| Nyasha Mutasa | 4 | Simba Mutasa (6) | has never sent a transfer |

13 transfers in every status. Transfers **8** and **9** are PENDING and older than 1 hour; **10** is PENDING but only 10 minutes old. All names and emails are made up.

---

## Tests

```bash
dotnet test
```

Needs the .NET 10 SDK. **45 unit tests** in `Wiremit.Transfers.UnitTests`:

- **Fee calculation:** the five expected results, the 2.00 minimum, rounding to cents, half a cent rounding up, and out-of-range amounts.
- **Amount and status rules:** range limits, at most 2 decimal places, case-insensitive status parsing.
- **Transfer service:** the business steps (unknown customer, unknown recipient, recipient of another customer, cancel once, cancel twice, cancel unknown) using an in-memory fake instead of a database.

Every endpoint was also tested by hand against a real PostgreSQL, locally and in Docker, using the `.http` file.

**CI** (`.github/workflows/ci.yml`) runs on every push: build and unit tests, a type-check and build of the web page, then a smoke test that runs `docker compose up --build`, waits for `/health`, creates a transfer, checks the web page and its `/api` proxy, and runs `queries.sql` with `ON_ERROR_STOP` so any SQL error fails the build.

## Web page

`web/` is a small React + TypeScript page (Vite, the browser's built-in `fetch`, plain CSS, no UI library):

- **Customer picker** (there is no login; you act as one of the demo customers) and a **health badge** that polls `/health`.
- **Send money form:** choose one of that customer's recipients and type an amount; the fee and total preview comes from `/fees/quote` as you type. Validation errors from the API (e.g. amount below 10) are shown next to the field. The page never has its own copy of the fee rule or the limits.
- **Transfers table:** newest first, status filter, and a **Cancel** button on PENDING transfers; a 409 from the API is shown as a message.

In Docker, nginx serves the built page and forwards `/api/*` to the API container, so the browser talks to a single origin and no CORS setup is needed. For development with hot reload: start the stack, then `cd web && npm install && npm run dev` (the Vite dev server on port 3000 forwards `/api` to `localhost:8080` the same way; stop the `web` container first, or set `WEB_PORT` to another port).

---

## The fee calculation fix

The original fee function had four bugs:

1. **Wrong rate:** it multiplied by `0.3` (30%) instead of `0.03` (3%). USD 100 would cost USD 30 in fees.
2. **The minimum was never applied:** it used `==` (compare) where it meant `=` (assign), so the line did nothing and small transfers got fees below USD 2.00.
3. **Rounded to whole dollars:** rounding without a number of decimal places drops the cents (3.70 would become 4). Fees must be rounded to 2 decimal places.
4. **Floating-point money:** binary floats can't represent most cents exactly. The C# version uses `decimal`, and the database uses `NUMERIC(12,2)`.

The fixed version is [`FeeCalculator.cs`](src/Wiremit.Transfers.Core/FeeCalculator.cs): it rounds `amount × 0.03` to cents (half a cent rounds up, `MidpointRounding.AwayFromZero`), *then* applies the USD 2.00 minimum, and rejects amounts outside 10–1,000. [`FeeCalculatorTests.cs`](tests/Wiremit.Transfers.UnitTests/FeeCalculatorTests.cs) covers the five expected results and each rule, and `POST /transfers` uses the same calculator.

---

## Design decisions

- **The database protects itself, not just the API.** CHECK constraints enforce amount 10–1,000, fee ≥ 2.00, `total = amount + fee` and the four statuses. A **composite foreign key** `(recipient_id, customer_id) → recipients (id, customer_id)` makes it impossible to store a transfer to someone else's recipient, even with a hand-written INSERT. The API still checks first so it can return a clear 400 message; the constraints are the last line of defence.
- **Race-safe cancel.** Cancel is one statement: `UPDATE … SET status = 'CANCELLED' WHERE id = @id AND status = 'PENDING' RETURNING …`. Reading the status and then updating it in two steps would let two simultaneous requests both see PENDING.
- **Indexes for the real queries.** `(customer_id, created_at DESC)` serves "a customer's transfers, newest first". A **partial** index on `created_at WHERE status = 'PENDING'` serves the "stuck PENDING transfers" report and stays small, because it only holds PENDING rows.
- **Dapper with visible SQL** rather than Entity Framework, so every query can be read and reviewed in [`TransferRepository.cs`](src/Wiremit.Transfers.Data/TransferRepository.cs). All values are passed as parameters, never concatenated.
- **Three projects:** `Api` (HTTP, request/response contracts, status codes), `Core` (fee, rules and `TransferService`, with no database code, so they're unit-tested in milliseconds), `Data` (SQL).
- **Seed dates relative to `now()`.** "This month" rows are placed between the start of the current UTC month and now, so the reports return rows on any day, including the 1st.
- **Compose waits for a truly ready database.** The healthcheck uses `pg_isready -h 127.0.0.1` (TCP), which stays red until the init scripts have finished, so the API never starts against a half-loaded database. The API runs as a non-root user from a multi-stage image.
- **No secrets in the repo.** The connection string comes from the `ConnectionStrings__Default` environment variable; only `.env.example` is committed.

## Assumptions

1. **IDs** are auto-incrementing integers (easy to type in a demo). A production service would expose UUIDs.
2. **Money** is `decimal` in C# and `NUMERIC(12,2)` in PostgreSQL. Amounts with more than 2 decimal places are rejected (400), not rounded.
3. **The range 10–1,000 includes both ends.**
4. **Fee:** round 3% to cents (half a cent rounds up), then apply the 2.00 minimum. `total = amount + fee`.
5. **USD only**, so there is no currency column; responses include `"currency": "USD"` for clarity.
6. **An unknown customer or recipient in the POST body is a 400** (invalid input), as is a recipient owned by a different customer. 404 is used when the resource in the URL doesn't exist.
7. **`GET /customers/{id}/transfers`** returns 404 for an unknown customer and `[]` for a customer with no transfers. The `status` filter is case-insensitive; an unknown value is a 400.
8. **Cancel:** 404 if the transfer doesn't exist, 409 if it exists but isn't PENDING. A successful cancel returns 200 with the updated transfer.
9. **"This month"** in query (b) means the calendar month in **UTC**.
10. **Query (b) counts PENDING and PAID transfers only.** CANCELLED and FAILED transfers moved no money and earned no fee.
11. **No endpoints create customers or recipients, and nothing moves a transfer to PAID or FAILED.** Payment processing is out of scope, so those statuses come from the seed data.
12. **No authentication.** The service is assumed to sit behind an authenticated gateway.

## Where I focused, and why

**My main focus was the backend and the data** (Tasks 1, 2 and 3). Everything else was secondary: done to the standard needed, and used as a chance to learn rather than as the main focus.

**Why the backend and the data:**

- **It is where the risk is.** This is a system that moves money. A wrong fee, a transfer to the wrong person or a transfer cancelled twice costs real money and trust, so correctness of money and records mattered more to me than anything else. A polished screen on top of incorrect data would be worth little.
- **It is where my experience is.** Backend development and working with data are what I am most used to, so this is where I could make the most careful decisions in the time available and explain every one of them.

**What that meant in practice:**

1. **The database protects itself.** CHECK constraints (amount 10–1,000, fee ≥ 2.00, `total = amount + fee`, the four statuses) and a composite foreign key make invalid transfers impossible, even with hand-written SQL that bypasses the API. The API checks first to give clear messages; the database is the last line of defence.
2. **The money maths is exact and tested.** `decimal` in C# and `NUMERIC(12,2)` in PostgreSQL, never floating point. The fee rule lives in one place (`FeeCalculator`) and every rule is unit-tested, including the boundaries (66.66 / 66.67, 9.99 / 10.00) and half a cent rounding up.
3. **The API behaves correctly under real use.** Cancel is a single conditional `UPDATE`, so two simultaneous cancels can't both succeed. Errors are consistent ProblemDetails with the right status codes (400 names the field that was wrong, 404 for unknown resources, 409 for a transfer that is no longer PENDING).

**Secondary, and where I was learning:**

- **DevOps (Task 4: Docker, Compose, environment variables, CI)** was not my main focus. I am currently learning DevOps, so I used this task to practise it and kept it simple: one command starts everything from a clean state, and every push is built, tested and smoke-tested on a fresh machine. It showed me its value straight away: running from a clean Docker start caught a real schema bug that manual testing had missed, and the CI pipeline now checks for that kind of mistake automatically.
- **The web page** (an extra) was not a focus either, but I added it on purpose: web and front-end development are also part of my core capabilities, and I wanted to show that I can contribute to that discipline as well as the backend. It is small by design. It lets the service be tried end to end as a user (create, view and cancel transfers), and it has no rules of its own: the fee preview, validation and errors all come from the API, so the page can never disagree with it.

**Trade-off under the deadline:** I put the time into correctness of the data and the rules, and into making the project easy to run, rather than into a full endpoint test suite. The endpoints were tested by hand against a real database and by the CI smoke test; automated endpoint tests are the first item under [What I would do next](#what-i-would-do-next).

## What I would do next

- **Integration tests** against a real PostgreSQL (Testcontainers): every endpoint over HTTP, the database constraints, the reporting queries, and a test that fires concurrent cancels and asserts exactly one succeeds.
- **Authentication and authorisation:** a customer should only see and cancel their own transfers.
- **Idempotency keys on `POST /transfers`**, so a client retrying after a timeout can't create the same transfer twice.
- **Payment processing:** move PENDING to PAID or FAILED through a worker, with an audit table recording every status change.
- **Pagination** on `GET /customers/{id}/transfers` (keyset on `created_at, id`, which the existing index supports).
- **Versioned migrations** (e.g. DbUp) instead of init scripts, so the schema can change after the first deployment.
- **Operations:** structured logging with a request id, metrics and rate limiting.
- **Web page:** real sign-in instead of the customer picker, and component tests (e.g. Vitest + Testing Library).

## Not finished

- **Automated endpoint tests.** The 45 unit tests cover the fee, the rules and the transfer service's business steps, but no test yet calls the endpoints over HTTP. Every endpoint was tested by hand (the `.http` file), and the CI smoke test calls `/health` and `POST /transfers` against the running stack on every push.

## Project layout

```
db/
  schema.sql            tables, constraints, indexes
  seed.sql              sample data (dates relative to now())
  queries.sql           reporting queries (a), (b), (c)
src/
  Wiremit.Transfers.Api/    controllers, request/response contracts, Program.cs
  Wiremit.Transfers.Core/   FeeCalculator, TransferRules, TransferService, repository interfaces
  Wiremit.Transfers.Data/   Dapper repositories (all SQL lives here)
tests/
  Wiremit.Transfers.UnitTests/
web/                        React page, its Dockerfile and nginx.conf
Dockerfile, docker-compose.yml, .env.example, .github/workflows/ci.yml
```

## Running the API without Docker

Start only the database with `docker compose up -d db`, then (PowerShell):

```powershell
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=wiremit;Username=wiremit;Password=local-dev-only"
dotnet run --project src/Wiremit.Transfers.Api     # http://localhost:5081
```

## Use of AI

I worked with Claude (Anthropic) as my coding assistant; no other AI tools were used. I started from my own plan for the service, and Claude helped me refine and expand it into the final design, then drafted the code in small steps with explanations. I reviewed, typed, ran and tested every step myself, debugged the issues that came up (port conflicts, configuration, a schema bug caught by the Docker build), made the scope and trade-off decisions, and can explain every part of the code and the reasoning behind it.
