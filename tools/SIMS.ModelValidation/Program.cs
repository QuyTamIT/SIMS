using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Domain.Common;
using SIMS.Persistence;
using SIMS.Persistence.Identity;

// This executable reads SQL as text. No SQL command or database connection is permitted.
var schemaPath = args.Length == 1
    ? Path.GetFullPath(args[0])
    : Path.GetFullPath("database/references/DatabaseScript.sql");
var sql = File.ReadAllText(schemaPath);
if (args.Length == 0)
    sql += Environment.NewLine + File.ReadAllText("database/references/AccountWorkflowUpgrade.sql");
// EF wraps filtered indexes in dynamic SQL when generating an idempotent script.
sql = Regex.Replace(sql, @"EXEC\(N'(?<ddl>CREATE (?:UNIQUE )?INDEX (?:[^']|'')+)'\);",
    match => match.Groups["ddl"].Value.Replace("''", "'") + ";");
var configuration = new ConfigurationBuilder().AddInMemoryCollection(
    new Dictionary<string, string?>
    {
        ["ConnectionStrings:DefaultConnection"] =
            "Server=offline.invalid;Database=SIMSDb;Integrated Security=True;Encrypt=True;"
    }).Build();

var connectionGuard = new RejectDatabaseConnections();
var services = new ServiceCollection();
services.AddLogging();
services.AddPersistence(configuration);
services.AddDbContext<ApplicationDbContext>(options => options
    .AddInterceptors(connectionGuard)
    .ConfigureWarnings(warnings => warnings.Default(WarningBehavior.Throw)));

