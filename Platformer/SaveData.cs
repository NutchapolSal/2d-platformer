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

    private int knockedOutCount = 0;
    private int ghostsAtFinishCount = 0;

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

    private int GetDBUserVersion()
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
            return versionReader.GetInt32(0);
        }
    }

    private void Migrate()
    {

        var command = db.CreateCommand();

        while (true)
        {
            var dbVersion = GetDBUserVersion();
            switch (dbVersion)
            {
                case 0:
                    MigrateV0(command);
                    break;
                case 1:
                    MigrateV1(command);
                    break;
                default:
                    // No migration needed
                    goto exit_loop;
            }
            command.CommandText =
            $"""
            PRAGMA user_version = {dbVersion + 1}
            """;
            command.ExecuteNonQuery();
        }
    exit_loop:;
    }

    private static void MigrateV0(SqliteCommand command)
    {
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
    }

    private static void MigrateV1(SqliteCommand command)
    {
        command.CommandText =
            """
            CREATE TABLE "ControlScheme" (
                "saveId" INTEGER,
                "controlScheme" INTEGER NOT NULL,
                PRIMARY KEY ("saveId"),
                FOREIGN KEY ("saveId") REFERENCES "SaveData" ("saveId")
            )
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

    public int GetTokensCollectedCount()
    {
        var stmt = new SqliteCommand(
            """
            SELECT COUNT(*) FROM "CollectedTokens"
            WHERE "saveId" = @saveId
            """,
            db
        );
        stmt.Parameters.AddWithValue("@saveId", SaveId);
        var count = (long)stmt.ExecuteScalar()!;
        return (int)count;
    }

    public void SetControlScheme(ActionScheme.Schemes s)
    {
        var stmt = new SqliteCommand(
            """
            INSERT INTO "ControlScheme" ("saveId", "controlScheme")
            VALUES (@saveId, @scheme)
            ON CONFLICT("saveId") DO UPDATE SET "controlScheme" = @scheme
            """,
            db
        );
        stmt.Parameters.AddWithValue("@saveId", SaveId);
        stmt.Parameters.AddWithValue("@scheme", (int)s);
        stmt.ExecuteNonQuery();
    }

    public ActionScheme.Schemes GetControlScheme()
    {
        var stmt = new SqliteCommand(
            """
            SELECT "controlScheme" FROM "ControlScheme"
            WHERE "saveId" = @saveId
            """,
            db
        );
        stmt.Parameters.AddWithValue("@saveId", SaveId);
        var result = stmt.ExecuteScalar();
        if (result == null)
        {
            return ActionScheme.Schemes.WASD;
        }
        return (ActionScheme.Schemes)(int)(long)result;
    }

    // hacked in!
    public void SetKnockedOutCount(int count)
    {
        knockedOutCount = count;
    }
    public int GetKnockedOutCount()
    {
        return knockedOutCount;
    }
    public void SetGhostsAtFinishCount(int count)
    {
        ghostsAtFinishCount = count;
    }
    public int GetGhostsAtFinishCount()
    {
        return ghostsAtFinishCount;
    }
    public void IncreaseKnockedOutCount()
    {
        knockedOutCount++;
    }
    public void IncreaseGhostsAtFinishCount()
    {
        ghostsAtFinishCount++;
    }
}