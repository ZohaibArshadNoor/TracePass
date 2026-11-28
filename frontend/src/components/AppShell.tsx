import React, { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  AlertTriangle,
  Award,
  Bell,
  Building2,
  ClipboardCheck,
  FileSpreadsheet,
  GitBranch,
  History,
  LayoutDashboard,
  Leaf,
  LogOut,
  Menu,
  Package,
  ShieldCheck,
  Sliders,
  X,
} from 'lucide-react'
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom'
import { apiRequest } from '../api/client'
import type { NotificationItem, PagedResult, Role } from '../api/types'
import { useAuth } from '../app/useAuth'

interface NavItem {
  label: string
  to: string
  icon: React.ComponentType<{ className?: string }>
  roles?: Role[]
}

const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard },
  { label: 'Product Passports', to: '/passports', icon: Package },
  { label: 'Certificates', to: '/certificates', icon: Award },
  { label: 'Supply Chain', to: '/traceability', icon: GitBranch },
  {
    label: 'Audits & Reviews',
    to: '/reviews',
    icon: ClipboardCheck,
    roles: ['Auditor', 'Administrator'],
  },
  {
    label: 'Recalls & Incidents',
    to: '/recalls',
    icon: AlertTriangle,
    roles: ['Manufacturer', 'Supplier', 'Distributor', 'Auditor', 'Administrator'],
  },
  {
    label: 'Materials & Suppliers',
    to: '/catalog',
    icon: FileSpreadsheet,
    roles: ['Manufacturer', 'Supplier', 'Auditor', 'Administrator'],
  },
  {
    label: 'Organizations & Users',
    to: '/admin/organizations',
    icon: Building2,
    roles: ['Administrator'],
  },
  {
    label: 'Compliance Rules',
    to: '/compliance/rules',
    icon: Sliders,
    roles: ['Administrator', 'Auditor', 'Manufacturer'],
  },
  {
    label: 'Audit Log',
    to: '/audit-logs',
    icon: History,
    roles: ['Administrator', 'Auditor'],
  },
]

