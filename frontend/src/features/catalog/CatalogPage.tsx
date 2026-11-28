import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Plus, Star } from 'lucide-react'
import { apiRequest } from '../../api/client'
import type { Material, MaterialCategory, PagedResult, SupplierProfile } from '../../api/types'
import { useAuth } from '../../app/useAuth'
import { DataTable, type Column } from '../../components/DataTable'
import { StatusBadge } from '../../components/StatusBadge'

const CATEGORIES: MaterialCategory[] = ['Fibre', 'Yarn', 'Fabric', 'Dye', 'Trim', 'Packaging']

export function CatalogPage() {
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const [tab, setTab] = useState<'materials' | 'suppliers'>('materials')
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [categoryFilter, setCategoryFilter] = useState('')
  const [showMaterialModal, setShowMaterialModal] = useState(false)
  const [matForm, setMatForm] = useState({
    name: '',
    category: 'Fibre' as MaterialCategory,
    originCountry: 'Pakistan',
    notes: '',
  })

  const isAdmin = user?.role === 'Administrator'

  const { data: materialsPage, isLoading: matsLoading } = useQuery({
    queryKey: ['materials', page, search, categoryFilter],
    queryFn: () => {
      const params = new URLSearchParams({
        pageNumber: String(page),
        pageSize: '10',
      })
      if (search) params.set('searchTerm', search)
      if (categoryFilter) params.set('category', categoryFilter)
      return apiRequest<PagedResult<Material>>(`/api/materials?${params.toString()}`)
    },
    enabled: tab === 'materials',
  })

  const { data: suppliersPage, isLoading: supLoading } = useQuery({
    queryKey: ['suppliers', page, search],
    queryFn: () => {
      const params = new URLSearchParams({
        pageNumber: String(page),
        pageSize: '10',
      })
      if (search) params.set('searchTerm', search)
      return apiRequest<PagedResult<SupplierProfile>>(`/api/suppliers?${params.toString()}`)
    },
    enabled: tab === 'suppliers',
  })

  const createMaterial = useMutation({
    mutationFn: () =>
      apiRequest<Material>('/api/materials', {
        method: 'POST',
        body: JSON.stringify(matForm),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['materials'] })
      setShowMaterialModal(false)
      setMatForm({ name: '', category: 'Fibre', originCountry: 'Pakistan', notes: '' })
    },
  })

  const materialCols: Column<Material>[] = [
    {
      key: 'name',
      header: 'Material',
      render: (m) => (
        <div>
          <p className="font-semibold text-slate-900">{m.name}</p>
          {m.notes && <p className="text-xs text-slate-500">{m.notes}</p>}
        </div>
      ),
    },
    {
      key: 'category',
      header: 'Category',
      render: (m) => <StatusBadge status={m.category} showDot={false} />,
    },
    { key: 'origin', header: 'Origin Country', render: (m) => m.originCountry },
    {
      key: 'status',
      header: 'Status',
      render: (m) => (
        <StatusBadge status={m.isActive ? 'Active' : 'Draft'} label={m.isActive ? 'Active' : 'Inactive'} />
      ),
    },
  ]

  const supplierCols: Column<SupplierProfile>[] = [
    {
      key: 'name',
      header: 'Supplier',
      render: (s) => (
        <div>
          <p className="font-semibold text-slate-900">{s.organizationName}</p>
          <p className="text-xs text-slate-500">{s.contactEmail ?? s.registrationNumber}</p>
        </div>
      ),
    },
    { key: 'country', header: 'Country', render: (s) => s.country },
    {
      key: 'categories',
      header: 'Supported Categories',
      render: (s) => (
        <div className="flex flex-wrap gap-1">
          {s.supportedCategories.map((c) => (
            <span
              key={c}
              className="rounded-md bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-700"
            >
              {c}
            </span>
          ))}
        </div>
      ),
    },
    {
      key: 'rating',
      header: 'Rating',
      render: (s) => (
        <span className="inline-flex items-center gap-1 font-medium text-slate-800">
          <Star className="h-3.5 w-3.5 fill-amber-400 text-amber-400" />
          {s.rating.toFixed(1)}
        </span>
      ),
    },
    {
      key: 'verified',
      header: 'Verification',
      render: (s) => <StatusBadge status={s.isVerified ? 'Verified' : 'Pending'} />,
    },
  ]

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">
            Materials &amp; Suppliers
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Master catalog of textile fibres, yarns, dyes, trims, and verified tier suppliers
          </p>
        </div>
        {isAdmin && tab === 'materials' && (
          <button
            type="button"
            onClick={() => setShowMaterialModal(true)}
            className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
          >
            <Plus className="h-4 w-4" />
            Add Material
          </button>
        )}
      </div>

      <div className="flex gap-3 border-b border-slate-200">
        <button
          type="button"
          onClick={() => {
            setTab('materials')
            setPage(1)
          }}
          className={`border-b-2 px-1 pb-3 text-sm font-semibold transition ${
            tab === 'materials'
              ? 'border-emerald-600 text-emerald-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Materials Catalog
        </button>
        <button
          type="button"
          onClick={() => {
            setTab('suppliers')
            setPage(1)
          }}
          className={`border-b-2 px-1 pb-3 text-sm font-semibold transition ${
            tab === 'suppliers'
              ? 'border-emerald-600 text-emerald-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Suppliers Directory
        </button>
      </div>

      {tab === 'materials' ? (
        <DataTable
          columns={materialCols}
          items={materialsPage?.items ?? []}
          keyExtractor={(m) => m.id}
          totalCount={materialsPage?.totalCount ?? 0}
          pageNumber={materialsPage?.pageNumber ?? 1}
          pageSize={materialsPage?.pageSize ?? 10}
          totalPages={materialsPage?.totalPages ?? 1}
          onPageChange={setPage}
          searchValue={search}
          onSearchChange={(val) => {
            setSearch(val)
            setPage(1)
          }}
          searchPlaceholder="Search materials..."
          isLoading={matsLoading}
          toolbarExtra={
            <select
              value={categoryFilter}
              onChange={(e) => {
                setCategoryFilter(e.target.value)
                setPage(1)
              }}
              className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700"
            >
              <option value="">All Categories</option>
              {CATEGORIES.map((c) => (
                <option key={c} value={c}>
                  {c}
                </option>
              ))}
            </select>
          }
        />
      ) : (
        <DataTable
          columns={supplierCols}
          items={suppliersPage?.items ?? []}
          keyExtractor={(s) => s.organizationId}
          totalCount={suppliersPage?.totalCount ?? 0}
          pageNumber={suppliersPage?.pageNumber ?? 1}
          pageSize={suppliersPage?.pageSize ?? 10}
          totalPages={suppliersPage?.totalPages ?? 1}
          onPageChange={setPage}
          searchValue={search}
          onSearchChange={(val) => {
            setSearch(val)
            setPage(1)
          }}
          searchPlaceholder="Search suppliers..."
          isLoading={supLoading}
        />
      )}

      {showMaterialModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Add Material</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault()
                createMaterial.mutate()
              }}
              className="mt-4 space-y-3.5"
            >
              <input
                required
                placeholder="Material Name"
                value={matForm.name}
                onChange={(e) => setMatForm({ ...matForm, name: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="grid grid-cols-2 gap-3">
                <select
                  value={matForm.category}
                  onChange={(e) =>
                    setMatForm({ ...matForm, category: e.target.value as MaterialCategory })
                  }
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                >
                  {CATEGORIES.map((c) => (
                    <option key={c} value={c}>
                      {c}
                    </option>
                  ))}
                </select>
                <input
                  required
                  placeholder="Origin Country"
                  value={matForm.originCountry}
                  onChange={(e) => setMatForm({ ...matForm, originCountry: e.target.value })}
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
              </div>
              <textarea
                rows={3}
                placeholder="Notes"
                value={matForm.notes}
                onChange={(e) => setMatForm({ ...matForm, notes: e.target.value })}
                className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
              />
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowMaterialModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={createMaterial.isPending}
                  className="rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white"
                >
                  {createMaterial.isPending ? 'Saving...' : 'Create Material'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  )
}
