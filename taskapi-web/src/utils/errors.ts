import { ApiError } from './api'

const codeKeys: Record<string, string> = {
  INVALID_RESPONSE: 'errors.invalidResponse',
  SESSION_EXPIRED: 'errors.sessionExpired',
  INVALID_PASSWORD: 'errors.currentPasswordInvalid',
  PASSWORD_REQUIREMENTS_NOT_MET: 'errors.passwordRequirementsNotMet',
  ROLE_NOT_FOUND: 'errors.roleNotFound',
  INVALID_ROLE_FORMAT: 'errors.invalidRoleFormat',
  ROLE_LOCKED: 'errors.roleLocked',
  ROLE_IN_USE: 'errors.roleInUse',
  USER_NOT_FOUND: 'errors.userNotFound',
  INVALID_ROLE_ASSIGNMENT: 'errors.invalidRoleAssignment',
  MAIN_ADMIN_LOCKED: 'errors.mainAdminLocked',
  PROJECT_NOT_FOUND: 'errors.projectNotFound',
  INVALID_PROJECT_FORMAT: 'errors.invalidProjectFormat',
  PROJECT_NAME_EXISTS: 'errors.projectNameExists',
  PERSONAL_PROJECT_EXISTS: 'errors.personalProjectExists',
  INVALID_PROJECT_MEMBER: 'errors.invalidProjectMember',
  PROJECT_MEMBER_EXISTS: 'errors.projectMemberExists',
  PROJECT_MANAGER_CANNOT_LEAVE: 'errors.projectManagerCannotLeave',
  TASKS_EXCEED_PROJECT_END: 'errors.tasksExceedProjectEnd',
  TASKS_BEFORE_PROJECT_START: 'errors.tasksBeforeProjectStart',
  PROJECT_CLOSED: 'errors.projectClosed',
  INVALID_CULTURE: 'errors.badRequest',
  INVALID_COLUMN_NAME: 'errors.invalidColumnName',
  COLUMN_NAME_IN_USE: 'errors.columnNameInUse',
  COLUMN_NOT_FOUND: 'errors.columnNotFound',
  COLUMN_NOT_EMPTY: 'errors.columnNotEmpty',
  MIN_COLUMNS: 'errors.minColumns',
  INVALID_AVATAR: 'profileAvatar.invalidType',
  AVATAR_TOO_LARGE: 'profileAvatar.tooLarge',
  SOURCE_TOO_LARGE: 'errors.sourceTooLarge',
  SOURCE_EMPTY: 'errors.sourceEmpty',
  SOURCE_NOT_FOUND: 'errors.sourceNotFound',
  SOURCE_NOT_SYNCED: 'errors.sourceNotSynced',
  INVALID_SOURCE_PATH: 'errors.invalidSourcePath',
  REVIEW_REQUIRED: 'errors.reviewRequired',
  REVIEW_VIA_SUBMIT: 'errors.reviewViaSubmit',
  COLUMN_LOCKED: 'errors.columnLocked',
  SUBMISSION_PENDING: 'errors.submissionPending',
  SUBMISSION_NOT_FOUND: 'errors.submissionNotFound',
  SUBMISSION_CLOSED: 'errors.submissionClosed',
  SUBMISSION_NOT_ALLOWED: 'errors.submissionNotAllowed',
  SOURCE_STALE: 'errors.sourceStale',
  REVIEW_NOTE_REQUIRED: 'errors.reviewNoteRequired',
  NO_CHANGES: 'errors.noChanges',
  PROJECT_NOT_CLOSED: 'errors.projectNotClosed',
  COMMENT_NOT_FOUND: 'errors.commentNotFound',
  INVALID_COMMENT: 'errors.invalidComment',
  LABEL_NOT_FOUND: 'errors.labelNotFound',
  INVALID_LABEL_NAME: 'errors.invalidLabelName',
  INVALID_LABEL_COLOR: 'errors.invalidLabelColor',
  LABEL_NAME_IN_USE: 'errors.labelNameInUse',
  INVALID_LABELS: 'errors.invalidLabels',
  ATTACHMENT_NOT_FOUND: 'errors.attachmentNotFound',
  INVALID_ATTACHMENT: 'errors.invalidAttachment',
  ATTACHMENT_TOO_LARGE: 'errors.attachmentTooLarge',
  PAYLOAD_TOO_LARGE: 'errors.payloadTooLarge',
  SUBTASK_NOT_FOUND: 'errors.subTaskNotFound',
  INVALID_SUBTASK: 'errors.invalidSubTask',
  PERSONAL_PROJECT_CANNOT_CLOSE: 'errors.personalProjectCannotClose',
  SAME_PASSWORD: 'errors.samePassword',
  INVALID_PROJECT_PERMISSION: 'errors.invalidProjectPermission',
  TASK_NOT_FOUND: 'errors.taskNotFound',
  TASK_ALREADY_TAKEN: 'errors.taskAlreadyTaken',
  INVALID_CANDIDATES: 'errors.invalidCandidates',
  TASK_COMPLETED_LOCKED: 'errors.taskCompletedLocked',
  INVALID_TASK_FORMAT: 'errors.invalidTaskFormat',
}

const statusKeys: Record<number, string> = {
  0: 'errors.network',
  400: 'errors.badRequest',
  401: 'errors.sessionExpired',
  403: 'errors.forbidden',
  404: 'errors.notFound',
}

/**
 * Hata nesnesini çeviri anahtarına çevirir.
 * conflictKey: eşzamanlı değişiklik (CONFLICT) için ekrana özel mesaj.
 * statusOverrides: bir ekranın HTTP durumlarını farklı anlatması gerektiğinde (ör. girişte 401).
 */
export function getErrorKey(
  error: unknown,
  conflictKey = 'errors.unexpected',
  statusOverrides: Record<number, string> = {},
): string {
  if (error instanceof RangeError) return 'errors.badRequest'
  if (!(error instanceof ApiError)) return 'errors.unexpected'
  if (error.code === 'CONFLICT') return conflictKey

  return codeKeys[error.code]
    ?? statusOverrides[error.status]
    ?? statusKeys[error.status]
    ?? 'errors.unexpected'
}

export function isForbidden(error: unknown): boolean {
  return error instanceof ApiError && error.status === 403
}
