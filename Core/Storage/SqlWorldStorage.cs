using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace Core.Storage
{
    public sealed class SqlWorldStorage : IWorldStorage
    {
        private const string DefaultConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CrazyUniverseDb;Integrated Security=True;TrustServerCertificate=True;";

        private readonly string _connectionString;

        public SqlWorldStorage(string? connectionString = null)
        {
            _connectionString = string.IsNullOrWhiteSpace(connectionString)
                ? DefaultConnectionString
                : connectionString;
        }

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            if (world is null)
                throw new ArgumentNullException(nameof(world));

            string worldName = string.IsNullOrWhiteSpace(path) ? "DefaultWorld" : path;

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(token);

            await using SqlTransaction transaction =
                (SqlTransaction)await connection.BeginTransactionAsync(token);

            try
            {
                int worldId = await UpsertWorldAsync(connection, transaction, worldName, token);
                await DeleteWorldAnimalsAsync(connection, transaction, worldId, token);

                foreach (AnimalDto animal in world.Animals)
                {
                    token.ThrowIfCancellationRequested();
                    await InsertAnimalAsync(connection, transaction, worldId, animal, token);
                }

                await transaction.CommitAsync(token);
            }
            catch
            {
                await transaction.RollbackAsync(token);
                throw;
            }
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            string worldName = string.IsNullOrWhiteSpace(path) ? "DefaultWorld" : path;

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(token);

            const string findWorldSql = @"
SELECT TOP (1) Id
FROM dbo.Worlds
WHERE Name = @Name
ORDER BY UpdatedAt DESC, Id DESC;";

            int? worldId = null;

            await using (var worldCmd = new SqlCommand(findWorldSql, connection))
            {
                worldCmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = worldName;
                object? result = await worldCmd.ExecuteScalarAsync(token);
                if (result != null && result != DBNull.Value)
                {
                    worldId = Convert.ToInt32(result);
                }
            }

            var dto = new WorldDto();

            if (!worldId.HasValue)
                return dto;

            const string animalsSql = @"
SELECT
    AnimalGuid,
    Name,
    AnimalType,
    Energy,
    GroupName,
    FirePower,
    ReincarnationCount,
    IceArmor
FROM dbo.Animals
WHERE WorldId = @WorldId
ORDER BY Id ASC;";

            await using var animalsCmd = new SqlCommand(animalsSql, connection);
            animalsCmd.Parameters.Add("@WorldId", SqlDbType.Int).Value = worldId.Value;

            await using var reader = await animalsCmd.ExecuteReaderAsync(token);
            while (await reader.ReadAsync(token))
            {
                token.ThrowIfCancellationRequested();

                Guid id = reader.IsDBNull(0) ? Guid.NewGuid() : reader.GetGuid(0);
                string name = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                string type = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
                int energy = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                string groupName = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
                int? firePower = reader.IsDBNull(5) ? null : reader.GetInt32(5);
                int? reincarnationCount = reader.IsDBNull(6) ? null : reader.GetInt32(6);
                int? iceArmor = reader.IsDBNull(7) ? null : reader.GetInt32(7);

                dto.Animals.Add(new AnimalDto
                {
                    Id = id,
                    Name = name,
                    Type = type,
                    Energy = energy,
                    GroupName = groupName,
                    FirePower = firePower,
                    ReincarnationCount = reincarnationCount,
                    IceArmor = iceArmor
                });
            }

            return dto;
        }

        private static async Task<int> UpsertWorldAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            string worldName,
            CancellationToken token)
        {
            const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.Worlds WHERE Name = @Name)
BEGIN
    UPDATE dbo.Worlds
    SET UpdatedAt = SYSUTCDATETIME()
    WHERE Name = @Name;

    SELECT Id FROM dbo.Worlds WHERE Name = @Name;
END
ELSE
BEGIN
    INSERT INTO dbo.Worlds (Name, UpdatedAt)
    OUTPUT INSERTED.Id
    VALUES (@Name, SYSUTCDATETIME());
END";

            await using var cmd = new SqlCommand(sql, connection, transaction);
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = worldName;

            object? result = await cmd.ExecuteScalarAsync(token);
            return Convert.ToInt32(result);
        }

        private static async Task DeleteWorldAnimalsAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            int worldId,
            CancellationToken token)
        {
            const string sql = "DELETE FROM dbo.Animals WHERE WorldId = @WorldId;";
            await using var cmd = new SqlCommand(sql, connection, transaction);
            cmd.Parameters.Add("@WorldId", SqlDbType.Int).Value = worldId;
            await cmd.ExecuteNonQueryAsync(token);
        }

        private static async Task InsertAnimalAsync(
            SqlConnection connection,
            SqlTransaction transaction,
            int worldId,
            AnimalDto animal,
            CancellationToken token)
        {
            const string sql = @"
INSERT INTO dbo.Animals
(
    WorldId,
    AnimalGuid,
    Name,
    AnimalType,
    Energy,
    GroupName,
    FirePower,
    ReincarnationCount,
    IceArmor,
    CreatedAt
)
VALUES
(
    @WorldId,
    @AnimalGuid,
    @Name,
    @AnimalType,
    @Energy,
    @GroupName,
    @FirePower,
    @ReincarnationCount,
    @IceArmor,
    SYSUTCDATETIME()
);";

            Guid animalGuid = animal.Id == Guid.Empty ? Guid.NewGuid() : animal.Id;
            string type = string.IsNullOrWhiteSpace(animal.Type) ? "Animal" : animal.Type;
            string name = string.IsNullOrWhiteSpace(animal.Name) ? type : animal.Name;
            string groupName = animal.GroupName ?? string.Empty;

            await using var cmd = new SqlCommand(sql, connection, transaction);
            cmd.Parameters.Add("@WorldId", SqlDbType.Int).Value = worldId;
            cmd.Parameters.Add("@AnimalGuid", SqlDbType.UniqueIdentifier).Value = animalGuid;
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
            cmd.Parameters.Add("@AnimalType", SqlDbType.NVarChar, 100).Value = type;
            cmd.Parameters.Add("@Energy", SqlDbType.Int).Value = animal.Energy;
            cmd.Parameters.Add("@GroupName", SqlDbType.NVarChar, 100).Value = groupName;
            cmd.Parameters.Add("@FirePower", SqlDbType.Int).Value =
                animal.FirePower.HasValue ? animal.FirePower.Value : DBNull.Value;
            cmd.Parameters.Add("@ReincarnationCount", SqlDbType.Int).Value =
                animal.ReincarnationCount.HasValue ? animal.ReincarnationCount.Value : DBNull.Value;
            cmd.Parameters.Add("@IceArmor", SqlDbType.Int).Value =
                animal.IceArmor.HasValue ? animal.IceArmor.Value : DBNull.Value;

            await cmd.ExecuteNonQueryAsync(token);
        }
    }
}