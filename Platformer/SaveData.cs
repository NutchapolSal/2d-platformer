using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Platformer;

public class SaveData
{
    public static string SaveFolderPath = Path.Join(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Splazhy",
        "Platformer"
    );

    public readonly long SaveId;

    private readonly SqliteConnection db;
    private SqliteTransaction? transaction;

    public SaveData(long saveId)
    {
        Directory.CreateDirectory(SaveFolderPath);

        var connectionString = new SqliteConnectionStringBuilder()
        {
            DataSource = Path.Join(SaveFolderPath, "savedata.db"),
            ForeignKeys = true,
        }.ToString();

        db = new SqliteConnection(connectionString);
        db.Open();

        var stmt = new SqliteCommand(
            """
            PRAGMA foreign_keys = OFF
            """,
            db
        );
        stmt.ExecuteNonQuery();

        stmt = new SqliteCommand(
            """
            PRAGMA journal_mode = WAL
            """,
            db
        );
        stmt.ExecuteNonQuery();

        Migrate();

        SaveId = saveId;
        stmt = new SqliteCommand(
            """
            INSERT INTO "SaveData"
            VALUES (@saveId)
            ON CONFLICT DO NOTHING
            """,
            db
        );
        stmt.Parameters.AddWithValue("@saveId", SaveId);
        stmt.ExecuteNonQuery();
    }

    private void Migrate()
    {
        var command = db.CreateCommand();

        command.CommandText =
            """
            PRAGMA user_version
            """;

        using (var versionReader = command.ExecuteReader())
        {

            if (!versionReader.Read())
            {
                throw new Exception("Failed to read user_version");
            }
            var version = versionReader.GetInt32(0);

            if (version == 1) return;
        }
        ;

        command.CommandText =
            """
            CREATE TABLE "SaveData" (
                "saveId" INTEGER PRIMARY KEY
            )
            """;
        command.ExecuteNonQuery();

        command.CommandText =
            """
            CREATE TABLE "CollectedTokens" (
                "saveId" INTEGER,
                "tokenId" TEXT,
                PRIMARY KEY ("saveId", "tokenId"),
                FOREIGN KEY ("saveId") REFERENCES "SaveData" ("saveId")
            )
            """;
        command.ExecuteNonQuery();

        command.CommandText =
            """
            PRAGMA user_version = 1
            """;
        command.ExecuteNonQuery();
    }

    public void Close()
    {
        db.Close();
    }

    public void BeginTransaction()
    {
        CleanupCachedStmts();
        transaction = db.BeginTransaction();
    }
    public void CommitTransaction()
    {
        transaction?.Commit();
        transaction = null;
        CleanupCachedStmts();
    }
    private void CleanupCachedStmts()
    {
        _checkTokenCollectedStmt?.Dispose();
        _checkTokenCollectedStmt = null;
    }


    private SqliteCommand? _checkTokenCollectedStmt;

    public void SetTokenCollected(Guid tokenId)
    {
        var stmt = new SqliteCommand(
            """
            INSERT INTO "CollectedTokens" ("saveId", "tokenId")
            VALUES (@saveId, @tokenId)
            ON CONFLICT DO NOTHING
            """,
            db
        );
        stmt.Parameters.AddWithValue("@saveId", SaveId);
        stmt.Parameters.AddWithValue("@tokenId", tokenId.ToString());
        stmt.ExecuteNonQuery();
    }

    public bool IsTokenCollected(Guid tokenId)
    {
        _checkTokenCollectedStmt ??= new SqliteCommand(
            """
            SELECT COUNT(*) FROM "CollectedTokens"
            WHERE "saveId" = @saveId AND "tokenId" = @tokenId
            """,
            db
        );
        _checkTokenCollectedStmt.Transaction = transaction;
        _checkTokenCollectedStmt.Parameters.Clear();
        _checkTokenCollectedStmt.Parameters.AddWithValue("@saveId", SaveId);
        _checkTokenCollectedStmt.Parameters.AddWithValue("@tokenId", tokenId.ToString());
        var count = (long)_checkTokenCollectedStmt.ExecuteScalar()!;
        return count > 0;
    }
}