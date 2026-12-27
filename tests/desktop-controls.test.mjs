import test from 'node:test';
import assert from 'node:assert/strict';
import {DEFAULT_DESKTOP_PREFS,normalizeDesktopPrefs,readDesktopPrefs,saveDesktopPrefs,DESKTOP_PREF_KEY,adjustedLook,COMBAT_KEYS,COMBAT_LABELS} from '../web/desktop-controls.mjs';
import {publicShellPath} from '../scripts/pwa-build.mjs';
test('valid desktop preferences normalize and preserve old grid saves without touching mobile',()=>{
 assert.deepEqual(normalizeDesktopPrefs(null,'grid'),{mode:'steps',sensitivity:1,invertY:false});
 assert.deepEqual(normalizeDesktopPrefs({mode:'other',sensitivity:100,invertY:'true'}),{mode:'fps',sensitivity:2.5,invertY:false});
 const map=new Map([['seal-depths-mobile-scheme','joystick']]);
 const storage={getItem:k=>map.get(k),setItem:(k,v)=>map.set(k,v)};
 assert.deepEqual(readDesktopPrefs(storage),DEFAULT_DESKTOP_PREFS);
 saveDesktopPrefs(storage,{mode:'drag',sensitivity:1.55,invertY:true});
 assert.deepEqual(readDesktopPrefs(storage),{mode:'drag',sensitivity:1.55,invertY:true});
 assert.equal(map.get('seal-depths-mobile-scheme'),'joystick');
 assert.ok(map.has(DESKTOP_PREF_KEY));
});
test('look sensitivity and invert Y do not change game input semantics',()=>{
 assert.deepEqual(adjustedLook(100,50,{mode:'fps',sensitivity:2,invertY:true}),{dx:200,dy:-100});
 assert.deepEqual(adjustedLook(100,50,{mode:'drag',sensitivity:.5,invertY:false}),{dx:50,dy:25});
});
test('each combat key maps to the real action, PWA shell includes controls only',()=>{
 assert.deepEqual(Object.values(COMBAT_LABELS),['1','2','3','4','5','6','7']);
 for(const [id,n] of Object.entries(COMBAT_LABELS))assert.equal(COMBAT_KEYS['Digit'+n],id);
 assert.equal(COMBAT_KEYS.Space,'attack');
 assert.equal(publicShellPath('/desktop-controls.mjs'),true);assert.equal(publicShellPath('/desktop-controls.css'),true);assert.equal(publicShellPath('/online.mjs'),false);
});
