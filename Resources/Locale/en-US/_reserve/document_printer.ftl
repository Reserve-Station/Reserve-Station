# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Document Printer

# Machine

ent-PrinterDoc = document printer
    .desc = Bureaucratic perfection. Stores a database of all Nanotrasen documents, and lets you print them as long as you have paper.
ent-PrinterDocFlatpack = document printer flatpack
    .desc = A flatpack used for constructing a document printer.
ent-PrinterDocMachineCircuitboard = document printer machine board
    .desc = A machine printed circuit board for a document printer.

# Recipe Categories

lathe-category-reports = Reports
lathe-category-statements = Statements
lathe-category-inquiries-and-appeals = Inquiries and appeals
lathe-category-complaints = Complaints
lathe-category-permissions = Permissions
lathe-category-orders-and-instructions = Orders and instructions
lathe-category-orders = Orders
lathe-category-evidence = Evidence
lathe-category-conclusions-and-decisions = Conclusions and decisions
lathe-category-error = Error

# Documents

ent-SheetPrinter = { ent-Paper }
    .desc = { ent-Paper.desc }
ent-SheetPrinter1 = { ent-Paper }
    .desc = { ent-Paper.desc }
ent-PrintedDocument = { ent-Paper }
    .desc = Bureaucratic unit. A document printed on a printer.

ent-PrintedDocumentReportStation = station situation report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportOnEliminationOfViolations = report on elimination of violations
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReporDepartment = department work report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportEmployeePerformance = employee work report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportOnTheChaptersMeeting = heads' meeting report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentInternalAffairsAgentsReport = internal investigation report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentConditionReport = technical condition report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportStudyObject = object study report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentExperimentReport = experiment report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDisposalReport = disposal report
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentApplicationAppointmentInterim = application for acting appointment
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentApplicationEmployment = application for employment
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentLetterResignation = letter of resignation
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentApplicationAccess = application for access
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentApplicationEquipment = application for equipment
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentAppeal = appeal
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentEvacuationShuttleRequest = evacuation shuttle request
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentShuttleRegistrationRequest = shuttle registration request
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestCallMembersCentralCommitteeDSO = request to summon CentCom members
    .desc = { ent-PrintedDocument.desc }
    .suffix = Death Squad
ent-PrintedDocumentRequestRequestToEstablishThreatLevel = request to set threat level
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestChangeSalary = request to change salary
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestForNonlistedEmployment = request for off-list employment
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestForPromotion = promotion request
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestDocuments = request for documents
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestEuthanasia = euthanasia request
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestConstructionWork = request for construction work
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestModernization = request for upgrades
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentComplaintViolationLaborRules = complaint of labor rule violations
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentComplaintOffense = complaint of an offense
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentPermissionEquipment = permission to use equipment
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionToTravelInCaseOfThreat = permission to move during threats
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentSearchPermission = search warrant
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionToCarryWeapons = permit to carry weapons
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPrescriptionDrugAuthorization = prescription drug authorization
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionDisposeBody = permission to dispose of a body
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentConstructionPermit = construction permit
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionToExtendMarriage = permission to extend a marriage
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentOrderDismissal = dismissal order
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderDeprivationAccess = order to revoke access
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderEncouragement = commendation order
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderParolePrisoner = prisoner parole order
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderRecognizingSentienceCreature = order recognizing a creature as sentient
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentOrderMedicalIntervention = order for medical intervention
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentProductManufacturingOrder = product manufacturing order
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderPurchaseResourcesEquipment = purchase order for resources and equipment
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderingSpecialEquipment = special equipment order
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderPurchaseWeapons = weapons purchase order
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentCertificate = certificate of merit
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentCertificateAdvancedTraining = certificate of advanced training
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentCertificateOffense = statement of an offense
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDeathCertificate = death certificate
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentMarriageCertificate = marriage certificate
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDivorceCertificate = divorce certificate
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentClosingIndictment = indictment
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentSentence = sentence
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentJudgment = court ruling
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentStatementHealth = medical report
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDecisionToStartTrial = decision to begin a trial
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentErrorLoadingFormHeader = ERROR loading form header
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentNoticeOfLiquidation = nOtIcE oF lIqUiDaTiOn
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentBusinessDeal = bUsInEsS dEaL
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentNoteBeginningMilitaryActions = nOtE oN tHe StArT oF hOsTiLiTiEs
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportAccomplishmentGoals = oBjEcTiVe CoMpLeTiOn RePoRt
    .desc = { ent-PrintedDocument.desc }
