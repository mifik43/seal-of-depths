-- Separate account namespace for native Godot solo cloud saves.
-- Old ChatGPT-owned accounts, payments, and expedition rooms are unchanged.
CREATE TABLE IF NOT EXISTS godot_accounts (
 id TEXT PRIMARY KEY NOT NULL CHECK(length(id)=32),
 key_hash TEXT NOT NULL UNIQUE CHECK(length(key_hash)=64),
 display_name TEXT NOT NULL CHECK(length(display_name) BETWEEN 1 AND 32),
 created_at INTEGER NOT NULL
);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS godot_sessions (
 token_hash TEXT PRIMARY KEY NOT NULL CHECK(length(token_hash)=64),
 account_id TEXT NOT NULL REFERENCES godot_accounts(id) ON DELETE CASCADE,
 created_at INTEGER NOT NULL,
 expires_at INTEGER NOT NULL CHECK(expires_at>created_at)
);
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS godot_sessions_owner ON godot_sessions(account_id,expires_at);
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS godot_sessions_expiry ON godot_sessions(expires_at);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS godot_slots (
 account_id TEXT NOT NULL REFERENCES godot_accounts(id) ON DELETE CASCADE,
 slot INTEGER NOT NULL CHECK(typeof(slot)='integer' AND slot BETWEEN 1 AND 4),
 revision INTEGER NOT NULL CHECK(typeof(revision)='integer' AND revision BETWEEN 1 AND 9007199254740991),
 code TEXT NOT NULL CHECK(length(code)<=350000),
 hero_name TEXT NOT NULL CHECK(length(hero_name) BETWEEN 1 AND 24),
 hero_level INTEGER NOT NULL CHECK(hero_level BETWEEN 1 AND 20),
 region TEXT NOT NULL CHECK(length(region)<=24),
 updated_at INTEGER NOT NULL,
 PRIMARY KEY(account_id,slot)
);
--> statement-breakpoint
-- Anonymous global registration/login quota. No IP, email, device fingerprint or tracking identifier is stored.
CREATE TABLE IF NOT EXISTS godot_rate (
 scope TEXT NOT NULL,
 window INTEGER NOT NULL,
 hits INTEGER NOT NULL CHECK(hits BETWEEN 1 AND 1000),
 PRIMARY KEY(scope,window)
);
