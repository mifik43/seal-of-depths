import concurrent.futures
import json
import sqlite3
import tempfile
import threading
import time
import unittest
from pathlib import Path
from urllib.request import Request, urlopen
from urllib.error import HTTPError

from economy import Economy, EconomyError, MERCHANTS, HOUSES, buyer_fee, seller_fee, GAME_HOUR_SECONDS, HISTORY_SECONDS, ACTIVE_WINDOW_SECONDS, ACTIVE_RATE_UNITS
from server import LocalServer


class Clock:
    def __init__(self):
        self.value=1_800_000_000
    def __call__(self):
        return self.value
    def advance(self,seconds):
        self.value+=seconds


class EconomyTests(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory()
        self.path=Path(self.tmp.name)/"test.sqlite3"
        self.clock=Clock()
        self.e=Economy(self.path,self.clock)
        self.a=self.e.register("alice","sample-password-one")
        self.b=self.e.register("boris","sample-password-two")
        self.c=self.e.register("clara","sample-password-three")
        self.req=0

    def tearDown(self):
        self.tmp.cleanup()

    def do(self, player, action, **data):
        self.req+=1
        data.setdefault("request_id",f"req_{self.req:08d}")
        return self.e.mutate(player["token"],action,data)

    def state(self,p):return self.e.read(p["token"],"me")

    def list(self,kind="fixed",price=20,qty=2,buyout=0):
        return self.do(self.a,"listings/create",item="leather",qty=qty,kind=kind,price=price,
                       duration_hours=12,house="senate_chamber",buyout=buyout)["id"]

    def expect(self,code,func,*args,**kwargs):
        with self.assertRaises(EconomyError) as cm:func(*args,**kwargs)
        self.assertEqual(cm.exception.code,code)

    def assets(self):
        # Exclude finished history rows; current bid and offer are true escrow.
        db=self.e.connect()
        try:
            gold=db.execute("SELECT SUM(gold) FROM accounts").fetchone()[0]+db.execute("SELECT SUM(gold) FROM merchant").fetchone()[0]
            for row in db.execute("SELECT high_bid FROM listings WHERE status='open' AND bidder IS NOT NULL"):
                gold+=row[0]+buyer_fee(row[0])
            gold+=db.execute("SELECT COALESCE(SUM(offered_gold),0) FROM offers WHERE status='open'").fetchone()[0]
            gold+=db.execute("SELECT COALESCE(SUM(reward),0) FROM contracts WHERE status='open'").fetchone()[0]
            fees=db.execute("SELECT COALESCE(SUM(seller_fee+buyer_fee),0) FROM auction_history").fetchone()[0]
            items={}
            for sql in ("SELECT item,qty FROM inventory","SELECT item,qty FROM merchant_inventory","SELECT item,qty FROM listings WHERE status='open'"):
                for item,qty in db.execute(sql):items[item]=items.get(item,0)+qty
            for row in db.execute("SELECT offered FROM offers WHERE status='open'"):
                for item,qty in json.loads(row[0]).items():items[item]=items.get(item,0)+qty
            return gold+fees,items
        finally:db.close()

    def test_account_security_and_starter_once(self):
        before=self.state(self.a)
        self.expect("name_taken",self.e.register,"ALICE","another-password")
        self.expect("invalid_credentials",self.e.login,"alice","wrong-password-xyz")
        logged=self.e.login("ALICE","sample-password-one")
        self.assertEqual(self.e.read(logged["token"],"me"),before)
        db=self.e.connect()
        try:
            row=db.execute("SELECT * FROM accounts WHERE id=?",(self.a["account_id"],)).fetchone()
            self.assertNotEqual(row["password_hash"],b"sample-password-one")
            self.assertNotEqual(row["salt"],row["password_hash"])
            self.assertFalse(db.execute("SELECT 1 FROM sessions WHERE token_hash=?",(logged["token"],)).fetchone())
        finally:db.close()
        self.e.logout(logged["token"])
        self.expect("unauthorized",self.e.read,logged["token"],"me")

    def test_fixed_escrow_fees_history_and_replay(self):
        initial=self.assets()
        lid=self.list()
        self.assertEqual(self.state(self.a)["inventory"]["leather"],2)
        self.expect("invalid_purchase",self.do,self.a,"listings/buy",id=lid)
        one=self.do(self.b,"listings/buy",id=lid,request_id="retry_fixed_123")
        again=self.do(self.b,"listings/buy",id=lid,request_id="retry_fixed_123")
        self.assertEqual(one,again)
        self.expect("request_conflict",self.do,self.b,"listings/cancel",id=lid,request_id="retry_fixed_123")
        self.expect("listing_closed",self.do,self.c,"listings/buy",id=lid)
        self.assertEqual(self.state(self.a)["gold"],100+20-seller_fee(20))
        self.assertEqual(self.state(self.b)["gold"],100-20-buyer_fee(20))
        self.assertEqual(self.state(self.b)["inventory"]["leather"],6)
        self.assertEqual(self.e.read(self.c["token"],"history",{"house":"senate_chamber","item":"leather"})["history"][0]["price"],20)
        self.assertEqual(initial,self.assets())

    def test_bids_step_refund_own_raise_and_expiry(self):
        initial=self.assets()
        lid=self.list("auction",price=20)
        self.do(self.b,"listings/bid",id=lid,amount=20)
        self.expect("low_bid",self.do,self.c,"listings/bid",id=lid,amount=20)
        self.expect("cannot_cancel",self.do,self.a,"listings/cancel",id=lid)
        self.do(self.b,"listings/bid",id=lid,amount=30)
        self.assertEqual(self.state(self.b)["gold"],69)
        self.expect("low_bid",self.do,self.c,"listings/bid",id=lid,amount=31)  # ceil 5%=2
        self.do(self.c,"listings/bid",id=lid,amount=32)
        self.assertEqual(self.state(self.b)["gold"],100)
        self.assertEqual(self.state(self.c)["gold"],67)
        self.clock.advance(12*GAME_HOUR_SECONDS)
        # Settle expiry separately to distinguish conservation from crafting.
        with self.e.transaction() as db:self.e.expire(db)
        self.assertEqual(self.assets(),initial)
        # World crafts, if advanced later, deliberately transform ingredients.
        self.assertEqual(self.state(self.c)["inventory"]["leather"],6)
        self.assertEqual(self.state(self.a)["gold"],130)
        self.assertEqual(len(self.e.read(self.a["token"],"history")["history"]),1)

    def test_buyout_refunds_bid_and_settles_once(self):
        initial=self.assets()
        lid=self.list("auction",price=10,buyout=35)
        self.do(self.b,"listings/bid",id=lid,amount=20)
        self.expect("buyout_available",self.do,self.c,"listings/bid",id=lid,amount=35)
        self.do(self.c,"listings/buy",id=lid)
        self.assertEqual(self.state(self.b)["gold"],100)
        self.assertEqual(self.state(self.c)["gold"],64)
        self.assertEqual(self.assets(),initial)

    def test_cancel_and_insufficient_gold_atomic(self):
        lid=self.list(price=100)
        before=self.assets()
        self.expect("insufficient_gold",self.do,self.b,"listings/buy",id=lid)
        self.assertEqual(self.assets(),before)
        self.do(self.a,"listings/cancel",id=lid)
        self.assertEqual(self.state(self.a)["inventory"]["leather"],4)
        self.expect("listing_closed",self.do,self.a,"listings/cancel",id=lid)
        self.expect("invalid_item",self.do,self.a,"merchants/sell",merchant="earth_market",item="forged_currency",qty=1)
        self.expect("invalid_value",self.do,self.a,"merchants/sell",merchant="earth_market",item="leather",qty=True)

    def test_direct_trade_and_privacy(self):
        before=self.assets()
        oid=self.do(self.a,"offers/create",target=self.b["account_id"],
                    offered={"leather":2},requested={"wood":3},offered_gold=7,requested_gold=5,duration=120)["id"]
        self.assertEqual(self.e.read(self.c["token"],"offers")["offers"],[])
        self.expect("forbidden",self.do,self.c,"offers/accept",id=oid)
        self.expect("forbidden",self.do,self.a,"offers/accept",id=oid)
        self.do(self.b,"offers/accept",id=oid)
        self.assertEqual(self.state(self.a)["inventory"]["wood"],7)
        self.assertEqual(self.state(self.b)["inventory"]["leather"],6)
        self.assertEqual(self.state(self.a)["gold"],98)
        self.expect("offer_closed",self.do,self.b,"offers/accept",id=oid)
        self.assertEqual(self.assets(),before)

    def test_direct_insufficient_items_rolls_back_both(self):
        oid=self.do(self.a,"offers/create",target=self.b["account_id"],
                    offered={"leather":2},requested={"iron_ingot":25},offered_gold=3,requested_gold=10,duration=60)["id"]
        before=self.assets()
        self.expect("insufficient_items",self.do,self.b,"offers/accept",id=oid)
        self.assertEqual(before,self.assets())
        self.assertEqual(self.state(self.b)["gold"],100)
        self.do(self.b,"offers/cancel",id=oid)
        self.assertEqual(self.state(self.a)["gold"],100)
        self.assertEqual(self.state(self.a)["inventory"]["leather"],4)

    def test_merchant_real_stock_and_conservation(self):
        before=self.assets()
        # This item is absent from seeded merchant stock; player sale creates stock.
        self.expect("out_of_stock",self.do,self.b,"merchants/buy",merchant="earth_market",item="healing_potion",qty=1)
        self.do(self.a,"merchants/sell",merchant="earth_market",item="healing_potion",qty=1)
        self.do(self.b,"merchants/buy",merchant="earth_market",item="healing_potion",qty=1)
        self.assertEqual(self.state(self.b)["inventory"]["healing_potion"],3)
        self.assertEqual(self.assets(),before)

    def test_concurrent_purchase_only_one_buyer(self):
        before=self.assets();lid=self.list()
        def buy(p,req):
            try:return self.e.mutate(p["token"],"listings/buy",{"id":lid,"request_id":req})["status"]
            except EconomyError as e:return e.code
        with concurrent.futures.ThreadPoolExecutor(2) as pool:
            f1=pool.submit(buy,self.b,"concurrent_001")
            f2=pool.submit(buy,self.c,"concurrent_002")
            self.assertCountEqual([f1.result(),f2.result()],["sold","listing_closed"])
        self.assertEqual(self.assets(),before)

    def test_bounded_persistent_world_independent_of_players(self):
        # A client is active for this period. World simulation is still
        # autonomous between requests, not triggered by crafting actions.
        for _ in range(4):
            self.clock.advance(GAME_HOUR_SECONDS)
            self.e.sweep()
            world=self.e.read(self.a["token"],"world")
        staff={n["id"]:n for n in world["workshops"]}
        self.assertIn("reinforced_armor",staff["earth_smith_ivan"]["known"])
        self.assertIn("wooden_armor",staff["under_smith_krom"]["known"])
        self.assertIn("shield",staff["under_smith_krom"]["known"])
        self.assertGreater(staff["sky_tailor_sirin"]["crafted"],0)
        self.assertTrue(any(e["action"]=="transport" for e in world["events"]))
        reopened=Economy(self.path,self.clock)
        self.assertEqual(reopened.read(self.a["token"],"world")["tick"],4)
        self.clock.advance(500*GAME_HOUR_SECONDS*ACTIVE_RATE_UNITS)
        reopened.sweep()
        active=reopened.login("alice","sample-password-one")
        self.assertEqual(reopened.read(active["token"],"world")["tick"],52)
        self.assertEqual(reopened.read(active["token"],"world")["tick"],52)
        db=reopened.connect()
        try:
            self.assertFalse(db.execute("SELECT 1 FROM merchant_inventory WHERE qty<0").fetchone())
        finally:db.close()

    def test_background_worker_advances_without_http_or_player(self):
        for player in (self.a,self.b,self.c):self.e.logout(player["token"])
        server=LocalServer(("127.0.0.1",0),self.e,sweep_interval=.02)
        try:
            self.clock.advance(4*GAME_HOUR_SECONDS*ACTIVE_RATE_UNITS)
            deadline=time.monotonic()+2
            tick=0
            while time.monotonic()<deadline:
                db=self.e.connect()
                try:tick=db.execute("SELECT tick FROM world_state").fetchone()[0]
                finally:db.close()
                if tick>=4:break
                time.sleep(.02)
            self.assertEqual(tick,4)
        finally:server.server_close()

    def test_history_window_and_quest_items_blocked(self):
        lid=self.list();self.do(self.b,"listings/buy",id=lid)
        self.assertEqual(len(self.e.read(self.a["token"],"history")["history"]),1)
        self.clock.advance(HISTORY_SECONDS+1)
        self.assertEqual(self.e.read(self.a["token"],"history")["history"],[])
        self.expect("invalid_item",self.do,self.a,"merchants/sell",merchant="earth_market",item="seal_fragment",qty=1)

    def test_unity_array_fields_and_price_perspective(self):
        me=self.state(self.a)
        self.assertEqual({row["item"]:row["qty"] for row in me["stacks"]},me["inventory"])
        merchant=self.e.read(self.a["token"],"merchants")["merchants"][0]
        leather=next(row for row in merchant["stacks"] if row["item"]=="leather")
        self.assertEqual(leather["buy_price"],5);self.assertEqual(leather["sell_price"],3)
        oid=self.do(self.a,"offers/create",target=self.b["account_id"],offered={"leather":1},requested={"wood":1},offered_gold=0,requested_gold=0,duration=30)["id"]
        offer=self.e.read(self.b["token"],"offers")["offers"][0]
        self.assertEqual(offer["id"],oid)
        self.assertEqual(offer["offered_stacks"],[{"item":"leather","qty":1}])
        self.assertEqual(offer["requested_stacks"],[{"item":"wood","qty":1}])

    def _clock_state(self,e=None):
        db=(e or self.e).connect()
        try:
            tick=db.execute("SELECT tick FROM world_state").fetchone()[0]
            actual,remainder=db.execute("SELECT real_at,remainder_units FROM world_clock").fetchone()
            return tick,actual,remainder
        finally:db.close()

    def test_idle_01_percent_fraction_persists_across_restart_and_token_not_presence(self):
        # Unexpired signed-in tokens are NOT equivalent to active clients.
        self.clock.advance(ACTIVE_WINDOW_SECONDS)
        self.e.sweep()
        whole,_,remainder=self._clock_state()
        self.assertEqual(whole,ACTIVE_WINDOW_SECONDS//GAME_HOUR_SECONDS)
        self.assertEqual(remainder,0)
        self.clock.advance(GAME_HOUR_SECONDS*ACTIVE_RATE_UNITS//2)
        self.e.sweep()
        self.assertEqual(self._clock_state()[0],whole)
        self.assertEqual(self._clock_state()[2],GAME_HOUR_SECONDS*ACTIVE_RATE_UNITS//2)
        reopened=Economy(self.path,self.clock)
        self.assertEqual(self._clock_state(reopened),self._clock_state())
        self.clock.advance(GAME_HOUR_SECONDS*ACTIVE_RATE_UNITS//2)
        reopened.sweep()
        self.assertEqual(self._clock_state(reopened)[0],whole+1)
        self.assertEqual(self._clock_state(reopened)[2],0)
        # Re-authentication starts normal future accrual; does not retroactively
        # turn past idle wall time into normal-speed work.
        state=reopened.read(self.a["token"],"world")
        self.assertEqual(state["active_players"],1)
        self.assertEqual(state["tick"],whole+1)
        self.clock.advance(GAME_HOUR_SECONDS)
        reopened.sweep()
        self.assertEqual(self._clock_state(reopened)[0],whole+2)

    def test_last_player_logout_stops_normal_rate_but_others_keep_world_active(self):
        self.e.logout(self.a["token"]);self.e.logout(self.b["token"])
        self.clock.advance(GAME_HOUR_SECONDS)
        self.e.sweep()
        self.assertEqual(self._clock_state()[0],1)
        self.e.logout(self.c["token"])
        self.clock.advance(GAME_HOUR_SECONDS)
        self.e.sweep()
        self.assertEqual(self._clock_state()[0],1)
        self.assertEqual(self._clock_state()[2],GAME_HOUR_SECONDS)

    def test_world_clock_backwards_wall_time_does_not_duplicate_ticks(self):
        self.clock.advance(GAME_HOUR_SECONDS)
        self.e.sweep()
        before=self._clock_state()
        self.clock.value-=30
        self.e.sweep()
        self.assertEqual(self._clock_state(),before)
        self.clock.advance(30)
        self.e.sweep()
        self.assertEqual(self._clock_state(),before)

    def test_delivery_escrow_exact_transfer_and_replay(self):
        initial=self.assets()
        cid=self.do(self.a,"contracts/create",item="wood",qty=3,reward=27,duration_hours=2)["id"]
        self.assertEqual(self.state(self.a)["gold"],73)
        self.assertEqual(self.assets(),initial)
        open_contract=self.e.read(self.c["token"],"contracts")["contracts"][0]
        self.assertEqual(open_contract["id"],cid)
        self.assertFalse(open_contract["mine"])
        self.assertIn("wood",open_contract["title"])
        self.expect("forbidden",self.do,self.a,"contracts/fulfill",id=cid)
        self.expect("forbidden",self.do,self.b,"contracts/cancel",id=cid)
        receipt=self.do(self.b,"contracts/fulfill",id=cid,request_id="contract_retry_1")
        self.assertEqual(receipt["reward"],27)
        self.assertEqual(self.do(self.b,"contracts/fulfill",id=cid,request_id="contract_retry_1"),receipt)
        self.expect("request_conflict",self.do,self.b,"contracts/cancel",id=cid,request_id="contract_retry_1")
        self.expect("contract_closed",self.do,self.c,"contracts/fulfill",id=cid)
        self.expect("contract_closed",self.do,self.a,"contracts/cancel",id=cid)
        self.assertEqual(self.state(self.b)["gold"],127)
        self.assertEqual(self.state(self.b)["inventory"]["wood"],1)
        self.assertEqual(self.state(self.a)["inventory"]["wood"],7)
        self.assertEqual(self.e.read(self.c["token"],"contracts")["contracts"],[])
        closed=self.e.read(self.a["token"],"contracts")["contracts"][0]
        self.assertEqual(closed["status"],"fulfilled")
        self.assertEqual(closed["fulfiller"],self.b["account_id"])
        self.assertEqual(initial,self.assets())

    def test_delivery_validation_no_grants_and_failed_fulfillment_rollback(self):
        before=self.assets()
        base={"item":"wood","qty":3,"reward":15,"duration_hours":2}
        for fields,code in [
            ({"reward":101},"insufficient_gold"),({"reward":0},"invalid_value"),
            ({"qty":-1},"invalid_value"),({"qty":True},"invalid_value"),
            ({"duration_hours":49},"invalid_value"),({"item":"seal_fragment"},"invalid_item"),
            ({"title":"fake free gold"},"invalid_fields"),({"gold":500},"invalid_fields"),
        ]:
            self.expect(code,self.do,self.a,"contracts/create",**{**base,**fields})
        self.assertEqual(self.assets(),before)
        cid=self.do(self.a,"contracts/create",item="wood",qty=5,reward=10,duration_hours=3)["id"]
        escrowed=self.assets()
        self.expect("insufficient_items",self.do,self.b,"contracts/fulfill",id=cid)
        self.expect("invalid_fields",self.do,self.b,"contracts/fulfill",id=cid,qty=1,reward=10000)
        self.assertEqual(escrowed,self.assets())
        self.assertEqual(self.state(self.b)["inventory"]["wood"],4)
        one=self.do(self.a,"contracts/cancel",id=cid,request_id="contract_cancel_1")
        self.assertEqual(self.do(self.a,"contracts/cancel",id=cid,request_id="contract_cancel_1"),one)
        self.assertEqual(self.state(self.a)["gold"],100)
        self.assertEqual(before,self.assets())

    def test_delivery_expires_refunds_once_even_if_replayed_after_restart(self):
        cid=self.do(self.a,"contracts/create",item="leather",qty=2,reward=35,duration_hours=1,request_id="contract_create_1")["id"]
        self.clock.advance(GAME_HOUR_SECONDS)
        with self.e.transaction() as db:self.e.expire(db)
        self.assertEqual(self.state(self.a)["gold"],100)
        reopened=Economy(self.path,self.clock)
        reopened.sweep()
        self.assertEqual(reopened.read(self.a["token"],"me")["gold"],100)
        same=reopened.mutate(self.a["token"],"contracts/create",{"request_id":"contract_create_1","item":"leather","qty":2,"reward":35,"duration_hours":1})
        self.assertEqual(same["id"],cid)
        self.assertEqual(reopened.read(self.a["token"],"contracts")["contracts"][0]["status"],"expired")
        self.assertEqual(reopened.read(self.b["token"],"contracts")["contracts"],[])
        self.expect("contract_closed",self.do,self.b,"contracts/fulfill",id=cid)

    def test_concurrent_delivery_only_one_reward_and_exact_stack(self):
        before=self.assets()
        cid=self.do(self.a,"contracts/create",item="wood",qty=2,reward=20,duration_hours=1)["id"]
        def complete(player,req):
            try:return self.e.mutate(player["token"],"contracts/fulfill",{"id":cid,"request_id":req})["status"]
            except EconomyError as e:return e.code
        with concurrent.futures.ThreadPoolExecutor(2) as pool:
            f1=pool.submit(complete,self.b,"contract_race_1")
            f2=pool.submit(complete,self.c,"contract_race_2")
            self.assertCountEqual([f1.result(),f2.result()],["fulfilled","contract_closed"])
        self.assertEqual(self.state(self.a)["inventory"]["wood"],6)
        self.assertEqual(self.state(self.a)["gold"],80)
        self.assertCountEqual([self.state(self.b)["gold"],self.state(self.c)["gold"]],[100,120])
        self.assertEqual(before,self.assets())

    def test_cancel_vs_delivery_atomic(self):
        before=self.assets()
        cid=self.do(self.a,"contracts/create",item="wood",qty=2,reward=25,duration_hours=1)["id"]
        def execute(player,action,request_id):
            try:return self.e.mutate(player["token"],action,{"id":cid,"request_id":request_id})["status"]
            except EconomyError as e:return e.code
        with concurrent.futures.ThreadPoolExecutor(2) as pool:
            f1=pool.submit(execute,self.a,"contracts/cancel","contract_race_cancel")
            f2=pool.submit(execute,self.b,"contracts/fulfill","contract_race_fulfill")
            self.assertIn([f1.result(),f2.result()],[["cancelled","contract_closed"],["contract_closed","fulfilled"]])
        self.assertEqual(before,self.assets())

    def test_legacy_db_upgrade_adds_contract_table_without_profile_reset(self):
        # Simulate the old initialized schema: legacy tables already contain
        # real balance/inventory and the new table has not been installed.
        self.do(self.a,"merchants/sell",merchant="earth_market",item="leather",qty=1)
        before=self.state(self.a)
        db=self.e.connect()
        try:
            db.execute("DROP TABLE contracts")
            db.execute("DROP TABLE world_presence")
            db.execute("DROP TABLE world_clock")
        finally:db.close()
        reopened=Economy(self.path,self.clock)
        self.assertEqual(reopened.read(self.a["token"],"me"),before)
        self.assertEqual(reopened.read(self.a["token"],"contracts")["contracts"],[])
        cid=reopened.mutate(self.a["token"],"contracts/create",{
            "request_id":"migration_contract","item":"wood","qty":1,"reward":15,"duration_hours":1})["id"]
        self.assertEqual(reopened.read(self.b["token"],"contracts")["contracts"][0]["id"],cid)

    def test_expired_offer_refund_and_history_retention(self):
        oid=self.do(self.a,"offers/create",target=self.b["account_id"],
                    offered={"leather":1},requested={"wood":1},offered_gold=3,requested_gold=0,duration=30)["id"]
        self.clock.advance(31)
        self.expect("offer_closed",self.do,self.b,"offers/accept",id=oid)
        self.assertEqual(self.state(self.a)["gold"],100)
        self.assertEqual(self.state(self.a)["inventory"]["leather"],4)
        self.assertEqual(self.e.read(self.b["token"],"offers")["offers"][0]["status"],"expired")


class HttpTests(unittest.TestCase):
    def test_real_json_entrypoint(self):
        with tempfile.TemporaryDirectory() as d:
            economy=Economy(Path(d)/"http.sqlite3")
            server=LocalServer(("127.0.0.1",0),economy)
            thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
            base=f"http://127.0.0.1:{server.server_port}/v1/"
            def call(path,body=None,token=None):
                headers={}
                if token:headers["Authorization"]="Bearer "+token
                if body is not None:headers["Content-Type"]="application/json"
                req=Request(base+path,data=None if body is None else json.dumps(body).encode(),headers=headers)
                try:
                    with urlopen(req,timeout=10) as r:return r.status,json.load(r)
                except HTTPError as r:return r.code,json.load(r)
            try:
                self.assertEqual(call("health")[0],200)
                code,a=call("register",{"username":"online_alice","password":"testing-password-1"})
                self.assertEqual(code,201)
                code,b=call("register",{"username":"online_boris","password":"testing-password-2"})
                self.assertEqual(code,201)
                self.assertEqual(call("me")[0],401)
                code,res=call("listings/create",{"request_id":"http_create_01","item":"leather","qty":1,
                                                "kind":"fixed","price":7,"duration_hours":12,
                                                "house":"wind_exchange","buyout":0},a["token"])
                self.assertEqual(code,200)
                lid=res["id"]
                self.assertEqual(call("listings?house=wind_exchange",token=b["token"])[1]["listings"][0]["id"],lid)
                self.assertEqual(call("listings/buy",{"request_id":"http_buy_0001","id":lid},b["token"])[0],200)
                self.assertEqual(call("me",token=b["token"])[1]["inventory"]["leather"],5)
                code,job=call("contracts/create",{"request_id":"http_contract_1","item":"wood","qty":2,
                                                  "reward":12,"duration_hours":4},a["token"])
                self.assertEqual(code,200)
                cid=job["id"]
                self.assertEqual(call("contracts",token=b["token"])[1]["contracts"][0]["id"],cid)
                self.assertEqual(call("contracts/fulfill",{"request_id":"http_complete_1","id":cid},b["token"])[0],200)
                self.assertEqual(call("me",token=b["token"])[1]["inventory"]["wood"],2)
                self.assertEqual(call("me",token=a["token"])[1]["inventory"]["wood"],6)
                self.assertEqual(call("logout",{},b["token"])[0],200)
                self.assertEqual(call("me",token=b["token"])[0],401)
            finally:
                server.shutdown();server.server_close();thread.join(timeout=3)


if __name__=="__main__":unittest.main(verbosity=2)
