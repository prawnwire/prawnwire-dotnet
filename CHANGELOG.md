# Changelog

All notable changes to this package are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package follows
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.0] - 2026-12-11

### Added

- `PrawnwireClient` for .NET 8 with sending and batch sending, message activity, suppressions, domains, members,
  plans, newsletter contacts, lists, fields, tags and hooks, agent mailboxes with their messages, threads and
  policies, and agent webhooks.
- `AddPrawnwire` for dependency injection on `IHttpClientFactory`, with the API key redacted from its logs.
- `PrawnwireException` with `Status`, `Code`, `Message` and `RetryAfter`.
- `PrawnwireWebhook.VerifySignature` for the `Prawnwire-Signature` header, with a fixed time comparison.
- No automatic retries, including the ones `HttpClient` makes by itself for requests without a body.
