"""Authoritative virtual-item ledger. No real-money payments or client grants.

Every mutation is serialized by SQLite BEGIN IMMEDIATE; gold/items in escrow are
not in the spendable balances. All SQL values are bound parameters.
"""
from __future__ import annotations

import hashlib
import hmac
import json
import re
import secrets
import sqlite3
import time
import uuid
from contextlib import contextmanager
from pathlib import Path

# NPC purchase price, NPC resale price. Stable IDs are server-owned, not
# arbitrary display strings supplied by the device.
ITEMS = {
    "leather": (3, 5), "iron_ingot": (5, 8), "wood": (2, 4),
    "cloth": (3, 5), "herbs": (2, 4), "nails": (2, 3),
    "leather_armor": (18, 30), "reinforced_armor": (32, 54),
    "wooden_armor": (14, 24), "healing_potion": (6, 10),
    "iron_sword": (20, 34), "wooden_shield": (10, 17),
    "cloth_robe": (12, 20), "bandage": (3, 5),
}
# Shared stable item IDs with the NPC economy.
ITEMS.update({i:(sell, buy) for i,sell,buy in [
    ("iron_ore",3,5),("steel_ingot",8,13),("shield",15,25),
    ("linen_clothing",12,20),("feathers",2,4),("wing_lining",15,25),
    ("web",2,4),("silk",5,8),("scales",4,7),("scale_cape",20,34),
    ("deep_ointment",8,13),("pearl",8,13),("pearl_infusion",10,17),
    ("wing_balm",8,13),("salt",2,4),("ash_smoke",2,4),("fantasy_venom",4,7),
    ("glass_lens",8,13),("charcoal",2,4),("resin",2,4),("crystal",8,13),
    ("grain",2,4),("bread",3,5),("stone",2,4),("brick",3,5),("sand",1,2),
    ("glass",4,7),("plank",3,5),("ship_hull",36,60),("ring",16,27),
    ("sword",20,34),("leather_strips",3,5),("boots",12,20),("staff",20,34),
    ("mana_potion",7,12),("ash",2,4),("iron_armor",28,47),("pearl_ring",22,37),
    ("salt_tincture",7,12),("steel_sword",30,50),("travel_bread",4,7),
    ("stone_arch",18,30),("cut_crystal",12,20),("ship_plank",5,8)
]})
HOUSES = {
    "senate_chamber": "Сенатская торговая палата",
    "wind_exchange": "Ветряная биржа",
    "pearl_market": "Жемчужный торг",
    "crown_foundry": "Крон-Литейный ряд",
}
GAME_HOUR_SECONDS = 60
HISTORY_SECONDS = 30 * 24 * GAME_HOUR_SECONDS
def category(item):
    if item.endswith("_armor") or item in ("shield","wooden_shield","linen_clothing","cloth_robe","scale_cape","boots","wing_lining"):
        return "armor"
    if item in ("sword","iron_sword","steel_sword","staff"):
        return "weapons"
    if item in ("healing_potion","mana_potion","wing_balm","deep_ointment","pearl_infusion","salt_tincture","bandage","bread","travel_bread"):
        return "consumables"
    if item in ("ring","pearl_ring"):
        return "accessories"
    return "resources"

