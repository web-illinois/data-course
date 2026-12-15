using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace ProgramInformationV2.Data.Uploads {
    public class UploadStorage {
        private readonly string _azureAccountKey = "";
        private readonly string _azureAccountName = "";
        private readonly string _azureClientUrl = "";
        private readonly string _azureImageContainerName = "";

        public UploadStorage(string? azureClientUrl, string? azureAccountName, string? azureAccountKey, string? azureImageContainerName) {
            _azureClientUrl = azureClientUrl?.Trim('/') ?? "";
            _azureAccountName = azureAccountName ?? "";
            _azureAccountKey = azureAccountKey ?? "";
            _azureImageContainerName = azureImageContainerName ?? "";
        }

        public async Task<bool> Delete(string url) {
            var filename = url.Split('/').Last();
            var blobServiceClient = GetServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient(GetContainer());
            var blobClient = containerClient.GetBlobClient(filename);
            return await blobClient.DeleteIfExistsAsync();
        }

        public bool IsPartOfPath(string url) => url.Contains(_azureClientUrl);

        public string GetFullPath(string filename) => $"{_azureClientUrl}/{GetContainer()}/{filename}";

        public async Task<string> Move(string newFilename, string oldUrl) {
            var blobServiceClient = GetServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient(GetContainer());
            var destBlobClient = containerClient.GetBlobClient(newFilename);
            _ = await destBlobClient.StartCopyFromUriAsync(new Uri(oldUrl));
            _ = await Delete(oldUrl);
            return GetFullPath(newFilename);
        }

        public async Task<string> CopyImage(string? oldUrl, string? newSource) {
            if (oldUrl == null || newSource == null || !IsPartOfPath(oldUrl)) {
                return oldUrl ?? "";
            }
            return newSource.Contains('!') ?
                await Copy(Path.GetFileName(oldUrl).Replace(newSource.Trim('!') + "-", newSource + "-"), oldUrl) :
                await Copy(Path.GetFileName(oldUrl).Replace(newSource + "!-", newSource + "-"), oldUrl);
        }

        private async Task<string> Copy(string newFilename, string oldUrl) {
            var blobServiceClient = GetServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient(GetContainer());
            var destBlobClient = containerClient.GetBlobClient(newFilename);
            try {
                _ = await destBlobClient.StartCopyFromUriAsync(new Uri(oldUrl));
            } catch (Exception e) {
                return e.Message;
            }
            return GetFullPath(newFilename);
        }

        public async Task<string> Upload(string name, string contentType, Stream stream) {
            try {
                var filename = $"{name}{StaticLookup.SupportedImageTypes[contentType]}";
                var blobServiceClient = GetServiceClient();
                var containerClient = blobServiceClient.GetBlobContainerClient(GetContainer());
                var blobClient = containerClient.GetBlobClient(filename);
                _ = await blobClient.UploadAsync(stream, new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } });
                return filename;
            } catch (Exception e) {
                Console.WriteLine(e.ToString());
                return "";
            }
        }

        public async Task<List<Tuple<string, string>>> ListFiles(string prefix) {
            var blobServiceClient = GetServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient(GetContainer());
            var files = new List<Tuple<string, string>>();

            await foreach (var blob in containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None)) {
                files.Add(Tuple.Create(blob.Name, GetFullPath(blob.Name)));
            }

            return files;
        }

        public async Task<Stream> OpenRead(string url) {
            var filename = Uri.UnescapeDataString(url.Split('/').Last());
            var blobServiceClient = GetServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient(GetContainer());
            var blobClient = containerClient.GetBlobClient(filename);
            return await blobClient.OpenReadAsync();
        }

        private string GetContainer(bool isImage = true) => _azureImageContainerName;

        private BlobServiceClient GetServiceClient() => new BlobServiceClient(new Uri(_azureClientUrl), new StorageSharedKeyCredential(_azureAccountName, _azureAccountKey));
    }
}
