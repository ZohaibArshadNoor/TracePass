import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { CheckCircle2, Play, ShieldAlert } from 'lucide-react'
import { useNavigate, useParams } from 'react-router-dom'
import { ApiError, apiRequest } from '../../api/client'
import type {
  Certificate,
  ComplianceHistory,
  PagedResult,
  ProductDetail,
  ProductSummary,
  ReviewDecision,
} from '../../api/types'
import { StatusBadge } from '../../components/StatusBadge'

export function AuditorReviewPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [comments, setComments] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [evidenceTab, setEvidenceTab] = useState<'certificates' | 'materials'>('certificates')

  const { data: queueData } = useQuery({
    queryKey: ['products', 'review-queue'],
    queryFn: () => apiRequest<PagedResult<ProductSummary>>('/api/products?pageSize=50'),
  })

  const activeId =
    id ||
    queueData?.items.find(
      (p) => p.passportStatus === 'Submitted' || p.passportStatus === 'UnderReview'
    )?.id ||
    queueData?.items[0]?.id

  const { data: product } = useQuery({
    queryKey: ['product', activeId],
    queryFn: () => apiRequest<ProductDetail>(`/api/products/${activeId}`),
    enabled: !!activeId,
  })

  const { data: history } = useQuery({
    queryKey: ['product', activeId, 'compliance-history'],
    queryFn: () => apiRequest<ComplianceHistory>(`/api/compliance/products/${activeId}/history`),
    enabled: !!activeId,
  })

  const { data: certsData } = useQuery({
    queryKey: ['certificates', 'for-review', activeId],
    queryFn: () =>
      apiRequest<PagedResult<Certificate>>(`/api/certificates?productId=${activeId}&pageSize=50`),
    enabled: !!activeId,
  })

  const runCheck = useMutation({
    mutationFn: () => apiRequest(`/api/compliance/products/${activeId}/run`, { method: 'POST' }),
    onSuccess: () => {
      setError(null)
      queryClient.invalidateQueries({ queryKey: ['product', activeId] })
      queryClient.invalidateQueries({ queryKey: ['product', activeId, 'compliance-history'] })
    },
  })

  const submitReview = useMutation({
    mutationFn: (decision: ReviewDecision) =>
      apiRequest('/api/compliance/reviews', {
        method: 'POST',
        body: JSON.stringify({
          productId: activeId,
          runId: history?.runs[0]?.id ?? null,
          decision,
          comments: comments.trim() || `Decision: ${decision}`,
        }),
      }),
    onSuccess: () => {
      setError(null)
      setComments('')
      queryClient.invalidateQueries({ queryKey: ['product', activeId] })
      queryClient.invalidateQueries({ queryKey: ['product', activeId, 'compliance-history'] })
      queryClient.invalidateQueries({ queryKey: ['products'] })
    },
    onError: (err) => setError(err instanceof ApiError ? err.message : 'Review failed.'),
  })

  const latestRun = history?.runs[0]

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">
            Auditor Review {product ? `— Passport ${product.passportCode}` : ''}
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Verify automated rule results side-by-side with linked evidence before approving
          </p>
        </div>

        <select
          value={activeId ?? ''}
          onChange={(e) => navigate(`/reviews/${e.target.value}`)}
          className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700"
        >
          {queueData?.items.map((p) => (
            <option key={p.id} value={p.id}>
              {p.passportCode} — {p.name} ({p.passportStatus})
            </option>
          ))}
        </select>
      </div>

      {error && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}

      {product && (
        <div className="grid gap-6 lg:grid-cols-12">
          {/* Left: Automated Rule Check Results */}
          <div className="space-y-4 rounded-xl border border-slate-200 bg-white p-5 shadow-xs lg:col-span-6">
            <div className="flex items-center justify-between">
              <h3 className="font-display text-base font-bold text-slate-900">
                Automated Rule Check Results
              </h3>
              <button
                type="button"
                onClick={() => runCheck.mutate()}
                className="inline-flex items-center gap-1.5 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-1.5 text-xs font-semibold text-emerald-700"
              >
                <Play className="h-3.5 w-3.5" />
                Re-run Rules
              </button>
            </div>

            {!latestRun ? (
              <p className="text-sm text-slate-500">
                No compliance check run yet. Click &ldquo;Re-run Rules&rdquo; to evaluate.
              </p>
            ) : (
              <div className="space-y-2.5">
                {latestRun.checks.map((c) => (
                  <div
                    key={c.id}
                    className="flex items-start justify-between gap-3 rounded-xl border border-slate-100 bg-slate-50/70 p-3.5"
                  >
                    <div className="flex items-start gap-2.5">
                      {c.result === 'Pass' ? (
                        <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-emerald-600" />
                      ) : (
                        <ShieldAlert className="mt-0.5 h-4 w-4 shrink-0 text-rose-600" />
                      )}
                      <div>
                        <p className="text-sm font-semibold text-slate-900">{c.ruleName}</p>
                        <p className="text-xs text-slate-600">{c.details}</p>
                      </div>
                    </div>
                    <StatusBadge status={c.result} />
                  </div>
                ))}
              </div>
            )}
          </div>

          {/* Right: Evidence Viewer & Decision Actions */}
          <div className="flex flex-col justify-between space-y-4 rounded-xl border border-slate-200 bg-white p-5 shadow-xs lg:col-span-6">
            <div>
              <div className="flex items-center justify-between border-b border-slate-100 pb-3">
                <div className="flex gap-4">
                  <button
                    type="button"
                    onClick={() => setEvidenceTab('certificates')}
                    className={`text-sm font-semibold ${
                      evidenceTab === 'certificates' ? 'text-emerald-700' : 'text-slate-500'
                    }`}
                  >
                    Certificates ({certsData?.items.length ?? 0})
                  </button>
                  <button
                    type="button"
                    onClick={() => setEvidenceTab('materials')}
                    className={`text-sm font-semibold ${
                      evidenceTab === 'materials' ? 'text-emerald-700' : 'text-slate-500'
                    }`}
                  >
                    Composition ({product.materials.length})
                  </button>
                </div>
                <StatusBadge status={product.passportStatus} />
              </div>

              <div className="mt-4 space-y-2.5">
                {evidenceTab === 'certificates' ? (
                  certsData?.items.length ? (
                    certsData.items.map((c) => (
                      <div key={c.id} className="rounded-xl border border-slate-200 p-3.5 text-sm">
                        <div className="flex items-center justify-between">
                          <span className="font-semibold text-slate-900">
                            {c.certType} — {c.certificateNo}
                          </span>
                          <StatusBadge status={c.verificationStatus} />
                        </div>
                        <p className="mt-1 text-xs text-slate-500">
                          {c.issuer} • Expires {new Date(c.expiryDate).toLocaleDateString()}
                        </p>
                      </div>
                    ))
                  ) : (
                    <p className="text-sm text-slate-500">
                      No product-scoped certificates attached yet.
                    </p>
                  )
                ) : (
                  product.materials.map((m) => (
                    <div
                      key={m.id}
                      className="flex items-center justify-between rounded-xl border border-slate-200 p-3.5 text-sm"
                    >
                      <span>
                        {m.materialName} ({m.supplierOrgName})
                      </span>
                      <span className="font-bold text-emerald-700">{m.percentage}%</span>
                    </div>
                  ))
                )}
              </div>
            </div>

            <div className="space-y-3 border-t border-slate-100 pt-4">
              <textarea
                rows={3}
                placeholder="Add review comments..."
                value={comments}
                onChange={(e) => setComments(e.target.value)}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm outline-none focus:border-emerald-500"
              />
              <div className="flex flex-wrap justify-end gap-2">
                <button
                  type="button"
                  onClick={() => submitReview.mutate('Rejected')}
                  disabled={submitReview.isPending}
                  className="rounded-lg bg-rose-600 px-4 py-2 text-xs font-semibold text-white hover:bg-rose-700"
                >
                  Reject to Draft
                </button>
                <button
                  type="button"
                  onClick={() => submitReview.mutate('CorrectionsRequested')}
                  disabled={submitReview.isPending}
                  className="rounded-lg bg-amber-500 px-4 py-2 text-xs font-semibold text-white hover:bg-amber-600"
                >
                  Request Corrections
                </button>
                <button
                  type="button"
                  onClick={() => submitReview.mutate('Approved')}
                  disabled={submitReview.isPending}
                  className="rounded-lg bg-[#059669] px-5 py-2 text-xs font-semibold text-white hover:bg-emerald-700"
                >
                  Approve
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
