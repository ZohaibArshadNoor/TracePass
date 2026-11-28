import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { ArrowLeft, ArrowRight, Check, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { ApiError, apiRequest } from '../../api/client'
import type {
  ClaimType,
  Material,
  Organization,
  PagedResult,
  ProductDetail,
  SupplierProfile,
} from '../../api/types'
import { useAuth } from '../../app/useAuth'

const CLAIM_TYPES: ClaimType[] = [
  'OrganicCotton',
  'RecycledContent',
  'RestrictedSubstancesFree',
  'BetterCotton',
  'SocialCompliance',
  'Other',
]

export function CreatePassportWizardPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [step, setStep] = useState(1)
  const [error, setError] = useState<string | null>(null)
  const [createdProductId, setCreatedProductId] = useState<string | null>(null)

  const [identity, setIdentity] = useState({
    styleNumber: '',
    name: '',
    category: 'Knitwear',
    brand: '',
    description: '',
    manufacturerOrgId: user?.organizationId ?? '',
  })

  const [composition, setComposition] = useState<
    { materialId: string; supplierOrgId: string; percentage: number; notes: string }[]
  >([])

  const [claims, setClaims] = useState<{ claimType: ClaimType; description: string }[]>([
    { claimType: 'OrganicCotton', description: '100% GOTS certified organic cotton' },
  ])

  const [sustainability, setSustainability] = useState({
    recycledContentPercent: '',
    carbonKgPerUnit: '',
    recyclabilityNotes: '',
  })

  const [batch, setBatch] = useState({
    batchNo: 'B-2026-001',
    productionOrderNo: 'PO-1001',
    manufactureDate: new Date().toISOString().slice(0, 10),
    productionLocation: 'Karachi, Pakistan',
    quantity: 5000,
  })

  const { data: materialsData } = useQuery({
    queryKey: ['materials', 'all'],
    queryFn: () => apiRequest<PagedResult<Material>>('/api/materials?pageSize=200'),
  })

  const { data: suppliersData } = useQuery({
    queryKey: ['suppliers', 'all'],
    queryFn: () => apiRequest<PagedResult<SupplierProfile>>('/api/suppliers?pageSize=200'),
  })

  const { data: orgsData } = useQuery({
    queryKey: ['organizations', 'manufacturers'],
    queryFn: () => apiRequest<Organization[]>('/api/organizations'),
    enabled: user?.role === 'Administrator',
  })

  const materials = materialsData?.items ?? []
  const suppliers = suppliersData?.items ?? []
  const manufacturers = (orgsData ?? []).filter((o) => o.type === 'Manufacturer')

  const fibreSum = composition.reduce((acc, row) => {
    const mat = materials.find((m) => m.id === row.materialId)
    return mat?.category === 'Fibre' ? acc + Number(row.percentage || 0) : acc
  }, 0)

  const step1Save = useMutation({
    mutationFn: () =>
      apiRequest<ProductDetail>('/api/products', {
        method: 'POST',
        body: JSON.stringify({
          ...identity,
          manufacturerOrgId: identity.manufacturerOrgId || null,
        }),
      }),
    onSuccess: (prod) => {
      setCreatedProductId(prod.id)
      setError(null)
      if (composition.length === 0 && materials.length > 0 && suppliers.length > 0) {
        const firstFibre = materials.find((m) => m.category === 'Fibre') ?? materials[0]
        setComposition([
          {
            materialId: firstFibre.id,
            supplierOrgId: suppliers[0].organizationId,
            percentage: 100,
            notes: '',
          },
        ])
      }
      setStep(2)
    },
    onError: (err) => setError(err instanceof ApiError ? err.message : 'Failed to create passport.'),
  })

  const step2Save = useMutation({
    mutationFn: () =>
      apiRequest<ProductDetail>(`/api/products/${createdProductId}/materials`, {
        method: 'PUT',
        body: JSON.stringify({ items: composition }),
      }),
    onSuccess: () => {
      setError(null)
      setStep(3)
    },
    onError: (err) => setError(err instanceof ApiError ? err.message : 'Failed to save composition.'),
  })

  const step3Save = useMutation({
    mutationFn: async () => {
      await apiRequest(`/api/products/${createdProductId}/claims`, {
        method: 'PUT',
        body: JSON.stringify({ claims }),
      })
      await apiRequest(`/api/products/${createdProductId}/sustainability`, {
        method: 'PUT',
        body: JSON.stringify({
          recycledContentPercent: sustainability.recycledContentPercent
            ? Number(sustainability.recycledContentPercent)
            : null,
          carbonKgPerUnit: sustainability.carbonKgPerUnit
            ? Number(sustainability.carbonKgPerUnit)
            : null,
          recyclabilityNotes: sustainability.recyclabilityNotes || null,
        }),
      })
    },
    onSuccess: () => {
      setError(null)
      setStep(4)
    },
    onError: (err) => setError(err instanceof ApiError ? err.message : 'Failed to save claims.'),
  })

  const step4Save = useMutation({
    mutationFn: async () => {
      await apiRequest(`/api/products/${createdProductId}/batches`, {
        method: 'POST',
        body: JSON.stringify({
          ...batch,
          manufactureDate: new Date(batch.manufactureDate).toISOString(),
        }),
      })
    },
    onSuccess: () => {
      navigate(`/passports/${createdProductId}`)
    },
    onError: (err) => setError(err instanceof ApiError ? err.message : 'Failed to save batch.'),
  })

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">
            Create Product Passport
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Complete each stage to prepare your Digital Product Passport for compliance review
          </p>
        </div>
      </div>

      {/* Stepper matching Reference UI */}
      <div className="flex items-center justify-between rounded-xl border border-slate-200 bg-white px-6 py-4">
        {[
          { n: 1, label: 'Product Identity' },
          { n: 2, label: 'Composition' },
          { n: 3, label: 'Claims & Impact' },
          { n: 4, label: 'Batches' },
        ].map((s) => {
          const active = step === s.n
          const done = step > s.n
          return (
            <div key={s.n} className="flex items-center gap-2.5">
              <span
                className={`flex h-7 w-7 items-center justify-center rounded-full text-xs font-bold ${
                  done || active
                    ? 'bg-[#059669] text-white'
                    : 'bg-slate-100 text-slate-500'
                }`}
              >
                {done ? <Check className="h-4 w-4" /> : s.n}
              </span>
              <span
                className={`hidden text-sm font-semibold sm:inline ${
                  active ? 'text-slate-900' : 'text-slate-400'
                }`}
              >
                {s.label}
              </span>
            </div>
          )
        })}
      </div>

      {error && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}

      <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-xs">
        {step === 1 && (
          <form
            onSubmit={(e) => {
              e.preventDefault()
              step1Save.mutate()
            }}
            className="space-y-4"
          >
            <h3 className="font-display text-lg font-bold text-slate-900">1. Product Identity</h3>
            <div className="grid gap-4 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">
                  Style Number *
                </label>
                <input
                  required
                  placeholder="GW-2025-001"
                  value={identity.styleNumber}
                  onChange={(e) => setIdentity({ ...identity, styleNumber: e.target.value })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">
                  Product Name *
                </label>
                <input
                  required
                  placeholder="Organic Cotton Polo Shirt"
                  value={identity.name}
                  onChange={(e) => setIdentity({ ...identity, name: e.target.value })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Category *</label>
                <input
                  required
                  value={identity.category}
                  onChange={(e) => setIdentity({ ...identity, category: e.target.value })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Brand *</label>
                <input
                  required
                  placeholder="GreenWear"
                  value={identity.brand}
                  onChange={(e) => setIdentity({ ...identity, brand: e.target.value })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
              </div>
            </div>

            {user?.role === 'Administrator' && (
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">
                  Manufacturer Organization *
                </label>
                <select
                  required
                  value={identity.manufacturerOrgId}
                  onChange={(e) =>
                    setIdentity({ ...identity, manufacturerOrgId: e.target.value })
                  }
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                >
                  <option value="">Select Manufacturer...</option>
                  {manufacturers.map((m) => (
                    <option key={m.id} value={m.id}>
                      {m.name}
                    </option>
                  ))}
                </select>
              </div>
            )}

            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Description</label>
              <textarea
                rows={3}
                placeholder="Premium organic cotton polo shirt for EU sustainable apparel export."
                value={identity.description}
                onChange={(e) => setIdentity({ ...identity, description: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
            </div>

            <div className="flex justify-between pt-4">
              <button
                type="button"
                onClick={() => navigate('/passports')}
                className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={step1Save.isPending}
                className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-5 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
              >
                {step1Save.isPending ? 'Saving...' : 'Next: Composition'}
                <ArrowRight className="h-4 w-4" />
              </button>
            </div>
          </form>
        )}

        {step === 2 && (
          <div className="space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="font-display text-lg font-bold text-slate-900">
                2. Material Composition
              </h3>
              <span
                className={`rounded-full px-3 py-1 text-xs font-semibold ${
                  fibreSum === 100
                    ? 'bg-emerald-50 text-emerald-700'
                    : 'bg-amber-50 text-amber-700'
                }`}
              >
                Fibre Total: {fibreSum}% (Must equal 100%)
              </span>
            </div>

            {composition.map((row, idx) => (
              <div
                key={idx}
                className="grid items-center gap-3 rounded-xl border border-slate-200 bg-slate-50/50 p-3 sm:grid-cols-12"
              >
                <select
                  value={row.materialId}
                  onChange={(e) => {
                    const copy = [...composition]
                    copy[idx].materialId = e.target.value
                    setComposition(copy)
                  }}
                  className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm sm:col-span-5"
                >
                  {materials.map((m) => (
                    <option key={m.id} value={m.id}>
                      {m.name} ({m.category})
                    </option>
                  ))}
                </select>
                <select
                  value={row.supplierOrgId}
                  onChange={(e) => {
                    const copy = [...composition]
                    copy[idx].supplierOrgId = e.target.value
                    setComposition(copy)
                  }}
                  className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm sm:col-span-4"
                >
                  {suppliers.map((s) => (
                    <option key={s.organizationId} value={s.organizationId}>
                      {s.organizationName}
                    </option>
                  ))}
                </select>
                <input
                  type="number"
                  min={1}
                  max={100}
                  step="0.5"
                  value={row.percentage}
                  onChange={(e) => {
                    const copy = [...composition]
                    copy[idx].percentage = Number(e.target.value)
                    setComposition(copy)
                  }}
                  className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm sm:col-span-2"
                />
                <button
                  type="button"
                  onClick={() => setComposition(composition.filter((_, i) => i !== idx))}
                  className="flex justify-center text-slate-400 hover:text-rose-600 sm:col-span-1"
                >
                  <Trash2 className="h-4 w-4" />
                </button>
              </div>
            ))}

            <button
              type="button"
              onClick={() => {
                if (materials.length && suppliers.length) {
                  setComposition([
                    ...composition,
                    {
                      materialId: materials[0].id,
                      supplierOrgId: suppliers[0].organizationId,
                      percentage: 0,
                      notes: '',
                    },
                  ])
                }
              }}
              className="inline-flex items-center gap-1.5 text-sm font-semibold text-emerald-700 hover:text-emerald-800"
            >
              <Plus className="h-4 w-4" />
              Add Material Row
            </button>

            <div className="flex justify-end gap-3 pt-4">
              <button
                type="button"
                onClick={() => step2Save.mutate()}
                disabled={step2Save.isPending}
                className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-5 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
              >
                {step2Save.isPending ? 'Saving...' : 'Next: Claims & Impact'}
                <ArrowRight className="h-4 w-4" />
              </button>
            </div>
          </div>
        )}

        {step === 3 && (
          <div className="space-y-5">
            <h3 className="font-display text-lg font-bold text-slate-900">
              3. Claims &amp; Sustainability Info
            </h3>
            {claims.map((c, idx) => (
              <div key={idx} className="grid gap-3 sm:grid-cols-12">
                <select
                  value={c.claimType}
                  onChange={(e) => {
                    const copy = [...claims]
                    copy[idx].claimType = e.target.value as ClaimType
                    setClaims(copy)
                  }}
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm sm:col-span-4"
                >
                  {CLAIM_TYPES.map((t) => (
                    <option key={t} value={t}>
                      {t}
                    </option>
                  ))}
                </select>
                <input
                  value={c.description}
                  onChange={(e) => {
                    const copy = [...claims]
                    copy[idx].description = e.target.value
                    setClaims(copy)
                  }}
                  placeholder="Claim description"
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm sm:col-span-7"
                />
                <button
                  type="button"
                  onClick={() => setClaims(claims.filter((_, i) => i !== idx))}
                  className="flex items-center justify-center text-slate-400 hover:text-rose-600 sm:col-span-1"
                >
                  <Trash2 className="h-4 w-4" />
                </button>
              </div>
            ))}
            <button
              type="button"
              onClick={() =>
                setClaims([...claims, { claimType: 'RestrictedSubstancesFree', description: '' }])
              }
              className="inline-flex items-center gap-1.5 text-sm font-semibold text-emerald-700"
            >
              <Plus className="h-4 w-4" />
              Add Claim
            </button>

            <div className="grid gap-4 border-t border-slate-100 pt-4 sm:grid-cols-2">
              <input
                type="number"
                step="0.1"
                placeholder="Recycled Content %"
                value={sustainability.recycledContentPercent}
                onChange={(e) =>
                  setSustainability({ ...sustainability, recycledContentPercent: e.target.value })
                }
                className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                type="number"
                step="0.01"
                placeholder="Carbon kg CO2e / unit"
                value={sustainability.carbonKgPerUnit}
                onChange={(e) =>
                  setSustainability({ ...sustainability, carbonKgPerUnit: e.target.value })
                }
                className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
            </div>
            <input
              placeholder="Recyclability & care notes"
              value={sustainability.recyclabilityNotes}
              onChange={(e) =>
                setSustainability({ ...sustainability, recyclabilityNotes: e.target.value })
              }
              className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
            />

            <div className="flex justify-between pt-4">
              <button
                type="button"
                onClick={() => setStep(2)}
                className="inline-flex items-center gap-1.5 rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
              >
                <ArrowLeft className="h-4 w-4" /> Back
              </button>
              <button
                type="button"
                onClick={() => step3Save.mutate()}
                disabled={step3Save.isPending}
                className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-5 py-2 text-sm font-semibold text-white"
              >
                {step3Save.isPending ? 'Saving...' : 'Next: Initial Batch'}
                <ArrowRight className="h-4 w-4" />
              </button>
            </div>
          </div>
        )}

        {step === 4 && (
          <form
            onSubmit={(e) => {
              e.preventDefault()
              step4Save.mutate()
            }}
            className="space-y-4"
          >
            <h3 className="font-display text-lg font-bold text-slate-900">4. Initial Batch</h3>
            <div className="grid gap-4 sm:grid-cols-2">
              <input
                required
                placeholder="Batch Number"
                value={batch.batchNo}
                onChange={(e) => setBatch({ ...batch, batchNo: e.target.value })}
                className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                placeholder="Production Order No"
                value={batch.productionOrderNo}
                onChange={(e) => setBatch({ ...batch, productionOrderNo: e.target.value })}
                className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                type="date"
                required
                value={batch.manufactureDate}
                onChange={(e) => setBatch({ ...batch, manufactureDate: e.target.value })}
                className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                required
                placeholder="Production Location"
                value={batch.productionLocation}
                onChange={(e) => setBatch({ ...batch, productionLocation: e.target.value })}
                className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                type="number"
                required
                min={1}
                placeholder="Quantity"
                value={batch.quantity}
                onChange={(e) => setBatch({ ...batch, quantity: Number(e.target.value) })}
                className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
            </div>
            <div className="flex justify-between pt-4">
              <button
                type="button"
                onClick={() => navigate(`/passports/${createdProductId}`)}
                className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
              >
                Skip Batch &amp; Finish
              </button>
              <button
                type="submit"
                disabled={step4Save.isPending}
                className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-5 py-2 text-sm font-semibold text-white"
              >
                <Check className="h-4 w-4" />
                {step4Save.isPending ? 'Finishing...' : 'Save & Open Passport'}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  )
}
