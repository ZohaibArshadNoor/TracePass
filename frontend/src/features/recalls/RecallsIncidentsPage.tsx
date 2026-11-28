import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AlertTriangle, Check, Plus, ShieldCheck } from 'lucide-react'
import { apiRequest } from '../../api/client'
import type {
  Incident,
  IncidentSeverity,
  PagedResult,
  ProductSummary,
  Recall,
} from '../../api/types'
import { useAuth } from '../../app/useAuth'
import { StatusBadge } from '../../components/StatusBadge'

export function RecallsIncidentsPage() {
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const [tab, setTab] = useState<'recalls' | 'incidents'>('recalls')
  const [showRecallModal, setShowRecallModal] = useState(false)
  const [showIncidentModal, setShowIncidentModal] = useState(false)
  const [recallForm, setRecallForm] = useState({ productId: '', reason: '' })
  const [incidentForm, setIncidentForm] = useState({
    productId: '',
    severity: 'High' as IncidentSeverity,
    description: '',
  })

  const canManageRecalls =
    user?.role === 'Manufacturer' || user?.role === 'Auditor' || user?.role === 'Administrator'
  const canResolveIncidents = user?.role === 'Auditor' || user?.role === 'Administrator'

  const { data: recallsPage } = useQuery({
    queryKey: ['recalls'],
    queryFn: () => apiRequest<PagedResult<Recall>>('/api/recalls?pageSize=50'),
  })

  const { data: incidentsPage } = useQuery({
    queryKey: ['incidents'],
    queryFn: () => apiRequest<PagedResult<Incident>>('/api/incidents?pageSize=50'),
  })

  const { data: productsPage } = useQuery({
    queryKey: ['products', 'for-recalls'],
    queryFn: () => apiRequest<PagedResult<ProductSummary>>('/api/products?pageSize=100'),
  })

  const createRecall = useMutation({
    mutationFn: () =>
      apiRequest('/api/recalls', {
        method: 'POST',
        body: JSON.stringify(recallForm),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['recalls'] })
      setShowRecallModal(false)
      setRecallForm({ productId: '', reason: '' })
    },
  })

  const acknowledgeRecall = useMutation({
    mutationFn: (id: string) => apiRequest(`/api/recalls/${id}/acknowledge`, { method: 'POST' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['recalls'] }),
  })

  const closeRecall = useMutation({
    mutationFn: (id: string) => apiRequest(`/api/recalls/${id}/close`, { method: 'POST' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['recalls'] }),
  })

  const createIncident = useMutation({
    mutationFn: () =>
      apiRequest('/api/incidents', {
        method: 'POST',
        body: JSON.stringify(incidentForm),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['incidents'] })
      setShowIncidentModal(false)
      setIncidentForm({ productId: '', severity: 'High', description: '' })
    },
  })

  const resolveIncident = useMutation({
    mutationFn: (id: string) =>
      apiRequest(`/api/incidents/${id}/resolve`, {
        method: 'POST',
        body: JSON.stringify({ resolutionNotes: 'Investigated and resolved.' }),
      }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['incidents'] }),
  })

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">
            Recalls &amp; Incidents
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Cascade product recall notices across affected suppliers and resolve safety incidents
          </p>
        </div>

        <div className="flex gap-2.5">
          <button
            type="button"
            onClick={() => setShowIncidentModal(true)}
            className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            <Plus className="h-4 w-4" />
            Report Incident
          </button>
          {canManageRecalls && (
            <button
              type="button"
              onClick={() => setShowRecallModal(true)}
              className="inline-flex items-center gap-2 rounded-lg bg-rose-600 px-4 py-2 text-sm font-semibold text-white hover:bg-rose-700"
            >
              <AlertTriangle className="h-4 w-4" />
              Initiate Recall
            </button>
          )}
        </div>
      </div>

      <div className="flex gap-4 border-b border-slate-200">
        <button
          type="button"
          onClick={() => setTab('recalls')}
          className={`border-b-2 pb-3 text-sm font-semibold ${
            tab === 'recalls' ? 'border-emerald-600 text-emerald-700' : 'border-transparent text-slate-500'
          }`}
        >
          Recalls ({recallsPage?.totalCount ?? 0})
        </button>
        <button
          type="button"
          onClick={() => setTab('incidents')}
          className={`border-b-2 pb-3 text-sm font-semibold ${
            tab === 'incidents' ? 'border-emerald-600 text-emerald-700' : 'border-transparent text-slate-500'
          }`}
        >
          Incidents ({incidentsPage?.totalCount ?? 0})
        </button>
      </div>

      {tab === 'recalls' ? (
        <div className="space-y-4">
          {recallsPage?.items.length ? (
            recallsPage.items.map((r) => (
              <div key={r.id} className="rounded-xl border border-slate-200 bg-white p-6 shadow-xs">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <div className="flex items-center gap-3">
                    <h3 className="font-display text-lg font-bold text-slate-900">
                      Recall #{r.recallCode}
                    </h3>
                    <StatusBadge status={r.status} />
                  </div>
                  <div className="flex gap-2">
                    <button
                      type="button"
                      onClick={() => acknowledgeRecall.mutate(r.id)}
                      className="rounded-lg border border-slate-200 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                    >
                      Acknowledge Notice
                    </button>
                    {canManageRecalls && r.status === 'Open' && (
                      <button
                        type="button"
                        onClick={() => closeRecall.mutate(r.id)}
                        className="rounded-lg bg-[#059669] px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-700"
                      >
                        Close Recall
                      </button>
                    )}
                  </div>
                </div>

                <div className="mt-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800">
                  <strong>
                    Affected Product: {r.productName} ({r.passportCode})
                  </strong>
                  <p className="mt-0.5 text-xs">Reason: {r.reason}</p>
                </div>

                <div className="mt-4 grid gap-4 md:grid-cols-3">
                  <div className="rounded-lg bg-slate-50 p-3 text-xs">
                    <p className="text-slate-500">Affected Quantity</p>
                    <p className="mt-1 font-display text-base font-bold text-slate-900">
                      {r.affectedQuantity.toLocaleString()} units
                    </p>
                  </div>
                  <div className="rounded-lg bg-slate-50 p-3 text-xs">
                    <p className="text-slate-500">Organizations Notified</p>
                    <p className="mt-1 font-display text-base font-bold text-slate-900">
                      {r.notices.length}
                    </p>
                  </div>
                  <div className="rounded-lg bg-slate-50 p-3 text-xs">
                    <p className="text-slate-500">Acknowledgements</p>
                    <p className="mt-1 font-display text-base font-bold text-slate-900">
                      {r.notices.filter((n) => n.acknowledgedAt).length} / {r.notices.length}
                    </p>
                  </div>
                </div>
              </div>
            ))
          ) : (
            <div className="rounded-xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">
              No active or historical recalls.
            </div>
          )}
        </div>
      ) : (
        <div className="space-y-3">
          {incidentsPage?.items.map((i) => (
            <div
              key={i.id}
              className="flex flex-wrap items-center justify-between gap-4 rounded-xl border border-slate-200 bg-white p-5 shadow-xs"
            >
              <div>
                <div className="flex items-center gap-2">
                  <span className="font-semibold text-slate-900">
                    {i.productName} ({i.passportCode})
                  </span>
                  <StatusBadge status={i.severity} />
                  <StatusBadge status={i.status} />
                </div>
                <p className="mt-1.5 text-sm text-slate-600">{i.description}</p>
              </div>
              {canResolveIncidents && i.status !== 'Resolved' && (
                <button
                  type="button"
                  onClick={() => resolveIncident.mutate(i.id)}
                  className="inline-flex items-center gap-1.5 rounded-lg bg-[#059669] px-3.5 py-2 text-xs font-semibold text-white"
                >
                  <Check className="h-3.5 w-3.5" />
                  Mark Resolved
                </button>
              )}
            </div>
          ))}
        </div>
      )}

      {showRecallModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Initiate Recall</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                createRecall.mutate()
              }}
              className="mt-4 space-y-3.5"
            >
              <select
                required
                value={recallForm.productId}
                onChange={(e) => setRecallForm({ ...recallForm, productId: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                <option value="">Select Product Passport...</option>
                {productsPage?.items.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.passportCode} — {p.name}
                  </option>
                ))}
              </select>
              <textarea
                required
                rows={3}
                placeholder="Reason for recall (e.g., Detected harmful dye above EU limits)"
                value={recallForm.reason}
                onChange={(e) => setRecallForm({ ...recallForm, reason: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="flex justify-end gap-2">
                <button
                  type="button"
                  onClick={() => setShowRecallModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="rounded-lg bg-rose-600 px-4 py-2 text-sm font-semibold text-white"
                >
                  Issue Recall
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {showIncidentModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Report Incident</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                createIncident.mutate()
              }}
              className="mt-4 space-y-3.5"
            >
              <select
                required
                value={incidentForm.productId}
                onChange={(e) => setIncidentForm({ ...incidentForm, productId: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                <option value="">Select Product Passport...</option>
                {productsPage?.items.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.passportCode} — {p.name}
                  </option>
                ))}
              </select>
              <select
                value={incidentForm.severity}
                onChange={(e) =>
                  setIncidentForm({
                    ...incidentForm,
                    severity: e.target.value as IncidentSeverity,
                  })
                }
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                {(['Low', 'Medium', 'High', 'Critical'] as IncidentSeverity[]).map((s) => (
                  <option key={s} value={s}>
                    {s}
                  </option>
                ))}
              </select>
              <textarea
                required
                rows={3}
                placeholder="Incident description..."
                value={incidentForm.description}
                onChange={(e) => setIncidentForm({ ...incidentForm, description: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="flex justify-end gap-2">
                <button
                  type="button"
                  onClick={() => setShowIncidentModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="inline-flex items-center gap-1.5 rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white"
                >
                  <ShieldCheck className="h-4 w-4" />
                  Submit Incident
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  )
}
