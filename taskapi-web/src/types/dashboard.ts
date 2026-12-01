import type { TaskPriority, TaskState } from './task'

export type DashboardTask = {
  id: number
  number: number
  title: string
  projectId: number
  projectName: string
  dueDate: string
  state: TaskState
  priority: TaskPriority
}

export type DashboardSummary = {
  projectCount: number
  /** Kullanıcı en az bir projeyi yönetiyorsa "Yönettiğim projeler" görünümü açılabilir. */
  hasManagedProjects: boolean
  isManagedView: boolean
  todoCount: number
  inProgressCount: number
  completedCount: number
  overdueCount: number
  candidateCount: number
  upcoming: DashboardTask[]
  candidates: DashboardTask[]
  projects: { id: number; name: string }[]
}
