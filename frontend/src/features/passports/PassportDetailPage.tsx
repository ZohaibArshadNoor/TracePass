import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  CheckCircle2,
  Download,
  FileText,
  Play,
  QrCode,
  Send,
  UploadCloud,
} from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { apiDownloadBlob, apiRequest, ApiError } from '../../api/client'
import type {
  ComplianceHistory,
  PassportStatus,
  ProductDetail,
  TimelineEntry,
} from '../../api/types'
import { useAuth } from '../../app/useAuth'
import { StatusBadge } from '../../components/StatusBadge'

const LIFECYCLE_STEPS: PassportStatus[] = [
  'Draft',
  'Submitted',
  'UnderReview',
  'Approved',
  'Published',
]

export function PassportDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const [tab, setTab] = useState<'overview' | 'composition' | 'batches' | 'timeline' | 'compliance'>(
    'overview'
  )
  const [actionError, setActionError] = useState<string | null>(null)

  const { data: product, isLoading } = useQuery({
    queryKey: ['product', id],
    queryFn: () => apiRequest<ProductDetail>(`/api/products/${id}`),
    enabled: !!id,
  })

  const { data: qrData } = useQuery({
    queryKey: ['product', id, 'qr'],
    queryFn: () =>
      apiRequest<{ id: string; codeValue: string; imageBase64: string }>(`/api/products/${id}/qr`),
    enabled: !!id,
  })

  const { data: timeline = [] } = useQuery({
    queryKey: ['product', id, 'timeline'],
    queryFn: () => apiRequest<TimelineEntry[]>(`/api/products/${id}/timeline`),
    enabled: !!id && tab === 'timeline',
  })

  const { data: complianceHistory } = useQuery({
    queryKey: ['product', id, 'compliance-history'],
    queryFn: () => apiRequest<ComplianceHistory>(`/api/compliance/products/${id}/history`),
    enabled: !!id && tab === 'compliance',
  })

  const runCheck = useMutation({
    mutationFn: () => apiRequest(`/api/compliance/products/${id}/run`, { method: 'POST' }),
    onSuccess: () => {
      setActionError(null)
      queryClient.invalidateQueries({ queryKey: ['product', id] })
      queryClient.invalidateQueries({ queryKey: ['product', id, 'compliance-history'] })
    },
    onError: (err) => setActionError(err instanceof ApiError ? err.message : 'Check failed.'),
  })

  const submitPassport = useMutation({
    mutationFn: () => apiRequest(`/api/products/${id}/submit`, { method: 'POST' }),
    onSuccess: () => {
      setActionError(null)
      queryClient.invalidateQueries({ queryKey: ['product', id] })
    },
    onError: (err) => setActionError(err instanceof ApiError ? err.message : 'Submit failed.'),
  })

  const publishPassport = useMutation({
    mutationFn: () => apiRequest(`/api/products/${id}/publish`, { method: 'POST' }),
    onSuccess: () => {
      setActionError(null)
      queryClient.invalidateQueries({ queryKey: ['product', id] })
    },
    onError: (err) => setActionError(err instanceof ApiError ? err.message : 'Publish failed.'),
  })

  async function triggerDownload(path: string, filename: string) {
    const blob = await apiDownloadBlob(path)
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = filename
    a.click()
    URL.revokeObjectURL(url)
  }

  if (isLoading || !product) {
    return <div className="h-64 animate-pulse rounded-xl bg-white" />
  }

  const canManage = user?.role === 'Manufacturer' || user?.role === 'Administrator'
  const canReview = user?.role === 'Auditor' || user?.role === 'Administrator'
  const currentStepIdx = Math.max(0, LIFECYCLE_STEPS.indexOf(product.passportStatus))

  return (
    <div className="space-y-6">
      {/* Header matching Reference UI */}
      <div className="flex flex-wrap items-start justify-between gap-4 rounded-xl border border-slate-200 bg-white p-6 shadow-xs">
        <div>
          <p className="text-xs font-medium text-slate-400">
            <Link to="/passports" className="hover:text-emerald-600">
              Product Passports
            </Link>{' '}
            / <span className="font-mono text-slate-600">{product.passportCode}</span>
          </p>
          <div className="mt-2 flex flex-wrap items-center gap-3">
            <h2 className="font-display text-2xl font-bold text-slate-900">{product.name}</h2>
            <StatusBadge status={product.passportStatus} />
            <StatusBadge status={product.complianceStatus} />
          </div>
          <p className="mt-1 text-sm text-slate-500">
            <span className="font-mono font-medium text-slate-700">{product.passportCode}</span> •{' '}
            Style {product.styleNumber} • Brand: {product.brand}
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          {qrData?.imageBase64 && (
            <img
              src={`data:image/png;base64,${qrData.imageBase64}`}
              alt="Passport QR"
              className="h-14 w-14 rounded-lg border border-slate-200 p-1"
            />
          )}
          <button
            type="button"
            onClick={() =>
              void triggerDownload(
                `/api/products/${product.id}/qr/download`,
                `${product.passportCode}-qr.png`
              )
            }
            className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3.5 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
          >
            <QrCode className="h-4 w-4" />
            Download QR
          </button>
          <button
            type="button"
            onClick={() =>
              void triggerDownload(
                `/api/reports/products/${product.id}/passport-pdf`,
                `${product.passportCode}-passport.pdf`
              )
            }
            className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-3.5 py-2 text-xs font-semibold text-white hover:bg-emerald-700"
          >
            <Download className="h-4 w-4" />
            Export PDF
          </button>
        </div>
      </div>

      {/* Horizontal Lifecycle Stepper */}
      <div className="rounded-xl border border-slate-200 bg-white px-6 py-4 shadow-xs">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div className="flex flex-wrap items-center gap-4">
            {LIFECYCLE_STEPS.map((st, idx) => {
              const reached = idx <= currentStepIdx
              return (
                <div key={st} className="flex items-center gap-2">
                  <CheckCircle2
                    className={`h-4 w-4 ${reached ? 'text-emerald-600' : 'text-slate-300'}`}
                  />
                  <span
                    className={`text-xs font-semibold ${
                      reached ? 'text-slate-900' : 'text-slate-400'
                    }`}
                  >
                    {st.replace(/([a-z])([A-Z])/g, '$1 $2')}
                  </span>
                </div>
              )
            })}
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => runCheck.mutate()}
              disabled={runCheck.isPending}
              className="inline-flex items-center gap-1.5 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-1.5 text-xs font-semibold text-emerald-700 hover:bg-emerald-100"
            >
              <Play className="h-3.5 w-3.5" />
              {runCheck.isPending ? 'Checking...' : 'Run Compliance Check'}
            </button>

            {canManage &&
              (product.passportStatus === 'Draft' ||
                product.passportStatus === 'CorrectionsRequested') && (
                <button
                  type="button"
                  onClick={() => submitPassport.mutate()}
                  disabled={submitPassport.isPending}
                  className="inline-flex items-center gap-1.5 rounded-lg bg-slate-900 px-3 py-1.5 text-xs font-semibold text-white hover:bg-slate-800"
                >
                  <Send className="h-3.5 w-3.5" />
                  Submit for Review
                </button>
              )}

            {canManage && product.passportStatus === 'Approved' && (
              <button
                type="button"
                onClick={() => publishPassport.mutate()}
                disabled={publishPassport.isPending}
                className="inline-flex items-center gap-1.5 rounded-lg bg-[#059669] px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-700"
              >
                <UploadCloud className="h-3.5 w-3.5" />
                Publish Passport
              </button>
            )}

            {canReview &&
              (product.passportStatus === 'Submitted' ||
                product.passportStatus === 'UnderReview') && (
                <Link
                  to={`/reviews/${product.id}`}
                  className="inline-flex items-center gap-1.5 rounded-lg bg-[#059669] px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-700"
                >
                  Open Auditor Review
                </Link>
              )}
          </div>
        </div>
      </div>

      {actionError && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {actionError}
        </div>
      )}

      {/* Tabs matching Reference UI */}
      <div className="rounded-xl border border-slate-200 bg-white shadow-xs">
        <div className="flex flex-wrap gap-6 border-b border-slate-100 px-6 pt-4">
          {[
            { id: 'overview', label: 'Overview' },
            { id: 'composition', label: 'Composition & Claims' },
            { id: 'batches', label: `Batches (${product.batches.length})` },
            { id: 'timeline', label: 'Supply Chain' },
            { id: 'compliance', label: 'Compliance History' },
          ].map((t) => (
            <button
              key={t.id}
              type="button"
              onClick={() => setTab(t.id as typeof tab)}
              className={`border-b-2 pb-3 text-sm font-semibold transition ${
                tab === t.id
                  ? 'border-emerald-600 text-emerald-700'
                  : 'border-transparent text-slate-500 hover:text-slate-800'
              }`}
            >
              {t.label}
            </button>
          ))}
        </div>

        <div className="p-6">
          {tab === 'overview' && (
            <div className="grid gap-6 md:grid-cols-12">
              <div className="flex flex-col justify-between rounded-xl border border-slate-200 bg-slate-50/70 p-5 md:col-span-4">
                <div>
                  <span className="text-xs font-semibold uppercase tracking-wide text-slate-400">
                    Passport Snapshot
                  </span>
                  <h4 className="mt-1 font-display text-lg font-bold text-slate-900">
                    {product.name}
                  </h4>
                  <p className="mt-2 text-sm text-slate-600">
                    {product.description || 'No description provided.'}
                  </p>
                </div>
                {product.passportStatus === 'Published' && (
                  <Link
                    to={`/p/${product.passportCode}`}
                    className="mt-6 inline-flex items-center justify-center gap-2 rounded-lg bg-emerald-600 px-4 py-2 text-xs font-semibold text-white hover:bg-emerald-700"
                  >
                    <QrCode className="h-4 w-4" />
                    Open Public QR Passport
                  </Link>
                )}
              </div>

              <div className="divide-y divide-slate-100 rounded-xl border border-slate-200 md:col-span-8">
                {[
                  ['Category', product.category],
                  [
                    'Fibre Composition',
                    product.materials
                      .map((m) => `${m.percentage}% ${m.materialName}`)
                      .join(', ') || 'Not configured',
                  ],
                  ['Brand', product.brand],
                  ['Manufacturer', product.manufacturerOrgName],
                  [
                    'Published On',
                    product.publishedAt
                      ? new Date(product.publishedAt).toLocaleDateString()
                      : 'Not yet published',
                  ],
                ].map(([label, val]) => (
                  <div key={label} className="grid grid-cols-3 px-5 py-3.5 text-sm">
                    <span className="font-medium text-slate-500">{label}</span>
                    <span className="col-span-2 font-semibold text-slate-900">{val}</span>
                  </div>
                ))}
              </div>
            </div>
          )}

          {tab === 'composition' && (
            <div className="grid gap-6 md:grid-cols-2">
              <div>
                <h4 className="mb-3 font-display text-sm font-bold uppercase tracking-wide text-slate-500">
                  Materials &amp; Suppliers
                </h4>
                <div className="space-y-2.5">
                  {product.materials.map((m) => (
                    <div
                      key={m.id}
                      className="flex items-center justify-between rounded-xl border border-slate-200 p-3.5 text-sm"
                    >
                      <div>
                        <p className="font-semibold text-slate-900">{m.materialName}</p>
                        <p className="text-xs text-slate-500">
                          {m.materialCategory} • {m.originCountry} • {m.supplierOrgName}
                        </p>
                      </div>
                      <span className="font-display text-base font-bold text-emerald-700">
                        {m.percentage}%
                      </span>
                    </div>
                  ))}
                </div>
              </div>

              <div>
                <h4 className="mb-3 font-display text-sm font-bold uppercase tracking-wide text-slate-500">
                  Claims &amp; Sustainability
                </h4>
                <div className="space-y-2.5">
                  {product.claims.map((c) => (
                    <div key={c.id} className="rounded-xl border border-slate-200 p-3.5 text-sm">
                      <StatusBadge status="Verified" label={c.claimType} />
                      <p className="mt-1.5 text-slate-700">{c.description}</p>
                    </div>
                  ))}
                  {product.sustainabilityInfo && (
                    <div className="rounded-xl border border-emerald-200 bg-emerald-50/50 p-4 text-sm">
                      <p className="font-semibold text-emerald-900">Sustainability Metrics</p>
                      <p className="mt-1 text-xs text-emerald-800">
                        Carbon Footprint: {product.sustainabilityInfo.carbonKgPerUnit ?? '—'} kg
                        CO2e/unit • Recycled Content:{' '}
                        {product.sustainabilityInfo.recycledContentPercent ?? '—'}%
                      </p>
                    </div>
                  )}
                </div>
              </div>
            </div>
          )}

          {tab === 'batches' && (
            <div className="space-y-3">
              {product.batches.length === 0 ? (
                <p className="text-sm text-slate-500">No batches recorded yet.</p>
              ) : (
                product.batches.map((b) => (
                  <div
                    key={b.id}
                    className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 p-4 text-sm"
                  >
                    <div>
                      <p className="font-semibold text-slate-900">Batch {b.batchNo}</p>
                      <p className="text-xs text-slate-500">
                        {b.productionLocation} • Manufactured{' '}
                        {new Date(b.manufactureDate).toLocaleDateString()}
                      </p>
                    </div>
                    <span className="rounded-lg bg-slate-100 px-3 py-1 font-semibold text-slate-800">
                      {b.quantity.toLocaleString()} units
                    </span>
                  </div>
                ))
              )}
            </div>
          )}

          {tab === 'timeline' && (
            <div className="space-y-3">
              {timeline.length === 0 ? (
                <p className="text-sm text-slate-500">
                  No supply-chain events or shipments recorded for this product yet.
                </p>
              ) : (
                timeline.map((entry) => (
                  <div
                    key={`${entry.entryKind}-${entry.sourceId}`}
                    className="flex items-start justify-between rounded-xl border border-slate-200 p-4 text-sm"
                  >
                    <div>
                      <div className="flex items-center gap-2">
                        <StatusBadge
                          status={entry.entryKind === 'Shipment' ? entry.stageOrStatus ?? 'InTransit' : 'Verified'}
                          label={entry.title}
                        />
                        {entry.batchNo && (
                          <span className="text-xs font-mono text-slate-500">
                            Batch {entry.batchNo}
                          </span>
                        )}
                      </div>
                      <p className="mt-1.5 text-xs text-slate-600">
                        {entry.organizationName}
                        {entry.location ? ` • ${entry.location}` : ''}
                        {entry.quantity ? ` • ${entry.quantity} units` : ''}
                      </p>
                    </div>
                    <span className="text-xs text-slate-400">
                      {new Date(entry.timestamp).toLocaleString()}
                    </span>
                  </div>
                ))
              )}
            </div>
          )}

          {tab === 'compliance' && (
            <div className="space-y-4">
              <div className="flex justify-end">
                <button
                  type="button"
                  onClick={() =>
                    void triggerDownload(
                      `/api/reports/products/${product.id}/compliance-pdf`,
                      `${product.passportCode}-compliance.pdf`
                    )
                  }
                  className="inline-flex items-center gap-2 rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                >
                  <FileText className="h-4 w-4" />
                  Export Compliance PDF
                </button>
              </div>
              {complianceHistory?.runs.map((run) => (
                <div key={run.id} className="rounded-xl border border-slate-200 p-4">
                  <div className="mb-3 flex items-center justify-between">
                    <span className="text-xs font-semibold text-slate-500">
                      Run {new Date(run.startedAt).toLocaleString()}
                    </span>
                    <StatusBadge status={run.overallResult} />
                  </div>
                  <div className="space-y-2">
                    {run.checks.map((c) => (
                      <div
                        key={c.id}
                        className="flex items-center justify-between rounded-lg bg-slate-50 px-3 py-2 text-xs"
                      >
                        <div>
                          <p className="font-semibold text-slate-800">{c.ruleName}</p>
                          <p className="text-slate-500">{c.details}</p>
                        </div>
                        <StatusBadge status={c.result} />
                      </div>
                    ))}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  )
}
