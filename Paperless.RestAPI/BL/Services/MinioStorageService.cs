using Minio;
using Minio.DataModel.Args;

namespace Paperless.RestAPI.BL.Services
{
    public class MinioStorageService
    {
        private readonly IMinioClient _minioClient;
        private readonly ILogger<MinioStorageService> _logger;
        private readonly string _bucketName;

        public MinioStorageService(IConfiguration config, ILogger<MinioStorageService> logger)
        {
            _logger = logger;
            _bucketName = config["MinIO:BucketName"] ?? "paperless-docs";
            
            _minioClient = new MinioClient()
                .WithEndpoint(config["MinIO:Endpoint"])
                .WithCredentials(config["MinIO:AccessKey"], config["MinIO:SecretKey"])
                .Build();
        }

        public async Task UploadFileAsync(Stream fileStream, string fileName, string contentType)
        {
            try
            {
                // Bucket prüfen und erstellen falls nicht existent
                bool found = await _minioClient.BucketExistsAsync(new BucketExistsArgs().WithBucket(_bucketName));
                if (!found)
                {
                    await _minioClient.MakeBucketAsync(new MakeBucketArgs().WithBucket(_bucketName));
                }

                // Datei hochladen
                var putObjectArgs = new PutObjectArgs()
                    .WithBucket(_bucketName)
                    .WithObject(fileName)
                    .WithStreamData(fileStream)
                    .WithObjectSize(fileStream.Length)
                    .WithContentType(contentType);

                await _minioClient.PutObjectAsync(putObjectArgs);
                _logger.LogInformation("Datei {FileName} erfolgreich in Bucket {Bucket} hochgeladen.", fileName, _bucketName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Upload zu MinIO");
                throw;
            }
        }
        public async Task<Stream> GetFileStreamAsync(string fileName)
        {
            var memoryStream = new MemoryStream();
            var args = new GetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(fileName)
                .WithCallbackStream((stream) => stream.CopyTo(memoryStream)); // Stream kopieren
            
            await _minioClient.GetObjectAsync(args);
            memoryStream.Position = 0; // Zurückspulen
            return memoryStream;
        }
    }
}