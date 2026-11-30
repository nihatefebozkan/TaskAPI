export const NotificationTypes = {
  CandidateAdded: 1,
  TaskAssigned: 2,
  MemberCreatedTask: 3,
  AddedToProject: 4,
  MemberLeft: 5,
  SubmissionCreated: 6,
  SubmissionApproved: 7,
  SubmissionRejected: 8,
  RemovedFromProject: 9,
  CommentAdded: 10,
} as const

export type NotificationType = typeof NotificationTypes[keyof typeof NotificationTypes]

export type NotificationItem = {
  id: number
  type: NotificationType
  projectId: number
  projectName: string
  taskId: number | null
  taskTitle: string | null
  actorUsername: string | null
  isRead: boolean
  createdAt: string
}
