/** Görev yorumu: yazan düzenler/siler, yönetici herkesinkini siler (bayraklar sunucudan gelir). */
export type TaskComment = {
  id: number
  taskId: number
  userId: number
  username: string
  body: string
  createdAt: string
  updatedAt: string | null
  canEdit: boolean
  canDelete: boolean
}

/** Projeye özel etiket; renk #RRGGBB. */
export type ProjectLabel = {
  id: number
  projectId: number
  name: string
  color: string
  taskCount: number
}

/** Görev eki: her uzantı, en fazla 25 MB; yükleyen ya da yönetici siler. */
export type TaskAttachment = {
  id: number
  taskId: number
  fileName: string
  contentType: string
  size: number
  username: string
  createdAt: string
  canDelete: boolean
}

/** Alt görev (yapılacaklar maddesi). */
export type SubTask = {
  id: number
  taskId: number
  title: string
  isDone: boolean
  order: number
  createdAt: string
  completedAt: string | null
}
