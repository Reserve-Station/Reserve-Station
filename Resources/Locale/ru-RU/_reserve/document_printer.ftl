# SPDX-License-Identifier: AGPL-3.0-or-later
#
# Title: Document Printer
#
# Document templates are in document_printer_texts.ftl.

# Machine

ent-PrinterDoc = принтер документов
    .desc = Бюрократическое совершенство. Хранит базу данных всех документов NanoTrasen и позволяет распечатывать их, пока есть бумага.
ent-PrinterDocFlatpack = упакованный принтер документов
    .desc = Упаковка, содержащая принтер для печати документов.
ent-PrinterDocMachineCircuitboard = принтер документов (машинная плата)
    .desc = Плата для сборки принтера для печати документов.

# Recipe Categories

lathe-category-reports = Отчёты
lathe-category-statements = Заявления
lathe-category-inquiries-and-appeals = Запросы и апелляции
lathe-category-complaints = Жалобы
lathe-category-permissions = Разрешения
lathe-category-orders-and-instructions = Приказы и инструкции
lathe-category-orders = Заказы
lathe-category-evidence = Доказательства
lathe-category-conclusions-and-decisions = Выводы и решения
lathe-category-error = Ошибка

# Documents

ent-SheetPrinter = { ent-Paper }
    .desc = { ent-Paper.desc }
ent-SheetPrinter1 = { ent-Paper }
    .desc = { ent-Paper.desc }
ent-PrintedDocument = { ent-Paper }
    .desc = Боюрократическая единица. Документ, распечатанный на принтере.

ent-PrintedDocumentReportStation = отчёт о ситуации на станции
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportOnEliminationOfViolations = отчёт об устранении нарушений
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReporDepartment = отчёт о работе отдела
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportEmployeePerformance = отчёт о работе сотрудника
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportOnTheChaptersMeeting = отчёт о собрании глав
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentInternalAffairsAgentsReport = отчёт о внутреннем расследовании
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentConditionReport = отчёт о техническом состоянии
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportStudyObject = отчёт об изучении объекта
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentExperimentReport = отчёт об эксперименте
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDisposalReport = отчёт об утилизации
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentApplicationAppointmentInterim = заявление о назначении на ВрИО
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentApplicationEmployment = заявление о трудоустройстве
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentLetterResignation = заявление об увольнении
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentApplicationAccess = заявление на получение доступа
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentApplicationEquipment = заявление на получение снаряжения
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentAppeal = обращение
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentEvacuationShuttleRequest = запрос эвакуационного шаттла
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentShuttleRegistrationRequest = запрос регистрации шаттла
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestCallMembersCentralCommitteeDSO = запрос на вызов членов ЦентКом
    .desc = { ent-PrintedDocument.desc }
    .suffix = Эскадрон смерти
ent-PrintedDocumentRequestRequestToEstablishThreatLevel = запрос установления уровня угрозы
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestChangeSalary = запрос на изменение заработной платы
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestForNonlistedEmployment = запрос внеперечневого трудоустройства
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestForPromotion = запрос повышения
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestDocuments = запрос предоставления документов
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestEuthanasia = запрос на проведение эвтаназии
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestConstructionWork = запрос на проведение строительных работ
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentRequestModernization = запрос на проведение модернизации
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentComplaintViolationLaborRules = жалоба на нарушение трудового порядка
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentComplaintOffense = жалоба на правонарушение
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentPermissionEquipment = разрешение на использование снаряжения
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionToTravelInCaseOfThreat = разрешение на передвижение при угрозе
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentSearchPermission = разрешение на обыск
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionToCarryWeapons = разрешение на ношение оружия
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPrescriptionDrugAuthorization = разрешение на рецептурный препарат
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionDisposeBody = разрешение на утилизацию тела
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentConstructionPermit = разрешение на строительство
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentPermissionToExtendMarriage = разрешение на расширение брака
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentOrderDismissal = приказ об увольнении
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderDeprivationAccess = приказ о лишении доступа
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderEncouragement = приказ о поощрении
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderParolePrisoner = приказ об УДО заключённого
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderRecognizingSentienceCreature = приказ о признании разумности существа
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentOrderMedicalIntervention = распоряжение о медицинском вмешательстве
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentProductManufacturingOrder = заказ на производство продукта
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderPurchaseResourcesEquipment = заказ на закупку ресурсов, снаряжения
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderingSpecialEquipment = заказ специального снаряжения
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentOrderPurchaseWeapons = заказ на закупку вооружения
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentCertificate = грамота
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentCertificateAdvancedTraining = свидетельство о повышении квалификации
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentCertificateOffense = свидетельство о правонарушении
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDeathCertificate = свидетельство о смерти
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentMarriageCertificate = свидетельство о заключении брака
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDivorceCertificate = свидетельство о расторжении брака
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentClosingIndictment = обвинительное заключение
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentSentence = приговор
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentJudgment = судебное решение
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentStatementHealth = заключение о состоянии здоровья
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentDecisionToStartTrial = решение о начале судебного процесса
    .desc = { ent-PrintedDocument.desc }

ent-PrintedDocumentErrorLoadingFormHeader = Оͬ͌̔̄̀Ш̫̼̈ͭͧͅИ̣̩̰̳Б̥̜̥̇͊̿͆̍̚̕К̫̽̍̋ͫ́͛͑А̛̼̚ загрузки заголовка формы
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentNoticeOfLiquidation = уВЕдОмЛеНиЕ о ЛиКвИдАцИи
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentBusinessDeal = дЕЛоВаЯ сДеЛкА
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentNoteBeginningMilitaryActions = нОТа О нАчАлЕ вОеНнЫх ДеЙсТвИй
    .desc = { ent-PrintedDocument.desc }
ent-PrintedDocumentReportAccomplishmentGoals = отЧёТ о ВыПоЛнЕнИи ЦеЛеЙ
    .desc = { ent-PrintedDocument.desc }
