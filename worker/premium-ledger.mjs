/* INTERNAL FUTURE ADAPTER ONLY: not imported by the HTTP Worker.
 * No enabled provider, no real credit/redeem endpoint. Never pass an HTTP payload
 * directly here. A future adapter must bind an immutable account + SKU purchase
 * intent to a provider-confirmed settled receipt, via authenticated backend
 * verification and replay-safe provider transaction ID. See docs.
 */
import {CATALOG} from './account.mjs';
const catalog=new Map(CATALOG.map(p=>[p.sku,p]));
const exact=(v,keys)=>v&&typeof v==='object'&&!Array.isArray(v)&&Object.keys(v).length===keys.length&&keys.every(k=>Object.hasOwn(v,k));
const issue=code=>Object.assign(Error(code),{code});
const accountId=id=>typeof id==='string'&&/^[a-zA-Z0-9._~:@/-]{1,256}$/.test(id);
const operationId=id=>typeof id==='string'&&/^[a-f0-9]{32,64}$/.test(id);
const revision=n=>Number.isSafeInteger(n)&&n>=0&&n<Number.MAX_SAFE_INTEGER;
export async function recordTrustedLedgerEvent(db,userId,event){
 const keys=['operationId','expectedRevision','kind','sku','receiptKey'];
 if(!accountId(userId)||!exact(event,keys)||!operationId(event.operationId)||!revision(event.expectedRevision)||typeof event.sku!=='string')throw issue('invalid_ledger_event');
 const p=catalog.get(event.sku),credit=event.kind==='verified_credit',redeem=event.kind==='redeem';
 if(!p||(!credit&&!redeem)||credit&&(p.kind!=='currency'||typeof event.receiptKey!=='string'||! /^[a-f0-9]{64}$/.test(event.receiptKey))||redeem&&(p.kind!=='cosmetic'||event.receiptKey!==null))throw issue('invalid_ledger_event');
 let delta=credit?p.crystals:-p.cost;
 const read=()=>db.prepare('SELECT expected_revision,kind,sku,delta,receipt_key FROM premium_ledger WHERE user_id=? AND operation_id=?').bind(userId,event.operationId).first();
 const replay=(row)=>{
  if(row.expected_revision!==event.expectedRevision||row.kind!==event.kind||row.sku!==event.sku||row.delta!==delta||row.receipt_key!==event.receiptKey)throw issue('operation_conflict');
  return {recorded:true,replayed:true,revision:row.expected_revision+1};
 };
 const old=await read();if(old)return replay(old);
 try{
  await db.batch([
   db.prepare('INSERT INTO premium_wallets(user_id) VALUES(?) ON CONFLICT(user_id) DO NOTHING').bind(userId),
   db.prepare('INSERT INTO premium_ledger(user_id,operation_id,expected_revision,kind,sku,delta,receipt_key,created_at) VALUES(?,?,?,?,?,?,?,?)').bind(userId,event.operationId,event.expectedRevision,event.kind,event.sku,delta,event.receiptKey,Date.now())
  ]);
 }catch{
  const row=await read();if(row)return replay(row);
  throw issue('ledger_conflict'); // Includes receipt collision, insufficient balance, stale revision, duplicate entitlement.
 }
 return {recorded:true,replayed:false,revision:event.expectedRevision+1};
}
