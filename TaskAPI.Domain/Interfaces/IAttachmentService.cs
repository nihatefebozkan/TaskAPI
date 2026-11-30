using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface IAttachmentService
    {
        Task<List<TaskAttachmentDto>> GetAll(int taskId);
        Task<TaskAttachmentDto> Upload(int taskId, string? fileName, string? contentType, long size, Stream content);
        Task<AttachmentFileDto> Download(int id);
        Task<bool> Delete(int id);
    }
}
