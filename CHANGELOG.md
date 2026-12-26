# Changelog

## 0.7.0

SDK for the API contract 0.7.0 (128 operations, vendored at `spec/`): **workspaces**. Additive: no public method or type was removed, renamed or changed. Publish only once the API with contract 0.7.0 is live.

### Added

- `Workspaces.CreateAsync` (optional idempotency key), `ListAsync`/`IterateAsync` (filter by `externalId`), `GetAsync`, `UpdateAsync` (`MonthlyLimit` unset keeps the limit, `null` removes it) and `UsageAsync`.
- `Corvo-Workspace` header: `CorvoOptions.WorkspaceId`, `CorvoClient.WithWorkspace(id)` and `CorvoClient.WorkspaceId`. Never sent to `Workspaces`, `Plans` or `Health`.
- `WebhookEvent` (the body of a delivery, with `WorkspaceId`) and `WebhookDelivery.WorkspaceId`.
- `QuotaStatus.Shared`, and `QuotaStatus.AvulsoBalance` (in the contract before 0.7.0, missing from the SDK). `Reason` may be `workspace_limit_reached`; `CreditTransaction.Source` may be `shared`.
- `WorkspaceErrorCodes`.

### Notes

- The API rate limit is now 300 requests per minute per key and workspace, 1200 per key.

## 0.6.0

SDK for the API contract 0.6.0 (123 operations, vendored at `spec/openapi.json`), which includes what 0.5.0 added. Additive: no public method was removed or changed.

### Added

- **Office mode:** `Settings.GetAsync`/`UpdateAsync`; `Certificates.ListOfficeAsync`, `IterateOfficeAsync`, `UploadOfficeAsync`, `ReplaceOfficeAsync`, `RemoveOfficeAsync`; `Companies.CreateBatchAsync`, `ListByProxyStatusAsync`, `IterateByProxyStatusAsync`; `DpsSequence.SetSeriesAsync`; `OfficeErrorCodes`.
- **MEI yearly limit:** `MeiLimit.GetAsync` and `SetManualRevenueAsync`; `Warnings` on `Invoice`, `NfeAccepted` and `NfeValidation`.
- **NF-e marketplaces:** `NfeMarketplaces.ListAsync`, `SaveAsync`, `DeleteAsync`; `NfeCreateParams.IndPres` and `Intermediary`; `NfeMarketplaceErrorCodes`.
- **Fields:** `Company.CertificateId`, `DpsSeries`, `OpeningDate`, `ProxyStatus`, `ProxyCheckedAt`, `ProxyLastError`; `DpsSeries` and `OpeningDate` on create, `CertificateId` and `OpeningDate` on update; `CnpjProfile.OpeningDate`; `Certificate.Purpose`; `Invoice.Certificate` and `AuthorizedBy`; `InvoiceServiceInput.ForeignTrade` and `InvoiceServiceSnapshot.ForeignTrade`; `InvoiceCustomerAddress.Number`, `Complement`, `District`, `CityCode`; `InvoiceSummary.CustomerName`, `Description`, `ItemCount`, `ScheduledFor`, `PortalFlag`, `ErrorCode`, `ErrorMessage`; `SavedCustomer.Id` and `Foreign`; `ServiceTaxProfile.PisCofinsCst` and `ApproximateTaxRates` (also on create and update); `IntegrationOperationDetail.RemembersCustomer`.

### Notes

- `Certificate.CompanyId` and `SavedCustomer.TaxId` can be null in the contract (office certificate, customer abroad). The SDK keeps them as non-null strings and gives an empty string.
- Every CNPJ field accepts the alphanumeric CNPJ; the SDK sends it as you write it.
- `FiscalProfileUpsertParams.SimplesApuracao` also accepts `ISS_MUNICIPAL`.
- `Customers.SearchAsync` also matches part of the e-mail and the start of the NIF.

## 0.4.0

SDK for the API contract 0.4.0 (111 operations, vendored at `spec/openapi.json`). Additive: no public method was removed or changed.

### Final contract

