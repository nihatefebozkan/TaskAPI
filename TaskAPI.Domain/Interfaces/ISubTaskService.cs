using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface ISubTaskService
    {
        Task<List<SubTaskDto>> GetAll(int taskId);
        Task<List<SubTaskDto>> Add(SubTaskDto dto);
        Task<List<SubTaskDto>> Update(int id, SubTaskDto dto);
        Task<List<SubTaskDto>> Delete(int id);
    }
}
