using Microsoft.Data.Sqlite;
using PromptBook.Models;

namespace PromptBook.Services
{
    public class DatabaseService : IDisposable
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "promptbook.db");
            _connectionString = $"Data Source={dbPath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var createTableSql = @"
                CREATE TABLE IF NOT EXISTS PromptRecords (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL DEFAULT '',
                    Prompt TEXT NOT NULL DEFAULT '',
                    Seed TEXT DEFAULT '',
                    ModelName TEXT DEFAULT '',
                    Sampler TEXT DEFAULT '',
                    Scheduler TEXT DEFAULT '',
                    OriginalFileName TEXT DEFAULT '',
                    Thumbnail BLOB,
                    RawPromptJson TEXT DEFAULT '',
                    WorkflowJson TEXT DEFAULT '',
                    CreatedAt TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS idx_title ON PromptRecords(Title);
                CREATE INDEX IF NOT EXISTS idx_prompt ON PromptRecords(Prompt);
            ";

            using var command = new SqliteCommand(createTableSql, connection);
            command.ExecuteNonQuery();
        }

        public int Insert(PromptRecord record)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sql = @"
                INSERT INTO PromptRecords
                (Title, Prompt, Seed, ModelName, Sampler, Scheduler, OriginalFileName, Thumbnail, RawPromptJson, WorkflowJson, CreatedAt)
                VALUES
                (@Title, @Prompt, @Seed, @ModelName, @Sampler, @Scheduler, @OriginalFileName, @Thumbnail, @RawPromptJson, @WorkflowJson, @CreatedAt);
                SELECT last_insert_rowid();
            ";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@Title", record.Title);
            command.Parameters.AddWithValue("@Prompt", record.Prompt);
            command.Parameters.AddWithValue("@Seed", record.Seed);
            command.Parameters.AddWithValue("@ModelName", record.ModelName);
            command.Parameters.AddWithValue("@Sampler", record.Sampler);
            command.Parameters.AddWithValue("@Scheduler", record.Scheduler);
            command.Parameters.AddWithValue("@OriginalFileName", record.OriginalFileName);
            command.Parameters.AddWithValue("@Thumbnail", record.Thumbnail ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@RawPromptJson", record.RawPromptJson);
            command.Parameters.AddWithValue("@WorkflowJson", record.WorkflowJson);
            command.Parameters.AddWithValue("@CreatedAt", record.CreatedAt.ToString("o"));

            return Convert.ToInt32(command.ExecuteScalar());
        }

        public void Update(PromptRecord record)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sql = @"
                UPDATE PromptRecords SET
                    Title = @Title,
                    Prompt = @Prompt,
                    Seed = @Seed,
                    ModelName = @ModelName,
                    Sampler = @Sampler,
                    Scheduler = @Scheduler
                WHERE Id = @Id
            ";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", record.Id);
            command.Parameters.AddWithValue("@Title", record.Title);
            command.Parameters.AddWithValue("@Prompt", record.Prompt);
            command.Parameters.AddWithValue("@Seed", record.Seed);
            command.Parameters.AddWithValue("@ModelName", record.ModelName);
            command.Parameters.AddWithValue("@Sampler", record.Sampler);
            command.Parameters.AddWithValue("@Scheduler", record.Scheduler);

            command.ExecuteNonQuery();
        }

        public void Delete(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sql = "DELETE FROM PromptRecords WHERE Id = @Id";
            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);
            command.ExecuteNonQuery();
        }

        public List<PromptRecord> GetAll()
        {
            return Search(string.Empty);
        }

        public List<PromptRecord> Search(string keyword)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sql = string.IsNullOrWhiteSpace(keyword)
                ? "SELECT * FROM PromptRecords ORDER BY CreatedAt DESC"
                : @"SELECT * FROM PromptRecords
                    WHERE Title LIKE @Keyword COLLATE NOCASE
                       OR Prompt LIKE @Keyword COLLATE NOCASE
                    ORDER BY CreatedAt DESC";

            using var command = new SqliteCommand(sql, connection);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                command.Parameters.AddWithValue("@Keyword", $"%{keyword}%");
            }

            var records = new List<PromptRecord>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                records.Add(MapToRecord(reader));
            }
            return records;
        }

        public PromptRecord? GetById(int id)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sql = "SELECT * FROM PromptRecords WHERE Id = @Id";
            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapToRecord(reader);
            }
            return null;
        }

        private static PromptRecord MapToRecord(SqliteDataReader reader)
        {
            return new PromptRecord
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Title = reader.GetString(reader.GetOrdinal("Title")),
                Prompt = reader.GetString(reader.GetOrdinal("Prompt")),
                Seed = reader.GetString(reader.GetOrdinal("Seed")),
                ModelName = reader.GetString(reader.GetOrdinal("ModelName")),
                Sampler = reader.GetString(reader.GetOrdinal("Sampler")),
                Scheduler = reader.GetString(reader.GetOrdinal("Scheduler")),
                OriginalFileName = reader.GetString(reader.GetOrdinal("OriginalFileName")),
                Thumbnail = reader.IsDBNull(reader.GetOrdinal("Thumbnail"))
                    ? null
                    : (byte[])reader["Thumbnail"],
                RawPromptJson = reader.GetString(reader.GetOrdinal("RawPromptJson")),
                WorkflowJson = reader.GetString(reader.GetOrdinal("WorkflowJson")),
                CreatedAt = DateTime.Parse(reader.GetString(reader.GetOrdinal("CreatedAt")))
            };
        }

        public void Dispose()
        {
        }
    }
}
