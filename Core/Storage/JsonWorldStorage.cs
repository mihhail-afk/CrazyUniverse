using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Core.Storage
{
    public class JsonWorldStorage : IWorldStorage
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true
        };

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is required.", nameof(path));

            await using var stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, world, Options, token);
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException("File path is empty.");
            if (!File.Exists(path))
                throw new FileNotFoundException("Save file was not found.", path);

            try
            {
                await using var stream = File.OpenRead(path);
                var dto = await JsonSerializer.DeserializeAsync<WorldDto>(stream, Options, token);

                if (dto == null || dto.Animals == null)
                    throw new InvalidDataException("JSON file does not contain valid world data.");

                return dto;
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"Invalid or incompatible JSON save file: {ex.Message}", ex);
            }
        }
    }
}