export const ProjectPermissions = {
  EditCompletedTask: 0,
  ManageDeletedTasks: 1,
  SelectCandidates: 2,
  ReleaseTask: 3,
} as const;

export type ProjectPermission = typeof ProjectPermissions[keyof typeof ProjectPermissions];

export type ProjectItem = {
  id: number;
  name: string | null;
  description: string | null;
  startDate: string;
  endDate: string;
  isPersonal: boolean;
  managerId: number;
  managerUsername: string;
  ownerId: number;
  createdAt: string;
  isClosed: boolean;
  /** Doluysa yönetici elle kapatmıştır (yeniden açılabilir). */
  closedAt: string | null;
  taskCount: number;
  completedCount: number;
  canManage: boolean;
  isMember: boolean;
  myPermissions: ProjectPermission[];
};

export type ProjectMember = {
  userId: number;
  username: string;
  isManager: boolean;
  addedAt: string | null;
  permissions?: ProjectPermission[];
};

/** Kullanıcı detayı → projeler: kullanıcının rolü, eklenme tarihi ve proje yetkileri. */
export type UserProject = {
  projectId: number;
  name: string;
  isPersonal: boolean;
  isClosed: boolean;
  isManager: boolean;
  addedAt: string | null;
  permissions: ProjectPermission[];
};

export type ProjectInput = {
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  isPersonal: boolean;
};

/** Pano sütunu: türü (kind) sıradaki yerinden gelir; ilk = başlangıç, son = tamamlandı. */
export type ProjectColumn = {
  id: number;
  projectId: number;
  name: string;
  order: number;
  kind: import('./task').TaskState;
  taskCount: number;
  isReview: boolean;
};

export type SummaryTask = {
  id: number;
  title: string;
  state: import('./task').TaskState;
  columnName: string;
  priority: import('./task').TaskPriority;
  dueDate: string;
  assigneeUsername: string | null;
  updatedAt: string | null;
  updatedByUsername: string | null;
};

/** Proje sayfası → Özet. Yönetici görünümünde workload/recent, üye görünümünde myTasks/waiting/candidate dolu. */
export type ProjectSummary = {
  isManagerView: boolean;
  totalTasks: number;
  completedTasks: number;
  completionPercent: number;
  overdueCount: number;
  columns: { id: number; name: string; kind: import('./task').TaskState; count: number }[];
  workload: { userId: number; username: string; open: number; completed: number; overdue: number }[];
  recent: SummaryTask[];
  myTasks: SummaryTask[];
  waiting: SummaryTask[];
  candidate: SummaryTask[];
};
