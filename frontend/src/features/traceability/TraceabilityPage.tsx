import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Check, GitBranch, Plus, Truck } from 'lucide-react'
import { apiRequest } from '../../api/client'
import type {
  Organization,
  PagedResult,
  ProductSummary,
  ShipmentStatus,
  SupplyChainEventType,
  TimelineEntry,
} from '../../api/types'
import { StatusBadge } from '../../components/StatusBadge'

const EVENT_TYPES: SupplyChainEventType[] = [
  'FibreSourced',
  'Spinning',
  'Weaving',
  'Knitting',
  'Dyeing',
  'Cutting',
  'Stitching',
  'Finishing',
  'QualityInspection',
  'Packing',
  'Dispatched',
  'Received',
]

interface ShipmentItem {
  id: string
  productId: string
  productName: string
  passportCode: string
  fromOrgName: string
  toOrgName: string
  shippedDate: string
  receivedDate?: string | null
  quantity: number
  status: ShipmentStatus
  referenceNo?: string | null
}

export function TraceabilityPage() {
  const queryClient = useQueryClient()
  const [selectedProductId, setSelectedProductId] = useState('')
  const [showEventModal, setShowEventModal] = useState(false)
  const [showShipmentModal, setShowShipmentModal] = useState(false)

  const [eventForm, setEventForm] = useState({
    productId: '',
    eventType: 'Spinning' as SupplyChainEventType,
    eventDate: new Date().toISOString().slice(0, 16),
    location: 'Faisalabad, Pakistan',
    referenceNo: '',
    notes: '',
  })

  const [shipmentForm, setShipmentForm] = useState({
    productId: '',
    toOrgId: '',
    shippedDate: new Date().toISOString().slice(0, 16),
    quantity: 1000,
    referenceNo: '',
  })

  const { data: productsData } = useQuery({
    queryKey: ['products', 'for-traceability'],
    queryFn: () => apiRequest<PagedResult<ProductSummary>>('/api/products?pageSize=100'),
  })

  const { data: orgs = [] } = useQuery({
    queryKey: ['organizations', 'for-shipments'],
    queryFn: () => apiRequest<Organization[]>('/api/organizations'),
  })

  const activeProductId = selectedProductId || productsData?.items[0]?.id || ''

  const { data: timeline = [], isLoading: timelineLoading } = useQuery({
    queryKey: ['product', activeProductId, 'timeline'],
    queryFn: () => apiRequest<TimelineEntry[]>(`/api/products/${activeProductId}/timeline`),
    enabled: !!activeProductId,
  })

  const { data: shipmentsPage } = useQuery({
    queryKey: ['shipments', activeProductId],
    queryFn: () =>
      apiRequest<PagedResult<ShipmentItem>>(
        `/api/shipments?pageSize=20${activeProductId ? `&productId=${activeProductId}` : ''}`
      ),
  })

  const createEvent = useMutation({
    mutationFn: () =>
      apiRequest('/api/events', {
        method: 'POST',
        body: JSON.stringify({
          ...eventForm,
          productId: eventForm.productId || activeProductId,
          eventDate: new Date(eventForm.eventDate).toISOString(),
        }),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['product', activeProductId, 'timeline'] })
      setShowEventModal(false)
    },
  })

  const createShipment = useMutation({
    mutationFn: () =>
      apiRequest('/api/shipments', {
        method: 'POST',
        body: JSON.stringify({
          ...shipmentForm,
          productId: shipmentForm.productId || activeProductId,
          shippedDate: new Date(shipmentForm.shippedDate).toISOString(),
        }),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['product', activeProductId, 'timeline'] })
      queryClient.invalidateQueries({ queryKey: ['shipments'] })
      setShowShipmentModal(false)
    },
  })

  const receiveShipment = useMutation({
    mutationFn: (shipmentId: string) =>
      apiRequest(`/api/shipments/${shipmentId}/receive`, {
        method: 'POST',
        body: JSON.stringify({ receivedDate: new Date().toISOString() }),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['shipments'] })
      queryClient.invalidateQueries({ queryKey: ['product', activeProductId, 'timeline'] })
    },
  })

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">
            Supply-Chain Traceability
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Track fibre-to-garment events and inter-organization shipments chronologically
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <select
            value={activeProductId}
            onChange={(e) => setSelectedProductId(e.target.value)}
            className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700"
          >
            {productsData?.items.map((p) => (
              <option key={p.id} value={p.id}>
                {p.passportCode} — {p.name}
              </option>
            ))}
          </select>
          <button
            type="button"
            onClick={() => setShowShipmentModal(true)}
            className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3.5 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            <Truck className="h-4 w-4" />
            Record Shipment
          </button>
          <button
            type="button"
            onClick={() => setShowEventModal(true)}
            className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
          >
            <Plus className="h-4 w-4" />
            Add Event
          </button>
        </div>
      </div>

      <div className="grid gap-6 lg:grid-cols-12">
        {/* Chronological Timeline */}
        <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-xs lg:col-span-7">
          <h3 className="font-display text-base font-bold text-slate-900">
            Merged Chronological Journey
          </h3>
          <div className="mt-5 space-y-4">
            {timelineLoading ? (
              <p className="text-sm text-slate-400">Loading timeline...</p>
            ) : timeline.length === 0 ? (
              <p className="text-sm text-slate-500">No events recorded for this product yet.</p>
            ) : (
              timeline.map((item) => (
                <div key={`${item.entryKind}-${item.sourceId}`} className="flex gap-3.5">
                  <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-emerald-50 text-emerald-600 ring-1 ring-emerald-200">
                    {item.entryKind === 'Shipment' ? (
                      <Truck className="h-4 w-4" />
                    ) : (
                      <GitBranch className="h-4 w-4" />
                    )}
                  </div>
                  <div className="flex-1 rounded-xl border border-slate-100 bg-slate-50/70 p-3.5">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <span className="font-semibold text-slate-900">{item.title}</span>
                      <span className="text-xs text-slate-400">
                        {new Date(item.timestamp).toLocaleString()}
                      </span>
                    </div>
                    <p className="mt-1 text-xs text-slate-600">
                      {item.organizationName}
                      {item.location ? ` • ${item.location}` : ''}
                      {item.quantity ? ` • ${item.quantity.toLocaleString()} units` : ''}
                    </p>
                    {item.notes && <p className="mt-1 text-xs text-slate-500">{item.notes}</p>}
                  </div>
                </div>
              ))
            )}
          </div>
        </div>

        {/* Shipments Card */}
        <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-xs lg:col-span-5">
          <h3 className="font-display text-base font-bold text-slate-900">Shipments</h3>
          <div className="mt-4 space-y-3">
            {shipmentsPage?.items.length ? (
              shipmentsPage.items.map((s) => (
                <div key={s.id} className="rounded-xl border border-slate-200 p-4 text-sm">
                  <div className="flex items-center justify-between">
                    <span className="font-semibold text-slate-900">
                      {s.fromOrgName} → {s.toOrgName}
                    </span>
                    <StatusBadge status={s.status} />
                  </div>
                  <p className="mt-1 text-xs text-slate-500">
                    {s.quantity.toLocaleString()} units • Shipped{' '}
                    {new Date(s.shippedDate).toLocaleDateString()}
                  </p>
                  {s.status === 'InTransit' && (
                    <button
                      type="button"
                      onClick={() => receiveShipment.mutate(s.id)}
                      className="mt-2.5 inline-flex items-center gap-1 rounded-lg bg-emerald-50 px-2.5 py-1 text-xs font-semibold text-emerald-700 hover:bg-emerald-100"
                    >
                      <Check className="h-3.5 w-3.5" />
                      Mark Received
                    </button>
                  )}
                </div>
              ))
            ) : (
              <p className="text-sm text-slate-500">No shipments recorded yet.</p>
            )}
          </div>
        </div>
      </div>

      {/* Add Event Modal */}
      {showEventModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">
              Add Supply-Chain Event
            </h3>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                createEvent.mutate()
              }}
              className="mt-4 space-y-3.5"
            >
              <select
                value={eventForm.eventType}
                onChange={(e) =>
                  setEventForm({
                    ...eventForm,
                    eventType: e.target.value as SupplyChainEventType,
                  })
                }
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                {EVENT_TYPES.map((t) => (
                  <option key={t} value={t}>
                    {t}
                  </option>
                ))}
              </select>
              <input
                type="datetime-local"
                required
                value={eventForm.eventDate}
                onChange={(e) => setEventForm({ ...eventForm, eventDate: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                required
                placeholder="Location (e.g., Multan, Pakistan)"
                value={eventForm.location}
                onChange={(e) => setEventForm({ ...eventForm, location: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                placeholder="Reference No"
                value={eventForm.referenceNo}
                onChange={(e) => setEventForm({ ...eventForm, referenceNo: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowEventModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white"
                >
                  Save Event
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Add Shipment Modal */}
      {showShipmentModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Record Shipment</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                createShipment.mutate()
              }}
              className="mt-4 space-y-3.5"
            >
              <select
                required
                value={shipmentForm.toOrgId}
                onChange={(e) => setShipmentForm({ ...shipmentForm, toOrgId: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              >
                <option value="">Select Destination Organization...</option>
                {orgs.map((o) => (
                  <option key={o.id} value={o.id}>
                    {o.name} ({o.type})
                  </option>
                ))}
              </select>
              <input
                type="datetime-local"
                required
                value={shipmentForm.shippedDate}
                onChange={(e) => setShipmentForm({ ...shipmentForm, shippedDate: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <input
                type="number"
                min={1}
                required
                placeholder="Quantity"
                value={shipmentForm.quantity}
                onChange={(e) =>
                  setShipmentForm({ ...shipmentForm, quantity: Number(e.target.value) })
                }
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowShipmentModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white"
                >
                  Create Shipment
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  )
}
