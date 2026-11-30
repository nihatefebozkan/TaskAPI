using TaskAPI.Domain.Dtos;

namespace TaskAPI.Domain.Interfaces
{
    public interface ITaskService
    {
        Task<TaskDto> Add(TaskDto dto);
        Task<TaskDto> Update(int id, TaskDto dto); // update , put
        Task<TaskDto?> Get(int id); // get
        Task<List<TaskDto>> GetAll(TaskFilterDto filter); // get
        Task<bool> Delete(int id); // delete
        Task<List<TaskDto>> GetDeleted(int projectId);
        Task<TaskDto> Restore(int id);
        Task<TaskDto> Take(int id);
        Task<TaskDto> Release(int id);
        Task<PagedResultDto<AdminTaskDto>> GetAllForAdmin(AdminTaskFilterDto filter);
    }
}
// errorcodeleri yoneticem tamma mı yani errorhandlerdeki yapıyı kullanmayacağım kendi olusturdugum errorcodesleri nasıl nerede yonetebilirim arastiricam