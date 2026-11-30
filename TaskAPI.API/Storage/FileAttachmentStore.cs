using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Storage
{
    // Ekler web kökünün dışında, App_Data/attachments altında durur; yalnız API ucu üzerinden indirilir.
    public class FileAttachmentStore(IWebHostEnvironment environment) : IAttachmentStore
    {
        private string Folder => Path.Combine(environment.ContentRootPath, "App_Data", "attachments");

        private string PathOf(string storedName)
        {
            // Yol enjeksiyonuna karşı yalnız dosya adı kullanılır.
            return Path.Combine(Folder, Path.GetFileName(storedName));
        }

        public async System.Threading.Tasks.Task Save(string storedName, Stream content)
        {
            Directory.CreateDirectory(Folder);

            await using var file = new FileStream(PathOf(storedName), FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await content.CopyToAsync(file);
        }

        public Stream? OpenRead(string storedName)
        {
            var path = PathOf(storedName);
            return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true) : null;
        }

        public void Delete(string storedName)
        {
            var path = PathOf(storedName);
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
