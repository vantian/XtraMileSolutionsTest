\# AGENTS.md



\## 1. Development Principles



The primary goal is to produce readable, maintainable, and predictable code.



\- Write code for developers who will maintain it, not only for the compiler.

\- Prefer simple and explicit implementations over clever or overly compact solutions.

\- Keep business logic easy to understand, debug, and trace.

\- Follow existing project conventions before introducing new patterns.

\- Apply SOLID, KISS, DRY, and YAGNI principles where appropriate.

\- Avoid premature optimization and unnecessary abstraction.

\- Keep changes focused on the actual requirements.



Readability and maintainability take priority over reducing the number of lines of code.



\## 2. Architecture



The backend follows Clean Architecture with CQRS and folder-based layer separation.



The main architectural layers are



\- Domain Entities, business rules, and domain calculations.

\- Application Commands, queries, handlers, DTOs, validators, and interfaces.

\- Infrastructure Database persistence, repositories, external services, and framework-specific implementations.

\- Presentation Minimal API endpoints, middleware, dependency registration, and HTTP response handling.



\### Architecture Rules



\- Dependencies must point toward the inner layers.

\- Domain must remain independent of external frameworks.

\- Application must not depend on concrete infrastructure implementations.

\- Infrastructure implements contracts defined by the Application layer.

\- Presentation delegates business operations to the Application layer.

\- Keep business logic outside API endpoints.

\- Use dependency injection to manage dependencies.

\- Maintain clear responsibilities between layers.

\- Do not introduce additional architectural layers without a practical reason.



Organize application features by business responsibility to make related code easier to locate and maintain.



\## 3. CQRS



Use Mediator.SourceGenerator and Mediator.Abstractions for CQRS implementation.



\- Queries are responsible for retrieving data.

\- Commands are responsible for modifying application state.

\- Each command or query should have a corresponding handler.

\- Keep handlers focused on a single business operation.

\- Use FluentValidation for input validation.

\- Use strongly typed DTOs for request and response contracts.

\- Do not expose database entities directly through API endpoints.

\- Propagate CancellationToken through asynchronous operations.



Handlers should express the business workflow clearly. Avoid hiding straightforward business operations behind unnecessary services or abstractions.



\## 4. Coding Standards



\### Naming Conventions



\- Use PascalCase for classes, methods, records, and public properties.

\- Use camelCase for local variables and parameters.

\- Use \_camelCase for private fields.

\- Prefix interface names with I.

\- Use the Async suffix for asynchronous methods where applicable.

\- Use descriptive names that represent the actual responsibility or business context.

\- Avoid unclear abbreviations and generic names.



\### Code Organization



\- Use file-scoped namespaces.

\- Prefer primary constructors where appropriate.

\- Enable nullable reference types.

\- Keep methods focused on a single responsibility.

\- Group related operations logically.

\- Maintain consistent formatting and indentation.

\- Use explicit types when they improve readability.

\- Use var when the assigned type is obvious.

\- Prefer early returns to reduce unnecessary nesting.

\- Use UTC for application timestamps.



Follow established patterns within the codebase instead of introducing different coding styles for similar operations.



\## 5. Readability and Logic Flow



Business logic should be easy to follow from the entry point to the final result.



\- Write operations in a logical and predictable sequence.

\- Use descriptive intermediate variables for complex expressions.

\- Avoid deeply nested conditions.

\- Avoid nested ternary expressions.

\- Avoid excessively chained method calls.

\- Prefer explicit control flow when it improves understanding.

\- Extract complex business rules into clearly named methods.

\- Avoid splitting simple operations into multiple methods unnecessarily.

\- Avoid magic numbers and unexplained constant values.

\- Make state changes and side effects explicit.

\- Handle expected failures clearly.



A developer should be able to follow the application flow without navigating through unnecessary layers of abstraction.



Prefer straightforward implementations that are easy to debug and maintain.



\## 6. Comments and Documentation



Code should be self-explanatory through meaningful names, clear structure, and predictable logic.



Comments are encouraged where they provide additional context, but they are not mandatory for every class, property, or method.



