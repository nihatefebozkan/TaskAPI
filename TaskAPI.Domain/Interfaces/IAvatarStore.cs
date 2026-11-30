namespace TaskAPI.Domain.Interfaces
{
    // Profil resimlerinin saklandığı yer (uygulaması API katmanında, sunucu diski).
    public interface IAvatarStore
    {
        System.Threading.Tasks.Task Save(string fileName, byte[] content);
        Task<byte[]?> Read(string fileName);
        void Delete(string fileName);
    }
}
