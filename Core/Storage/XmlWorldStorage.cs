using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace Core.Storage
{
    public class XmlWorldStorage : IWorldStorage
    {
        private static readonly XmlSerializer Serializer = new(typeof(WorldDto));

        public Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is required.", nameof(path));

            token.ThrowIfCancellationRequested();

            using var stream = File.Create(path);
            Serializer.Serialize(stream, world);
            return Task.CompletedTask;
        }

        public Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException("File path is empty.");
            if (!File.Exists(path))
                throw new FileNotFoundException("Save file was not found.", path);

            token.ThrowIfCancellationRequested();

            try
            {
                using var stream = File.OpenRead(path);
                if (Serializer.Deserialize(stream) is not WorldDto dto || dto.Animals == null)
                    throw new InvalidDataException("XML file does not contain valid world data.");

                return Task.FromResult(dto);
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"Invalid or incompatible XML save file: {ex.Message}", ex);
            }
        }
    }
}