import type { TFunction } from 'i18next'
import { NotificationTypes } from '../types/notification'
import type { NotificationItem } from '../types/notification'

const bodyKeys: Record<number, string> = {
  [NotificationTypes.CandidateAdded]: 'notifications.candidateAdded',
  [NotificationTypes.TaskAssigned]: 'notifications.taskAssigned',
  [NotificationTypes.MemberCreatedTask]: 'notifications.memberCreatedTask',
  [NotificationTypes.AddedToProject]: 'notifications.addedToProject',
  [NotificationTypes.MemberLeft]: 'notifications.memberLeft',
  [NotificationTypes.SubmissionCreated]: 'notifications.submissionCreated',
  [NotificationTypes.SubmissionApproved]: 'notifications.submissionApproved',
  [NotificationTypes.SubmissionRejected]: 'notifications.submissionRejected',
  [NotificationTypes.RemovedFromProject]: 'notifications.removedFromProject',
  [NotificationTypes.CommentAdded]: 'notifications.commentAdded',
}

/** Sunucu tür + adları gönderir; cümle kullanıcının dilinde burada kurulur. Başlık: proje adı. */
export function notificationText(item: NotificationItem, t: TFunction) {
  return {
    title: item.projectName,
    body: t(bodyKeys[item.type] ?? 'notifications.generic', {
      task: item.taskTitle ?? '',
      actor: item.actorUsername ?? t('notifications.someone'),
    }),
  }
}

/** Bildirime tıklayınca gidilecek adres: görev varsa detayı açılır. */
export function notificationLink(item: NotificationItem) {
  // Projeden çıkarılan kullanıcı projeyi artık göremez; proje listesine gider.
  if (item.type === NotificationTypes.RemovedFromProject) return '/projects'

  return item.taskId ? `/projects/${item.projectId}?task=${item.taskId}` : `/projects/${item.projectId}`
}
