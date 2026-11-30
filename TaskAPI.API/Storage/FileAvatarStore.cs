using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Storage
{
    // Dosyalar web kökünün dışında, App_Data/avatars altında durur; yalnız API ucu üzerinden okunur.
    public class FileAvatarStore(IWebHostEnvironment environment) : IAvatarStore
    {
        private string Folder => Path.Combine(environment.ContentRootPath, "App_Data", "avatars");

        private string PathOf(string fileName)
        {
            // Yol enjeksiyonuna karşı yalnız dosya adı kullanılır.
            return Path.Combine(Folder, Path.GetFileName(fileName));
        }

        public async System.Threading.Tasks.Task Save(string fileName, byte[] content)
        {
            Directory.CreateDirectory(Folder);
            await File.WriteAllBytesAsync(PathOf(fileName), content);
        }

        public async Task<byte[]?> Read(string fileName)
        {
            var path = PathOf(fileName);
            return File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
        }

        public void Delete(string fileName)
        {
            var path = PathOf(fileName);
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
