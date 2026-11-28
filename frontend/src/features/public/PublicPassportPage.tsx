import { useQuery } from '@tanstack/react-query'
import {
  AlertOctagon,
  Award,
  CheckCircle2,
  Leaf,
  MapPin,
  ShieldCheck,
} from 'lucide-react'
import { useParams } from 'react-router-dom'
import { apiRequest } from '../../api/client'
import type { PublicPassport } from '../../api/types'

export function PublicPassportPage() {
  const { code } = useParams<{ code: string }>()

  const { data: passport, isLoading, isError } = useQuery({
    queryKey: ['public-passport', code],
    queryFn: () =>
      apiRequest<PublicPassport>(`/api/public/passports/${code}`, {
        skipAuthRefresh: true,
      }),
    enabled: !!code,
    retry: false,
  })

  if (isLoading) {
    return (
      <div className="mx-auto max-w-md px-4 py-10">
        <div className="h-96 animate-pulse rounded-3xl bg-white shadow-sm" />
      </div>
    )
  }

  if (isError || !passport) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-slate-50 px-4">
        <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-8 text-center shadow-sm">
          <AlertOctagon className="mx-auto h-10 w-10 text-rose-500" />
          <h1 className="mt-3 font-display text-xl font-bold text-slate-900">
            Passport Not Available
          </h1>
          <p className="mt-2 text-sm text-slate-500">
            No published Digital Product Passport was found for code{' '}
            <span className="font-mono font-semibold text-slate-700">{code}</span>.
          </p>
        </div>
      </div>
    )
  }

  return (
    <div className="min-h-screen bg-slate-100 py-6 sm:py-10">
      <div className="mx-auto max-w-md space-y-4 px-4">
        {/* Top Branding */}
        <div className="flex items-center justify-between px-1">
          <div className="flex items-center gap-2">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-[#0F2922] text-emerald-400">
              <Leaf className="h-4 w-4" />
            </div>
            <span className="font-display text-lg font-bold text-[#0F2922]">TracePass</span>
          </div>
          <span className="rounded-full bg-white px-3 py-1 font-mono text-xs font-semibold text-slate-600 shadow-2xs">
            {passport.passportCode}
          </span>
        </div>

        {/* Recall Banner or Verified Banner */}
        {passport.isRecalled ? (
          <div className="rounded-2xl border border-rose-300 bg-rose-600 p-5 text-white shadow-sm">
            <div className="flex items-center gap-3">
              <AlertOctagon className="h-8 w-8 shrink-0" />
              <div>
                <h1 className="font-display text-lg font-bold">Product Recall Notice</h1>
                <p className="text-xs text-rose-100">{passport.recallReason}</p>
              </div>
            </div>
          </div>
        ) : (
          <div className="rounded-2xl bg-[#059669] p-5 text-white shadow-sm">
            <div className="flex items-center gap-3">
              <CheckCircle2 className="h-8 w-8 shrink-0 text-emerald-100" />
              <div>
                <h1 className="font-display text-lg font-bold">Verified Product</h1>
                <p className="text-xs text-emerald-100">
                  Verified on{' '}
                  {passport.verifiedOn
                    ? new Date(passport.verifiedOn).toLocaleDateString()
                    : '—'}
                </p>
              </div>
            </div>
          </div>
        )}

        {/* Product Identity Card */}
        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-2xs">
          <span className="text-xs font-semibold uppercase tracking-wide text-emerald-700">
            {passport.category} • {passport.styleNumber}
          </span>
          <h2 className="mt-1 font-display text-xl font-bold text-slate-900">{passport.name}</h2>
          <p className="text-sm text-slate-500">Brand: {passport.brand}</p>
          {passport.description && (
            <p className="mt-2.5 text-xs leading-relaxed text-slate-600">{passport.description}</p>
          )}
          <div className="mt-4 flex items-center gap-2 rounded-xl bg-slate-50 px-3 py-2 text-xs text-slate-600">
            <MapPin className="h-4 w-4 text-emerald-600" />
            <span>
              Manufactured by <strong>{passport.manufacturerName}</strong> (
              {passport.manufacturerCountry})
            </span>
          </div>
        </div>

        {/* Fibre Composition */}
        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-2xs">
          <h3 className="font-display text-sm font-bold uppercase tracking-wide text-slate-500">
            Fibre &amp; Material Composition
          </h3>
          <div className="mt-3 space-y-3">
            {passport.composition.map((item, idx) => (
              <div key={idx}>
                <div className="flex justify-between text-xs font-semibold text-slate-800">
                  <span>
                    {item.materialName} ({item.originCountry})
                  </span>
                  <span className="text-emerald-700">{item.percentage}%</span>
                </div>
                <div className="mt-1.5 h-2 overflow-hidden rounded-full bg-slate-100">
                  <div
                    className="h-full rounded-full bg-[#059669]"
                    style={{ width: `${Math.min(100, item.percentage)}%` }}
                  />
                </div>
              </div>
            ))}
          </div>
        </div>

        {/* Certifications */}
        {passport.certifications.length > 0 && (
          <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-2xs">
            <h3 className="font-display text-sm font-bold uppercase tracking-wide text-slate-500">
              Verified Certifications
            </h3>
            <div className="mt-3 grid grid-cols-2 gap-2.5">
              {passport.certifications.map((cert, idx) => (
                <div
                  key={idx}
                  className="rounded-xl border border-emerald-200 bg-emerald-50/50 p-3 text-xs"
                >
                  <div className="flex items-center gap-1.5 font-bold text-emerald-800">
                    <Award className="h-4 w-4" />
                    <span>{cert.certType}</span>
                  </div>
                  <p className="mt-1 text-[11px] text-slate-600">{cert.issuer}</p>
                  <p className="mt-0.5 text-[11px] font-semibold text-emerald-700">
                    {cert.validityStatus}
                  </p>
                </div>
              ))}
            </div>
          </div>
        )}

        {/* Supply Chain Journey */}
        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-2xs">
          <h3 className="font-display text-sm font-bold uppercase tracking-wide text-slate-500">
            Supply Chain Journey
          </h3>
          <div className="mt-4 space-y-3.5 border-l-2 border-emerald-200 pl-4">
            {passport.supplyChainJourney.length === 0 ? (
              <p className="text-xs text-slate-500">Verified origin: {passport.manufacturerCountry}</p>
            ) : (
              passport.supplyChainJourney.map((step, idx) => (
                <div key={idx} className="relative">
                  <span className="absolute -left-[23px] top-0.5 flex h-3.5 w-3.5 items-center justify-center rounded-full bg-emerald-600 ring-4 ring-white" />
                  <p className="text-xs font-bold text-slate-900">
                    {step.stage} — {step.location}
                  </p>
                  <p className="text-[11px] text-slate-500">
                    {new Date(step.eventDate).toLocaleDateString()}
                  </p>
                </div>
              ))
            )}
          </div>
        </div>

        {/* Sustainability Footer */}
        <div className="rounded-2xl border border-emerald-200 bg-emerald-50 p-5 text-center">
          <div className="inline-flex items-center gap-1.5 text-sm font-bold text-emerald-900">
            <ShieldCheck className="h-4 w-4 text-emerald-600" />
            <span>A Sustainable Choice</span>
          </div>
          <p className="mt-1 text-xs text-emerald-800">Together for a greener planet</p>
          {passport.sustainability?.carbonKgPerUnit != null && (
            <p className="mt-2 text-xs font-semibold text-emerald-700">
              Carbon Footprint: {passport.sustainability.carbonKgPerUnit} kg CO2e/unit
            </p>
          )}
        </div>
      </div>
    </div>
  )
}
