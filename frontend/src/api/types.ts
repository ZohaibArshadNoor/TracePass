export type Role =
  | 'Administrator'
  | 'Manufacturer'
  | 'Supplier'
  | 'Distributor'
  | 'Buyer'
  | 'Auditor'

export type OrganizationType =
  | 'Manufacturer'
  | 'Supplier'
  | 'Distributor'
  | 'Buyer'
  | 'AuditFirm'
  | 'Other'

export type MaterialCategory = 'Fibre' | 'Yarn' | 'Fabric' | 'Dye' | 'Trim' | 'Packaging'

export type PassportStatus =
  | 'Draft'
  | 'Submitted'
  | 'UnderReview'
  | 'CorrectionsRequested'
  | 'Approved'
  | 'Published'
  | 'Archived'

export type ComplianceStatus = 'NotEvaluated' | 'Compliant' | 'NonCompliant' | 'Warning'

export type ClaimType =
  | 'OrganicCotton'
  | 'RecycledContent'
  | 'RestrictedSubstancesFree'
  | 'BetterCotton'
  | 'SocialCompliance'
  | 'Other'

export type SupplyChainEventType =
  | 'FibreSourced'
  | 'Spinning'
  | 'Weaving'
  | 'Knitting'
  | 'Dyeing'
  | 'Cutting'
  | 'Stitching'
  | 'Finishing'
  | 'QualityInspection'
  | 'Packing'
  | 'Dispatched'
  | 'Received'

export type ShipmentStatus = 'InTransit' | 'Received' | 'Delayed' | 'Cancelled'

export type CertType =
  | 'OekoTex100'
  | 'GOTS'
  | 'GRS'
  | 'BetterCotton'
  | 'Amfori'
  | 'Wrap'
  | 'Iso9001'
  | 'Iso14001'
  | 'TestReport'
  | 'ReachDeclaration'
  | 'Other'

export type VerificationStatus = 'Pending' | 'Verified' | 'Rejected'
export type RuleSeverity = 'Blocking' | 'Warning'
export type CheckResult = 'Pass' | 'Fail' | 'Warning'
export type ReviewDecision = 'Approved' | 'Rejected' | 'CorrectionsRequested'
export type RecallStatus = 'Open' | 'Closed'
export type IncidentSeverity = 'Low' | 'Medium' | 'High' | 'Critical'
export type IncidentStatus = 'Open' | 'Investigating' | 'Resolved'
export type AuditSource = 'User' | 'Agent' | 'Automation' | 'System'

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  pageNumber: number
  pageSize: number
  totalPages: number
  hasPrevious: boolean
  hasNext: boolean
}

export interface CurrentUser {
  id: string
  email: string
  firstName: string
  lastName: string
  role: Role
  roles: Role[]
  organizationId: string | null
  organizationName?: string | null
}

export interface CurrentUserApiResponse {
  id: string
  email: string
  firstName: string
  lastName: string
  organizationId: string | null
  roles: Role[]
}

export interface LoginResponse {
  accessToken: string
  expiresAt: string
  userId: string
  email: string
  firstName: string
  lastName: string
  roles: Role[]
}

export interface Organization {
  id: string
  name: string
  type: OrganizationType
  registrationNumber?: string | null
  country: string
  contactEmail?: string | null
  contactPhone?: string | null
  isVerified: boolean
  isActive: boolean
  createdAt: string
}

export interface UserItem {
  id: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
  organizationId: string | null
  organizationName: string | null
  isActive: boolean
}

export interface Material {
  id: string
  name: string
  category: MaterialCategory
  originCountry: string
  notes?: string | null
  isActive: boolean
  createdAt: string
}

export interface SupplierProfile {
  id: string
  organizationId: string
  organizationName: string
  country: string
  registrationNumber?: string | null
  contactEmail?: string | null
  contactPhone?: string | null
  isVerified: boolean
  rating: number
  notes?: string | null
  supportedCategories: MaterialCategory[]
  createdAt: string
}

export interface ProductSummary {
  id: string
  passportCode: string
  styleNumber: string
  name: string
  category: string
  brand: string
  manufacturerOrgId: string
  manufacturerOrgName: string
  passportStatus: PassportStatus
  complianceStatus: ComplianceStatus
  publishedAt?: string | null
  createdAt: string
  updatedAt: string
}

export interface ProductBatch {
  id: string
  productId: string
  batchNo: string
  productionOrderNo?: string | null
  manufactureDate: string
  productionLocation: string
  quantity: number
  createdAt: string
}

export interface ProductMaterial {
  id: string
  materialId: string
  materialName: string
  materialCategory: MaterialCategory
  originCountry: string
  supplierOrgId: string
  supplierOrgName: string
  percentage: number
  notes?: string | null
}

export interface ProductClaim {
  id: string
  claimType: ClaimType
  description: string
  createdAt: string
}

export interface SustainabilityInfo {
  id: string
  recycledContentPercent?: number | null
  carbonKgPerUnit?: number | null
  recyclabilityNotes?: string | null
  updatedAt: string
}