using var provider = services.BuildServiceProvider(
    new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
using var scope = provider.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
_ = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
_ = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
_ = scope.ServiceProvider.GetRequiredService<SignInManager<AppUser>>();

// Both runtime model validation and the full design-time relational model are required.
_ = context.Model;
var model = context.GetService<IDesignTimeModel>().Model;
var relationalModel = model.GetRelationalModel();
var errors = new List<string>();
var expectedTables = Regex.Matches(sql,
    @"CREATE TABLE \[(?<table>[^\]]+)\] \((?<body>.*?)\r?\n\s*\);",
    RegexOptions.Singleline).Cast<Match>()
    .Where(match => match.Groups["table"].Value != "__EFMigrationsHistory")
    .ToDictionary(match => match.Groups["table"].Value, match => match.Groups["body"].Value);
var actualTables = relationalModel.Tables.ToDictionary(table => table.Name);
CheckSet("tables", expectedTables.Keys, actualTables.Keys, errors);

var columnCount = 0;
var foreignKeyCount = 0;
var indexCount = 0;
foreach (var (name, body) in expectedTables)
{
    if (!actualTables.TryGetValue(name, out var table))
        continue;

    var expectedColumns = Regex.Matches(body,
        @"^\s*\[(?<name>[^\]]+)\]\s+(?<type>\w+(?:\([^)]*\))?)\s+(?<null>NOT NULL|NULL)",
        RegexOptions.Multiline).Cast<Match>().ToDictionary(match => match.Groups["name"].Value);
    var actualColumns = table.Columns.ToDictionary(column => column.Name);
    CheckSet($"{name} columns", expectedColumns.Keys, actualColumns.Keys, errors);
    foreach (var (columnName, expected) in expectedColumns)
    {
        columnCount++;
        if (!actualColumns.TryGetValue(columnName, out var actual))
            continue;
        Check(actual.StoreType == expected.Groups["type"].Value,
            $"{name}.{columnName} SQL type: {actual.StoreType}", errors);
        Check(actual.IsNullable == (expected.Groups["null"].Value == "NULL"),
            $"{name}.{columnName} nullability", errors);
        Check(actual.DefaultValueSql is null && actual.ComputedColumnSql is null,
            $"{name}.{columnName} unexpected generated SQL/default", errors);
    }

    var primaryKey = Regex.Match(body,
        @"CONSTRAINT \[(?<name>[^\]]+)\] PRIMARY KEY \((?<columns>[^)]+)\)");
    Check(table.PrimaryKey?.Name == primaryKey.Groups["name"].Value,
        $"{name} primary key name", errors);
    Check(table.PrimaryKey is not null && table.PrimaryKey.Columns.Select(column => column.Name)
        .SequenceEqual(Columns(primaryKey.Groups["columns"].Value)),
        $"{name} primary key columns", errors);

    var expectedForeignKeys = Regex.Matches(body,
        @"CONSTRAINT \[(?<name>FK_[^\]]+)\] FOREIGN KEY \((?<columns>[^)]+)\) REFERENCES \[(?<principal>[^\]]+)\] \((?<keys>[^)]+)\)(?: ON DELETE (?<delete>CASCADE|SET NULL|NO ACTION))?")
        .Cast<Match>().ToDictionary(match => match.Groups["name"].Value);
    var actualForeignKeys = table.ForeignKeyConstraints.ToDictionary(key => key.Name);
    CheckSet($"{name} foreign keys", expectedForeignKeys.Keys, actualForeignKeys.Keys, errors);
    foreach (var (keyName, expected) in expectedForeignKeys)
    {
        foreignKeyCount++;
        if (!actualForeignKeys.TryGetValue(keyName, out var actual))
            continue;
        Check(actual.Columns.Select(column => column.Name)
            .SequenceEqual(Columns(expected.Groups["columns"].Value)), $"{keyName} columns", errors);
        Check(actual.PrincipalTable.Name == expected.Groups["principal"].Value,
            $"{keyName} principal table", errors);
        Check(actual.PrincipalUniqueConstraint.Columns.Select(column => column.Name)
            .SequenceEqual(Columns(expected.Groups["keys"].Value)), $"{keyName} principal key", errors);
        var delete = expected.Groups["delete"].Value switch
        {
            "CASCADE" => "Cascade",
            "SET NULL" => "SetNull",
            _ => "NoAction"
        };
        Check(actual.OnDeleteAction.ToString() == delete, $"{keyName} delete action", errors);
    }

    var expectedIndexes = Regex.Matches(sql,
        @"CREATE (?<unique>UNIQUE )?INDEX \[(?<name>[^\]]+)\] ON \[" + Regex.Escape(name) +
        @"\] \((?<columns>[^)]+)\)(?: WHERE (?<filter>[^;]+))?;")
        .Cast<Match>().ToDictionary(match => match.Groups["name"].Value);
    var actualIndexes = table.Indexes.ToDictionary(index => index.Name);
    CheckSet($"{name} indexes", expectedIndexes.Keys, actualIndexes.Keys, errors);
    foreach (var (indexName, expected) in expectedIndexes)
    {
        indexCount++;
        if (!actualIndexes.TryGetValue(indexName, out var actual))
            continue;
        Check(actual.Columns.Select(column => column.Name)
            .SequenceEqual(Columns(expected.Groups["columns"].Value)), $"{indexName} columns", errors);
        Check(actual.IsUnique == expected.Groups["unique"].Success, $"{indexName} uniqueness", errors);
        Check((actual.Filter ?? "") == expected.Groups["filter"].Value, $"{indexName} filter", errors);
    }
}

Check(model.FindEntityType(typeof(BaseEntity)) is null, "BaseEntity unexpectedly mapped", errors);
Check(model.GetEntityTypes().All(entity => entity.BaseType is null), "Unexpected mapped hierarchy", errors);
Check(model.GetEntityTypes().All(entity => entity.GetQueryFilter() is null), "Unexpected query filter", errors);
Check(model.GetEntityTypes().All(entity => !entity.GetSeedData().Any()), "Unexpected seed data", errors);
Check(model.GetEntityTypes().All(entity => entity.GetProperties().All(property => !property.IsShadowProperty())),
    "Unexpected shadow property", errors);

var generatedSql = context.Database.GenerateCreateScript();
Check(Regex.Matches(generatedSql, @"\bIDENTITY\b").Count == 2,
    "Expected only two claim identity columns", errors);
var queries = new[]
{
    context.Students.Include(student => student.Department).ToQueryString(),
    context.Courses.Include(course => course.AssignedFaculty)
        .Include(course => course.PrerequisiteCourse).ToQueryString(),
    context.Enrollments.Include(enrollment => enrollment.Student)
        .Include(enrollment => enrollment.Course).Include(enrollment => enrollment.Semester).ToQueryString(),
    context.AcademicRecords.Include(record => record.Student).Include(record => record.Semester).ToQueryString(),
    context.Users.Include(user => user.Students).ToQueryString(),
    context.Users.Include(user => user.Faculties).ToQueryString()
};
Check(queries.All(query => query.Contains("SELECT", StringComparison.Ordinal)), "Query translation failed", errors);
Check(context.Database.GetDbConnection().State == ConnectionState.Closed && connectionGuard.Attempts == 0,
    "A database connection was attempted", errors);

if (errors.Count > 0)
    throw new InvalidOperationException("Model validation failed:\n" + string.Join("\n", errors));

Console.WriteLine($"PASS: {actualTables.Count} model tables, {columnCount} columns, " +
    $"{expectedTables.Count} primary keys, {foreignKeyCount} foreign keys, {indexCount} indexes.");
Console.WriteLine($"PASS: {queries.Length} query translations; Identity/DI resolved; EF warnings are errors.");
Console.WriteLine("PASS: no shadow properties, mapped base, query filters or seed data; connection attempts = 0.");
Console.WriteLine("__EFMigrationsHistory is provider-managed and excluded from entity-table comparison.");

static string[] Columns(string value) => Regex.Matches(value, @"\[([^\]]+)\]")
    .Cast<Match>().Select(match => match.Groups[1].Value).ToArray();

static void Check(bool condition, string message, List<string> errors)
{
    if (!condition)
        errors.Add(message);
}

static void CheckSet(string label, IEnumerable<string> expected, IEnumerable<string> actual, List<string> errors)
{
    Check(expected.Order(StringComparer.Ordinal).SequenceEqual(actual.Order(StringComparer.Ordinal)),
        $"{label}: expected [{string.Join(", ", expected)}], actual [{string.Join(", ", actual)}]", errors);
}

internal sealed class RejectDatabaseConnections : DbConnectionInterceptor
{
    public int Attempts { get; private set; }

    public override InterceptionResult ConnectionOpening(
        DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    {
        Attempts++;
        throw new InvalidOperationException("Database access is forbidden in offline model validation.");
    }

    public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
        DbConnection connection, ConnectionEventData eventData, InterceptionResult result,
        CancellationToken cancellationToken = default)
    {
        Attempts++;
        throw new InvalidOperationException("Database access is forbidden in offline model validation.");
    }
}
