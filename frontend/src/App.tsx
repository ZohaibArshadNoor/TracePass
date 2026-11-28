import React from 'react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './app/AuthContext'
import { useAuth } from './app/useAuth'
import { AppShell } from './components/AppShell'
import { OrganizationsUsersPage } from './features/admin/OrganizationsUsersPage'
import { AuditLogsPage } from './features/audit/AuditLogsPage'
import { LoginPage } from './features/auth/LoginPage'
import { CatalogPage } from './features/catalog/CatalogPage'
import { CertificatesPage } from './features/certificates/CertificatesPage'
import { AuditorReviewPage } from './features/compliance/AuditorReviewPage'
import { ComplianceRulesPage } from './features/compliance/ComplianceRulesPage'
import { DashboardPage } from './features/dashboard/DashboardPage'
import { CreatePassportWizardPage } from './features/passports/CreatePassportWizardPage'
import { PassportDetailPage } from './features/passports/PassportDetailPage'
import { PassportsListPage } from './features/passports/PassportsListPage'
import { PublicPassportPage } from './features/public/PublicPassportPage'
import { RecallsIncidentsPage } from './features/recalls/RecallsIncidentsPage'
import { TraceabilityPage } from './features/traceability/TraceabilityPage'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 20_000,
      retry: 1,
    },
  },
})

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { user, isLoading } = useAuth()

  if (isLoading) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-slate-50 text-sm font-medium text-slate-500">
        Loading TracePass...
      </div>
    )
  }

  if (!user) {
    return <Navigate to="/login" replace />
  }

  return <>{children}</>
}

function PublicOnlyLogin() {
  const { user, isLoading } = useAuth()
  if (isLoading) return null
  return user ? <Navigate to="/" replace /> : <LoginPage />
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<PublicOnlyLogin />} />
            <Route path="/p/:code" element={<PublicPassportPage />} />

            <Route
              path="/"
              element={
                <ProtectedRoute>
                  <AppShell />
                </ProtectedRoute>
              }
            >
              <Route index element={<DashboardPage />} />
              <Route path="passports" element={<PassportsListPage />} />
              <Route path="passports/new" element={<CreatePassportWizardPage />} />
              <Route path="passports/:id" element={<PassportDetailPage />} />
              <Route path="certificates" element={<CertificatesPage />} />
              <Route path="traceability" element={<TraceabilityPage />} />
              <Route path="reviews" element={<AuditorReviewPage />} />
              <Route path="reviews/:id" element={<AuditorReviewPage />} />
              <Route path="recalls" element={<RecallsIncidentsPage />} />
              <Route path="catalog" element={<CatalogPage />} />
              <Route path="admin/organizations" element={<OrganizationsUsersPage />} />
              <Route path="compliance/rules" element={<ComplianceRulesPage />} />
              <Route path="audit-logs" element={<AuditLogsPage />} />
            </Route>

            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  )
}
