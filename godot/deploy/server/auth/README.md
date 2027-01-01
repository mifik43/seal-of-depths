# Private 0.59.6 server candidate: verified email identity

**Base:** test/coop-world-server, db642ae7a58e5dbf43ca32bf3651514860c899f0, tree c866268f737b4f79565950fd8f3fcab1f58045c0. This is a private review candidate, not deployed. The Unity client, signing, production compose, router and mail are not changed here.

## Protocol (version 6, compatible)
- HTTPS POST /auth/v1/email/start with {"email":"name@example.invalid"} -> generic 202 with challenge. Caddy strips the /auth prefix. Mail codes are 8 digits, expire in 10 minutes, max 5 attempts, single use; hashed via per-request HMAC. The mail sink used in QA does not deliver email.
- HTTPS POST /auth/v1/email/verify with {"challenge":"…","code":"12345678"} -> verified token (64 lowercase hexadecimal), or generic unauthorized.
- WSS /rpg request {"type":"login_session","version":6,"token":"…"} -> protocol6 profile containing slots and private own account_id (64hex, stable opaque namespace). It is not a credential and is not accepted from public clients. The token is not returned in profile.
- Existing login with pre-shared invitation key remains compatible. Public guest and public invitation registration remain closed. Local laboratory registration remains unchanged. Existing characters and four slots persist. account_id is an additive profile field.
- Optional account migration: first sign in on a legacy WSS session with the existing key, before joining room/world, request a fresh email challenge, then send {"type":"link_email","version":6,"challenge":"…","code":"12345678"} on that same authenticated WSS. {"type":"email_link","status":"verified","token":"…"} proves both the invitation and email. Only the authenticated live WSS may choose the ID; client supplies no account ID. Do NOT publicly verify the same code first; that would create a separate account. An email already bound to another ID or an ID bound to another email is rejected, never merged. Invitation remains usable by prior clients; linking does not revoke it. Link UI must explicitly guide legacy users.
- HTTPS POST /auth/v1/logout with {"token":"…"} -> generic success; tokens revoked immediately for new WSS, and existing email WSS closes on revalidation (normally ≤34 sec; fail-closed by 40 sec). Client should also close WSS immediately. Existing legacy sessions remain independent.
- Concurrent WSS sessions for the same ID are denied (never forcefully displace an existing player). Closing the socket releases the active session, so preflight identity and world entry can use the same token. Reconnection cannot allocate a second profile.

## Separate ownership and routes
Godot remains the sole online writer of the existing account JSON. Newly allocated email IDs are stored with an explicit additive email_accounts map; older schema1 files are valid and retain legacy entries. The identity database must supply an explicit kind of **legacy** or **email**, signed by the private local service channel: a new email ID colliding with an unmarked legacy digest is rejected; a legacy link cannot create a missing account. No automatic account merge. The account JSON is not written by the identity service.

The identity service uses its own private SQLite file, HMAC key, SMTP secret and local internal shared secret; the game process receives only the internal shared secret file. It cannot access the SMTP or HMAC files. Identity process listens only on 127.0.0.1 in the game namespace, separate public and internal ports. Public port has an authenticated private proxy header and exact user API routes, and always denies /internal even with the internal header. Internal port denies all public routes, and requires private internal credential. Public caller can never select account_id. Proxy-supplied source IP must be a syntactically valid address from a loopback connection with the independent proxy secret; proxy **overwrites** source and secret headers. Arbitrary X-Forwarded-For and client-supplied headers are not trusted. If actual outer relay only exposes a shared connection IP, keep the shared bucket; do not strip/accept arbitrary forwarded headers. One shared rate bucket may be conservative.

Public mail send budgets: 3 per address/15min, 5 per trusted source/10min, 30 global/min. WSGI public and internal listeners each have 8 bounded workers, 4KiB request and 2KiB response limits, no request body/token logging. Godot asynchronous internal HTTP limit: 8 ongoing, 8 attempts/sec globally + one attempt/sec per peer, timeout 4 seconds, response cap 2048 bytes, zero redirects, fixed loopback port and fixed two internal paths. Cancel when WSS disconnected; auth failures never create profile. Session tokens are random, hashed in SQLite, expire after 30 days. No native Google/Yandex sign-in in this candidate.

## Configuration pending review (not commands to run now)
Default SEAL_EMAIL_AUTH_ENABLED empty/0: only legacy behavior. Invalid enabled config fails closed at startup. Review exact current production compose, confirm image and proxy routing, then use example Dockerfile and compose.email-auth.example.yml only as a review starting point; Docker/Caddy executables are not available in this test environment, so no claim of validated container image or live proxy.

Private host files:
- internal 64hex secret (UID10001 0600), mounted RO in game and identity containers.
- distinct proxy 64hex secret (UID10001 0600), mounted RO in identity; give independently permissioned copy to relay process which reads its own private file at startup into SEAL_AUTH_PROXY_SECRET, and overwrites outbound header. Never check this into Git or use a client-supplied value.
- distinct 64hex HMAC secret (UID10001 0600) mounted only in identity.
- SMTP app password (UID10001 0600) mounted only in identity; configure user's authorized mailbox and TLS-only endpoint 465. No password in Git or chat.
- identity directory UID10001 0700, separate from existing account JSON.
- no new host ports or public /internal route; only exact HTTPS /auth/v1/email/start, /verify, /logout plus existing /rpg. Keep inventory's unrelated virtual host unchanged.

Caddy example snippet is not complete actual infrastructure. Reuse existing TLS termination and validate the exact Caddyfile, source policy, request/path restrictions, outer proxy, private service port and secrets before publishing. Do not send live emails before the owner explicitly arranges mail test. Synthetic sink only in QA.

**Backup and rollback:** Before any real rollout, stop identity and game gracefully, snapshot existing accounts JSON plus SQLite using consistent offline backups, store private integrity manifests. No live data or secrets were read or written for this candidate. Back up the new identity DB and account JSON together; do not restart an old binary over post-email data (the old writer drops unknown additive markers). Roll back via matched backup or reviewed migration that preserves marker and new accounts, not arbitrary restore. No automatically merged or deleted accounts. Standalone identity prototype databases without explicit account kind fail closed; this is intentional because inferring kind can silently link another account.

## QA (local only)
Godot official 4.8 headless and source class cache, same baseline exact files and test suites. Synthetic local TLS fixture for WSS; no unsafe certificate flags. Tests:
python -m unittest -v test_identity.py test_mail.py test_wsgi.py test_scopes.py
python test_live_auth.py /absolute/path/to/imported/godot
The second uses synthetic loopback identity, temporary account stores, verified self-signed TLS test proxy, mail sink, no production IP or domain. Stock account/public/WSS client tests are unmodified; fixture runner and logs included separately. Local filesystem import omitted audio/media not needed for these server suites. Caddy policy/real SMTP/Docker/Unity/Android integration and native update publication remain unverified.
