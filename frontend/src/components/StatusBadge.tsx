type BadgeVariant = 'emerald' | 'amber' | 'rose' | 'slate' | 'sky' | 'indigo'

const VARIANT_CLASSES: Record<BadgeVariant, string> = {
  emerald: 'bg-emerald-50 text-emerald-700 ring-1 ring-inset ring-emerald-600/20',
  amber: 'bg-amber-50 text-amber-700 ring-1 ring-inset ring-amber-600/20',
  rose: 'bg-rose-50 text-rose-700 ring-1 ring-inset ring-rose-600/20',
  slate: 'bg-slate-100 text-slate-700 ring-1 ring-inset ring-slate-500/20',
  sky: 'bg-sky-50 text-sky-700 ring-1 ring-inset ring-sky-600/20',
  indigo: 'bg-indigo-50 text-indigo-700 ring-1 ring-inset ring-indigo-600/20',
}

const DOT_CLASSES: Record<BadgeVariant, string> = {
  emerald: 'bg-emerald-500',
  amber: 'bg-amber-500',
  rose: 'bg-rose-500',
  slate: 'bg-slate-400',
  sky: 'bg-sky-500',
  indigo: 'bg-indigo-500',
}

function resolveVariant(status: string): BadgeVariant {
  switch (status) {
    case 'Compliant':
    case 'Verified':
    case 'Approved':
    case 'Published':
    case 'Pass':
    case 'Received':
    case 'Resolved':
    case 'Closed':
    case 'Active':
    case 'Valid':
      return 'emerald'
    case 'Warning':
    case 'ExpiringSoon':
    case 'CorrectionsRequested':
    case 'Pending':
    case 'Investigating':
    case 'InTransit':
    case 'Delayed':
      return 'amber'
    case 'NonCompliant':
    case 'Fail':
    case 'Rejected':
    case 'Expired':
    case 'Open':
    case 'Critical':
    case 'High':
    case 'Cancelled':
      return 'rose'
    case 'Submitted':
      return 'sky'
    case 'UnderReview':
      return 'indigo'
    default:
      return 'slate'
  }
}

export function StatusBadge({
  status,
  label,
  showDot = true,
}: {
  status: string
  label?: string
  showDot?: boolean
}) {
  const variant = resolveVariant(status)
  const text = label ?? status.replace(/([a-z])([A-Z])/g, '$1 $2')

  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium ${VARIANT_CLASSES[variant]}`}
    >
      {showDot && <span className={`h-1.5 w-1.5 rounded-full ${DOT_CLASSES[variant]}`} />}
      {text}
    </span>
  )
}
