import {DatabaseSync} from 'node:sqlite';
import {readFileSync} from 'node:fs';
const migrations=['0000_accounts_rooms.sql','0001_account.sql','0002_godot_accounts.sql'].map(f=>readFileSync(new URL('../drizzle/'+f,import.meta.url),'utf8')).join('\n');
export function makeDB(){const db=new DatabaseSync(':memory:');db.exec('PRAGMA foreign_keys=ON');db.exec(migrations.replaceAll('--> statement-breakpoint',''));class Statement{constructor(sql,args=[]){this.sql=sql;this.args=args}bind(...args){return new Statement(this.sql,args)} first(){return Promise.resolve(db.prepare(this.sql).get(...this.args)||null)} all(){return Promise.resolve({results:db.prepare(this.sql).all(...this.args)})} execute(){let r=db.prepare(this.sql).run(...this.args);return {success:true,meta:{changes:Number(r.changes)}}} run(){return Promise.resolve(this.execute())}}
 return {raw:db,prepare:sql=>new Statement(sql),batch(statements){db.exec('BEGIN');try{let result=statements.map(s=>s.execute());db.exec('COMMIT');return Promise.resolve(result)}catch(e){db.exec('ROLLBACK');throw e}}}
}