export function AppShell() {
  const { user, logout } = useAuth()
  const location = useLocation()
  const queryClient = useQueryClient()
  const [sidebarOpen, setSidebarOpen] = useState(false)
  const [notifOpen, setNotifOpen] = useState(false)

  const { data: unreadData } = useQuery({
    queryKey: ['notifications', 'unread-count'],
    queryFn: () => apiRequest<{ unreadCount: number }>('/api/notifications/unread-count'),
    refetchInterval: 30000,
    enabled: !!user,
  })

  const { data: notifList } = useQuery({
    queryKey: ['notifications', 'recent'],
    queryFn: () =>
      apiRequest<PagedResult<NotificationItem>>('/api/notifications?pageNumber=1&pageSize=8'),
    enabled: notifOpen && !!user,
  })

  const markAllRead = useMutation({
    mutationFn: () => apiRequest<void>('/api/notifications/read-all', { method: 'POST' }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] })
    },
  })

  const visibleNav = NAV_ITEMS.filter(
    (item) => !item.roles || (user && item.roles.includes(user.role))
  )

  const currentTitle =
    visibleNav.find((n) =>
      n.to === '/' ? location.pathname === '/' : location.pathname.startsWith(n.to)
    )?.label ?? 'TracePass'

  const unreadCount = unreadData?.unreadCount ?? 0

  return (
    <div className="flex min-h-screen bg-slate-50">
      {sidebarOpen && (
        <div
          className="fixed inset-0 z-30 bg-slate-950/50 lg:hidden"
          onClick={() => setSidebarOpen(false)}
        />
      )}

      {/* Forest Green Sidebar */}
      <aside
        className={`fixed inset-y-0 left-0 z-40 flex w-64 flex-col bg-[#0F2922] text-slate-200 transition-transform duration-200 lg:static lg:translate-x-0 ${
          sidebarOpen ? 'translate-x-0' : '-translate-x-full'
        }`}
      >
        <div className="flex h-16 items-center justify-between border-b border-white/10 px-5">
          <Link to="/" className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-emerald-500/20 text-emerald-400 ring-1 ring-emerald-400/30">
              <Leaf className="h-5 w-5" />
            </div>
            <span className="font-display text-lg font-bold tracking-tight text-white">
              TracePass
            </span>
          </Link>
          <button
            type="button"
            onClick={() => setSidebarOpen(false)}
            className="rounded-lg p-1 text-slate-400 hover:bg-white/10 hover:text-white lg:hidden"
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        <nav className="flex-1 space-y-1 overflow-y-auto px-3 py-4">
          {visibleNav.map((item) => {
            const Icon = item.icon
            return (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === '/'}
                onClick={() => setSidebarOpen(false)}
                className={({ isActive }) =>
                  `flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition ${
                    isActive
                      ? 'bg-emerald-500/20 text-emerald-300 ring-1 ring-emerald-400/25'
                      : 'text-slate-300 hover:bg-white/5 hover:text-white'
                  }`
                }
              >
                <Icon className="h-4 w-4 shrink-0" />
                <span className="truncate">{item.label}</span>
              </NavLink>
            )
          })}
        </nav>

        <div className="border-t border-white/10 p-4">
          <div className="flex items-center gap-3 rounded-xl bg-white/5 px-3 py-2.5">
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-emerald-500/20 text-emerald-300">
              <ShieldCheck className="h-4 w-4" />
            </div>
            <div className="min-w-0 flex-1">
              <p className="truncate text-xs font-semibold text-white">
                {user?.organizationName || 'TracePass Platform'}
              </p>
              <p className="truncate text-[11px] text-emerald-300/80">{user?.role}</p>
            </div>
          </div>
        </div>
      </aside>

      {/* Main Content Area */}
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="sticky top-0 z-20 flex h-16 items-center justify-between border-b border-slate-200 bg-white/90 px-4 backdrop-blur-sm sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setSidebarOpen(true)}
              className="rounded-lg p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
            >
              <Menu className="h-5 w-5" />
            </button>
            <h1 className="font-display text-base font-semibold text-slate-900 sm:text-lg">
              {currentTitle}
            </h1>
          </div>

          <div className="flex items-center gap-3">
            {/* Notification Bell */}
            <div className="relative">
              <button
                type="button"
                onClick={() => setNotifOpen((prev) => !prev)}
                className="relative rounded-lg border border-slate-200 bg-white p-2 text-slate-600 transition hover:bg-slate-50"
                aria-label="Notifications"
              >
                <Bell className="h-4 w-4" />
                {unreadCount > 0 && (
                  <span className="absolute -right-1 -top-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-rose-600 px-1 text-[10px] font-bold text-white">
                    {unreadCount}
                  </span>
                )}
              </button>

              {notifOpen && (
                <div className="absolute right-0 mt-2 w-80 rounded-xl border border-slate-200 bg-white shadow-lg">
                  <div className="flex items-center justify-between border-b border-slate-100 px-4 py-3">
                    <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                      Notifications
                    </span>
                    <button
                      type="button"
                      onClick={() => markAllRead.mutate()}
                      className="text-xs font-medium text-emerald-600 hover:text-emerald-700"
                    >
                      Mark all read
                    </button>
                  </div>
                  <div className="max-h-72 divide-y divide-slate-100 overflow-y-auto">
                    {notifList?.items.length ? (
                      notifList.items.map((n) => (
                        <div
                          key={n.id}
                          className={`px-4 py-3 text-xs ${n.isRead ? 'bg-white' : 'bg-emerald-50/40'}`}
                        >
                          <p className="font-medium text-slate-800">{n.message}</p>
                          <p className="mt-1 text-[11px] text-slate-400">
                            {new Date(n.createdAt).toLocaleString()}
                          </p>
                        </div>
                      ))
                    ) : (
                      <p className="px-4 py-6 text-center text-xs text-slate-500">
                        No notifications yet.
                      </p>
                    )}
                  </div>
                </div>
              )}
            </div>

            {/* User Badge + Logout */}
            <div className="flex items-center gap-2.5 rounded-full border border-slate-200 bg-slate-50 py-1 pl-2 pr-3">
              <div className="flex h-7 w-7 items-center justify-center rounded-full bg-[#0F2922] text-xs font-bold text-emerald-300">
                {user?.firstName?.[0]}
                {user?.lastName?.[0]}
              </div>
              <span className="hidden text-xs font-medium text-slate-700 sm:inline">
                {user?.firstName} {user?.lastName}
              </span>
            </div>

            <button
              type="button"
              onClick={() => void logout()}
              title="Sign out"
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-200 bg-white px-2.5 py-2 text-xs font-medium text-slate-600 transition hover:bg-slate-50 hover:text-rose-600"
            >
              <LogOut className="h-4 w-4" />
              <span className="hidden sm:inline">Sign Out</span>
            </button>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6 lg:p-8">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
