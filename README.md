# AgenticCommerce

AgenticCommerce explores how to bring LLMs into an existing application’s business workflows. Built with .NET, React and Ollama, it combines a traditional e-commerce storefront with a conversational assistant that can find products and add them to a basket.

The focus is on the engineering behind that integration. The assistant uses the same application commands and queries as the REST API, while the application retains responsibility for validation, persistence and reliable basket operations.

**Technology stack** — .NET 10 · ASP.NET Core · EF Core · SQL Server · MediatR · React · TypeScript · Vite · Ollama · Qwen3

## Application Demo

### Product catalogue

Browse products, apply filters and manage a shared basket.

![Product catalogue with filters and basket access](docs/images/product-catalogue.png)

### Conversational product discovery

Search in natural language and refine a request using the context of earlier messages.

![Dedicated chat page with suggested shopping prompts](docs/images/chat-page.png)

![Conversational product discovery and a switch to products under £50](docs/images/conversational-search.gif)

### Basket operations

Ask the assistant to add a product and see the saved result reflected in the basket.

![Assistant adding a Cotton T-Shirt and showing the saved basket](docs/images/basket-operation.gif)

## Key Features

- **Traditional shopping** — product browsing and filtering, basket management and simulated checkout.
- **Natural-language discovery** — product searches by keyword, price and stock availability.
- **Multi-turn conversation** — contextual follow-ups, greetings and general conversation.
- **Agent orchestration and tool calling** — the application routes requests and executes registered tools.
- **AI-driven basket operations** — add a product through the existing basket use case.
- **Persistent history** — conversations and tool exchanges are stored in SQL Server.
- **Application-owned validation and idempotency** — business rules and duplicate-operation protection apply to basket commands invoked through either REST or chat.

## Architecture

```mermaid
flowchart TD
    UI[React storefront and chat] --> API[ASP.NET Core API]
    API --> Agent[Agent orchestrator]
    Agent --> Routes[Intent classification and conversation handlers]
    Routes <--> Model[Ollama / Qwen3]
    Routes --> Tools[Tool registry and adapters]
    Tools --> UseCases[MediatR commands and queries]
    API --> UseCases
    UseCases --> Persistence[Repositories and EF Core]
    Agent --> History[Conversation history]
    History --> Persistence
    Persistence --> SQL[(SQL Server)]
```

### Engineering Highlights

- **Clean Architecture and CQRS** — Core contains domain behaviour and application use cases, with separate commands and queries. Infrastructure supplies persistence and model integration.
- **Shared application behaviour** — REST endpoints and AI tools reuse the same validated MediatR commands and queries.
- **Agent orchestration** — intent classification selects a conversation strategy, keeping general replies and shopping workflows organised.
- **Tool adapters** — registered adapters translate model arguments into application requests.
- **Conversation management** — persisted messages and tool results support contextual follow-ups and troubleshooting.
- **Controlled execution** — the application validates tool requests and constructs shopping responses from verified results.
- **Idempotency** — basket command handlers recognise retries and replay recorded results.
- **Automated regression testing** — xUnit tests with controlled model replies cover routing, conversation replay, tool execution and failure handling.

### Repository Structure

| Project | Responsibility |
|---|---|
| `AgenticCommerce.Api` | Versioned endpoints, API DTOs, dependency registration and error responses |
| `AgenticCommerce.Core` | Domain entities, commands, queries, validation, orchestration and tool adapters |
| `AgenticCommerce.Infra` | EF Core, repositories, migrations, seeding and the Ollama HTTP client |
| `AgenticCommerce.Web` | React storefront, dedicated chat view and shared basket |
| `AgenticCommerce.Core.Tests` | Regression tests using xUnit and Moq |

## Run Locally

The supplied setup uses Windows, a local SQL Server instance and Windows authentication.

Prerequisites:

- .NET 10 SDK or later, with the .NET 10 runtime installed.
- Node.js 22.12 or later and npm.
- SQL Server with permission to create the development database.
- Ollama running locally, with enough memory to run `qwen3:4b`.

Clone the repository and download the model:

```powershell
git clone https://github.com/SalehAkram/agentic-commerce.git
cd agentic-commerce
ollama pull qwen3:4b
```

Review [appsettings.Development.json](AgenticCommerce.Api/appsettings.Development.json). The configuration uses `Sql:ConnectionString` for database access and `Ollama:BaseUrl`, `Ollama:Model` and `Ollama:TimeoutSeconds` for model requests. Defaults point to database `sqldb-agentic-commerce` on `localhost`, Ollama at `http://localhost:11434`, model `qwen3:4b` and a 120-second request timeout.

From the repository root, create the database and start the API:

```powershell
dotnet restore
dotnet tool restore
dotnet dev-certs https --trust
dotnet ef database update --project AgenticCommerce.Infra --startup-project AgenticCommerce.Api -- --environment Development
dotnet run --project AgenticCommerce.Api --launch-profile https
```

The repository pins the EF CLI tool to version `10.0.14`. Development startup seeds the initial products and customer. The HTTPS launch profile serves the API at `https://localhost:7021` and `http://localhost:5279`, with Swagger at `https://localhost:7021/swagger`.

In a second terminal, starting from the repository root:

```powershell
cd AgenticCommerce.Web
npm ci
npm run dev
```

Open the address printed by Vite. The development proxy forwards `/api` requests to `https://localhost:7021`.

## Building and Testing

From the repository root:

```powershell
dotnet build
dotnet test
cd AgenticCommerce.Web
npm run build
npm run lint
```

The regression suite uses controlled model replies and mocked persistence. Live UI testing is also needed to evaluate how the local model interprets different prompts.

## Current Scope and Limitations

Phase one supports conversational product discovery and basket additions through `search_products` and `add_basket_item`. Checkout is available through the traditional UI. The application uses a seeded development customer. Authentication and real payment processing are outside the current scope.

Model interpretation can vary, and search supports keyword, price and stock filters. Exclusion queries need further work. Idempotency protects basket commands; a retry of the complete chat request can still rerun inference and append another conversation exchange.

## Future Enhancements

- Checkout tooling with explicit customer confirmation.
- Configurable thinking capture, retention and conversation context budgets.
- Microsoft Foundry integration and model comparisons.
- Complete chat-response replay, additional basket tools and broader evaluation.

## Technical Article

A planned companion article, **“Beyond the Chatbot: Building an Agentic E-Commerce Platform with .NET, React and Ollama,”** will explore the architecture, implementation decisions, sequence diagrams and engineering challenges in more depth.
