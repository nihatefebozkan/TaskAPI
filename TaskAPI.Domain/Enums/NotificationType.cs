namespace TaskAPI.Domain.Enums
{
    public enum NotificationType
    {
        CandidateAdded = 1,
        TaskAssigned = 2,
        MemberCreatedTask = 3,
        AddedToProject = 4,
        MemberLeft = 5,
        // 6-8 eski teslim sisteminindi; numaralar yeniden kullanılmaz.
        RemovedFromProject = 9,
        CommentAdded = 10,
    }
}
