import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Plus, QrCode } from 'lucide-react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { apiRequest } from '../../api/client'
import type { PagedResult, PassportStatus, ProductSummary } from '../../api/types'
import { useAuth } from '../../app/useAuth'
import { DataTable, type Column } from '../../components/DataTable'
import { StatusBadge } from '../../components/StatusBadge'

const STATUSES: PassportStatus[] = [
  'Draft',
  'Submitted',
  'UnderReview',
  'CorrectionsRequested',
  'Approved',
  'Published',
  'Archived',
]

export function PassportsListPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')

  const statusFilter = searchParams.get('status') ?? ''
  const canCreate = user?.role === 'Manufacturer' || user?.role === 'Administrator'

  const { data, isLoading } = useQuery({
    queryKey: ['products', page, search, statusFilter],
    queryFn: () => {
      const params = new URLSearchParams({
        pageNumber: String(page),
        pageSize: '10',
      })
      if (search) params.set('searchTerm', search)
      if (statusFilter) params.set('status', statusFilter)
      return apiRequest<PagedResult<ProductSummary>>(`/api/products?${params.toString()}`)
    },
  })

  const columns: Column<ProductSummary>[] = [
    {
      key: 'code',
      header: 'Passport',
      render: (p) => (
        <div>
          <p className="font-semibold text-slate-900">{p.name}</p>
          <p className="text-xs font-mono text-emerald-700">
            {p.passportCode} • {p.styleNumber}
          </p>
        </div>
      ),
    },
    { key: 'brand', header: 'Brand / Category', render: (p) => `${p.brand} • ${p.category}` },
    { key: 'mfg', header: 'Manufacturer', render: (p) => p.manufacturerOrgName },
    {
      key: 'status',
      header: 'Lifecycle',
      render: (p) => <StatusBadge status={p.passportStatus} />,
    },
    {
      key: 'compliance',
      header: 'Compliance',
      render: (p) => <StatusBadge status={p.complianceStatus} />,
    },
    {
      key: 'qr',
      header: 'Public Link',
      className: 'text-right',
      render: (p) =>
        p.passportStatus === 'Published' ? (
          <Link
            to={`/p/${p.passportCode}`}
            onClick={(e) => e.stopPropagation()}
            className="inline-flex items-center gap-1 rounded-lg border border-emerald-200 bg-emerald-50 px-2.5 py-1 text-xs font-medium text-emerald-700 hover:bg-emerald-100"
          >
            <QrCode className="h-3.5 w-3.5" />
            View Public
          </Link>
        ) : (
          <span className="text-xs text-slate-400">—</span>
        ),
    },
  ]

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">Product Passports</h2>
          <p className="mt-1 text-sm text-slate-500">
            Create, verify, and publish Digital Product Passports with QR codes
          </p>
        </div>
        {canCreate && (
          <Link
            to="/passports/new"
            className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
          >
            <Plus className="h-4 w-4" />
            Create Product Passport
          </Link>
        )}
      </div>

      <DataTable
        columns={columns}
        items={data?.items ?? []}
        keyExtractor={(p) => p.id}
        totalCount={data?.totalCount ?? 0}
        pageNumber={data?.pageNumber ?? 1}
        pageSize={data?.pageSize ?? 10}
        totalPages={data?.totalPages ?? 1}
        onPageChange={setPage}
        searchValue={search}
        onSearchChange={(val) => {
          setSearch(val)
          setPage(1)
        }}
        searchPlaceholder="Search by name, code, or style..."
        isLoading={isLoading}
        onRowClick={(p) => navigate(`/passports/${p.id}`)}
        toolbarExtra={
          <select
            value={statusFilter}
            onChange={(e) => {
              const next = new URLSearchParams(searchParams)
              if (e.target.value) next.set('status', e.target.value)
              else next.delete('status')
              setSearchParams(next)
              setPage(1)
            }}
            className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700"
          >
            <option value="">All Statuses</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>
                {s}
              </option>
            ))}
          </select>
        }
      />
    </div>
  )
}