def buyer_fee(price): return (price*2+99)//100
def seller_fee(price): return (price*5+99)//100
def bid_step(price): return max(1,(price*5+99)//100)
def bid_escrow(price): return price+buyer_fee(price)

MERCHANTS = ("earth_market", "sky_market", "water_market", "underground_market")
# Persistent server-authoritative workshop seed. These are finite seed resources;
# all later crafts consume real merchant inventory. Player sales replenish inputs.
RECIPES = {
    "leather_armor": {"leather":3},
    "reinforced_armor": {"leather":2,"iron_ingot":2,"nails":2},
    "wooden_armor": {"wood":3,"resin":1},
    "shield": {"wood":2,"iron_ingot":1},
    "linen_clothing": {"cloth":3},
    "wing_lining": {"cloth":2,"feathers":2},
    "healing_potion": {"herbs":2},
    "deep_ointment": {"herbs":1,"salt":1},
}
WORKSHOPS = (
    ("earth_smith_ivan","earth_market","smith",("leather_armor","reinforced_armor")),
    ("under_smith_krom","underground_market","smith",("wooden_armor","shield")),
    ("sky_tailor_sirin","sky_market","tailor",("linen_clothing","wing_lining")),
    ("water_healer_aigul","water_market","healer",("healing_potion","deep_ointment")),
)
WORKSHOP_NAMES={"earth_smith_ivan":"Гурт","under_smith_krom":"Феофан","sky_tailor_sirin":"Марфа","water_healer_aigul":"Ксения"}
WORKSHOP_SEED={
    "earth_market":{"leather":12,"iron_ingot":8,"nails":8},
    "underground_market":{"wood":14,"resin":4,"iron_ingot":5},
    "sky_market":{"cloth":14,"feathers":8},
    "water_market":{"herbs":16,"salt":8},
}
MAX_CATCHUP=48
# One active second = 1000 units; one fully idle second = 1 unit.
# Presence expires even while a token itself remains valid.
ACTIVE_WINDOW_SECONDS=120
ACTIVE_RATE_UNITS=1000
OFFLINE_RATE_UNITS=1
WORLD_TICK_UNITS=GAME_HOUR_SECONDS*ACTIVE_RATE_UNITS
MAX_AMOUNT = 1_000_000_000
MAX_QUANTITY = 1_000
MAX_STACKS = 12
TOKEN_TTL = 7 * 86400
PASSWORD_ITERATIONS = 600_000
SCHEMA = """
CREATE TABLE IF NOT EXISTS accounts(
 id TEXT PRIMARY KEY, username TEXT UNIQUE NOT NULL, password_hash BLOB NOT NULL,
 salt BLOB NOT NULL, gold INTEGER NOT NULL CHECK(typeof(gold)='integer' AND gold >= 0), created INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS sessions(
 token_hash TEXT PRIMARY KEY, account TEXT NOT NULL REFERENCES accounts(id),
 expires INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS inventory(
 account TEXT NOT NULL REFERENCES accounts(id), item TEXT NOT NULL,
 qty INTEGER NOT NULL CHECK(typeof(qty)='integer' AND qty >= 0), PRIMARY KEY(account,item)
);
CREATE TABLE IF NOT EXISTS merchant(
 id TEXT PRIMARY KEY, gold INTEGER NOT NULL CHECK(typeof(gold)='integer' AND gold>=0)
);
CREATE TABLE IF NOT EXISTS merchant_inventory(
 merchant TEXT NOT NULL REFERENCES merchant(id), item TEXT NOT NULL,
 qty INTEGER NOT NULL CHECK(typeof(qty)='integer' AND qty>=0), PRIMARY KEY(merchant,item)
);
CREATE TABLE IF NOT EXISTS listings(
 id TEXT PRIMARY KEY, seller TEXT NOT NULL REFERENCES accounts(id),
 item TEXT NOT NULL, qty INTEGER NOT NULL CHECK(qty>0),
 kind TEXT NOT NULL CHECK(kind IN ('fixed','auction')),
 price INTEGER NOT NULL CHECK(price>0), house TEXT NOT NULL, buyout INTEGER NOT NULL DEFAULT 0 CHECK(buyout>=0), high_bid INTEGER NOT NULL DEFAULT 0 CHECK(high_bid>=0),
 bidder TEXT REFERENCES accounts(id), expires INTEGER NOT NULL,
 status TEXT NOT NULL CHECK(status IN ('open','sold','cancelled','expired')),
 CHECK ((bidder IS NULL AND high_bid=0) OR (bidder IS NOT NULL AND high_bid>0))
);
CREATE INDEX IF NOT EXISTS listings_expiry ON listings(status,expires);
CREATE TABLE IF NOT EXISTS auction_history(
 listing TEXT PRIMARY KEY REFERENCES listings(id), house TEXT NOT NULL, item TEXT NOT NULL,
 qty INTEGER NOT NULL CHECK(qty>0), price INTEGER NOT NULL CHECK(price>0),
 seller_fee INTEGER NOT NULL CHECK(seller_fee>=0), buyer_fee INTEGER NOT NULL CHECK(buyer_fee>=0), sold_at INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS auction_history_time ON auction_history(sold_at);
CREATE TABLE IF NOT EXISTS offers(
 id TEXT PRIMARY KEY, sender TEXT NOT NULL REFERENCES accounts(id),
 target TEXT NOT NULL REFERENCES accounts(id), offered TEXT NOT NULL,
 requested TEXT NOT NULL, offered_gold INTEGER NOT NULL CHECK(offered_gold>=0),
 requested_gold INTEGER NOT NULL CHECK(requested_gold>=0),
 expires INTEGER NOT NULL,
 status TEXT NOT NULL CHECK(status IN ('open','accepted','cancelled','expired'))
);
CREATE INDEX IF NOT EXISTS offers_expiry ON offers(status,expires);
-- Player material-delivery contracts. Adding this table is compatible
-- with all previously created market databases; no legacy table is altered.
CREATE TABLE IF NOT EXISTS contracts(
 id TEXT PRIMARY KEY, requester TEXT NOT NULL REFERENCES accounts(id),
 item TEXT NOT NULL, qty INTEGER NOT NULL CHECK(typeof(qty)='integer' AND qty>0),
 reward INTEGER NOT NULL CHECK(typeof(reward)='integer' AND reward>0),
 created INTEGER NOT NULL, expires INTEGER NOT NULL,
 fulfiller TEXT REFERENCES accounts(id),
 status TEXT NOT NULL CHECK(status IN ('open','fulfilled','cancelled','expired')),
 CHECK ((status='fulfilled' AND fulfiller IS NOT NULL AND fulfiller<>requester)
     OR (status<>'fulfilled' AND fulfiller IS NULL))
);
CREATE INDEX IF NOT EXISTS contracts_expiry ON contracts(status,expires);
CREATE INDEX IF NOT EXISTS contracts_requester ON contracts(requester,status,created);
CREATE INDEX IF NOT EXISTS contracts_fulfiller ON contracts(fulfiller);
CREATE TABLE IF NOT EXISTS world_state(
 singleton INTEGER PRIMARY KEY CHECK(singleton=1), tick_at INTEGER NOT NULL, tick INTEGER NOT NULL
);
CREATE TABLE IF NOT EXISTS world_clock(
 singleton INTEGER PRIMARY KEY CHECK(singleton=1), real_at INTEGER NOT NULL,
 remainder_units INTEGER NOT NULL CHECK(typeof(remainder_units)='integer' AND remainder_units>=0)
);
CREATE TABLE IF NOT EXISTS world_presence(
 token_hash TEXT PRIMARY KEY REFERENCES sessions(token_hash) ON DELETE CASCADE,
 active_until INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS presence_expiry ON world_presence(active_until);
CREATE TABLE IF NOT EXISTS workshop(
 id TEXT PRIMARY KEY, merchant TEXT NOT NULL REFERENCES merchant(id), role TEXT NOT NULL,
 skill INTEGER NOT NULL CHECK(skill>=0), known TEXT NOT NULL, crafted INTEGER NOT NULL CHECK(crafted>=0)
);
CREATE TABLE IF NOT EXISTS world_log(
 id INTEGER PRIMARY KEY AUTOINCREMENT, tick INTEGER NOT NULL, actor TEXT NOT NULL, action TEXT NOT NULL, detail TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS receipts(
 account TEXT NOT NULL REFERENCES accounts(id), request_id TEXT NOT NULL,
 operation TEXT NOT NULL, digest TEXT NOT NULL, response TEXT NOT NULL,
 PRIMARY KEY(account,request_id)
);
"""


class EconomyError(Exception):
    def __init__(self, status, code, message):
        super().__init__(message)
        self.status, self.code, self.message = status, code, message


def fail(status, code, message):
    raise EconomyError(status, code, message)


def number(value, lower, upper, label):
    if type(value) is not int or not lower <= value <= upper:
        fail(400, "invalid_value", f"{label} must be an integer in {lower}..{upper}")
    return value


def string(value, label, pattern):
    if not isinstance(value, str) or len(value)>256 or not re.fullmatch(pattern, value):
        fail(400, "invalid_value", f"Invalid {label}")
    return value


def item_id(value):
    if not isinstance(value, str) or value not in ITEMS:
        fail(400, "invalid_item", "Unknown item")
    return value


def assets(value):
    if not isinstance(value, dict) or len(value) > MAX_STACKS:
        fail(400, "invalid_items", f"Expected an item quantity object of at most {MAX_STACKS} entries")
    result = {}
    for item, qty in value.items():
        result[item_id(item)] = number(qty, 1, MAX_QUANTITY, "quantity")
    return result


def normalized_name(value):
    return string(value, "username", r"[A-Za-z0-9_]{3,24}").lower()


def valid_password(value):
    if not isinstance(value, str) or not 10 <= len(value) <= 128:
        fail(400, "invalid_password", "Password must contain 10..128 characters")
    try:
        return value.encode("utf-8")
    except UnicodeEncodeError:
        fail(400, "invalid_password", "Password contains invalid characters")


def password_hash(password_bytes, salt):
    return hashlib.pbkdf2_hmac("sha256", password_bytes, salt, PASSWORD_ITERATIONS)


def token_hash(token):
    return hashlib.sha256(token.encode("ascii")).hexdigest()


def json_value(value):
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"), sort_keys=True)


class Economy:
    def __init__(self, path, clock=None):
        self.path = str(Path(path).resolve())
        self.clock = clock or time.time
        db=self.connect()
        try:
            db.execute("PRAGMA journal_mode=WAL")
            db.executescript(SCHEMA)
            # Seed a finite purse per merchant once, never reset merchant stock on restart.
            db.executemany("INSERT OR IGNORE INTO merchant(id,gold) VALUES(?,2000)",
                           [(merchant,) for merchant in MERCHANTS])
            db.execute("BEGIN IMMEDIATE")
            if db.execute("INSERT OR IGNORE INTO world_state VALUES(1,?,0)",(self.now(),)).rowcount:
                for merchant,stock in WORKSHOP_SEED.items():
                    for item,qty in stock.items():self.merchant_stack(db,merchant,item,qty)
            db.execute("INSERT OR IGNORE INTO world_clock(singleton,real_at,remainder_units) "
                       "SELECT 1,tick_at,0 FROM world_state WHERE singleton=1")
            for actor,merchant,role,choices in WORKSHOPS:
                db.execute("INSERT OR IGNORE INTO workshop VALUES(?,?,?,0,?,0)",(actor,merchant,role,json_value([choices[0]])))
            db.commit()
        except BaseException:
            db.rollback()
            raise
        finally:
            db.close()

    def connect(self):
        db = sqlite3.connect(self.path, isolation_level=None, timeout=15)
        db.row_factory = sqlite3.Row
        db.execute("PRAGMA foreign_keys=ON")
        db.execute("PRAGMA busy_timeout=15000")
        return db

    @contextmanager
    def transaction(self):
        db = self.connect()
        try:
            db.execute("BEGIN IMMEDIATE")
            yield db
            db.commit()
        except BaseException:
            db.rollback()
            raise
        finally:
            db.close()

    def now(self):
        return int(self.clock())

    @staticmethod
    def gold(db, account):
        row = db.execute("SELECT gold FROM accounts WHERE id=?", (account,)).fetchone()
        if row is None:
            fail(404, "account_not_found", "Account not found")
        return row[0]

    @classmethod
    def credit(cls, db, account, delta):
        if not delta:
            return
        if cls.gold(db, account) + delta < 0:
            fail(409, "insufficient_gold", "Not enough spendable gold")
        db.execute("UPDATE accounts SET gold=gold+? WHERE id=?", (delta, account))

    @staticmethod
    def stack(db, account, item, delta):
        current = db.execute("SELECT qty FROM inventory WHERE account=? AND item=?",
                             (account, item)).fetchone()
        qty = (current[0] if current else 0) + delta
        if qty < 0:
            fail(409, "insufficient_items", "Not enough spendable items")
        if qty == 0:
            db.execute("DELETE FROM inventory WHERE account=? AND item=?", (account, item))
        else:
            db.execute("INSERT INTO inventory(account,item,qty) VALUES(?,?,?) "
                       "ON CONFLICT(account,item) DO UPDATE SET qty=excluded.qty", (account, item, qty))

    @classmethod
    def transfer_assets(cls, db, account, items, gold, sign):
        cls.credit(db, account, sign * gold)
        for item, qty in items.items():
            cls.stack(db, account, item, sign * qty)

    def issue_token(self, db, account):
        token = secrets.token_urlsafe(32)
        expires = self.now() + TOKEN_TTL
        # Account for elapsed time before changing the set of active sessions.
        self.advance_world(db)
        db.execute("DELETE FROM sessions WHERE expires<=?", (self.now(),))
        db.execute("INSERT INTO sessions VALUES(?,?,?)", (token_hash(token), account, expires))
        self.mark_presence(db,token)
        return {"account_id": account, "token": token, "expires": expires}

    def register(self, username, password):
        username = normalized_name(username)
        raw = valid_password(password)
        salt = secrets.token_bytes(16)
        pw_hash = password_hash(raw, salt)
        account = uuid.uuid4().hex
        with self.transaction() as db:
            if db.execute("SELECT 1 FROM accounts WHERE username=?", (username,)).fetchone():
                fail(409, "name_taken", "Username is taken")
            db.execute("INSERT INTO accounts VALUES(?,?,?,?,?,?)",
                       (account, username, pw_hash, salt, 100, self.now()))
            # One starter grant per account. Re-login never reallocates assets.
            for item, qty in {"leather": 4, "wood": 4, "herbs": 2, "healing_potion": 2}.items():
                self.stack(db, account, item, qty)
            return self.issue_token(db, account)

    def login(self, username, password):
        username, raw = normalized_name(username), valid_password(password)
        db = self.connect()
        try:
            row = db.execute("SELECT id,password_hash,salt FROM accounts WHERE username=?", (username,)).fetchone()
        finally:
            db.close()
        # A missing account still incurs password hashing to reduce timing leaks.
        expected = password_hash(raw, row["salt"] if row else bytes(16))
        if not row or not hmac.compare_digest(expected, row["password_hash"]):
            fail(401, "invalid_credentials", "Invalid username or password")
        with self.transaction() as db:
            return self.issue_token(db, row["id"])

    def authenticate(self, db, token):
        if not isinstance(token, str) or not re.fullmatch(r"[A-Za-z0-9_-]{43}", token):
            fail(401, "unauthorized", "Valid bearer token required")
        row = db.execute("SELECT account FROM sessions WHERE token_hash=? AND expires>?",
                         (token_hash(token), self.now())).fetchone()
        if not row:
            fail(401, "unauthorized", "Valid bearer token required")
        return row[0]

    def logout(self, token):
        with self.transaction() as db:
            self.authenticate(db, token)
            self.advance_world(db)
            db.execute("DELETE FROM sessions WHERE token_hash=?", (token_hash(token),))
        return {"ok": True}

    def expire(self, db):
        now = self.now()
        for row in db.execute("SELECT * FROM listings WHERE status='open' AND expires<=?", (now,)).fetchall():
            if row["bidder"]:
                # Auction winner's payment was already reserved at bid time.
                self.settle_listing(db, row, row["bidder"], row["high_bid"])
                status = "sold"
            else:
                self.stack(db, row["seller"], row["item"], row["qty"])
                status = "expired"
            db.execute("UPDATE listings SET status=? WHERE id=?", (status, row["id"]))
        for row in db.execute("SELECT * FROM offers WHERE status='open' AND expires<=?", (now,)).fetchall():
            self.transfer_assets(db, row["sender"], json.loads(row["offered"]), row["offered_gold"], 1)
            db.execute("UPDATE offers SET status='expired' WHERE id=?", (row["id"],))

        # Reward was escrowed at creation. Release only once for an open contract.
        for row in db.execute("SELECT id,requester,reward FROM contracts WHERE status='open' AND expires<=?",(now,)).fetchall():
            self.credit(db,row["requester"],row["reward"])
            db.execute("UPDATE contracts SET status='expired' WHERE id=?",(row["id"],))

    def settle_listing(self, db, row, buyer, amount):
        # Bid or buy already removed price and buyer fee from spendable funds.
        self.credit(db, row["seller"], amount-seller_fee(amount))
        self.stack(db, buyer, row["item"], row["qty"])
        db.execute("INSERT INTO auction_history VALUES(?,?,?,?,?,?,?,?)",
                   (row["id"],row["house"],row["item"],row["qty"],amount,
                    seller_fee(amount),buyer_fee(amount),self.now()))

    @staticmethod
    def merchant_stack(db,merchant,item,delta):
        current=db.execute("SELECT qty FROM merchant_inventory WHERE merchant=? AND item=?",(merchant,item)).fetchone()
        qty=(current[0] if current else 0)+delta
        if qty<0:fail(409,"out_of_stock","Merchant stock is insufficient")
        if qty:
            db.execute("INSERT INTO merchant_inventory VALUES(?,?,?) ON CONFLICT(merchant,item) DO UPDATE SET qty=excluded.qty",(merchant,item,qty))
        else:
            db.execute("DELETE FROM merchant_inventory WHERE merchant=? AND item=?",(merchant,item))

    def mark_presence(self,db,token):
        # Called only after successful token authentication (or issuance).
        # Never backdate the presence interval on wall-clock corrections.
        t=token_hash(token)
        row=db.execute("SELECT expires FROM sessions WHERE token_hash=?",(t,)).fetchone()
        until=min(row["expires"],self.now()+ACTIVE_WINDOW_SECONDS)
        db.execute("INSERT INTO world_presence VALUES(?,?) ON CONFLICT(token_hash) "
                   "DO UPDATE SET active_until=MAX(active_until,excluded.active_until)",(t,until))

    def advance_world(self, db):
        state=db.execute("SELECT tick_at,tick FROM world_state WHERE singleton=1").fetchone()
        wc=db.execute("SELECT real_at,remainder_units FROM world_clock WHERE singleton=1").fetchone()
        now=max(wc["real_at"],self.now())
        # All new presence records are established only after accounting
        # through 'now'. Thus every extant presence interval began at or
        # before this clock's real_at; their union ends at the latest expiry.
        last_online=db.execute("SELECT MAX(MIN(p.active_until,s.expires)) FROM world_presence p "
                               "JOIN sessions s ON s.token_hash=p.token_hash").fetchone()[0]
        active_seconds=max(0,min(now,last_online or wc["real_at"])-wc["real_at"])
        idle_seconds=now-wc["real_at"]-active_seconds
        units=wc["remainder_units"]+active_seconds*ACTIVE_RATE_UNITS+idle_seconds*OFFLINE_RATE_UNITS
        elapsed,remainder=divmod(units,WORLD_TICK_UNITS)
        steps=min(MAX_CATCHUP,elapsed)
        # Persist fractions and elapsed wall time even when zero ticks were
        # completed. Long downtime discards only full ticks above the cap.
        db.execute("UPDATE world_clock SET real_at=?,remainder_units=? WHERE singleton=1",(now,remainder))
        db.execute("UPDATE world_state SET tick_at=? WHERE singleton=1",(now,))
        if not steps:return
        tick=state["tick"]
        for _ in range(steps):
            tick+=1
            for actor,merchant,role,choices in WORKSHOPS:
                npc=db.execute("SELECT * FROM workshop WHERE id=?",(actor,)).fetchone()
                known=json.loads(npc["known"])
                skill=npc["skill"]
                stock=dict(db.execute("SELECT item,qty FROM merchant_inventory WHERE merchant=?",(merchant,)))
                possible=lambda recipe:all(stock.get(i,0)>=q for i,q in RECIPES[recipe].items())
                # Independently discover an advanced craft after practice and
                # exposure to its material requirements; never learn from a client grant.
                if skill>=2 and len(known)==1 and possible(choices[1]):
                    known.append(choices[1])
                    db.execute("INSERT INTO world_log(tick,actor,action,detail) VALUES(?,?,?,?)",(tick,actor,"discovered",choices[1]))
                available=[recipe for recipe in reversed(known) if possible(recipe)]
                if not available:
                    db.execute("UPDATE workshop SET known=? WHERE id=?",(json_value(known),actor))
                    continue
                recipe=available[0]
                for item,qty in RECIPES[recipe].items():self.merchant_stack(db,merchant,item,-qty)
                self.merchant_stack(db,merchant,recipe,1)
                db.execute("UPDATE workshop SET skill=?,known=?,crafted=crafted+1 WHERE id=?",(skill+1,json_value(known),actor))
                db.execute("INSERT INTO world_log(tick,actor,action,detail) VALUES(?,?,?,?)",(tick,actor,"crafted",json_value({"item":recipe,"inputs":RECIPES[recipe]})))
            if tick%4==0:
                # The caravan moves a real physical stack, not a duplicated stock record.
                index=(tick//4-1)%len(MERCHANTS);source=MERCHANTS[index];target=MERCHANTS[(index+1)%len(MERCHANTS)]
                row=db.execute("SELECT item,qty FROM merchant_inventory WHERE merchant=? AND qty>=4 ORDER BY qty DESC,item LIMIT 1",(source,)).fetchone()
                if row:
                    item,qty=row["item"],min(2,row["qty"]-2)
                    self.merchant_stack(db,source,item,-qty);self.merchant_stack(db,target,item,qty)
                    db.execute("INSERT INTO world_log(tick,actor,action,detail) VALUES(?,?,?,?)",(tick,"caravan","transport",json_value({"from":source,"to":target,"item":item,"qty":qty})))
        # Retain fractional time; when offline longer than the cap, discard
        # excess elapsed hours rather than creating an unbounded crafting burst.
        db.execute("UPDATE world_state SET tick=? WHERE singleton=1",(tick,))
        db.execute("DELETE FROM world_log WHERE tick<?",(max(0,tick-720),))

    def sweep(self):
        with self.transaction() as db:
            self.expire(db)
            self.advance_world(db)

    def read(self, token, resource, filters=None):
        with self.transaction() as db:
            account = self.authenticate(db, token)
            self.expire(db)
            self.advance_world(db)
            self.mark_presence(db,token)
            if resource == "contracts":
                # Active jobs are public to authenticated players. Finished
                # history is visible only to the requesting/delivering account.
                rows=db.execute(
                    "SELECT c.id,c.requester,a.username AS requester_name,c.item,c.qty,c.reward,"
                    "c.created,c.expires,c.fulfiller,c.status FROM contracts c JOIN accounts a ON a.id=c.requester "
                    "WHERE c.status='open' OR c.requester=? OR c.fulfiller=? "
                    "ORDER BY CASE WHEN c.requester=? OR c.fulfiller=? THEN 0 ELSE 1 END,"
                    "CASE WHEN c.status='open' THEN 0 ELSE 1 END,c.created DESC,c.id LIMIT 200",
                    (account,account,account,account))
                result=[]
                for row in rows:
                    contract=dict(row)
                    # No player-controlled quest descriptions; client may localize the item.
                    contract["title"]="Доставка: "+row["item"]+" ×"+str(row["qty"])
                    contract["mine"]=row["requester"]==account
                    result.append(contract)
                return {"contracts":result}
            if resource == "world":
                state=dict(db.execute("SELECT tick_at,tick FROM world_state WHERE singleton=1").fetchone())
                state["clock_remainder_units"]=db.execute("SELECT remainder_units FROM world_clock WHERE singleton=1").fetchone()[0]
                state["active_players"]=db.execute("SELECT COUNT(DISTINCT s.account) FROM world_presence p JOIN sessions s ON s.token_hash=p.token_hash WHERE p.active_until>? AND s.expires>?",(self.now(),self.now())).fetchone()[0]
                state["offline_rate_permille"]=OFFLINE_RATE_UNITS
                state["workshops"]=[dict(row) for row in db.execute("SELECT * FROM workshop ORDER BY id")]
                for npc in state["workshops"]:
                    npc["known"]=json.loads(npc["known"])
                    npc["name"]=WORKSHOP_NAMES[npc["id"]]
                state["events"]=[dict(row) for row in db.execute("SELECT tick,actor,action,detail FROM world_log ORDER BY id DESC LIMIT 50")]
                return state
            if resource == "me":
                user = dict(db.execute("SELECT id,username,gold,created FROM accounts WHERE id=?",
                                       (account,)).fetchone())
                user["inventory"] = dict(db.execute(
                    "SELECT item,qty FROM inventory WHERE account=? ORDER BY item", (account,)))
                user["stacks"]=[{"item":i,"qty":q} for i,q in user["inventory"].items()]
                return user
            if resource == "catalog":
                return {"houses":HOUSES,"house_list":[{"id":h,"name":n} for h,n in HOUSES.items()],"items":[{"id":i,"category":category(i),"player_buy_price":p[1],"player_sell_price":p[0]} for i,p in ITEMS.items()],
                        "game_hour_seconds":GAME_HOUR_SECONDS}
            if resource in ("listings","history"):
                filters=filters or {}
                if set(filters)-{"house","item","category"}:
                    fail(400,"invalid_filter","Unknown filter")
                house=filters.get("house")
                item=filters.get("item")
                cat=filters.get("category")
                if house is not None and house not in HOUSES:fail(400,"invalid_house","Unknown auction house")
                if item is not None:item_id(item)
                if cat is not None and cat not in {category(i) for i in ITEMS}:fail(400,"invalid_category","Unknown category")
                if resource=="listings":
                    rows=db.execute("SELECT id,seller,item,qty,kind,price,house,buyout,high_bid,bidder,expires,status FROM listings "
                                    "WHERE status='open' ORDER BY expires,id").fetchall()
                else:
                    rows=db.execute("SELECT listing,house,item,qty,price,seller_fee,buyer_fee,sold_at FROM auction_history "
                                    "WHERE sold_at>=? ORDER BY sold_at DESC,listing", (self.now()-HISTORY_SECONDS,)).fetchall()
                result=[]
                for row in rows:
                    if house is not None and row["house"]!=house:continue
                    if item is not None and row["item"]!=item:continue
                    if cat is not None and category(row["item"])!=cat:continue
                    r=dict(row);r["category"]=category(r["item"])
                    if resource=="listings":r["minimum_bid"]=r["price"] if not r["high_bid"] else r["high_bid"]+bid_step(r["high_bid"])
                    result.append(r)
                    if len(result)>=200:break
                return {resource:result}
            if resource == "offers":
                # Only sender/target can see a direct offer. Closed rows shown for reconnection.
                result = []
                for row in db.execute("SELECT * FROM offers WHERE sender=? OR target=? ORDER BY expires DESC LIMIT 200",
                                      (account, account)):
                    offer = dict(row)
                    offer["offered"] = json.loads(offer["offered"])
                    offer["requested"] = json.loads(offer["requested"])
                    offer["offered_stacks"]=[{"item":i,"qty":q} for i,q in offer["offered"].items()]
                    offer["requested_stacks"]=[{"item":i,"qty":q} for i,q in offer["requested"].items()]
                    result.append(offer)
                return {"offers": result}
            if resource == "players":
                return {"players": [dict(row) for row in db.execute(
                    "SELECT id,username FROM accounts WHERE id<>? ORDER BY username LIMIT 200", (account,))]}
            if resource == "merchants":
                result = []
                for m in MERCHANTS:
                    stock=dict(db.execute("SELECT item,qty FROM merchant_inventory WHERE merchant=? ORDER BY item",(m,)))
                    prices=[{"item":i,"qty":stock.get(i,0),"buy_price":p[1],"sell_price":p[0],
                             "player_buy_price":p[1],"player_sell_price":p[0]} for i,p in ITEMS.items()]
                    result.append({"id":m,"stock":stock,
                        "stacks":[r for r in prices if r["qty"]>0],"price_table":prices,
                        "buy_prices":{i:p[0] for i,p in ITEMS.items()},
                        "sell_prices":{i:p[1] for i,p in ITEMS.items()}})
                return {"merchants": result}
            fail(404, "unknown_resource", "Unknown resource")

    def mutate(self, token, operation, payload):
        if not isinstance(payload, dict):
            fail(400, "invalid_body", "JSON object required")
        request_id = string(payload.get("request_id"), "request_id", r"[A-Za-z0-9_-]{8,64}")
        body = {k: v for k, v in payload.items() if k != "request_id"}
        digest = hashlib.sha256(json_value(body).encode()).hexdigest()
        handlers = {
            "listings/create": self.list_create,
            "listings/buy": self.list_buy,
            "listings/bid": self.list_bid,
            "listings/cancel": self.list_cancel,
            "offers/create": self.offer_create,
            "offers/accept": self.offer_accept,
            "offers/cancel": self.offer_cancel,
            "contracts/create": self.contract_create,
            "contracts/fulfill": self.contract_fulfill,
            "contracts/cancel": self.contract_cancel,
            "merchants/sell": self.merchant_sell,
            "merchants/buy": self.merchant_buy,
        }
        if operation not in handlers:
            fail(404, "unknown_operation", "Unknown operation")
        with self.transaction() as db:
            account = self.authenticate(db, token)
            self.expire(db)
            self.advance_world(db)
            self.mark_presence(db,token)
            receipt = db.execute("SELECT * FROM receipts WHERE account=? AND request_id=?",
                                 (account, request_id)).fetchone()
            if receipt:
                if receipt["operation"] != operation or receipt["digest"] != digest:
                    fail(409, "request_conflict", "Request ID already used for a different operation")
                return json.loads(receipt["response"])
            response = handlers[operation](db, account, body)
            db.execute("INSERT INTO receipts VALUES(?,?,?,?,?)",
                       (account, request_id, operation, digest, json_value(response)))
            return response

    @staticmethod
    def exact_fields(payload, expected):
        if set(payload) != set(expected):
            fail(400, "invalid_fields", "Unexpected or missing fields")

    @staticmethod
    def listing(db, payload):
        listing_id = string(payload.get("id"), "listing ID", r"[a-f0-9]{32}")
        row = db.execute("SELECT * FROM listings WHERE id=?", (listing_id,)).fetchone()
        if not row or row["status"] != "open":
            fail(409, "listing_closed", "Listing is unavailable")
        return row

    def list_create(self, db, account, body):
        self.exact_fields(body, ("item", "qty", "kind", "price", "duration_hours","house","buyout"))
        item, qty = item_id(body["item"]), number(body["qty"], 1, MAX_QUANTITY, "quantity")
        price = number(body["price"], 1, MAX_AMOUNT, "price")
        duration = number(body["duration_hours"], 12, 48, "in-game duration")*GAME_HOUR_SECONDS
        kind = body["kind"]
        house=body["house"]
        buyout=number(body["buyout"],0,MAX_AMOUNT,"buyout")
        if kind not in ("fixed", "auction"):
            fail(400, "invalid_kind", "Listing kind must be fixed or auction")
        if not isinstance(house,str) or house not in HOUSES:
            fail(400,"invalid_house","Unknown auction house")
        if (kind=="fixed" and buyout!=0) or (kind=="auction" and buyout and buyout<price):
            fail(400,"invalid_buyout","Buyout must be zero or at least the opening price for an auction")
        if db.execute("SELECT COUNT(*) FROM listings WHERE seller=? AND status='open'", (account,)).fetchone()[0] >= 100:
            fail(409, "limit", "Too many open listings")
        self.stack(db, account, item, -qty)
        lid = uuid.uuid4().hex
        db.execute("INSERT INTO listings(id,seller,item,qty,kind,price,expires,status,house,buyout) VALUES(?,?,?,?,?,?,?,'open',?,?)",
                   (lid, account, item, qty, kind, price, self.now()+duration,house,buyout))
        return {"id": lid, "status": "open"}

    def list_buy(self, db, account, body):
        self.exact_fields(body, ("id",))
        row = self.listing(db, body)
        price=row["price"] if row["kind"]=="fixed" else row["buyout"]
        if row["seller"] == account or not price:
            fail(409, "invalid_purchase", "Cannot buy own listing or an auction without buyout")
        if row["bidder"]==account:
            self.credit(db,account,-(bid_escrow(price)-bid_escrow(row["high_bid"])))
        else:
            self.credit(db,account,-bid_escrow(price))
            if row["bidder"]:self.credit(db,row["bidder"],bid_escrow(row["high_bid"]))
        self.settle_listing(db,row,account,price)
        db.execute("UPDATE listings SET bidder=?,high_bid=?,status='sold' WHERE id=?",
                   (account, price, row["id"]))
        return {"id": row["id"], "status": "sold","price":price,"buyer_fee":buyer_fee(price)}

    def list_bid(self, db, account, body):
        self.exact_fields(body, ("id", "amount"))
        row = self.listing(db, body)
        amount = number(body["amount"], 1, MAX_AMOUNT, "bid")
        if row["seller"] == account or row["kind"] != "auction":
            fail(409, "invalid_bid", "Cannot bid on own or fixed-price listing")
        minimum=row["price"] if not row["high_bid"] else row["high_bid"]+bid_step(row["high_bid"])
        if amount<minimum:
            fail(409, "low_bid", "Bid must meet the opening price or at least 5% above the current bid")
        if row["buyout"] and amount>=row["buyout"]:
            fail(409,"buyout_available","Use the buyout operation at the advertised price")
        if row["bidder"] == account:
            self.credit(db, account, -(bid_escrow(amount)-bid_escrow(row["high_bid"])))
        else:
            self.credit(db, account, -bid_escrow(amount))
            if row["bidder"]:
                self.credit(db, row["bidder"], bid_escrow(row["high_bid"]))
        db.execute("UPDATE listings SET bidder=?,high_bid=? WHERE id=?", (account, amount, row["id"]))
        return {"id": row["id"], "status": "open", "high_bid": amount,"escrow":bid_escrow(amount)}

    def list_cancel(self, db, account, body):
        self.exact_fields(body, ("id",))
        row = self.listing(db, body)
        if row["seller"] != account or row["bidder"]:
            fail(409, "cannot_cancel", "Only seller can cancel before the first bid")
        self.stack(db, account, row["item"], row["qty"])
        db.execute("UPDATE listings SET status='cancelled' WHERE id=?", (row["id"],))
        return {"id": row["id"], "status": "cancelled"}

    @staticmethod
    def get_offer(db, body):
        oid = string(body.get("id"), "offer ID", r"[a-f0-9]{32}")
        row = db.execute("SELECT * FROM offers WHERE id=?", (oid,)).fetchone()
        if not row or row["status"] != "open":
            fail(409, "offer_closed", "Offer is unavailable")
        return row

    def offer_create(self, db, account, body):
        self.exact_fields(body, ("target", "offered", "requested", "offered_gold", "requested_gold", "duration"))
        target = string(body["target"], "target account", r"[a-f0-9]{32}")
        if target == account or not db.execute("SELECT 1 FROM accounts WHERE id=?", (target,)).fetchone():
            fail(400, "invalid_target", "Choose another existing player")
        offered, requested = assets(body["offered"]), assets(body["requested"])
        offer_gold = number(body["offered_gold"], 0, MAX_AMOUNT, "offered gold")
        request_gold = number(body["requested_gold"], 0, MAX_AMOUNT, "requested gold")
        duration = number(body["duration"], 30, 7*86400, "duration")
        if not (offered or offer_gold) or not (requested or request_gold):
            fail(400, "empty_trade", "Both sides must include an asset")
        if db.execute("SELECT COUNT(*) FROM offers WHERE sender=? AND status='open'", (account,)).fetchone()[0] >= 100:
            fail(409, "limit", "Too many open offers")
        self.transfer_assets(db, account, offered, offer_gold, -1)
        oid = uuid.uuid4().hex
        db.execute("INSERT INTO offers VALUES(?,?,?,?,?,?,?,?,'open')",
                   (oid, account, target, json_value(offered), json_value(requested),
                    offer_gold, request_gold, self.now()+duration))
        return {"id": oid, "status": "open"}

    def offer_accept(self, db, account, body):
        self.exact_fields(body, ("id",))
        row = self.get_offer(db, body)
        if row["target"] != account:
            fail(403, "forbidden", "Only the named recipient can accept")
        offered, requested = json.loads(row["offered"]), json.loads(row["requested"])
        # Debit recipient first; can't use the offered items to fund the request.
        self.transfer_assets(db, account, requested, row["requested_gold"], -1)
        self.transfer_assets(db, row["sender"], requested, row["requested_gold"], 1)
        self.transfer_assets(db, account, offered, row["offered_gold"], 1)
        db.execute("UPDATE offers SET status='accepted' WHERE id=?", (row["id"],))
        return {"id": row["id"], "status": "accepted"}

    def offer_cancel(self, db, account, body):
        self.exact_fields(body, ("id",))
        row = self.get_offer(db, body)
        if account not in (row["sender"], row["target"]):
            fail(403, "forbidden", "Only offer participants may cancel or reject")
        self.transfer_assets(db, row["sender"], json.loads(row["offered"]), row["offered_gold"], 1)
        db.execute("UPDATE offers SET status='cancelled' WHERE id=?", (row["id"],))
        return {"id": row["id"], "status": "cancelled"}

    @staticmethod
    def get_contract(db, body):
        cid=string(body.get("id"),"contract ID",r"[a-f0-9]{32}")
        row=db.execute("SELECT * FROM contracts WHERE id=? AND status='open'",(cid,)).fetchone()
        if not row:
            fail(409,"contract_closed","Delivery contract is unavailable")
        return row

    def contract_create(self, db, account, body):
        self.exact_fields(body,("item","qty","reward","duration_hours"))
        item=item_id(body["item"])
        qty=number(body["qty"],1,MAX_QUANTITY,"quantity")
        reward=number(body["reward"],1,MAX_AMOUNT,"reward")
        duration=number(body["duration_hours"],1,48,"in-game duration")*GAME_HOUR_SECONDS
        if db.execute("SELECT COUNT(*) FROM contracts WHERE requester=? AND status='open'",(account,)).fetchone()[0]>=100:
            fail(409,"limit","Too many open contracts")
        # Reward is spendable server currency, not client-granted gold.
        self.credit(db,account,-reward)
        cid=uuid.uuid4().hex;now=self.now()
        db.execute("INSERT INTO contracts(id,requester,item,qty,reward,created,expires,status) VALUES(?,?,?,?,?,?,?,'open')",
                   (cid,account,item,qty,reward,now,now+duration))
        return {"id":cid,"status":"open","item":item,"qty":qty,"reward":reward}

    def contract_fulfill(self,db,account,body):
        self.exact_fields(body,("id",))
        row=self.get_contract(db,body)
        if row["requester"]==account:
            fail(403,"forbidden","Requester cannot fulfill their own delivery contract")
        # Only the exact registered server-owned stack is accepted, and the
        # exact escrowed reward is released. One BEGIN IMMEDIATE transaction
        # serializes fulfillment/cancellation/expiry and receipt creation.
        self.stack(db,account,row["item"],-row["qty"])
        self.stack(db,row["requester"],row["item"],row["qty"])
        self.credit(db,account,row["reward"])
        db.execute("UPDATE contracts SET status='fulfilled',fulfiller=? WHERE id=?",(account,row["id"]))
        return {"id":row["id"],"status":"fulfilled","item":row["item"],"qty":row["qty"],"reward":row["reward"]}

    def contract_cancel(self,db,account,body):
        self.exact_fields(body,("id",))
        row=self.get_contract(db,body)
        if row["requester"]!=account:
            fail(403,"forbidden","Only the requester can cancel a delivery contract")
        self.credit(db,account,row["reward"])
        db.execute("UPDATE contracts SET status='cancelled' WHERE id=?",(row["id"],))
        return {"id":row["id"],"status":"cancelled","reward":row["reward"]}

    @staticmethod
    def merchant_fields(body):
        if set(body) != {"merchant", "item", "qty"}:
            fail(400, "invalid_fields", "Unexpected or missing fields")
        merchant = body["merchant"]
        if merchant not in MERCHANTS:
            fail(400, "invalid_merchant", "Unknown merchant")
        return merchant, item_id(body["item"]), number(body["qty"], 1, MAX_QUANTITY, "quantity")

    def merchant_sell(self, db, account, body):
        merchant, item, qty = self.merchant_fields(body)
        cost = ITEMS[item][0] * qty
        purse = db.execute("SELECT gold FROM merchant WHERE id=?", (merchant,)).fetchone()[0]
        if purse < cost:
            fail(409, "merchant_purse", "Merchant cannot afford the sale")
        self.stack(db, account, item, -qty)
        self.credit(db, account, cost)
        db.execute("UPDATE merchant SET gold=gold-? WHERE id=?", (cost, merchant))
        db.execute("INSERT INTO merchant_inventory VALUES(?,?,?) ON CONFLICT(merchant,item) "
                   "DO UPDATE SET qty=qty+excluded.qty", (merchant, item, qty))
        return {"status": "sold", "gold": cost}

    def merchant_buy(self, db, account, body):
        merchant, item, qty = self.merchant_fields(body)
        cost = ITEMS[item][1] * qty
        stock = db.execute("SELECT qty FROM merchant_inventory WHERE merchant=? AND item=?",
                           (merchant, item)).fetchone()
        if not stock or stock[0] < qty:
            fail(409, "out_of_stock", "Merchant does not have enough of this item")
        self.credit(db, account, -cost)
        self.stack(db, account, item, qty)
        db.execute("UPDATE merchant_inventory SET qty=qty-? WHERE merchant=? AND item=?", (qty, merchant, item))
        db.execute("DELETE FROM merchant_inventory WHERE merchant=? AND item=? AND qty=0", (merchant, item))
        db.execute("UPDATE merchant SET gold=gold+? WHERE id=?", (cost, merchant))
        return {"status": "bought", "gold": cost}
