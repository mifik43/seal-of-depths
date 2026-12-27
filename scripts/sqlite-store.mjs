/** Persistent Node implementation of the small D1 interface used by the Worker.
 * Only for the standalone host; the Sites Worker still uses its managed D1 binding.
 */
import {DatabaseSync} from 'node:sqlite';
import {readFileSync,readdirSync} from 'node:fs';
import {join} from 'node:path';
import {createHash} from 'node:crypto';
export function openSQLite(filename,{migrations=new URL('../drizzle/',import.meta.url)}={}){
 const db=new DatabaseSync(filename);db.exec('PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;');
 db.exec('CREATE TABLE IF NOT EXISTS local_migrations(name TEXT PRIMARY KEY, sha TEXT NOT NULL, applied_at INTEGER NOT NULL)');
 for(const name of readdirSync(migrations).filter(v=>/^\d{4}_[a-z0-9_]+\.sql$/.test(v)).sort()){
  const sql=readFileSync(new URL(name,migrations),'utf8'),sum=createHash('sha256').update(sql).digest('hex'),prior=db.prepare('SELECT sha FROM local_migrations WHERE name=?').get(name);
  if(prior){if(prior.sha!==sum){db.close();throw Error('Applied migration changed: '+name)}continue}
  db.exec('BEGIN IMMEDIATE');try{db.exec(sql.replaceAll('--> statement-breakpoint',''));db.prepare('INSERT INTO local_migrations VALUES(?,?,?)').run(name,sum,Date.now());db.exec('COMMIT')}catch(e){db.exec('ROLLBACK');db.close();throw e}
 }
 class Statement{constructor(sql,args=[]){this.sql=sql;this.args=args}bind(...args){return new Statement(this.sql,args)} first(){return Promise.resolve(db.prepare(this.sql).get(...this.args)||null)} all(){return Promise.resolve({results:db.prepare(this.sql).all(...this.args)})} execute(){const r=db.prepare(this.sql).run(...this.args);return {success:true,meta:{changes:Number(r.changes)}}} run(){return Promise.resolve(this.execute())}}
 return {raw:db,prepare:sql=>new Statement(sql),batch(statements){db.exec('BEGIN IMMEDIATE');try{const result=statements.map(s=>s.execute());db.exec('COMMIT');return Promise.resolve(result)}catch(e){db.exec('ROLLBACK');throw e}},close(){db.close()}}
}
