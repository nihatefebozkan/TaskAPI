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
