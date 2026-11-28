import React, { useCallback, useEffect, useState } from 'react'
import { apiRequest, setAccessToken } from '../api/client'
import type { CurrentUser, LoginResponse } from '../api/types'
import { AuthContext } from './useAuth'

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [isLoading, setIsLoading] = useState(true)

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
        setUser(refreshed.user)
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
  }, [])

  const login = useCallback(async (email: string, password: string) => {
    const res = await apiRequest<LoginResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
      skipAuthRefresh: true,
    })
    setAccessToken(res.accessToken)
    setUser(res.user)
  }, [])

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
