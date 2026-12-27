/** Desktop-only input preferences. No game state, rewards or save changes. */
export const DESKTOP_MODES=Object.freeze(['fps','drag','steps']);
export const DESKTOP_PREF_KEY='seal-depths-desktop-controls-v1';
export const DEFAULT_DESKTOP_PREFS=Object.freeze({mode:'fps',sensitivity:1,invertY:false});
export function normalizeDesktopPrefs(raw,legacy){
 const oldMode=legacy==='classic'||legacy==='grid'?'steps':'fps';
 return {mode:DESKTOP_MODES.includes(raw?.mode)?raw.mode:oldMode,sensitivity:typeof raw?.sensitivity==='number'&&Number.isFinite(raw.sensitivity)?Math.round(Math.max(.35,Math.min(2.5,raw.sensitivity))*20)/20:1,invertY:raw?.invertY===true};
}
export function readDesktopPrefs(storage){
 try{storage??=globalThis.localStorage;return normalizeDesktopPrefs(JSON.parse(storage.getItem(DESKTOP_PREF_KEY)||'null'),storage.getItem('seal-depths-controls'))}catch{return {...DEFAULT_DESKTOP_PREFS}}
}
export function saveDesktopPrefs(storage,value){
 const normalized=normalizeDesktopPrefs(value);
 try{storage??=globalThis.localStorage;storage.setItem(DESKTOP_PREF_KEY,JSON.stringify(normalized))}catch{}
 return normalized;
}
export function adjustedLook(dx,dy,prefs){
 const {sensitivity,invertY}=normalizeDesktopPrefs(prefs);
 return {dx:dx*sensitivity,dy:dy*sensitivity*(invertY?-1:1)};
}
export const COMBAT_KEYS=Object.freeze({Digit1:'attack',Numpad1:'attack',Space:'attack',Digit2:'skill',Numpad2:'skill',Digit3:'special',Numpad3:'special',Digit4:'guard',Numpad4:'guard',Digit5:'potion',Numpad5:'potion',Digit6:'ether',Numpad6:'ether',Digit7:'retreat',Numpad7:'retreat'});
export const COMBAT_LABELS=Object.freeze({attack:'1',skill:'2',special:'3',guard:'4',potion:'5',ether:'6',retreat:'7'});
export function desktopLayout(){return !matchMedia('(max-width:760px), (max-width:1100px) and (max-height:550px)').matches}
export function editableTarget(el){return !!el?.closest?.('input,textarea,select,[contenteditable=true]')}
/** Call only inside a trusted click; unsupported browser stays playable by drag. */
export async function requestLookLock(canvas,onFallback){
 try{
   if(typeof canvas.requestPointerLock!=='function')throw Error('capture unavailable');
   await canvas.requestPointerLock();return true;
 }catch{onFallback?.();return false}
}
