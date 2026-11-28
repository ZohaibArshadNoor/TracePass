import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Check, Download, Plus, UploadCloud, X } from 'lucide-react'
import { ApiError, apiDownloadBlob, apiRequest } from '../../api/client'
import type { CertType, Certificate, PagedResult, ProductSummary } from '../../api/types'
import { useAuth } from '../../app/useAuth'
import { DataTable, type Column } from '../../components/DataTable'
import { StatusBadge } from '../../components/StatusBadge'

const CERT_TYPES: CertType[] = [
  'OekoTex100',
  'GOTS',
  'GRS',
  'BetterCotton',
  'Amfori',
  'Wrap',
  'Iso9001',
  'Iso14001',
  'TestReport',
  'ReachDeclaration',
  'Other',
]

export function CertificatesPage() {
  const { user } = useAuth()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [showUploadModal, setShowUploadModal] = useState(false)
  const [uploadError, setUploadError] = useState<string | null>(null)
  const [selectedFile, setSelectedFile] = useState<File | null>(null)
  const [form, setForm] = useState(() => ({
    certType: 'GOTS' as CertType,
    certificateNo: '',
    issuer: 'Control Union',
    issueDate: new Date().toISOString().slice(0, 10),
    expiryDate: new Date(Date.now() + 365 * 86400000).toISOString().slice(0, 10),
    productId: '',
  }))

  const canVerify = user?.role === 'Auditor' || user?.role === 'Administrator'

  const { data, isLoading } = useQuery({
    queryKey: ['certificates', page, search],
    queryFn: () => {
      const params = new URLSearchParams({
        pageNumber: String(page),
        pageSize: '10',
      })
      if (search) params.set('searchTerm', search)
      return apiRequest<PagedResult<Certificate>>(`/api/certificates?${params.toString()}`)
    },
  })

  const { data: productsData } = useQuery({
    queryKey: ['products', 'for-certs'],
    queryFn: () => apiRequest<PagedResult<ProductSummary>>('/api/products?pageSize=100'),
    enabled: showUploadModal,
  })

  const uploadCert = useMutation({
    mutationFn: async () => {
      const fd = new FormData()
      fd.append('certType', form.certType)
      fd.append('certificateNo', form.certificateNo)
      fd.append('issuer', form.issuer)
      fd.append('issueDate', new Date(form.issueDate).toISOString())
      fd.append('expiryDate', new Date(form.expiryDate).toISOString())
      if (form.productId) fd.append('productId', form.productId)
      if (selectedFile) fd.append('file', selectedFile)

      return apiRequest<Certificate>('/api/certificates', {
        method: 'POST',
        body: fd,
      })
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['certificates'] })
      setShowUploadModal(false)
      setSelectedFile(null)
      setUploadError(null)
    },
    onError: (err) => setUploadError(err instanceof ApiError ? err.message : 'Upload failed.'),
  })

  const verifyAction = useMutation({
    mutationFn: ({ id, approve }: { id: string; approve: boolean }) =>
      apiRequest(`/api/certificates/${id}/${approve ? 'verify' : 'reject'}`, {
        method: 'POST',
        body: JSON.stringify({ notes: approve ? 'Verified by auditor' : 'Rejected by auditor' }),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['certificates'] })
    },
  })

  async function downloadFile(cert: Certificate) {
    const blob = await apiDownloadBlob(`/api/certificates/${cert.id}/file`)
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = cert.file?.originalName ?? `${cert.certificateNo}.pdf`
    a.click()
    URL.revokeObjectURL(url)
  }

  const columns: Column<Certificate>[] = [
    {
      key: 'no',
      header: 'Certificate',
      render: (c) => (
        <div>
          <p className="font-semibold text-slate-900">
            {c.certType} • {c.certificateNo}
          </p>
          <p className="text-xs text-slate-500">
            {c.issuer} • {c.organizationName}
          </p>
        </div>
      ),
    },
    {
      key: 'scope',
      header: 'Linked Product',
      render: (c) => c.passportCode ?? 'Organization Scope',
    },
    {
      key: 'expiry',
      header: 'Validity',
      render: (c) => (
        <div className="flex items-center gap-2">
          <span className="text-xs text-slate-600">
            {new Date(c.expiryDate).toLocaleDateString()}
          </span>
          {c.isExpired ? (
            <StatusBadge status="Expired" />
          ) : c.isExpiringSoon ? (
            <StatusBadge status="ExpiringSoon" label={`${c.daysUntilExpiry}d left`} />
          ) : null}
        </div>
      ),
    },
    {
      key: 'status',
      header: 'Verification',
      render: (c) => <StatusBadge status={c.verificationStatus} />,
    },
    {
      key: 'actions',
      header: 'Actions',
      className: 'text-right',
      render: (c) => (
        <div className="flex justify-end gap-1.5">
          {c.fileId && (
            <button
              type="button"
              onClick={() => void downloadFile(c)}
              className="rounded-lg border border-slate-200 p-1.5 text-slate-600 hover:bg-slate-50"
              title="Download Certificate File"
            >
              <Download className="h-3.5 w-3.5" />
            </button>
          )}
          {canVerify && c.verificationStatus === 'Pending' && (
            <>
              <button
                type="button"
                onClick={() => verifyAction.mutate({ id: c.id, approve: true })}
                className="rounded-lg bg-emerald-50 p-1.5 text-emerald-700 hover:bg-emerald-100"
                title="Verify"
              >
                <Check className="h-3.5 w-3.5" />
              </button>
              <button
                type="button"
                onClick={() => verifyAction.mutate({ id: c.id, approve: false })}
                className="rounded-lg bg-rose-50 p-1.5 text-rose-700 hover:bg-rose-100"
                title="Reject"
              >
                <X className="h-3.5 w-3.5" />
              </button>
            </>
          )}
        </div>
      ),
    },
  ]

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="font-display text-2xl font-bold text-slate-900">
            Certificates &amp; Evidence
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            Upload GOTS, OEKO-TEX, and GRS certificates (PDF, JPG, PNG up to 10 MB)
          </p>
        </div>
        <button
          type="button"
          onClick={() => setShowUploadModal(true)}
          className="inline-flex items-center gap-2 rounded-lg bg-[#059669] px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
        >
          <Plus className="h-4 w-4" />
          Upload Certificate
        </button>
      </div>

      <DataTable
        columns={columns}
        items={data?.items ?? []}
        keyExtractor={(c) => c.id}
        totalCount={data?.totalCount ?? 0}
        pageNumber={data?.pageNumber ?? 1}
        pageSize={data?.pageSize ?? 10}
        totalPages={data?.totalPages ?? 1}
        onPageChange={setPage}
        searchValue={search}
        onSearchChange={(val) => {
          setSearch(val)
          setPage(1)
        }}
        searchPlaceholder="Search certificates..."
        isLoading={isLoading}
      />

      {/* Upload Certificate Modal matching Reference UI */}
      {showUploadModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
          <div className="w-full max-w-2xl rounded-2xl bg-white p-6 shadow-xl">
            <h3 className="font-display text-lg font-bold text-slate-900">Upload Certificate</h3>
            {uploadError && (
              <div className="mt-3 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-xs text-rose-700">
                {uploadError}
              </div>
            )}
            <form
              onSubmit={(e) => {
                e.preventDefault()
                uploadCert.mutate()
              }}
              className="mt-4 grid gap-5 md:grid-cols-2"
            >
              <label className="flex cursor-pointer flex-col items-center justify-center rounded-xl border-2 border-dashed border-slate-300 bg-slate-50 p-6 text-center transition hover:border-emerald-500">
                <UploadCloud className="h-10 w-10 text-emerald-600" />
                <p className="mt-2 text-sm font-semibold text-slate-800">
                  {selectedFile ? selectedFile.name : 'Drag & drop your certificate or click to browse'}
                </p>
                <p className="mt-1 text-xs text-slate-400">Supports PDF, JPG, PNG (Max 10 MB)</p>
                <input
                  type="file"
                  accept=".pdf,.jpg,.jpeg,.png"
                  className="hidden"
                  onChange={(e) => setSelectedFile(e.target.files?.[0] ?? null)}
                />
              </label>

              <div className="space-y-3">
                <select
                  value={form.certType}
                  onChange={(e) => setForm({ ...form, certType: e.target.value as CertType })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                >
                  {CERT_TYPES.map((t) => (
                    <option key={t} value={t}>
                      {t}
                    </option>
                  ))}
                </select>
                <input
                  required
                  placeholder="Certificate No (e.g., GOTS-123456)"
                  value={form.certificateNo}
                  onChange={(e) => setForm({ ...form, certificateNo: e.target.value })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
                <input
                  required
                  placeholder="Issuer (e.g., Control Union)"
                  value={form.issuer}
                  onChange={(e) => setForm({ ...form, issuer: e.target.value })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                />
                <div className="grid grid-cols-2 gap-2">
                  <input
                    type="date"
                    required
                    value={form.issueDate}
                    onChange={(e) => setForm({ ...form, issueDate: e.target.value })}
                    className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                  />
                  <input
                    type="date"
                    required
                    value={form.expiryDate}
                    onChange={(e) => setForm({ ...form, expiryDate: e.target.value })}
                    className="rounded-lg border border-slate-200 px-3 py-2 text-sm"
                  />
                </div>
                <select
                  value={form.productId}
                  onChange={(e) => setForm({ ...form, productId: e.target.value })}
                  className="w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
                >
                  <option value="">Organization-wide scope</option>
                  {productsData?.items.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.passportCode} — {p.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="flex justify-end gap-2 md:col-span-2">
                <button
                  type="button"
                  onClick={() => setShowUploadModal(false)}
                  className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-600"
                >
                  Discard
                </button>
                <button
                  type="submit"
                  disabled={uploadCert.isPending}
                  className="rounded-lg bg-[#059669] px-5 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
                >
                  {uploadCert.isPending ? 'Uploading...' : 'Accept & Save'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  )
}
