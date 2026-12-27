CREATE TABLE IF NOT EXISTS solo_saves (
 user_id TEXT PRIMARY KEY NOT NULL,
 revision INTEGER NOT NULL CHECK (revision > 0),
 state_json TEXT NOT NULL,
 updated_at INTEGER NOT NULL
);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS coop_rooms (
 id TEXT PRIMARY KEY NOT NULL,
 invite TEXT NOT NULL UNIQUE,
 owner_id TEXT NOT NULL,
 revision INTEGER NOT NULL CHECK (revision > 0),
 state_json TEXT NOT NULL,
 members_json TEXT NOT NULL,
 closed INTEGER NOT NULL DEFAULT 0 CHECK (closed IN (0,1)),
 created_at INTEGER NOT NULL,
 updated_at INTEGER NOT NULL
);
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS coop_rooms_owner_open ON coop_rooms(owner_id, closed, created_at);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS coop_members (
 room_id TEXT NOT NULL REFERENCES coop_rooms(id) ON DELETE CASCADE,
 user_id TEXT NOT NULL,
 PRIMARY KEY (room_id, user_id)
);
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS coop_members_user ON coop_members(user_id, room_id);
