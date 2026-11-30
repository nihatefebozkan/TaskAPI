namespace TaskAPI.Domain.Enums
{
    public enum ProjectSaveResult
    {
        Saved = 0,
        NameInUse = 1,
        TasksExceedEnd = 2,
        TasksBeforeStart = 3
    }
}