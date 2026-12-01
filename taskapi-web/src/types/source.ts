export type SourceEntry = {
  path: string
  size: number
  sha: string
}

export type SourceCommit = {
  sha: string
  message: string
  authorName: string
  authorLogin: string | null
  committedAt: string
  additions: number
  deletions: number
  changedFiles: number
  url: string
}

export type SourceRepository = {
  owner: string
  name: string
  branch: string
  url: string
  cloneUrl: string
  connectedAt: string
  connectedByUsername: string | null
  /** Yalnız yöneticiye gelir. */
  tokenHint: string | null
  webhookSecret: string | null
}

/** Proje sayfası → Kaynaklar: bağlı GitHub deposu, son commit'ler ve dosyalar. */
export type SourceStatus = {
  isConnected: boolean
  canManage: boolean
  repository: SourceRepository | null
  head: SourceCommit | null
  lastCheckedAt: string | null
  lastError: string | null
  seenCommit: string | null
  seenAt: string | null
  isUpToDate: boolean
  recentCommits: SourceCommit[]
  files: SourceEntry[]
  filesTruncated: boolean
}

/** Proje açılınca: kullanıcının henüz almadığı commit'ler. */
export type SourceUpdates = {
  isConnected: boolean
  isUpToDate: boolean
  neverSynced: boolean
  headCommit: string | null
  branch: string | null
  cloneUrl: string | null
  missingCount: number
  commits: SourceCommit[]
}

export type SourceConnectInput = {
  projectId: number
  repository: string
  branch?: string
  token: string
}

export type SourceFile = {
  path: string
  size: number
  isBinary: boolean
  content: string | null
  url: string
}

export type TaskCommit = SourceCommit & {
  /** Commit'in eşleştiği TaskAPI kullanıcısı. */
  username: string | null
}

export type TaskCommitList = {
  isConnected: boolean
  items: TaskCommit[]
}

export type SourceTaskRef = {
  number: number
  taskId: number | null
  title: string | null
}

export type SourceLastActivity = {
  at: string
  /** true: webhook'tan gelen gerçek push anı; false: son commit zamanı. */
  isPush: boolean
  sha: string
  message: string
  url: string
  commitCount: number
  tasks: SourceTaskRef[]
}

export type SourceFolderShare = { path: string; changes: number; share: number }

export type SourceContributor = {
  key: string
  userId: number | null
  displayName: string
  gitHubLogin: string | null
  isMember: boolean
  isMe: boolean
  rank: number
  commits: number
  additions: number
  deletions: number
  activeDays: number
  linkedTasks: number
  unlinkedCommits: number
  topFolders: SourceFolderShare[]
  last: SourceLastActivity | null
}

export type SourceActivityBucket = {
  start: string
  total: number
  counts: Record<string, number>
}

export type SourceFolderStats = {
  path: string
  total: number
  byContributor: Record<string, number>
}

export type SourceUnmatchedAuthor = {
  key: string
  name: string
  login: string | null
  email: string | null
  commits: number
  lastAt: string
}

/** Üyeler ekranı → Kod katkıları. Yönetici herkesi görür; üye yalnız kendi satırını ve genel grafiği. */
export type SourceStats = {
  isConnected: boolean
  canManage: boolean
  hasWebhookPushes: boolean
  days: number
  bucket: 'day' | 'week'
  totalCommits: number
  totalAdditions: number
  totalDeletions: number
  activeContributors: number
  activity: SourceActivityBucket[]
  contributors: SourceContributor[]
  folders: SourceFolderStats[]
  unmatchedAuthors: SourceUnmatchedAuthor[]
  members: { userId: number; username: string }[]
}
