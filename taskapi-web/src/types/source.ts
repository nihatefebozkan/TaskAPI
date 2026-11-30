export type SourceEntry = {
  path: string
  size: number
  sha: string
}

/** Proje sayfası → Kaynaklar. Senkronize edilen sürüm indirilebilir. */
export type SourceStatus = {
  hasSource: boolean
  canManage: boolean
  headCommit: string | null
  fileCount: number
  totalBytes: number
  updatedAt: string | null
  updatedByUsername: string | null
  syncedCommit: string | null
  syncedAt: string | null
  isUpToDate: boolean
  files: SourceEntry[]
}

export const SubmissionStatuses = { Pending: 0, Approved: 1, Rejected: 2 } as const
export type SubmissionStatus = typeof SubmissionStatuses[keyof typeof SubmissionStatuses]

export type ManifestEntry = { path: string; sha: string }

export type SubmissionPlan = {
  baseCommit: string
  needed: string[]
  added: string[]
  deleted: string[]
  unchanged: number
}

export type Submission = {
  id: number
  taskId: number
  username: string
  note: string
  status: SubmissionStatus
  changedFiles: number
  commitSha: string
  createdAt: string
  reviewedByUsername: string | null
  reviewedAt: string | null
  reviewNote: string | null
}

export type SubmissionList = {
  hasSource: boolean
  canSubmit: boolean
  canReview: boolean
  isSynced: boolean
  items: Submission[]
}

export type DiffFile = {
  path: string
  oldPath: string | null
  status: string
  additions: number
  deletions: number
  isBinary: boolean
}

export type SubmissionDiff = {
  files: DiffFile[]
  patch: string
  truncated: boolean
}
