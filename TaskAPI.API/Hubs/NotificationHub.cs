using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskAPI.Core.Rules.Access;
using TaskAPI.Domain.Interfaces;

namespace TaskAPI.API.Hubs
{
    // Her bağlantı kullanıcının kendi grubuna girer (bildirimler).
    // Pano açıkken istemci JoinProject ile projenin grubuna girer (canlı yenileme).
    [Authorize]
    public class NotificationHub(IProjectService projectService) : Hub
    {
        public override async System.Threading.Tasks.Task OnConnectedAsync()
        {
            var userId = UserAccessRules.GetPreparedUserId(Context.GetHttpContext());
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.User(userId));
            await base.OnConnectedAsync();
        }

        public async System.Threading.Tasks.Task JoinProject(int projectId)
        {
            // Projeyi göremeyen kullanıcı için Get hata fırlatır; gruba eklenmez.
            await projectService.Get(projectId);
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.Project(projectId));
        }

        public async System.Threading.Tasks.Task LeaveProject(int projectId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, NotificationGroups.Project(projectId));
        }
    }
}
