import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Building2, CheckCircle2, Plus, Search, UserPlus } from 'lucide-react'
import { apiRequest } from '../../api/client'
import type { Organization, OrganizationType, Role, UserItem } from '../../api/types'
import { StatusBadge } from '../../components/StatusBadge'

const ORG_TYPES: OrganizationType[] = [
  'Manufacturer',
  'Supplier',
  'Distributor',
  'Buyer',
  'AuditFirm',
  'Other',
]

const ROLES: Role[] = [
  'Administrator',
  'Manufacturer',
  'Supplier',
  'Distributor',
  'Buyer',
  'Auditor',
]

export function OrganizationsUsersPage() {
  const queryClient = useQueryClient()
  const [tab, setTab] = useState<'organizations' | 'users'>('organizations')
  const [search, setSearch] = useState('')
  const [typeFilter, setTypeFilter] = useState<string>('ALL')
  const [showOrgModal, setShowOrgModal] = useState(false)
  const [showUserModal, setShowUserModal] = useState(false)

  const [orgForm, setOrgForm] = useState({
    name: '',
    type: 'Manufacturer' as OrganizationType,
    country: 'Pakistan',
    registrationNumber: '',
    contactEmail: '',
    contactPhone: '',
  })

  const [userForm, setUserForm] = useState({
    firstName: '',
    lastName: '',
    email: '',
    password: '',
    role: 'Manufacturer' as Role,
    organizationId: '',
  })

  const { data: orgs = [], isLoading: orgsLoading } = useQuery({
    queryKey: ['organizations'],
    queryFn: () => apiRequest<Organization[]>('/api/organizations'),
  })

  const { data: users = [], isLoading: usersLoading } = useQuery({
    queryKey: ['users'],
    queryFn: () => apiRequest<UserItem[]>('/api/users'),
  })

  const createOrg = useMutation({
    mutationFn: () =>
      apiRequest<Organization>('/api/organizations', {
        method: 'POST',
        body: JSON.stringify(orgForm),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['organizations'] })
      setShowOrgModal(false)
      setOrgForm({
        name: '',
        type: 'Manufacturer',
        country: 'Pakistan',
        registrationNumber: '',
        contactEmail: '',
        contactPhone: '',
      })
    },
  })

  const verifyOrg = useMutation({
    mutationFn: (id: string) =>
      apiRequest<Organization>(`/api/organizations/${id}/verify`, { method: 'POST' }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['organizations'] })
    },
  })

  const createUser = useMutation({
    mutationFn: () =>
      apiRequest<UserItem>('/api/users', {
        method: 'POST',
        body: JSON.stringify({
          ...userForm,
          organizationId: userForm.organizationId || null,
        }),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['users'] })
      setShowUserModal(false)
      setUserForm({
        firstName: '',
        lastName: '',
        email: '',
        password: '',
        role: 'Manufacturer',
        organizationId: '',
      })
    },
  })

  const filteredOrgs = orgs.filter((o) => {
    const matchesSearch =
      !search ||
      o.name.toLowerCase().includes(search.toLowerCase()) ||
      o.country.toLowerCase().includes(search.toLowerCase())
    const matchesType = typeFilter === 'ALL' || o.type === typeFilter
    return matchesSearch && matchesType
  })

  const filteredUsers = users.filter(
    (u) =>
      !search ||
      `${u.firstName} ${u.lastName}`.toLowerCase().includes(search.toLowerCase()) ||
      u.email.toLowerCase().includes(search.toLowerCase())
  )

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">
            Organizations &amp; Users
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Manage supply-chain organizations, verification status, and role-based user accounts
          </p>
        </div>

        <div className="flex items-center gap-2.5">
          <button
            type="button"
            onClick={() => setShowUserModal(true)}
            className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            <UserPlus className="h-4 w-4" />
            Add User
          </button>
          <button
            type="button"
            onClick={() => setShowOrgModal(true)}
            className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
          >
            <Plus className="h-4 w-4" />
            Add Organization
          </button>
        </div>
      </div>

      {/* Tabs + Toolbar */}
      <div className="rounded-xl border border-slate-200 bg-white shadow-xs">
        <div className="flex flex-wrap items-center justify-between gap-4 border-b border-slate-100 px-5 pt-4">
          <div className="flex gap-6">
            <button
              type="button"
              onClick={() => setTab('organizations')}
              className={`border-b-2 pb-3 text-sm font-semibold transition ${
                tab === 'organizations'
                  ? 'border-emerald-600 text-emerald-700'
                  : 'border-transparent text-slate-500 hover:text-slate-800'
              }`}
            >
              Organizations ({orgs.length})
            </button>
            <button
              type="button"
              onClick={() => setTab('users')}
              className={`border-b-2 pb-3 text-sm font-semibold transition ${
                tab === 'users'
                  ? 'border-emerald-600 text-emerald-700'
                  : 'border-transparent text-slate-500 hover:text-slate-800'
              }`}
            >
              Users ({users.length})
            </button>
          </div>

          <div className="flex flex-wrap items-center gap-2.5 pb-3">
            <div className="relative">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder={`Search ${tab}...`}
                className="rounded-lg border border-slate-200 bg-slate-50/70 py-1.5 pl-9 pr-3 text-sm outline-none focus:border-emerald-500 focus:bg-white"
              />
            </div>

            {tab === 'organizations' && (
              <select
                value={typeFilter}
                onChange={(e) => setTypeFilter(e.target.value)}
                className="rounded-lg border border-slate-200 bg-white px-3 py-1.5 text-sm text-slate-700 outline-none focus:border-emerald-500"
              >
                <option value="ALL">All Types</option>
                {ORG_TYPES.map((t) => (
                  <option key={t} value={t}>
                    {t}
                  </option>
                ))}
              </select>
            )}
          </div>
        </div>

        {tab === 'organizations' ? (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b border-slate-100 bg-slate-50/70 text-xs font-semibold uppercase tracking-wider text-slate-500">
                  <th className="px-5 py-3.5">Organization</th>
                  <th className="px-5 py-3.5">Type</th>
                  <th className="px-5 py-3.5">Status</th>
                  <th className="px-5 py-3.5">Country</th>
                  <th className="px-5 py-3.5 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {orgsLoading ? (
                  <tr>
                    <td colSpan={5} className="px-5 py-8 text-center text-slate-400">
                      Loading organizations...
                    </td>
                  </tr>
                ) : (
                  filteredOrgs.map((org) => (
                    <tr key={org.id} className="hover:bg-slate-50/70">
                      <td className="px-5 py-3.5 font-medium text-slate-900">
                        <div className="flex items-center gap-2.5">
                          <Building2 className="h-4 w-4 text-slate-400" />
                          <span>{org.name}</span>
                        </div>
                      </td>
                      <td className="px-5 py-3.5 text-slate-600">{org.type}</td>
                      <td className="px-5 py-3.5">
                        <StatusBadge status={org.isVerified ? 'Verified' : 'Pending'} />
                      </td>
                      <td className="px-5 py-3.5 text-slate-600">{org.country}</td>
                      <td className="px-5 py-3.5 text-right">
                        {!org.isVerified && (
                          <button
                            type="button"
                            onClick={() => verifyOrg.mutate(org.id)}
                            className="inline-flex items-center gap-1 rounded-lg border border-emerald-200 bg-emerald-50 px-2.5 py-1 text-xs font-semibold text-emerald-700 hover:bg-emerald-100"
                          >
                            <CheckCircle2 className="h-3.5 w-3.5" />
                            Verify
                          </button>
                        )}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b border-slate-100 bg-slate-50/70 text-xs font-semibold uppercase tracking-wider text-slate-500">
                  <th className="px-5 py-3.5">Name</th>
                  <th className="px-5 py-3.5">Email</th>
                  <th className="px-5 py-3.5">Role</th>
                  <th className="px-5 py-3.5">Organization</th>
                  <th className="px-5 py-3.5">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {usersLoading ? (
                  <tr>
                    <td colSpan={5} className="px-5 py-8 text-center text-slate-400">
                      Loading users...
                    </td>
                  </tr>
                ) : (
                  filteredUsers.map((u) => (
                    <tr key={u.id} className="hover:bg-slate-50/70">
                      <td className="px-5 py-3.5 font-medium text-slate-900">
                        {u.firstName} {u.lastName}
                      </td>
                      <td className="px-5 py-3.5 text-slate-600">{u.email}</td>
                      <td className="px-5 py-3.5">
                        <div className="flex flex-wrap gap-1">
                          {u.roles.map((r) => (
                            <StatusBadge key={r} status={r} showDot={false} />
                          ))}
                        </div>
                      </td>
                      <td className="px-5 py-3.5 text-slate-600">{u.organizationName ?? '—'}</td>
                      <td className="px-5 py-3.5">
                        <StatusBadge status={u.isActive ? 'Active' : 'Draft'} label={u.isActive ? 'Active' : 'Inactive'} />
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Add Organization Modal */}
      {showOrgModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Add Organization</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                createOrg.mutate()
              }}
              className="mt-4 space-y-3.5"
            >
              <input
                required
                placeholder="Organization Name"
                value={orgForm.name}
                onChange={(e) => setOrgForm({ ...orgForm, name: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="grid grid-cols-2 gap-3">
                <select
                  value={orgForm.type}
                  onChange={(e) =>
                    setOrgForm({ ...orgForm, type: e.target.value as OrganizationType })
                  }
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                >
                  {ORG_TYPES.map((t) => (
                    <option key={t} value={t}>
                      {t}
                    </option>
                  ))}
                </select>
                <input
                  required
                  placeholder="Country"
                  value={orgForm.country}
                  onChange={(e) => setOrgForm({ ...orgForm, country: e.target.value })}
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
              </div>
              <input
                placeholder="Registration Number"
                value={orgForm.registrationNumber}
                onChange={(e) => setOrgForm({ ...orgForm, registrationNumber: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                type="email"
                placeholder="Contact Email"
                value={orgForm.contactEmail}
                onChange={(e) => setOrgForm({ ...orgForm, contactEmail: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowOrgModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={createOrg.isPending}
                  className="rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white"
                >
                  {createOrg.isPending ? 'Saving...' : 'Create'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Add User Modal */}
      {showUserModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Provision User</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                createUser.mutate()
              }}
              className="mt-4 space-y-3.5"
            >
              <div className="grid grid-cols-2 gap-3">
                <input
                  required
                  placeholder="First Name"
                  value={userForm.firstName}
                  onChange={(e) => setUserForm({ ...userForm, firstName: e.target.value })}
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
                <input
                  required
                  placeholder="Last Name"
                  value={userForm.lastName}
                  onChange={(e) => setUserForm({ ...userForm, lastName: e.target.value })}
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
              </div>
              <input
                type="email"
                required
                placeholder="Email"
                value={userForm.email}
                onChange={(e) => setUserForm({ ...userForm, email: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                type="password"
                required
                placeholder="Temporary Password (min 8 chars)"
                value={userForm.password}
                onChange={(e) => setUserForm({ ...userForm, password: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <select
                value={userForm.role}
                onChange={(e) => setUserForm({ ...userForm, role: e.target.value as Role })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                {ROLES.map((r) => (
                  <option key={r} value={r}>
                    {r}
                  </option>
                ))}
              </select>
              <select
                value={userForm.organizationId}
                onChange={(e) => setUserForm({ ...userForm, organizationId: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                <option value="">No Organization</option>
                {orgs.map((o) => (
                  <option key={o.id} value={o.id}>
                    {o.name} ({o.type})
                  </option>
                ))}
              </select>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowUserModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={createUser.isPending}
                  className="rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white"
                >
                  {createUser.isPending ? 'Creating...' : 'Create User'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  )
}