export interface QrCodeMeta {
  id: string
  codeValue: string
  generatedAt: string
}

export interface ProductDetail extends ProductSummary {
  description?: string | null
  batches: ProductBatch[]
  materials: ProductMaterial[]
  claims: ProductClaim[]
  sustainabilityInfo?: SustainabilityInfo | null
  qrCode?: QrCodeMeta | null
}

export interface TimelineEntry {
  sourceId: string
  entryKind: 'Event' | 'Shipment'
  timestamp: string
  title: string
  stageOrStatus?: string | null
  batchId?: string | null
  batchNo?: string | null
  organizationId: string
  organizationName: string
  targetOrganizationName?: string | null
  location?: string | null
  referenceNo?: string | null
  notes?: string | null
  quantity?: number | null
}

export interface Certificate {
  id: string
  organizationId: string
  organizationName: string
  productId?: string | null
  productName?: string | null
  passportCode?: string | null
  batchId?: string | null
  batchNo?: string | null
  materialId?: string | null
  materialName?: string | null
  certType: CertType
  certificateNo: string
  issuer: string
  issueDate: string
  expiryDate: string
  isExpired: boolean
  isExpiringSoon: boolean
  daysUntilExpiry: number
  fileId?: string | null
  file?: {
    id: string
    originalName: string
    contentType: string
    sizeBytes: number
    sha256: string
  } | null
  verificationStatus: VerificationStatus
  verificationNotes?: string | null
  verifiedAt?: string | null
  createdAt: string
}

export interface ComplianceRule {
  id: string
  name: string
  ruleType: string
  configJson: string
  severity: RuleSeverity
  isActive: boolean
  updatedAt: string
}

export interface ComplianceCheck {
  id: string
  ruleId: string
  ruleName: string
  ruleType: string
  severity: RuleSeverity
  result: CheckResult
  reasonCode: string
  details: string
  explanation?: string | null
  checkedAt: string
}

export interface ComplianceCheckRun {
  id: string
  productId: string
  startedBy: string
  startedAt: string
  overallResult: ComplianceStatus
  checks: ComplianceCheck[]
}

export interface ComplianceReview {
  id: string
  productId: string
  runId: string
  reviewerId: string
  decision: ReviewDecision
  comments: string
  reviewedAt: string
}

export interface ComplianceHistory {
  productId: string
  passportStatus: PassportStatus
  complianceStatus: ComplianceStatus
  runs: ComplianceCheckRun[]
  reviews: ComplianceReview[]
}

export interface PublicPassport {
  passportCode: string
  styleNumber: string
  name: string
  category: string
  brand: string
  description?: string | null
  manufacturerName: string
  manufacturerCountry: string
  complianceStatus: ComplianceStatus
  verifiedOn?: string | null
  publishedAt?: string | null
  isRecalled: boolean
  recallReason?: string | null
  composition: {
    materialName: string
    materialCategory: MaterialCategory
    originCountry: string
    percentage: number
  }[]
  claims: {
    claimType: ClaimType
    description: string
  }[]
  certifications: {
    certType: CertType
    issuer: string
    issueDate: string
    expiryDate: string
    validityStatus: string
  }[]
  supplyChainJourney: {
    stage: string
    location: string
    eventDate: string
  }[]
  sustainability?: {
    recycledContentPercent?: number | null
    carbonKgPerUnit?: number | null
    recyclabilityNotes?: string | null
  } | null
}

export interface DashboardSummary {
  totalPassports: number
  publishedPassports: number
  compliantPercentage: number
  expiringCertificates: number
  expiredCertificates: number
  averageTimeToApprovalDays: number
  openRecalls: number
  openIncidents: number
  pendingReviews: number
  correctionsRequested: number
  complianceBreakdown: {
    compliant: number
    warning: number
    nonCompliant: number
    notEvaluated: number
  }
  monthlyApprovals: {
    month: string
    approvals: number
  }[]
}

export interface RecallNotice {
  id: string
  organizationId: string
  organizationName: string
  organizationType: string
  sentAt: string
  acknowledgedAt?: string | null
}

export interface Recall {
  id: string
  recallCode: string
  productId: string
  productName: string
  passportCode: string
  batchId?: string | null
  batchNo?: string | null
  affectedQuantity: number
  reason: string
  status: RecallStatus
  initiatedBy: string
  initiatedAt: string
  closedAt?: string | null
  notices: RecallNotice[]
}

export interface Incident {
  id: string
  productId: string
  productName: string
  passportCode: string
  description: string
  severity: IncidentSeverity
  reportedBy: string
  assignedTo?: string | null
  status: IncidentStatus
  resolutionNotes?: string | null
  reportedAt: string
  resolvedAt?: string | null
}

export interface NotificationItem {
  id: string
  type: string
  message: string
  linkEntityType?: string | null
  linkEntityId?: string | null
  isRead: boolean
  createdAt: string
}

export interface AuditLogItem {
  id: string
  userId?: string | null
  actorName?: string | null
  source: AuditSource
  action: string
  entityType: string
  entityId: string
  oldValue?: string | null
  newValue?: string | null
  createdAt: string
}
