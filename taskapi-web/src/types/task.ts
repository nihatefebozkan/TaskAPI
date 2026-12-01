export const TaskStates = {
    Todo: 0,
    InProgress: 1,
    Completed: 2,
} as const;

export type TaskState = typeof TaskStates[keyof typeof TaskStates];

export const TaskPriorities = {
    Low: 0,
    Medium: 1,
    High: 2,
} as const;

export type TaskPriority = typeof TaskPriorities[keyof typeof TaskPriorities];

export type TaskItem = {
    columnId: number | null;
    id: number;
    /** Projeye özel numara; ekranda ve commit mesajlarında T-3 olarak yazılır. */
    number: number;
    title: string | null;
    description: string | null;
    createdAt: string;
    updatedAt: string | null;
    completedAt: string | null;
    startDate: string;
    dueDate: string;
    state: TaskState;
    priority: TaskPriority;
    projectId: number;
    assigneeId: number | null;
    assigneeUsername: string | null;
    createdByUsername: string | null;
    updatedByUsername: string | null;
    canEdit: boolean;
    deletedAt: string | null;
    deletedByUsername?: string | null;
    candidateIds: number[];
    labelIds?: number[];
    commentCount?: number;
    attachmentCount?: number;
    subTaskCount?: number;
    subTaskDoneCount?: number;
    canTake: boolean;
    canRelease: boolean;
};

export type TaskInput = {
    columnId?: number | null;
    title: string;
    description: string;
    startDate: string;
    dueDate: string;
    state: TaskState;
    priority: TaskPriority;
    assigneeId?: number | null;
    candidateIds?: number[];
};

export type AdminTaskFilters = {
    projectId?: number;
    state?: TaskState;
    priority?: TaskPriority;
    search?: string;
    includeDeleted?: boolean;
    onlyDeleted?: boolean;
    sortBy?: 'dueDate' | 'title' | 'createdAt' | 'priority';
    descending?: boolean;
    page?: number;
    size?: number;
};

export type AdminTaskItem = {
    task: TaskItem;
    projectName: string;
    projectIsClosed: boolean;
};

export type PagedResult<T> = {
    items: T[];
    totalCount: number;
    page: number;
    size: number;
};

export type TaskFilters = {
    state?: TaskState;
    priority?: TaskPriority;
    startDateFrom?: string;
    startDateTo?: string;
    dueDateFrom?: string;
    dueDateTo?: string;
};