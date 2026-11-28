import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Save } from 'lucide-react'
import { apiRequest } from '../../api/client'
import type { ComplianceRule, RuleSeverity } from '../../api/types'
import { useAuth } from '../../app/useAuth'
import { StatusBadge } from '../../components/StatusBadge'

export function ComplianceRulesPage() {
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const isAdmin = user?.role === 'Administrator'
  const [editing, setEditing] = useState<ComplianceRule | null>(null)

  const { data: rules = [], isLoading } = useQuery({
    queryKey: ['compliance-rules'],
    queryFn: () => apiRequest<ComplianceRule[]>('/api/compliance/rules'),
  })

  const updateRule = useMutation({
    mutationFn: (r: ComplianceRule) =>
      apiRequest(`/api/compliance/rules/${r.id}`, {
        method: 'PUT',
        body: JSON.stringify({
          name: r.name,
          configJson: r.configJson,
          severity: r.severity,
          isActive: r.isActive,
        }),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['compliance-rules'] })
      setEditing(null)
    },
  })

  return (
    <div className="space-y-6">
      <div>
        <h2 className="font-display text-2xl font-bold text-slate-900">Compliance Rules</h2>
        <p className="mt-1 text-sm text-slate-500">
          Deterministic backend rules evaluated on every product passport compliance check
        </p>
      </div>

      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xs">
        <table className="w-full text-left text-sm">
          <thead>
            <tr className="border-b border-slate-100 bg-slate-50/70 text-xs font-semibold uppercase tracking-wider text-slate-500">
              <th className="px-5 py-3.5">Rule Name</th>
              <th className="px-5 py-3.5">Evaluator Type</th>
              <th className="px-5 py-3.5">Config JSON</th>
              <th className="px-5 py-3.5">Severity</th>
              <th className="px-5 py-3.5">Status</th>
              {isAdmin && <th className="px-5 py-3.5 text-right">Edit</th>}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {isLoading ? (
              <tr>
                <td colSpan={6} className="px-5 py-8 text-center text-slate-400">
                  Loading rules...
                </td>
              </tr>
            ) : (
              rules.map((r) => (
                <tr key={r.id} className="hover:bg-slate-50/70">
                  <td className="px-5 py-3.5 font-semibold text-slate-900">{r.name}</td>
                  <td className="px-5 py-3.5 font-mono text-xs text-slate-600">{r.ruleType}</td>
                  <td className="px-5 py-3.5 font-mono text-xs text-slate-500">{r.configJson}</td>
                  <td className="px-5 py-3.5">
                    <StatusBadge
                      status={r.severity === 'Blocking' ? 'Critical' : 'Warning'}
                      label={r.severity}
                    />
                  </td>
                  <td className="px-5 py-3.5">
                    <StatusBadge
                      status={r.isActive ? 'Active' : 'Draft'}
                      label={r.isActive ? 'Active' : 'Disabled'}
                    />
                  </td>
                  {isAdmin && (
                    <td className="px-5 py-3.5 text-right">
                      <button
                        type="button"
                        onClick={() => setEditing({ ...r })}
                        className="text-xs font-semibold text-emerald-700 hover:underline"
                      >
                        Configure
                      </button>
                    </td>
                  )}
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {editing && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Configure Rule</h3>
            <div className="mt-4 space-y-3.5">
              <input
                value={editing.name}
                onChange={(e) => setEditing({ ...editing, name: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <select
                value={editing.severity}
                onChange={(e) =>
                  setEditing({ ...editing, severity: e.target.value as RuleSeverity })
                }
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                <option value="Blocking">Blocking</option>
                <option value="Warning">Warning</option>
              </select>
              <textarea
                rows={3}
                value={editing.configJson}
                onChange={(e) => setEditing({ ...editing, configJson: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 font-mono text-xs"
              />
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  checked={editing.isActive}
                  onChange={(e) => setEditing({ ...editing, isActive: e.target.checked })}
                />
                Rule Active
              </label>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setEditing(null)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="button"
                  onClick={() => updateRule.mutate(editing)}
                  className="inline-flex items-center gap-1.5 rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white"
                >
                  <Save className="h-4 w-4" />
                  Save
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