The vendored `spec/openapi.json` is the final 0.4.0 contract. `Invoices.CalculateAsync(ProductCalculateParams)` now returns a typed `ProductCalculation` (items with `IcmsSn`, `ApproximateTaxes`, `IbsCbs` and `Warnings`; totals; warnings), no longer the NFS-e `InvoiceCalculation`. On `GetByExternalIdAsync`, a `409 EXTERNAL_ID_AMBIGUOUS` fills `Error.Matches` with the notes that share the reference (`Id`, `Type`, `Status`, `CreatedAt`); `Error.Details` stays for field-level problems.

### Added

- **NF-e (model 55) and NFC-e (model 65)** on `/v1/invoices`: `Invoices.CreateNfeAsync`, `CreateNfceAsync` (the idempotency key is required), `ValidateAsync` (dry-run, optional preview XML), `CalculateAsync(ProductCalculateParams)`, `GetDocumentAsync` and `GetByExternalIdAsync` (an `InvoiceDocument` told apart by `Type`), `ListNfeAsync`/`IterateNfeAsync`, `ListAllAsync`/`IterateAllAsync`, `NfeEventsAsync`, `CancelNfeAsync`, `CorrectAsync` (correction letter, NF-e only), `DiscardAsync`, `SyncAsync`, `ResubmitAsync`, `CreateInutilizationAsync`, `ListInutilizationsAsync`, `NumberGapsAsync`.
- Typed models: `NfeCreateParams`, `NfceCreateParams`, `NfeItem` (NCM, CFOP, discount, freight, insurance, other), `NfeItemTax` (CSOSN, `PCredSN`), `NfeRecipient`/`NfceRecipient`, `NfePayment` (`TPag`, `Card`), `Nfe` (totals, events, last error), `NfeAccepted`, `NfeValidation`, `NfeEvent`, `NfeInutilization`, `NfeNumberGap`, `InvoiceSummary`. NF-e scheduling comes back as a `Schedule` with `Type == "nfe"`.
- `Companies.GetNfeSettingsAsync` and `UpdateNfeSettingsAsync` (IE, CRT, series, defaults, readiness).
- `DpsSequence.CheckAsync` and `ConfirmAsync` (check the DPS numbering with the government).
- `IntegrationOperations.ListPendingAsync`, `GetAsync`, `ResolveAsync` and `IgnoreAsync`.
- Webhooks: `WebhookEvents.Nfe`, `WebhookEvents.Nfce` and `AllEvents` (42 events); `WebhookDelivery.DocumentId` and the `InvoiceId`, `DocumentId`, `EventType` and `Status` filters of the delivery list.
- Product favorites (`Kind`, `Code`, `Gtin`, `Ncm`, `Cest`, `Cfop`, `Unit`, `UnitPrice`, `Csosn`, `Origin`) and saved customers with `StateRegistration`, `IndIeDest` and `Address`.
- `Invoices.SendEmailAsync(id, InvoiceEmailParams)` with `RegenerateLink`; `InvoiceListParams.Origin`; `Schedule.Type` and the `ScheduleListParams.Type` filter; `CnpjProfile.Cnae`, `SecondaryCnaes`, `SuggestedServiceCode`; `PortalStatus.Authorities` and `Connection`; `Invoice.Type`; `IntegrationProvider.WebhookEvents` and the new credential field options.

### Notes

- `Invoices.GetAsync` and `ListAsync` still answer an NFS-e. For an NF-e or NFC-e use `GetDocumentAsync`, `ListNfeAsync` or `ListAllAsync`.
- `InvoiceOverview.RecentInvoices` can now hold an NF-e or NFC-e: it appears as an `Invoice` with `Type` `nfe`/`nfce` and only the fields the overview carries.
- `WebhookEvents.All` is still the twelve NFS-e events; `AllEvents` has all 42.
- `ServiceFavoriteCreateParams.Label` and `ServiceCode` are now optional (a product favorite has no service code).

## 0.3.0

