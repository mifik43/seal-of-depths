-- Slot 1 is the original solo_saves row. Never copy or replace it during migration.
CREATE TABLE IF NOT EXISTS account_saves (
 user_id TEXT NOT NULL,
 slot INTEGER NOT NULL CHECK(typeof(slot)='integer' AND slot BETWEEN 2 AND 4),
 revision INTEGER NOT NULL CHECK(typeof(revision)='integer' AND revision BETWEEN 1 AND 9007199254740991),
 state_json TEXT NOT NULL CHECK(length(state_json)<=200000),
 updated_at INTEGER NOT NULL,
 PRIMARY KEY(user_id, slot)
);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS account_profiles (
 user_id TEXT PRIMARY KEY NOT NULL,
 revision INTEGER NOT NULL CHECK(typeof(revision)='integer' AND revision BETWEEN 1 AND 9007199254740991),
 display_name TEXT NOT NULL CHECK(length(display_name)<=40),
 compact INTEGER NOT NULL CHECK(compact IN (0,1)),
 show_history INTEGER NOT NULL CHECK(show_history IN (0,1)),
 updated_at INTEGER NOT NULL
);
--> statement-breakpoint
-- Independent ledger: no foreign key to client-controlled solo save, no money in local saves.
CREATE TABLE IF NOT EXISTS premium_wallets (
 user_id TEXT PRIMARY KEY NOT NULL,
 balance INTEGER NOT NULL DEFAULT 0 CHECK(typeof(balance)='integer' AND balance BETWEEN 0 AND 1000000000),
 revision INTEGER NOT NULL DEFAULT 0 CHECK(typeof(revision)='integer' AND revision BETWEEN 0 AND 9007199254740991)
);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS premium_ledger (
 user_id TEXT NOT NULL REFERENCES premium_wallets(user_id),
 operation_id TEXT NOT NULL CHECK(length(operation_id) BETWEEN 24 AND 64),
 expected_revision INTEGER NOT NULL CHECK(typeof(expected_revision)='integer' AND expected_revision BETWEEN 0 AND 9007199254740990),
 kind TEXT NOT NULL CHECK(kind IN ('verified_credit','redeem')),
 sku TEXT NOT NULL,
 delta INTEGER NOT NULL CHECK(typeof(delta)='integer' AND delta BETWEEN -1000000 AND 1000000 AND delta<>0),
 receipt_key TEXT UNIQUE,
 created_at INTEGER NOT NULL CHECK(typeof(created_at)='integer' AND created_at>=0),
 PRIMARY KEY(user_id,operation_id),
 UNIQUE(user_id,expected_revision),
 CHECK((kind='verified_credit' AND sku='crystals_100' AND delta=100 AND receipt_key IS NOT NULL AND length(receipt_key)=64)
 OR (kind='verified_credit' AND sku='crystals_300' AND delta=300 AND receipt_key IS NOT NULL AND length(receipt_key)=64)
 OR (kind='redeem' AND sku='portrait_amber' AND delta=-100 AND receipt_key IS NULL)
 OR (kind='redeem' AND sku='portrait_moon' AND delta=-150 AND receipt_key IS NULL)
 OR (kind='redeem' AND sku='skin_iron_warden' AND delta=-200 AND receipt_key IS NULL)
 OR (kind='redeem' AND sku='skin_moonmantle' AND delta=-250 AND receipt_key IS NULL))
);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS premium_entitlements (
 user_id TEXT NOT NULL REFERENCES premium_wallets(user_id),
 sku TEXT NOT NULL CHECK(sku IN ('portrait_amber','portrait_moon','skin_iron_warden','skin_moonmantle')),
 operation_id TEXT NOT NULL,
 created_at INTEGER NOT NULL,
 PRIMARY KEY(user_id,sku),
 FOREIGN KEY(user_id,operation_id) REFERENCES premium_ledger(user_id,operation_id)
);
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS premium_ledger_history ON premium_ledger(user_id,expected_revision DESC);
--> statement-breakpoint
CREATE TRIGGER IF NOT EXISTS premium_ledger_check BEFORE INSERT ON premium_ledger BEGIN
 SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM premium_wallets w WHERE w.user_id=NEW.user_id AND w.revision=NEW.expected_revision AND w.balance+NEW.delta BETWEEN 0 AND 1000000000)
 THEN RAISE(ABORT,'wallet_revision_or_balance') END;
 SELECT CASE WHEN NEW.kind='redeem' AND EXISTS (SELECT 1 FROM premium_entitlements e WHERE e.user_id=NEW.user_id AND e.sku=NEW.sku)
 THEN RAISE(ABORT,'entitlement_exists') END;
END;
--> statement-breakpoint
CREATE TRIGGER IF NOT EXISTS premium_ledger_apply AFTER INSERT ON premium_ledger BEGIN
 UPDATE premium_wallets SET balance=balance+NEW.delta,revision=revision+1 WHERE user_id=NEW.user_id;
 INSERT INTO premium_entitlements(user_id,sku,operation_id,created_at)
 SELECT NEW.user_id,NEW.sku,NEW.operation_id,NEW.created_at WHERE NEW.kind='redeem';
END;
--> statement-breakpoint
CREATE TRIGGER IF NOT EXISTS premium_ledger_no_update BEFORE UPDATE ON premium_ledger BEGIN
 SELECT RAISE(ABORT,'immutable_ledger');
END;
--> statement-breakpoint
CREATE TRIGGER IF NOT EXISTS premium_ledger_no_delete BEFORE DELETE ON premium_ledger BEGIN
 SELECT RAISE(ABORT,'immutable_ledger');
END;
