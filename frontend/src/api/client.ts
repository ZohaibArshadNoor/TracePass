const API_BASE = import.meta.env.VITE_API_BASE_URL ?? ''

let inMemoryAccessToken: string | null = null

export function setAccessToken(token: string | null) {
  inMemoryAccessToken = token
}

export function getAccessToken(): string | null {
  return inMemoryAccessToken
}

export class ApiError extends Error {
  status: number
  code?: string
  errors?: { field: string; message: string }[]

  constructor(
    message: string,
    status: number,
    code?: string,
    errors?: { field: string; message: string }[]
  ) {
    super(message)
    this.status = status
    this.code = code
    this.errors = errors
  }
}

async function parseErrorResponse(res: Response): Promise<ApiError> {
  try {
    const data = await res.json()
    return new ApiError(
      data?.message || res.statusText || 'Request failed',
      res.status,
      data?.code,
      data?.errors
    )
  } catch {
    return new ApiError(res.statusText || 'Request failed', res.status)
  }
}

let refreshInFlight: Promise<string | null> | null = null

async function tryRefreshToken(): Promise<string | null> {
  if (refreshInFlight) {
    return refreshInFlight
  }

  refreshInFlight = (async () => {
    try {
      const res = await fetch(`${API_BASE}/api/auth/refresh`, {
        method: 'POST',
        credentials: 'include',
      })
      if (!res.ok) {
        inMemoryAccessToken = null
        return null
      }
      const data = await res.json()
      inMemoryAccessToken = data.accessToken ?? null
      return inMemoryAccessToken
    } catch {
      inMemoryAccessToken = null
      return null
    } finally {
      refreshInFlight = null
    }
  })()

  return refreshInFlight
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit & { skipAuthRefresh?: boolean } = {}
): Promise<T> {
  const { skipAuthRefresh, headers, body, ...rest } = init
  const reqHeaders = new Headers(headers)

  if (inMemoryAccessToken && !reqHeaders.has('Authorization')) {
    reqHeaders.set('Authorization', `Bearer ${inMemoryAccessToken}`)
  }

  if (body && !(body instanceof FormData) && !reqHeaders.has('Content-Type')) {
    reqHeaders.set('Content-Type', 'application/json')
  }

  let res = await fetch(`${API_BASE}${path}`, {
    ...rest,
    headers: reqHeaders,
    body,
    credentials: 'include',
  })

  if (res.status === 401 && !skipAuthRefresh) {
    const newToken = await tryRefreshToken()
    if (newToken) {
      reqHeaders.set('Authorization', `Bearer ${newToken}`)
      res = await fetch(`${API_BASE}${path}`, {
        ...rest,
        headers: reqHeaders,
        body,
        credentials: 'include',
      })
    }
  }

  if (!res.ok) {
    throw await parseErrorResponse(res)
  }

  if (res.status === 204) {
    return undefined as T
  }

  return (await res.json()) as T
}

export async function apiDownloadBlob(path: string): Promise<Blob> {
  const reqHeaders = new Headers()
  if (inMemoryAccessToken) {
    reqHeaders.set('Authorization', `Bearer ${inMemoryAccessToken}`)
  }

  const res = await fetch(`${API_BASE}${path}`, {
    headers: reqHeaders,
    credentials: 'include',
  })

  if (!res.ok) {
    throw await parseErrorResponse(res)
  }

  return await res.blob()
}
