import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { apiRequest } from '../../api/client'
import type { AuditLogItem, AuditSource, PagedResult } from '../../api/types'
import { DataTable, type Column } from '../../components/DataTable'
import { StatusBadge } from '../../components/StatusBadge'

const SOURCES: AuditSource[] = ['User', 'Agent', 'Automation', 'System']

export function AuditLogsPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [source, setSource] = useState('')

  const { data, isLoading } = useQuery({
    queryKey: ['audit-logs', page, search, source],
    queryFn: () => {
      const params = new URLSearchParams({
        pageNumber: String(page),
        pageSize: '15',
      })
      if (search) params.set('searchTerm', search)
      if (source) params.set('source', source)
      return apiRequest<PagedResult<AuditLogItem>>(`/api/audit-logs?${params.toString()}`)
    },
  })

  const columns: Column<AuditLogItem>[] = [
    {
      key: 'timestamp',
      header: 'Timestamp',
      render: (a) => (
        <span className="font-mono text-xs text-slate-600">
          {new Date(a.createdAt).toLocaleString()}
        </span>
      ),
    },
    {
      key: 'source',
      header: 'Source',
      render: (a) => <StatusBadge status={a.source} showDot={false} />,
    },
    { key: 'entity', header: 'Entity Type', render: (a) => a.entityType },
    { key: 'actor', header: 'Actor', render: (a) => a.actorName ?? a.userId ?? 'System' },
    {
      key: 'action',
      header: 'Action',
      render: (a) => <span className="font-semibold text-emerald-700">{a.action}</span>,
    },
    {
      key: 'details',
      header: 'Entity ID',
      render: (a) => <span className="font-mono text-xs text-slate-500">{a.entityId}</span>,
    },
  ]

  return (
    <div className="space-y-6">
      <div>
        <h2 className="font-display text-2xl font-bold text-slate-900">Audit Log</h2>
        <p className="mt-1 text-sm text-slate-500">
          Immutable append-only trail of every user, rule engine, automation, and agent action
        </p>
      </div>

      <DataTable
        columns={columns}
        items={data?.items ?? []}
        keyExtractor={(a) => a.id}
        totalCount={data?.totalCount ?? 0}
        pageNumber={data?.pageNumber ?? 1}
        pageSize={data?.pageSize ?? 15}
        totalPages={data?.totalPages ?? 1}
        onPageChange={setPage}
        searchValue={search}
        onSearchChange={(val) => {
          setSearch(val)
          setPage(1)
        }}
        searchPlaceholder="Search action or entity..."
        isLoading={isLoading}
        toolbarExtra={
          <select
            value={source}
            onChange={(e) => {
              setSource(e.target.value)
              setPage(1)
            }}
            className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700"
          >
            <option value="">All Sources</option>
            {SOURCES.map((s) => (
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
