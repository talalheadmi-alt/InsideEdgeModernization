# Implementation Plan

Spec: gap-report.md. Context: context.json. Details per feature: features/FEAT-00N.json (steps, acceptance, verification).

- [ ] 1. FEAT-001 backend: LegacyMenus.BusinessData, SetupCatalog.Screens route `business-data`, contracts, IBusinessDataStore + XmlBusinessDataStore (seeded from embedded legacy BusinessData.xml, no DB), service with legacy validation, endpoints GET /api/business-data, GET/PUT /api/business-data/{root} (no delete), DI, unit + integration tests, RouteBaseline, fix the RouteForMenu assertion in ClientSiteLookupServiceTests.
      Verify: `dotnet build Acuative.InsideEdge.slnx` and `dotnet test Acuative.InsideEdge.slnx` (only known NamingGuardTests failure).
- [ ] 2. FEAT-002 portal (needs 1): ui/portal/src/app/pages/setup/business-data/{components,models,services}, route in setup.routes.ts, menu-screens.ts key, specs.
      Verify: in ui/portal `npm run build` and `npm test -- --watch=false --browsers=ChromeHeadless`.
- [ ] 3. FEAT-003 consumers (needs 1): CLNINVFREQ, CLNINVTYPE, PHONETYPESITE, EMP_SKILL_PROFICIENCY read from the store with constants as fallback; finish gap-report.md.
      Verify: full dotnet test and portal build/tests.

## Digest
Read and verified: legacy files listed in context.json; SetupCatalog.cs, ClientSiteLookupEndpoints/Service/Contracts (template); ClientSiteLookupServiceTests.cs line ~122 holds the assertion to change; RouteBaseline, MaintainScreenEndpointTests, ApiFactory UseSetting lines 34-39. Not run: build/tests (not executed in planning).
