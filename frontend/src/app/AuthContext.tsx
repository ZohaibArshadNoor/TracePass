import React, { useCallback, useEffect, useState } from 'react'
import { apiRequest, setAccessToken } from '../api/client'
import type {
  CurrentUser,
  CurrentUserApiResponse,
  LoginResponse,
  Role,
} from '../api/types'
import { AuthContext } from './useAuth'

function toCurrentUser(me: CurrentUserApiResponse): CurrentUser {
  const primaryRole = (me.roles?.[0] as Role | undefined) ?? 'Buyer'
  return {
    id: me.id,
    email: me.email,
    firstName: me.firstName,
    lastName: me.lastName,
    role: primaryRole,
    roles: me.roles ?? [primaryRole],
    organizationId: me.organizationId ?? null,
    organizationName: null,
  }
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  const loadCurrentUser = useCallback(async (fallback?: LoginResponse) => {
    try {
      const me = await apiRequest<CurrentUserApiResponse>('/api/auth/me')
      setUser(toCurrentUser(me))
    } catch {
      if (fallback) {
        const primaryRole = (fallback.roles?.[0] as Role | undefined) ?? 'Buyer'
        setUser({
          id: fallback.userId,
          email: fallback.email,
          firstName: fallback.firstName,
          lastName: fallback.lastName,
          role: primaryRole,
          roles: fallback.roles ?? [primaryRole],
          organizationId: null,
          organizationName: null,
        })
      } else {
        setUser(null)
      }
    }
  }, [])

  useEffect(() => {
    let active = true
    ;(async () => {
      try {
        const refreshed = await apiRequest<LoginResponse>('/api/auth/refresh', {
          method: 'POST',
          skipAuthRefresh: true,
        })
        if (!active) return
        setAccessToken(refreshed.accessToken)
        await loadCurrentUser(refreshed)
      } catch {
        setAccessToken(null)
        if (active) setUser(null)
      } finally {
        if (active) setIsLoading(false)
      }
    })()

    return () => {
      active = false
    }
  }, [loadCurrentUser])

  const login = useCallback(
    async (email: string, password: string) => {
      const res = await apiRequest<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password }),
        skipAuthRefresh: true,
      })
      setAccessToken(res.accessToken)
      await loadCurrentUser(res)
    },
    [loadCurrentUser]
  )

  const logout = useCallback(async () => {
    try {
      await apiRequest<void>('/api/auth/logout', {
        method: 'POST',
        skipAuthRefresh: true,
      })
    } finally {
      setAccessToken(null)
      setUser(null)
    }
  }, [])

  return (
    <AuthContext.Provider value={{ user, isLoading, login, logout }}>
      {children}
    </AuthContext.Provider>
  )
}
