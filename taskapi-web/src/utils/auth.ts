import { ApiError, apiRequest } from './api'
import { encodeBase64 } from './base64'
import type { ChangePasswordRequest, LoginRequest, LoginResponse, ProfileResponse } from '../types/auth'

const accessStorageKey = 'accessToken'

function getExpiration(accessToken: string): number {
  try {
    const parts = accessToken.split('.')

    if (parts.length !== 3) {
      throw new Error('Invalid JWT format.')
    }

    const base64 = parts[1]
      .replace(/-/g, '+')
      .replace(/_/g, '/')

    const paddedBase64 = base64.padEnd(
      Math.ceil(base64.length / 4) * 4,
      '=',
    )

    const payload = JSON.parse(atob(paddedBase64))

    if (
      !payload ||
      typeof payload.exp !== 'number' ||
      !Number.isFinite(payload.exp) ||
      payload.exp <= 0 ||
      !Number.isFinite(payload.exp * 1000)
    ) {
      throw new Error('Invalid expiration.')
    }

    return payload.exp * 1000
  } catch {
    throw new ApiError(502, 'INVALID_RESPONSE')
  }
}

function readStoredSession(): LoginResponse | null {
  try {
    const accessToken = sessionStorage.getItem(accessStorageKey)

    if (!accessToken) {
      return null
    }

    getExpiration(accessToken)

    return { accessToken }
  } catch {
    try {
      sessionStorage.removeItem(accessStorageKey)
    } catch {
      // Depolama engellenmiş olabilir.
    }

    return null
  }
}

let session: LoginResponse | null = readStoredSession()
let sessionQueue: Promise<void> = Promise.resolve()

function saveSession(tokens: LoginResponse) {
  session = {
    accessToken: tokens.accessToken,
  }

  try {
    sessionStorage.setItem(accessStorageKey, tokens.accessToken)
  } catch {
    // Depolama engelliyse oturum yalnızca bellekte devam eder.
  }
}

function clearSession() {
  session = null

  try {
    sessionStorage.removeItem(accessStorageKey)
  } catch {
    // Bellekteki oturum yine de temizlenir.
  }
}

function runWithSessionLock<T>(
  operation: () => Promise<T>,
): Promise<T> {
  const result = sessionQueue.then(operation)

  sessionQueue = result.then(
    () => undefined,
    () => undefined,
  )

  return result
}

export function getSession() {
  return session
}

function ensureTokens(tokens: LoginResponse) {
  if (
    !tokens ||
    typeof tokens.accessToken !== 'string' ||
    !tokens.accessToken.trim() ||
    getExpiration(tokens.accessToken) <= Date.now()
  ) {
    throw new ApiError(502, 'INVALID_RESPONSE')
  }
}

export async function register(request: LoginRequest): Promise<void> {
  const result = await apiRequest<boolean>('api/Auth/Register', {
    method: 'POST',
    body: JSON.stringify({
      username: request.username,
      password: encodeBase64(request.password),
    }),
  })

  if (result !== true) {
    throw new ApiError(502, 'INVALID_RESPONSE')
  }
}

export function login(request: LoginRequest): Promise<void> {
  return runWithSessionLock(async () => {
    const tokens = await apiRequest<LoginResponse>('api/Auth/Login', {
      method: 'POST',
      body: JSON.stringify({
        username: request.username,
        password: encodeBase64(request.password),
      }),
    })

    ensureTokens(tokens)
    saveSession(tokens)
  })
}

async function refreshSession(): Promise<void> {
  try {
    const tokens = await apiRequest<LoginResponse>('api/Auth/Refresh', {
      method: 'POST',
    })

    ensureTokens(tokens)
    saveSession(tokens)
  } catch (error) {
    if (
      error instanceof ApiError &&
      (
        error.status === 400 ||
        error.status === 401 ||
        error.code === 'INVALID_RESPONSE'
      )
    ) {
      clearSession()
    }

    throw error
  }
}

export function refresh(): Promise<void> {
  return runWithSessionLock(refreshSession)
}

export function restoreSession(): Promise<void> {
  return runWithSessionLock(async () => {
    if (
      session &&
      getExpiration(session.accessToken) > Date.now() + 15_000
    ) {
      return
    }

    try {
      await refreshSession()
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        clearSession()
        return
      }

      throw error
    }
  })
}

export function logout(): Promise<void> {
  return runWithSessionLock(async () => {
    try {
      const result = await apiRequest<boolean>('api/Auth/Logout', {
        method: 'POST',
      })

      if (result !== true) {
        throw new ApiError(502, 'INVALID_RESPONSE')
      }
    } finally {
      clearSession()
    }
  })
}

export function authenticatedRequest<T>(
  path: string,
  options: Omit<RequestInit, 'body'> & { body?: string | FormData } = {},
): Promise<T> {
  return runWithSessionLock(async () => {
    if (!session) {
      throw new ApiError(401, 'SESSION_EXPIRED')
    }

    if (getExpiration(session.accessToken) <= Date.now() + 15_000) {
      await refreshSession()
    }

    const send = () => {
      if (!session) {
        throw new ApiError(401, 'SESSION_EXPIRED')
      }

      const headers = new Headers(options.headers)

      headers.set(
        'Authorization',
        `Bearer ${session.accessToken}`,
      )

      return apiRequest<T>(path, {
        ...options,
        headers,
      })
    }

    try {
      return await send()
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 401) {
        throw error
      }

      await refreshSession()

      try {
        return await send()
      } catch (retryError) {
        if (
          retryError instanceof ApiError &&
          retryError.status === 401
        ) {
          clearSession()

          throw new ApiError(
            401,
            'SESSION_EXPIRED',
            retryError.correlationId,
          )
        }

        throw retryError
      }
    }
  })
}
export function getProfile(signal?: AbortSignal): Promise<ProfileResponse> {
  return authenticatedRequest<ProfileResponse>('api/Auth/Profile', { signal })
}

export async function changePassword(
  request: ChangePasswordRequest,
  signal?: AbortSignal,
): Promise<void> {
  const result = await authenticatedRequest<boolean>('api/Auth/ChangePassword', {
    method: 'POST',
    signal,
    body: JSON.stringify({
      currentPassword: encodeBase64(request.currentPassword),
      newPassword: encodeBase64(request.newPassword),
    }),
  })

  if (result !== true) {
    throw new ApiError(502, 'INVALID_RESPONSE')
  }
}

/** GitHub kullanıcı adını kaydeder (boşsa kaldırır); commit'ler bu adla kişiye bağlanır. */
export function changeGitHubLogin(login: string): Promise<ProfileResponse> {
  return authenticatedRequest<ProfileResponse>(`api/Auth/GitHub?login=${encodeURIComponent(login)}`, { method: 'POST' })
}

/** Tema tercihini (system / light / dark) hesaba kaydeder. */
export async function changeTheme(theme: string): Promise<void> {
  await authenticatedRequest<boolean>(`api/Auth/Theme?theme=${encodeURIComponent(theme)}`, { method: 'POST' })
}

/** Dil tercihini kaydeder; yeni erişim anahtarı culture claim'ini taşısın diye oturum yenilenir. */
export async function changeCulture(culture: string): Promise<void> {
  await authenticatedRequest<boolean>(`api/Auth/Culture?culture=${encodeURIComponent(culture)}`, { method: 'POST' })
  await refresh()
}
