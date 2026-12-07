using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MiniERP.Infrastructure.Persistence;

public sealed class MiniErpDbContextFactory : IDesignTimeDbContextFactory<MiniErpDbContext>
{
    public MiniErpDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MiniErpDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("MINIERP_CONNECTIONSTRING")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=MiniERP;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsAssembly(typeof(MiniErpDbContext).Assembly.FullName));

        return new MiniErpDbContext(optionsBuilder.Options);
    }
}