SDK for the API contract 0.3.0 (94 operations, vendored at `spec/openapi.json`; also at <https://corvo.tech/openapi.json>).

### Breaking

- `Invoices.CreateAsync` now returns `Result<InvoiceCreateResult>`: read `.Invoice` for an immediate invoice or `.Schedule` when `Options.Type` is `SCHEDULE` or `RECURRING` (the API answers a schedule, not an invoice).
- Plan slugs are `free`, `self-hosted`, `solo`, `equipe`, `empresa`, `escala` (`developer`, `growth`, `scale`, `volume` are gone). Treat the slug as an open string.
- `CreditBalance`: removed `TenantId`, `OverageUnits`, `OverageAmountCents`; added `PlanRemaining`, `AvulsoBalance`. `Balance` and `HardLimit` are `int`.
- `BillingUsage`: removed `OverageUnits`, `OverageAmountCents`; added `AvulsoBalance`. `BillingSubscription` gained `StripePortalAvailable`, `StripeSubscription`, `PixSubscription`. `GET /billing/plan` answers `404 NO_PLAN_ASSIGNED` without a plan.
- `CreditTransaction.Amount` is `int`; new `Metadata`.
- `InvoiceCustomerInput.TaxId` is optional (use `Foreign` for a customer outside Brazil).
- `WebhookTestResult` is now `{ Sent, Error, StatusCode }`; `WebhookDelivery.ResponseBody` is a `string`.
- `Invoices.SendEmailAsync(id, idempotencyKey, email, ct)`: the new `email` parameter comes before `ct`.
- A test key can no longer reach live webhooks (`Webhook.Environment`), and webhook URLs that resolve to private networks are refused (API behavior, documented).

### Contract fixes

- Public plan prices: `Plans.ListAsync` (`GET /plans`, new `cycle` parameter) and `Plans.GetAsync` (`GET /plans/{slug}`) need no API key and are part of the contract (`PlanPrice`: `Slug`, `Name`, `MonthlyAllowance`, `BasePriceCents`, `MonthlyEquivalentCents`, `ChargeTotalCents`, `Currency`; it replaces `PlanQuote`). `Plans.GetAsync(slug, cycle, ct)`: `cycle` comes before `ct`.
- `PackageSummary.Total` (`InvoicePackage.SummaryAsync`) is a `string` decimal such as `"1234.50"`, no longer a number.
- `CompanyUpdateParams.TaxId` is removed: the CNPJ cannot be changed.
- `InvoiceCalculation.Classification`, `Applicability` and `Calculation` are `JsonElement?` (may be null). Company, invoice email/cancellation/portal fields and `Webhook.Environment` accept null.
- `InvoiceBatchError.Details` is an array of issues or an object. `NfseNumber`, `DpsNumber` and `DpsSequence.LastNumber` are 64-bit integers.
- `Invoices.SendEmailAsync` and `Imports.EmitAsync` send no body when there is nothing to send.

### Added


- Customers (`Customers.SearchAsync/IterateAsync/GetAsync/UpdateAsync/DeleteAsync`), `Cnpj.LookupAsync`, `ServiceFavorites`.
- `AccountantPackage`, `InvoicePackage` (summary and ZIP download), `DpsSequence`, `FiscalProfiles`, `ServiceTaxProfiles`, `FiscalPortal.StatusAsync`.
- `Schedules` (list, get, update, pause, resume, cancel, runs).
- `Imports` (multipart upload, list, get, emit, rows, update row, discard, CSV template and errors).
- `Integrations`, `IntegrationConnections`, `IntegrationOperations`.
- `Invoices.SubstituteAsync`, `OverviewAsync`, `ReviewAsync`; `InvoiceListParams.CustomerTaxId`; optional email destination on `SendEmailAsync`.
- `Credits.PreviewPurchaseAsync` (`GET /credits/purchase/preview?units=N`).
- Invoice fields: `SubstitutesInvoiceId`, `SubstitutionDescription`, `PortalFlag`, `PurchaseOrder`, `Notes`, recurrence options, foreign customers; company `MunicipalityAgreement`, `SimplesRate`, `SimplesIssRate`, `Warnings`.
- Webhook event `nfse.invoice.taker_rejected` (12 events).
- `OpenApiCoverageTests`: fails when an operation of `spec/openapi.json` has no method.
- CI checks formatting (`dotnet format --verify-no-changes`).

### Notes

- `Plans` (public price catalog) is not part of the 0.3.0 contract; it is kept unchanged.

## 0.2.0

Companies, certificates, invoices (batch, cancel), webhooks, credits, billing, plans and health.
