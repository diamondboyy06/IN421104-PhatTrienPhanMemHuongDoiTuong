using EduHub.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Tests.Support;

public sealed class SqliteDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public EduHubDbContext Context { get; }

    public SqliteDb()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<EduHubDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new EduHubDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