Add comments when explaining



\- Non-obvious business rules.

\- Complex calculations.

\- Important control flow.

\- Architectural decisions.

\- External service limitations.

\- Database connection and persistence behavior.

\- Workarounds and compatibility requirements.

\- Unexpected or intentional implementation behavior.



Do not add comments that



\- Repeat what the code already expresses.

\- Describe obvious variable declarations.

\- Explain basic programming syntax.

\- Duplicate method or property names.

\- Provide unnecessary descriptions for straightforward operations.



Use XML documentation for public contracts or methods whose behavior requires additional explanation.



Use English for all comments and technical documentation.



Keep comments relevant and update them whenever the associated implementation changes.



\## 7. Database and Persistence



Use Entity Framework Core with the SQLite In-Memory provider.



\- Keep database configuration within Infrastructure.

\- Use AsNoTracking for all read-only EF Core queries.

\- Use asynchronous database operations.

\- Propagate CancellationToken.

\- Keep database queries readable and efficient.

\- Avoid loading unnecessary data.

\- Avoid exposing IQueryable outside the persistence layer.

\- Keep database mutations explicit.

\- Maintain the SQLite database connection for the application lifetime.



Use repositories where they provide meaningful separation between business logic and persistence.



Avoid generic repositories or additional persistence abstractions without a clear requirement.



\## 8. API Development



Use ASP.NET Core Minimal API.



\- Keep endpoint implementations small and focused.

\- Delegate business operations to CQRS handlers.

\- Use appropriate HTTP methods and status codes.

\- Use consistent request and response contracts.

\- Apply centralized validation and exception handling.

\- Return meaningful error responses using ProblemDetails.

\- Maintain configurable CORS policies.

\- Keep endpoint registrations organized by feature.



Do not place business logic, database queries, or external service implementations directly inside endpoints.



\## 9. Frontend Development



The frontend is a lightweight React TypeScript application primarily intended to demonstrate backend functionality.



\- Use React, TypeScript, Vite, and Plain CSS.

\- Keep the folder structure simple.

\- Use strongly typed API contracts.

\- Use a centralized Axios client.

\- Configure the backend URL through VITE\_API\_BASE\_URL.

\- Prefer built-in React state management.

\- Keep components focused and readable.

\- Handle loading, empty, success, and error states.

\- Use lightweight animations that improve the user experience.

\- Avoid unnecessary state management libraries and frontend abstractions.



Frontend complexity should remain proportional to the application requirements.



\## 10. Testing



Tests should verify application behavior and business requirements.



\- Use descriptive test method names.

\- Follow the Arrange, Act, Assert pattern.

\- Keep individual test scenarios focused.

\- Test business rules, boundary conditions, and failure scenarios.

\- Mock external service dependencies.

\- Use SQLite In-Memory for persistence tests.

\- Ensure automated tests run without external network calls.

\- Provide HTTP files for manual API testing.



Avoid tests that depend unnecessarily on internal implementation details.



\## 11. Configuration and Deployment



\- Use appsettings.json and environment variables for backend configuration.

\- Use .env files for frontend configuration.

\- Keep environment-specific values outside business logic.

\- Maintain separate Backend and Frontend root directories.

\- Provide independent Dockerfiles for both applications.

\- Support Firebase Hosting using the vantian-xtramile-demo hosting target.

\- Keep deployment and configuration instructions documented in README.md.



\## 12. Working with Existing Code



Before making changes



\- Understand the existing implementation and its responsibilities.

\- Follow established architecture and coding conventions.

\- Identify affected components and dependencies.



When implementing changes



\- Prefer the simplest solution that satisfies the requirements.

\- Preserve existing behavior unless a change is explicitly required.

\- Avoid unrelated refactoring.

\- Avoid unnecessary dependencies.

\- Maintain backward compatibility where applicable.



After making changes



\- Review the implementation for readability and consistency.

\- Remove unused code and imports.

\- Verify affected functionality through builds and relevant tests.

\- Update documentation when technical behavior changes.



The final implementation should be understandable and maintainable by another developer without requiring knowledge of the original development conversation.

