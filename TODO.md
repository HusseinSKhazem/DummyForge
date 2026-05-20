# TODO (v2 ideas)

These were noted while building v1 but intentionally deferred to keep the
flagship focused.

## Auth (optional)
- Email + password login (the original spec called for this, removed by request)
- Password reset
- Allow a "claim my anonymous collections" flow when login is added

## Power features
- Multiple response scenarios per endpoint (with a switcher)
- Conditional matching by request body / headers / query
- OpenAPI / Postman import
- Forking and public sharing
- AI-generated example responses from a path

## Reliability
- Rate limit per browser cookie / IP on the mock-serving route
- Optional auth header check before serving (lock a collection)
- Postgres backend for multi-host deployments

## UX polish
- Drag-to-reorder endpoints in the sidebar
- Endpoint search / filter when the list gets long
- Diff view between versions of a response body
- Live demo on the landing page (creates an anonymous demo mock)

## Observability
- Per-endpoint counters (req/min, avg latency, top status codes)
- Export hits as CSV / NDJSON
