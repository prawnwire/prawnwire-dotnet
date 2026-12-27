# Changelog

All notable changes to this package are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package follows
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.2.0] - 2026-12-27

Every change is additive, except that a `Contact` now has `UserId` and `Language`. The conformance suite is now 267 cases.

### Added

- Sending with templates: `Emails.SendWithTemplateAsync` and `SendBatchWithTemplatesAsync`, with `SendWithTemplateRequest`.
- `Templates.ListAsync`, `CreateAsync`, `GetAsync`, `EditAsync`, `DeleteAsync`, `StatsAsync` and `ValidateAsync`.
- `Events`, `Segments`, `Forms`, `Goals`, `Folders`, `Campaigns`, `Flows`, `Newsletters`, `Themes`, `Footers`, `Components`, `Assets` and
  `SendingAddresses` resources, `Lists.GetAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync` and `SetFooterAsync`, `Fields.CreateAsync` and
  `DeleteAsync`, `Contacts.BatchAsync`, `DeleteAsync`, `SuppressionAsync` and `SuppressionRemoveAsync`, and `Suppressions.SettingsAsync` and
  `UpdateSettingsAsync`.
- Contacts are found by user id: `UpsertContactRequest.UserId`, `Language` and `Subscribed`, `ListContactsRequest.UserId`,
  `Contacts.AddTagByUserIdAsync` and `RemoveTagByUserIdAsync`.

## [0.1.0] - 2026-12-11

### Added

- `PrawnwireClient` for .NET 8 with sending and batch sending, message activity, suppressions, domains, members,
  plans, newsletter contacts, lists, fields, tags and hooks, agent mailboxes with their messages, threads and
  policies, and agent webhooks.
- `AddPrawnwire` for dependency injection on `IHttpClientFactory`, with the API key redacted from its logs.
- `PrawnwireException` with `Status`, `Code`, `Message` and `RetryAfter`.
- `PrawnwireWebhook.VerifySignature` for the `Prawnwire-Signature` header, with a fixed time comparison.
- No automatic retries, including the ones `HttpClient` makes by itself for requests without a body.
