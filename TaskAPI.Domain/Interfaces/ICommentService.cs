using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface ICommentService
    {
        Task<List<TaskCommentDto>> GetAll(int taskId);
        Task<TaskCommentDto> Add(TaskCommentDto dto);
        Task<TaskCommentDto> Update(int id, TaskCommentDto dto);
        Task<bool> Delete(int id);
    }
}
