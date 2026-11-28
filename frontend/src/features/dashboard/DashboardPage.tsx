import { useQuery } from '@tanstack/react-query'
import {
  AlertTriangle,
  ArrowRight,
  CheckCircle2,
  Clock,
  FileWarning,
  ShieldCheck,
} from 'lucide-react'
import { Link } from 'react-router-dom'
import {
  Area,
  AreaChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import { apiRequest } from '../../api/client'
import type { DashboardSummary } from '../../api/types'

export function DashboardPage() {
  const { data, isLoading } = useQuery({
    queryKey: ['dashboard', 'summary'],
    queryFn: () => apiRequest<DashboardSummary>('/api/dashboard/summary'),
  })

  if (isLoading) {
    return (
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {Array.from({ length: 4 }).map((_, i) => (
          <div key={i} className="h-32 animate-pulse rounded-xl border border-slate-200 bg-white" />
        ))}
      </div>
    )
  }

  const summary = data ?? {
    totalPassports: 0,
    publishedPassports: 0,
    compliantPercentage: 0,
    expiringCertificates: 0,
    expiredCertificates: 0,
    averageTimeToApprovalDays: 0,
    openRecalls: 0,
    openIncidents: 0,
    pendingReviews: 0,
    correctionsRequested: 0,
    complianceBreakdown: { compliant: 0, warning: 0, nonCompliant: 0, notEvaluated: 0 },
    monthlyApprovals: [],
  }

  const pieData = [
    { name: 'Compliant', value: summary.complianceBreakdown.compliant, color: '#059669' },
    { name: 'Warning', value: summary.complianceBreakdown.warning, color: '#F59E0B' },
    { name: 'Non-Compliant', value: summary.complianceBreakdown.nonCompliant, color: '#EF4444' },
    { name: 'Not Evaluated', value: summary.complianceBreakdown.notEvaluated, color: '#94A3B8' },
  ].filter((d) => d.value > 0)

  const chartPieData = pieData.length > 0 ? pieData : [{ name: 'No Data', value: 1, color: '#E2E8F0' }]

  return (
    <div className="space-y-6">
      <div>
        <h2 className="font-display text-2xl font-bold text-slate-900">Dashboard</h2>
        <p className="mt-1 text-sm text-slate-500">
          Overview of your Digital Product Passport compliance and traceability performance
        </p>
      </div>

      {/* KPI Row matching Reference UI */}
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Compliant Passports
            </span>
            <span className="rounded-lg bg-emerald-50 p-2 text-emerald-600">
              <ShieldCheck className="h-4 w-4" />
            </span>
          </div>
          <p className="mt-3 font-display text-3xl font-bold tabular-nums text-slate-900">
            {summary.compliantPercentage}%
          </p>
          <p className="mt-1 text-xs text-emerald-600">
            {summary.publishedPassports} published of {summary.totalPassports} total
          </p>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Expiring Certificates
            </span>
            <span className="rounded-lg bg-amber-50 p-2 text-amber-600">
              <FileWarning className="h-4 w-4" />
            </span>
          </div>
          <p className="mt-3 font-display text-3xl font-bold tabular-nums text-slate-900">
            {summary.expiringCertificates}
          </p>
          <p className="mt-1 text-xs text-amber-600">
            {summary.expiredCertificates} expired requiring renewal
          </p>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Avg. Time to Approval
            </span>
            <span className="rounded-lg bg-sky-50 p-2 text-sky-600">
              <Clock className="h-4 w-4" />
            </span>
          </div>
          <p className="mt-3 font-display text-3xl font-bold tabular-nums text-slate-900">
            {summary.averageTimeToApprovalDays} days
          </p>
          <p className="mt-1 text-xs text-slate-500">From draft creation to auditor approval</p>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Open Recalls &amp; Incidents
            </span>
            <span className="rounded-lg bg-rose-50 p-2 text-rose-600">
              <AlertTriangle className="h-4 w-4" />
            </span>
          </div>
          <p className="mt-3 font-display text-3xl font-bold tabular-nums text-slate-900">
            {summary.openRecalls + summary.openIncidents}
          </p>
          <Link
            to="/recalls"
            className="mt-1 inline-flex items-center gap-1 text-xs font-medium text-rose-600 hover:text-rose-700"
          >
            <span>
              {summary.openRecalls} recalls, {summary.openIncidents} incidents
            </span>
            <ArrowRight className="h-3 w-3" />
          </Link>
        </div>
      </div>

      {/* Charts + Action Queues */}
      <div className="grid gap-6 lg:grid-cols-12">
        {/* Donut Chart */}
        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs lg:col-span-4">
          <h3 className="font-display text-base font-semibold text-slate-900">
            Compliance Status Breakdown
          </h3>
          <div className="mt-4 h-56">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie
                  data={chartPieData}
                  dataKey="value"
                  nameKey="name"
                  innerRadius={56}
                  outerRadius={84}
                  paddingAngle={3}
                >
                  {chartPieData.map((entry) => (
                    <Cell key={entry.name} fill={entry.color} />
                  ))}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </div>
          <div className="mt-2 grid grid-cols-2 gap-2 text-xs">
            {[
              { label: 'Compliant', val: summary.complianceBreakdown.compliant, dot: 'bg-emerald-600' },
              { label: 'Warning', val: summary.complianceBreakdown.warning, dot: 'bg-amber-500' },
              { label: 'Non-Compliant', val: summary.complianceBreakdown.nonCompliant, dot: 'bg-rose-500' },
              { label: 'Not Evaluated', val: summary.complianceBreakdown.notEvaluated, dot: 'bg-slate-400' },
            ].map((row) => (
              <div key={row.label} className="flex items-center justify-between rounded-lg bg-slate-50 px-2.5 py-1.5">
                <span className="flex items-center gap-1.5 text-slate-600">
                  <span className={`h-2 w-2 rounded-full ${row.dot}`} />
                  {row.label}
                </span>
                <span className="font-semibold tabular-nums text-slate-800">{row.val}</span>
              </div>
            ))}
          </div>
        </div>

        {/* Monthly Approvals Area Chart */}
        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs lg:col-span-5">
          <h3 className="font-display text-base font-semibold text-slate-900">
            Monthly Passport Approvals
          </h3>
          <div className="mt-4 h-64">
            <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={summary.monthlyApprovals}>
                <defs>
                  <linearGradient id="emeraldFill" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="#059669" stopOpacity={0.28} />
                    <stop offset="95%" stopColor="#059669" stopOpacity={0.02} />
                  </linearGradient>
                </defs>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" />
                <XAxis dataKey="month" tick={{ fontSize: 12, fill: '#64748B' }} />
                <YAxis allowDecimals={false} tick={{ fontSize: 12, fill: '#64748B' }} />
                <Tooltip />
                <Area
                  type="monotone"
                  dataKey="approvals"
                  stroke="#059669"
                  strokeWidth={2.5}
                  fill="url(#emeraldFill)"
                />
              </AreaChart>
            </ResponsiveContainer>
          </div>
        </div>

        {/* Action Queues */}
        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs lg:col-span-3">
          <h3 className="font-display text-base font-semibold text-slate-900">Action Queues</h3>
          <div className="mt-4 space-y-3">
            <Link
              to="/passports?status=Submitted"
              className="flex items-center justify-between rounded-xl border border-slate-100 bg-slate-50/70 p-3.5 transition hover:border-emerald-200 hover:bg-emerald-50/40"
            >
              <div className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-amber-100 text-amber-700">
                  <Clock className="h-4 w-4" />
                </span>
                <div>
                  <p className="text-sm font-semibold text-slate-800">Pending Reviews</p>
                  <p className="text-xs text-slate-500">Submitted &amp; under review</p>
                </div>
              </div>
              <span className="font-display text-lg font-bold tabular-nums text-slate-900">
                {summary.pendingReviews}
              </span>
            </Link>

            <Link
              to="/passports?status=CorrectionsRequested"
              className="flex items-center justify-between rounded-xl border border-slate-100 bg-slate-50/70 p-3.5 transition hover:border-emerald-200 hover:bg-emerald-50/40"
            >
              <div className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-rose-100 text-rose-700">
                  <AlertTriangle className="h-4 w-4" />
                </span>
                <div>
                  <p className="text-sm font-semibold text-slate-800">Corrections Requested</p>
                  <p className="text-xs text-slate-500">Action needed by manufacturer</p>
                </div>
              </div>
              <span className="font-display text-lg font-bold tabular-nums text-slate-900">
                {summary.correctionsRequested}
              </span>
            </Link>

            <Link
              to="/certificates"
              className="flex items-center justify-between rounded-xl border border-slate-100 bg-slate-50/70 p-3.5 transition hover:border-emerald-200 hover:bg-emerald-50/40"
            >
              <div className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-emerald-100 text-emerald-700">
                  <CheckCircle2 className="h-4 w-4" />
                </span>
                <div>
                  <p className="text-sm font-semibold text-slate-800">Expiring Certificates</p>
                  <p className="text-xs text-slate-500">Next 30 days</p>
                </div>
              </div>
              <span className="font-display text-lg font-bold tabular-nums text-slate-900">
                {summary.expiringCertificates}
              </span>
            </Link>
          </div>
        </div>
      </div>
    </div>
  )
}
