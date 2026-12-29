# EHR connection

**Status:** In Progress
**Priority:** High
**Created:** 2026-12-28

## Context

The IT agency sent the EHR service documentation on 2026-12-28 (`EHR_Services_For_Providers.docx`
and sample XML files, by email). A clinic can send planned outpatient visits with the SOAP method
`SendPlannedAmbulatory` at `https://ehrsvc.moh.gov.ge/ws.asmx`, using its own user name and password.
The password expires every month. The documentation does not describe the values of the coded
fields (visit type, outcome, condition, illness), which fields are required, or the reply format.

## Approach

1. This change: a SUPERADMIN stores the EHR user and password in Javshani and downloads the
   service's classifiers. That checks the connection and gives the coded values. The password is
   encrypted with ASP.NET Data Protection, bound to the tenant, and is never returned or logged.
2. Next: doctor personal number and birth date, procedure prices, the visit XML, a trial send to the
   agency's test facility, then a send button in the visit form (`SendPlannedAmbulatory`,
   `ReplacePlannedAmbulatory` for corrections).

Nothing in step 1 sends patient data.

## Key Files

- Create: `EhrConnectionController.cs`, `EhrConnectionService.cs`, `EhrSoapClient.cs`,
  `DataProtectionSecretProtector.cs`, `EhrConnection.cs`, migration `AddEhrConnection`
- Modify: `TenantDbContext.cs`, both `DependencyInjection.cs` files
- Frontend: "კავშირი" tab on `/ehr`

## Verification

Save the connection, then download the classifiers. A wrong password must show the service's
message. An ADMIN must get 403. The password must not appear in logs or in any response.

## Relay (2026-12-29)

The EHR service is unreachable from outside Georgia: a TCP check from more than 60 locations in over
30 countries timed out, and so does the Azure Web App. `Ehr:Relay` (`host:port`) makes the EHR client
connect through a small server in Georgia (`infra/ehr-relay.sh`, steps in `infra/README.md`). The
relay forwards TCP only. TLS is still verified against the ministry's host name, and an http service
URL is refused when a relay is set. Empty means a direct connection, as before.
