namespace TaskAPI.Domain.Interfaces
{
    // Görev eklerinin saklandığı yer (uygulaması API katmanında, sunucu diski).
    public interface IAttachmentStore
    {
        System.Threading.Tasks.Task Save(string storedName, Stream content);
        Stream? OpenRead(string storedName);
        void Delete(string storedName);
    }
}
