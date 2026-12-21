# Benday.EfCore

Base classes for the **repository pattern**, **adapter pattern**, and **service layer pattern** with Entity Framework Core. Hide your dependencies, keep your domain models clean, and make your business logic testable without a database.

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

| Package | Version | Downloads |
|---------|---------|-----------|
| [Benday.EfCore](https://www.nuget.org/packages/Benday.EfCore/) | [![NuGet](https://img.shields.io/nuget/v/Benday.EfCore.svg)](https://www.nuget.org/packages/Benday.EfCore/) | [![NuGet Downloads](https://img.shields.io/nuget/dt/Benday.EfCore.svg)](https://www.nuget.org/packages/Benday.EfCore/) |
| [Benday.EfCore.SqlServer](https://www.nuget.org/packages/Benday.EfCore.SqlServer/) | [![NuGet](https://img.shields.io/nuget/v/Benday.EfCore.SqlServer.svg)](https://www.nuget.org/packages/Benday.EfCore.SqlServer/) | [![NuGet Downloads](https://img.shields.io/nuget/dt/Benday.EfCore.SqlServer.svg)](https://www.nuget.org/packages/Benday.EfCore.SqlServer/) |
| [Benday.EfCore.Testing](https://www.nuget.org/packages/Benday.EfCore.Testing/) | [![NuGet](https://img.shields.io/nuget/v/Benday.EfCore.Testing.svg)](https://www.nuget.org/packages/Benday.EfCore.Testing/) | [![NuGet Downloads](https://img.shields.io/nuget/dt/Benday.EfCore.Testing.svg)](https://www.nuget.org/packages/Benday.EfCore.Testing/) |

Targets .NET 10.0 (EF Core 10) and .NET 11.0 (EF Core 11).

Written by Benjamin Day  
Pluralsight Author | Microsoft MVP  
https://www.benday.com  
https://www.honestcheetah.com  
info@benday.com  
YouTube: https://www.youtube.com/@_benday  

*Got ideas for features you'd like to see? Found a bug? Let us know by submitting an [issue](https://github.com/benday-inc/Benday.EfCore/issues).* *Want to contribute? Submit a pull request.*

[Source code](https://github.com/benday-inc/Benday.EfCore) | [API Documentation](https://benday-inc.github.io/Benday.EfCore/api/index.html)

## Packages

| Package | Description |
|---|---|
| [`Benday.EfCore`](https://www.nuget.org/packages/Benday.EfCore/) | Provider-agnostic core: entities, domain models, adapters, repositories, service layers, DI registration, query diagnostics |
| [`Benday.EfCore.SqlServer`](https://www.nuget.org/packages/Benday.EfCore.SqlServer/) | SQL Server wiring: `UseConnectionString`, `ApplyBendaySqlServerConcurrency`, design-time factory, query-diagnostics interceptor |
| [`Benday.EfCore.Testing`](https://www.nuget.org/packages/Benday.EfCore.Testing/) | Test doubles: `InMemoryRepository<T>`, `FakeValidatorStrategy<T>`, `FakeUsernameProvider` |

## Installation

```bash
# SQL Server apps: this brings in Benday.EfCore as a dependency
dotnet add package Benday.EfCore.SqlServer

# In your unit test project
dotnet add package Benday.EfCore.Testing
```

Using another EF Core provider? Reference `Benday.EfCore` on its own and supply the provider through `ConfigureDbContext(...)`.

## What's in v11

v11 is a ground-up modernization:

- **.NET 10 with EF Core 10**, and **.NET 11 with EF Core 11** -- the packages multi-target, so the EF Core major version follows your target framework.
- **Provider-agnostic core** -- the base classes moved out of `Benday.EfCore.SqlServer` into the new `Benday.EfCore` package. `Benday.EfCore.SqlServer` is now a thin SQL Server layer on top of it.
- **Async throughout** -- every repository and service method is async.
- **Shared interface layer** via [`Benday.Common.Interfaces`](https://www.nuget.org/packages/Benday.Common.Interfaces/) (`IEntityIdentity<int>`, `IDeleteable`, `IAsyncReadableRepository<T,int>`, `IAsyncService<T,int>`). This is the same contract used by [`Benday.CosmosDb`](https://www.nuget.org/packages/Benday.CosmosDb/) -- swap the storage, keep the contract.
- **Adapter + service layer** base classes for mapping between domain models and EF entities.
- **No search predicate machinery** -- write your own LINQ queries in your repository.
- **Opt-in query diagnostics** -- slow-query flagging and per-method attribution for dev-time perf work (see [Query diagnostics](#query-diagnostics-development-perf-tooling)).

### Upgrading from Benday.EfCore.SqlServer v10

This is a breaking release.

- **Packages:** the base classes now ship in `Benday.EfCore`. Keep your `Benday.EfCore.SqlServer` reference (upgraded to v11) for the SQL Server wiring; it depends on `Benday.EfCore`.
- **Namespaces:** types live in feature namespaces under `Benday.EfCore` -- `Benday.EfCore.Entities`, `.DomainModels`, `.Adapters`, `.Repositories`, `.ServiceLayers`, `.Registration`, `.Diagnostics`, `.Migrations`. Only the SQL Server pieces remain under `Benday.EfCore.SqlServer`.
- **Renamed:** `SqlEntityFrameworkRepositoryBase` / `SqlEntityFrameworkCrudRepositoryBase` are now `EfCoreRepositoryBase` / `EfCoreCrudRepositoryBase`.
- **Removed:** the search base class (`SqlEntityFrameworkSearchableRepositoryBase`) and its predicate methods, the `LinqPredicateExtensions` / `ParameterSubstitutionVisitor` helpers, and `IInt32Identity` (use `IEntityIdentity<int>`).
- **Concurrency:** `CoreFieldsEntityBase.Timestamp` no longer carries `[Timestamp]`. Call `modelBuilder.ApplyBendaySqlServerConcurrency()` at the end of `OnModelCreating`, or you silently lose optimistic concurrency.

## Getting Started

The walkthrough below builds one aggregate -- a `Person` with child `PersonNote` rows -- from entity to registered service.

### Define the Entities

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Benday.EfCore.Entities;

[Table("Person")]
public class Person : CoreFieldsEntityBase
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    public List<PersonNote> Notes { get; set; } = new();

    // Tell the repository which child collections this aggregate root owns.
    public override IList<IDependentEntityCollection>? GetDependentEntities()
    {
        return new List<IDependentEntityCollection>
        {
            new DependentEntityCollection<PersonNote>(Notes)
        };
    }
}

public class PersonNote : EntityBase
{
    public int PersonId { get; set; }
    public Person? Person { get; set; }

    [Required]
    public string NoteText { get; set; } = string.Empty;
}
```

`EntityBase` supplies `Id` and `IsMarkedForDelete`. `CoreFieldsEntityBase` adds the audit fields (`CreatedBy`, `CreatedDate`, `LastModifiedBy`, `LastModifiedDate`) and the `Timestamp` concurrency token.

### Create the DbContext

```csharp
using Benday.EfCore.SqlServer;
using Microsoft.EntityFrameworkCore;

public class MyDbContext : DbContext
{
    public MyDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Person> Persons => Set<Person>();
    public DbSet<PersonNote> PersonNotes => Set<PersonNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Person>()
            .HasMany(p => p.Notes)
            .WithOne(n => n.Person!)
            .HasForeignKey(n => n.PersonId)
            .OnDelete(DeleteBehavior.Cascade);

        // Maps CoreFieldsEntityBase.Timestamp as a SQL Server rowversion. Keep this last.
        modelBuilder.ApplyBendaySqlServerConcurrency();
    }
}
```

### Define the Domain Models and Adapter

Domain models are what your business logic sees; EF never touches them. The adapter maps in both directions.

```csharp
using System.ComponentModel.DataAnnotations;
using Benday.EfCore.Adapters;
using Benday.EfCore.DomainModels;

public class PersonDomainModel : CoreFieldsDomainModelBase
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    public List<PersonNoteDomainModel> Notes { get; set; } = new();
}

public class PersonNoteDomainModel : DomainModelBase
{
    [Required]
    public string NoteText { get; set; } = string.Empty;
}

public class PersonNoteAdapter : AdapterBase<PersonNoteDomainModel, PersonNote>
{
    protected override void PerformAdapt(PersonNoteDomainModel fromValue, PersonNote toValue)
    {
        toValue.NoteText = fromValue.NoteText;
    }

    protected override void PerformAdapt(PersonNote fromValue, PersonNoteDomainModel toValue)
    {
        toValue.Id = fromValue.Id;
        toValue.NoteText = fromValue.NoteText;
    }
}

public class PersonAdapter : CoreFieldsAdapterBase<PersonDomainModel, Person>
{
    private readonly PersonNoteAdapter _noteAdapter = new();

    protected override void PerformAdapt(PersonDomainModel fromValue, Person toValue)
    {
        // Audit fields and the concurrency token are copied by the base class.
        toValue.FirstName = fromValue.FirstName;
        toValue.LastName = fromValue.LastName;

        // Collection merge: match by Id, add new, mark missing for delete.
        _noteAdapter.Adapt(fromValue.Notes, toValue.Notes);
    }

    protected override void PerformAdapt(Person fromValue, PersonDomainModel toValue)
    {
        toValue.FirstName = fromValue.FirstName;
        toValue.LastName = fromValue.LastName;

        toValue.Notes = new List<PersonNoteDomainModel>();
        _noteAdapter.Adapt(fromValue.Notes, toValue.Notes);
    }
}
```

### Create the Repository

```csharp
using Benday.Common.Interfaces;
using Benday.EfCore.Repositories;
using Microsoft.EntityFrameworkCore;

public interface IPersonRepository : IAsyncReadableRepository<Person, int>
{
    Task<IList<Person>> SearchByLastNameAsync(string lastName);
}

public class SqlPersonRepository :
    EfCoreCrudRepositoryBase<Person, MyDbContext>, IPersonRepository
{
    public SqlPersonRepository(MyDbContext context) : base(context)
    {
    }

    protected override DbSet<Person> EntityDbSet => Context.Persons;

    protected override IQueryable<Person> AddIncludes(IQueryable<Person> queryable)
    {
        return queryable.Include(p => p.Notes);
    }

    protected override IQueryable<Person> AddDefaultSort(IQueryable<Person> queryable)
    {
        return queryable.OrderBy(p => p.LastName).ThenBy(p => p.FirstName);
    }

    // Custom queries are plain LINQ.
    public async Task<IList<Person>> SearchByLastNameAsync(string lastName)
    {
        var query = Tag(AddIncludes(EntityDbSet.AsQueryable())
            .Where(p => p.LastName == lastName));

        return await query.ToListAsync();
    }
}
```

The base class gives you `GetAllAsync`, `GetByIdAsync`, `SaveAsync`, and `DeleteAsync`.

### Create the Service

```csharp
using Benday.Common.Interfaces;
using Benday.EfCore.ServiceLayers;

public interface IPersonService : IAsyncService<PersonDomainModel, int>
{
}

public class PersonService :
    CoreFieldsServiceLayerBase<PersonDomainModel, Person>, IPersonService
{
    public PersonService(
        IPersonRepository repository,
        PersonAdapter adapter,
        IValidatorStrategy<PersonDomainModel> validator,
        IUsernameProvider usernameProvider)
        : base(repository, adapter, validator, usernameProvider)
    {
    }
}

// Supplies the name written to CreatedBy / LastModifiedBy.
public class EnvironmentUsernameProvider : IUsernameProvider
{
    public string Username => Environment.UserName;
}
```

### Register and Use It

```csharp
using Benday.EfCore.Registration;

builder.Services.AddBendayEfCore<MyDbContext>(options =>
{
    options.UseConnectionString(builder.Configuration, "default");
    options.RegisterDbContext();
    options.RegisterUsernameProvider<EnvironmentUsernameProvider>();

    // Repository + adapter + default (DataAnnotations) validator + service in one call.
    options.RegisterAggregate<
        IPersonRepository, SqlPersonRepository,
        PersonAdapter,
        PersonDomainModel,
        IPersonService, PersonService>();
});
```

`RegisterAggregate` does not register an `IUsernameProvider`, so services built on `CoreFieldsServiceLayerBase` need the `RegisterUsernameProvider` call.

```csharp
public class PeopleController : ControllerBase
{
    private readonly IPersonService _service;

    public PeopleController(IPersonService service)
    {
        _service = service;
    }

    public async Task<PersonDomainModel> Create()
    {
        var person = new PersonDomainModel { FirstName = "Ada", LastName = "Lovelace" };
        person.Notes.Add(new PersonNoteDomainModel { NoteText = "First programmer." });

        // Validates, adapts to the entity, saves, and copies the Id and audit fields back.
        await _service.SaveAsync(person);

        return person;
    }

    public async Task<PersonDomainModel?> Get(int id)
    {
        return await _service.GetByIdAsync(id);
    }
}
```

`SaveAsync` throws `InvalidObjectException` when validation fails.

### Migrations

Give `dotnet ef` a way to build your context by subclassing the design-time factory. It reads the `default` connection string from `appsettings.json` and environment variables.

```csharp
using Benday.EfCore.SqlServer.Migrations;
using Microsoft.EntityFrameworkCore;

public class MyDesignTimeDbContextFactory : SqlServerDesignTimeDbContextFactory<MyDbContext>
{
    protected override MyDbContext Create(DbContextOptions<MyDbContext> options)
    {
        return new MyDbContext(options);
    }
}
```

## The layers

| Layer | Base class | Purpose |
|---|---|---|
| **Entity** | `EntityBase`, `CoreFieldsEntityBase` | EF Core entities. `CoreFieldsEntityBase` adds audit fields + a concurrency token (mapped per provider). |
| **Domain model** | `DomainModelBase`, `CoreFieldsDomainModelBase` | Business-logic types on the far side of the adapter boundary. EF never sees them. |
| **Adapter** | `AdapterBase<TModel, TEntity>` | Bidirectional mapping, including collection merge (match by Id, add new, mark missing for delete). |
| **Repository** | `EfCoreRepositoryBase`, `EfCoreCrudRepositoryBase` | Async CRUD + the dependent-entity (aggregate) save/delete lifecycle. Implements `IAsyncReadableRepository<T,int>`. |
| **Service** | `ServiceLayerBase`, `CoreFieldsServiceLayerBase` | Orchestration: validate → get/create → adapt → save → copy back. `CoreFields` variant populates audit fields. |
| **Registration** | `EfCoreRegistrationHelper<TDbContext>` | Fluent DI: `services.AddBendayEfCore<MyDbContext>(...)`. |


## Aggregate roots and dependent entities

An entity that owns children overrides `GetDependentEntities()` to expose each child collection
as a `DependentEntityCollection<T>`. The repository then handles the child lifecycle on save:
children flagged `IsMarkedForDelete` are removed from the database, and the in-memory collection
is pruned afterward.

## Optimistic concurrency note

`CoreFieldsEntityBase` exposes a `Timestamp` property for optimistic concurrency. The property is
provider-agnostic -- SQL Server consumers map it as `rowversion` by calling
`modelBuilder.ApplyBendaySqlServerConcurrency()` in `OnModelCreating`. Because of this token,
**you cannot blind-update a detached `CoreFields` entity** -- EF has no original rowversion to check
and the update affects zero rows. Always **load the entity first** (so it carries its token), then
modify and save. The service layer does exactly this (`GetByIdAsync` → adapt → save). Plain
`EntityBase` entities (no token) can be attach-updated while detached.

## On .NET 11 / EF Core 11

When your app targets `net11.0` you get EF Core 11, which changes a few SQL Server defaults:

- **Compatibility level defaults to 160 (SQL Server 2022).** For SQL Server 2019 or a database at a
  lower compatibility level, pass provider options:
  `options.UseConnectionString(connectionString, o => o.UseCompatibilityLevel(150));`
  (and override `ConfigureSqlServer` on your `SqlServerDesignTimeDbContextFactory` subclass).
- **Entra ID authentication moved out of `Microsoft.Data.SqlClient`.** If your connection string uses
  `Authentication=Active Directory ...`, add a reference to `Microsoft.Data.SqlClient.Extensions.Azure`.

See the [EF Core 11 breaking changes](https://learn.microsoft.com/ef/core/what-is-new/ef-core-11.0/breaking-changes)
for the full list.

## Query diagnostics (development perf tooling)

Opt-in diagnostics for finding slow and chatty queries during development -- modeled on the diagnostics
in [`Benday.CosmosDb`](https://www.nuget.org/packages/Benday.CosmosDb/). It's **off by default and
zero-overhead** until you turn it on.

Enable it at registration (the interceptor ships in **`Benday.EfCore.SqlServer`**):

```csharp
services.AddBendayEfCore<MyDbContext>(options =>
{
    options.UseConnectionString(connectionString);

    // route every captured query to an NDJSON file...
    options.WithQueryLogSink<MyDbContext, FileEfCoreQueryLogSink>();
    // ...and flag anything slower than 100 ms
    options.WithQueryDiagnostics(o => o.SlowQueryThreshold = TimeSpan.FromMilliseconds(100));

    options.RegisterDbContext();
    // ... RegisterAggregate<...>() etc.
});
```

Each database command produces a structured `EfCoreQueryDiagnostics` event -- SQL text, duration, row
count, an `ExceededThreshold` flag, and a `Source` label identifying the repository method that issued
it. Implement `IEfCoreQueryLogSink` for custom handling, or use the built-in `FileEfCoreQueryLogSink`
(NDJSON, written off-thread so it never blocks a query).

Repository methods are labeled automatically. The CRUD base tags its own queries; in a **custom query
method** you get the same labeling from a single `Tag(...)` call:

```csharp
public async Task<IList<Person>> SearchByLastNameAsync(string lastName)
{
    // tagged "SqlPersonRepository.SearchByLastNameAsync" -- method name captured automatically
    var query = Tag(AddIncludes(EntityDbSet.AsQueryable())
        .Where(p => p.LastName == lastName));

    return await query.ToListAsync();
}
```

For a custom method that **writes** (calls `SaveChanges`), wrap it in `using (DiagnosticsScope()) { ... }`
instead -- inserts/updates/deletes can't carry a query tag. Keep tags constant (type + method); never
interpolate runtime values, or you'll pollute the SQL Server plan cache.

## Testing Your Service Layer

**`Benday.EfCore.Testing`** provides `InMemoryRepository<T>`, `FakeValidatorStrategy<T>`, and `FakeUsernameProvider`, so you can unit-test a service layer with no database. `InMemoryRepository<T>` keeps saved entities in its `Items` list and assigns ids the way the database would.

## Build and test

```bash
# Build
dotnet build Benday.EfCore.slnx

# Unit tests (in-memory, no database required)
dotnet test test/Benday.EfCore.SqlServer.UnitTests

# Integration tests (require SQL Server -- see below)
dotnet test test/Benday.EfCore.SqlServer.IntegrationTests
```

### Local SQL Server for integration tests

The integration tests need SQL Server at `localhost` (`sa` / `Pa$$word`). Start it in Docker:

```powershell
./start-local-dev.ps1          # starts the sql_server container
./start-local-dev.ps1 -Pull    # also pull the latest image
./start-local-dev.ps1 -Remove  # recreate the container from scratch
```

The `benday-efcore-sqlserver-net<major>` databases (one per target framework) and their schema are created automatically via EF Core
migrations on first test run. When SQL Server is not reachable, the integration tests **skip**
(rather than fail), so `dotnet test` on the whole solution stays green without a database.

## License

MIT
