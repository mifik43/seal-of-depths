/* Explicit public solo shell allowlist. Add new local game modules here;
 * online.html, online.mjs, online.css, account/API routes never belong here.
 */
import {createHash} from 'node:crypto';
const SOLO_MODULES=new Set(['app','art','combat-motion','dungeon-assets','engine','interaction-effects',
  'materials','motion','navigation','patrol','sound','town-ui','town-world','town-assets','overworld','overworld-render','town-architecture','town-props3d','tactics','encounters','elements','city-chronicles','city-chronicle-ui','rune-trials','rune-trial-ui','story-paths','inventory','level-progress','desktop-controls','mobile-play','scene-props','gear-progression','professions','profession-ui','view','pwa']);
const FIXED=new Set(['/index.html','/style.css','/pwa.css','/inventory.css','/level-progress.css','/mobile-play.css','/desktop-controls.css','/manifest.webmanifest','/seal-icon.svg',
  '/seal-icon-192.png','/seal-icon-512.png','/seal-icon-maskable-512.png','/seal-apple-touch-180.png']);
export function publicShellPath(path){
  if(FIXED.has(path))return true;
  const module=/^\/([a-z0-9-]+)\.mjs$/.exec(path);
  return !!(module&&SOLO_MODULES.has(module[1])) ||
    /^\/(?:character|dungeon|material|town)-[a-z0-9-]+-v\d+\.webp$/.test(path);
}
export function generatePWA(assets,template,workerSource){
  const paths=Object.keys(assets).filter(publicShellPath).sort();
  for (const required of [...FIXED,...Array.from(SOLO_MODULES,m=>'/'+m+'.mjs')]){
    if(!paths.includes(required))throw Error('Missing required public shell asset: '+required);
  }
  const hash=createHash('sha256');
  hash.update('seal-public-shell-v1\0');
  hash.update(template);hash.update('\0');hash.update(workerSource);hash.update('\0');
  for (const path of paths){
    const value=assets[path];
    hash.update(path+'\0');
    hash.update(typeof value==='string'?value:Buffer.from(value.binary,'base64'));
    hash.update('\0');
  }
  const version=hash.digest('hex').slice(0,32);
  const serviceWorker='const BUILD_VERSION='+JSON.stringify(version)+';\nconst PUBLIC_PATHS=Object.freeze('+JSON.stringify(paths)+');\n'+template+'\n';
  return {version,paths,serviceWorker};
}
