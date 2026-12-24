using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SipatOnline.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// What waits for the company to answer: a participant's question, and only that. The database says it of every comment, the
/// ones that were there before the column and the ones a version of the API that does not know the column writes.
/// </summary>
public sealed class CommentQuestionTests
{
    private const string Before = "20270203130000_AddPartnerDemoIndex";

    [DockerFact]
    public async Task A_question_is_what_a_participant_asks_and_not_an_answer()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        await using var db = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(postgres.GetConnectionString(), npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName))
            .Options);

        await db.GetService<IMigrator>().MigrateAsync(Before);
        await WriteAsync(db);
        await db.Database.MigrateAsync();
        await WriteAsync(db);

        var questions = await db.VideoComments.AsNoTracking().Where(comment => comment.IsQuestion).OrderBy(comment => comment.Id)
            .Select(comment => comment.Body).ToListAsync();
        Assert.Equal(["Posso usar a luva molhada?", "Posso usar a luva molhada?"], questions);
        Assert.Equal(10, await db.VideoComments.CountAsync());
    }

    private static Task WriteAsync(PlatformDbContext db) => db.Database.ExecuteSqlRawAsync("""
        WITH asked AS (
            INSERT INTO comments."Comments" ("TenantId", "SipatEventId", "VideoReference", "VideoTitle", "AuthorId", "FromOperation", "FromCompany", "Body", "SentAt")
            SELECT gen_random_uuid(), gen_random_uuid(), 'catalog:1', 'Vídeo', gen_random_uuid(), operation, company, body, now()
            FROM (VALUES (false, false, 'Posso usar a luva molhada?'), (false, false, 'Muito bom o conteúdo'),
                         (false, true, 'Alguém ficou com dúvida?'), (true, false, 'Alguém ficou com dúvida?')) AS said (operation, company, body)
            RETURNING "Id", "TenantId", "SipatEventId")
        INSERT INTO comments."Comments" ("TenantId", "SipatEventId", "VideoReference", "VideoTitle", "ParentId", "AuthorId", "FromOperation", "FromCompany", "Body", "SentAt")
        SELECT "TenantId", "SipatEventId", 'catalog:1', 'Vídeo', "Id", gen_random_uuid(), false, false, 'Será que pode?', now() FROM asked ORDER BY "Id" LIMIT 1
        """);
}
