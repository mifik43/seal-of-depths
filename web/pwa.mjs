/* Installation and offline state belong to the public shell only.
 * Never reads a hero save, an account, credentials, or personal API responses.
 */
const $=id=>document.getElementById(id);
const status=$('pwa-status'),installButton=$('pwa-install'),checkButton=$('pwa-check'),help=$('pwa-help'),update=$('pwa-update');
let installedPrompt=null,registration=null,failed=false,checking=false;
const solo=location.pathname==='/'||location.pathname==='/index.html';
const topLevel=window.self===window.top;
const standalone=()=>window.matchMedia('(display-mode: standalone)').matches||navigator.standalone===true;
const eligible=()=>topLevel&&window.isSecureContext&&'serviceWorker' in navigator;
function showStatus(message){if(status)status.textContent=message;}
function reflect(){
  if(installButton){
    installButton.hidden=standalone();
    installButton.textContent=installedPrompt?'Установить игру':'Как установить';
  }
  if(checkButton){checkButton.hidden=!eligible();checkButton.disabled=!registration||checking||navigator.onLine===false;}
  if(update)update.hidden=!registration?.waiting;
  if(!topLevel){
    showStatus('Для установки и автономной игры откройте игру в отдельной вкладке браузера.');
  }else if(!window.isSecureContext){
    showStatus('Для установки и автономной игры нужен HTTPS (или локальный localhost).');
  }else if(navigator.onLine===false){
    showStatus(solo?(navigator.serviceWorker?.controller?'Без сети. Одиночная игра использует подготовленную локальную копию. Кабинет и онлайн требуют подключения.':registration?.active?'Без сети. Автономная копия подготовлена для следующего открытия игры. Кабинет и онлайн требуют подключения.':'Без сети. Автономная копия ещё не подтверждена; кабинет и онлайн недоступны.')
      :'Без сети. Для входа в кабинет и сетевой игры требуется подключение; одиночная игра может быть доступна из локальной копии.');
  }else if(registration?.waiting){
    showStatus('Новая версия загружена. Сохраните поход, закройте все открытые вкладки игры и откройте её снова.');
  }else if(registration?.active){
    showStatus((standalone()?'Игра открыта как приложение. ':'')+'Одиночная игра подготовлена для автономного запуска.'+
      (navigator.serviceWorker?.controller?'':' При следующем открытии будет использована локальная копия.')+' Кабинет и онлайн требуют сети.');
  }else if(failed){
    showStatus('Подготовка автономной копии не удалась. Можно играть с сетью; повторите позже.');
  }else if(eligible()){
    showStatus('Подготавливаем одиночную игру для автономного запуска. Не закрывайте страницу.');
  }else{
    showStatus('Автономная установка недоступна в этом браузере. Одиночная игра работает при подключении.');
  }
}
function observe(worker){
  if(!worker)return;
  worker.addEventListener('statechange',()=>{
    if(worker.state==='redundant'&&!registration?.active)failed=true;
    reflect();
  });
}
async function initialize(){
  reflect();
  if(!eligible())return;
  try{
    registration=await navigator.serviceWorker.register('/sw.js',{scope:'/',updateViaCache:'none'});
    observe(registration.installing);
    registration.addEventListener('updatefound',()=>observe(registration.installing));
    navigator.serviceWorker.addEventListener('controllerchange',reflect);
    reflect();
  }catch{
    failed=true;
    reflect();
  }
}
window.addEventListener('beforeinstallprompt',event=>{
  if(!topLevel)return;
  event.preventDefault();
  installedPrompt=event;
  reflect();
});
window.addEventListener('appinstalled',()=>{installedPrompt=null;reflect();});
window.addEventListener('online',reflect);
window.addEventListener('offline',reflect);
window.matchMedia('(display-mode: standalone)').addEventListener?.('change',reflect);
installButton?.addEventListener('click',async()=>{
  if(installedPrompt){
    const prompt=installedPrompt;
    installedPrompt=null;
    try{await prompt.prompt();await prompt.userChoice;}catch{if(help)help.open=true;}
    reflect();
  }else if(help){
    help.open=!help.open;
    if(help.open)help.querySelector('summary')?.focus();
  }
});
checkButton?.addEventListener('click',async()=>{
  if(!registration||checking||navigator.onLine===false)return;
  checking=true;
  reflect();
  try{
    await registration.update();
    checking=false;
    reflect();
    if(!registration.waiting&&!registration.installing){
      showStatus('Проверка обновлений завершена. Если новая версия появится, сохраните поход перед закрытием вкладок.');
    }
  }catch{
    checking=false;
    reflect();
    showStatus('Не удалось проверить обновление. Текущая игра не изменена.');
  }
});
// An account link is not a cache fallback. The offline notice is only based
// on the browser's network hint; an apparently online server can still fail.
if(solo)for(const link of document.querySelectorAll('a[href="/online.html"]')){
  link.addEventListener('click',event=>{
    if(navigator.onLine===false){
      event.preventDefault();
      showStatus('Кабинет и онлайн требуют подключения. Сейчас одиночная игра остаётся доступной из локальной копии, если она была подготовлена.');
      status?.focus();
    }
  });
}

// Touch UI enhancement uses the existing pointer/keyboard controls; no
// simulation of combat, movement, character or account state is performed.
const touchToggle=$('pwa-touch'),sprint=$('pwa-sprint'),controlStyle=$('control-style');
const coarse=matchMedia('(pointer:coarse)');
let touch=coarse.matches||navigator.maxTouchPoints>0,sprintPointer=null;
try{
  const saved=localStorage.getItem('seal-depths-touch-ui');
  if(saved==='on'||saved==='off')touch=saved==='on';
}catch{}
function releaseSprint(){
  if(sprintPointer===null)return;
  sprintPointer=null;
  sprint?.setAttribute('aria-pressed','false');
  document.dispatchEvent(new KeyboardEvent('keyup',{key:'Shift',code:'ShiftLeft',bubbles:true}));
}
function refreshTouch(){
  const free=controlStyle?.textContent?.includes('свободное');
  document.documentElement.classList.toggle('pwa-touch',touch&&solo);
  if(touchToggle){
    touchToggle.setAttribute('aria-pressed',String(touch));
    touchToggle.textContent='Сенсорный режим: '+(touch?'вкл.':'выкл.');
  }
  if(sprint){
    sprint.hidden=!(touch&&free);
    if(sprint.hidden)releaseSprint();
  }
}
touchToggle?.addEventListener('click',()=>{
  touch=!touch;
  try{localStorage.setItem('seal-depths-touch-ui',touch?'on':'off');}catch{}
  refreshTouch();
});
if(controlStyle)new MutationObserver(refreshTouch).observe(controlStyle,{subtree:true,childList:true,characterData:true});
sprint?.addEventListener('pointerdown',event=>{
  if(event.button!==0||sprintPointer!==null||sprint.hidden)return;
  event.preventDefault();
  sprintPointer=event.pointerId;
  try{sprint.setPointerCapture?.(event.pointerId);}catch{}
  sprint.setAttribute('aria-pressed','true');
  document.dispatchEvent(new KeyboardEvent('keydown',{key:'Shift',code:'ShiftLeft',bubbles:true}));
});
for(const event of ['pointerup','pointercancel','lostpointercapture'])sprint?.addEventListener(event,e=>{if(e.pointerId===sprintPointer)releaseSprint()});
window.addEventListener('blur',releaseSprint);
document.addEventListener('visibilitychange',()=>{if(document.hidden)releaseSprint();});
refreshTouch();
initialize();
