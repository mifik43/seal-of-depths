"use strict";
(() => {
 const API="https://seal-of-depths-rpg.maroonstoat4096.chatgpt.site/api/godot/v1";
 const storageKey="seal-godot-session-v1";
 const keyRegex=/^SEAL3D-[a-f0-9]{64}$/, tokenRegex=/^SEAL3D-S-[a-f0-9]{64}$/;
 const $=id=>document.getElementById(id);
 let token="", account=null, slots=[], slotChoice=null, busy=false;
 try{const t=sessionStorage.getItem(storageKey);if(tokenRegex.test(t||""))token=t;}catch{}
 function session(value){token=tokenRegex.test(value||"")?value:"";try{if(token)sessionStorage.setItem(storageKey,token);else sessionStorage.removeItem(storageKey);}catch{}}
 function message(value,error=false){$("status").textContent=value;$("status").classList.toggle("error",error);}
 const errors={invalid_key:"Ключ входа неверен.",sign_in_required:"Сеанс закончился. Войди снова.",stale_save:"Слот уже изменён на другом устройстве. Обнови список.",invalid_save:"Код сохранения неверен. Используй код из 3D-игры.",rate_limited:"Слишком много запросов. Попробуй позже.",invalid_name:"Имя должно содержать от 1 до 32 символов.",server_error:"Сервер временно недоступен. Локальные сохранения не изменены.",database_unavailable:"База временно недоступна.",network_error:"Не удалось связаться с сервером. Проверь интернет."};
 function errorText(error){return errors[error.message]||"Запрос не выполнен. Попробуй позже.";}
 async function api(path,method="GET",body=null,auth=true){
  const h={Accept:"application/json"};if(auth&&token)h["X-Seal-Session"]=token;
  if(body!==null)h["Content-Type"]="application/json";
  const controller=new AbortController(),timer=setTimeout(()=>controller.abort(),15000);
  try{
   const r=await fetch(API+path,{method,headers:h,body:body===null?undefined:JSON.stringify(body),credentials:"omit",cache:"no-store",redirect:"error",signal:controller.signal});
   const data=await r.json();if(!r.ok||!data?.ok){
    if(r.status===401&&auth){session("");account=null;slots=[];render();}
    throw new Error(typeof data?.error==="string"?data.error:"server_error");
   }
   return data;
  }catch(e){if(e instanceof SyntaxError||e.name==="TypeError"||e.name==="AbortError")throw new Error("network_error");throw e;}finally{clearTimeout(timer);}
 }
 function button(text,callback,disabled=false){const b=document.createElement("button");b.type="button";b.textContent=text;b.disabled=disabled;b.addEventListener("click",callback);return b;}
 function render(){
  $("auth").hidden=!!account;$("cabinet").hidden=!account;
  if(!account){$("upload").hidden=true;$("download").hidden=true;$("issued").hidden=true;$("issued-key").value="";return;}
  $("display-name").textContent=account.displayName;
  const grid=$("slots");grid.replaceChildren();
  for(const s of slots){const c=document.createElement("article");c.className="card";
   const h=document.createElement("h2");h.textContent="Слот "+s.slot;c.append(h);
   const p=document.createElement("p");p.textContent=s.hero?s.hero.name+" · уровень "+s.hero.level+" · "+s.hero.region:"Пока пуст";c.append(p);
   if(s.updatedAt){const d=document.createElement("p");d.textContent="Обновлён: "+new Date(s.updatedAt).toLocaleString("ru-RU");c.append(d);}
   const row=document.createElement("div");row.className="actions";
   row.append(button("Записать",()=>{slotChoice=s;$("slot-number").textContent=s.slot;$("upload").hidden=false;$("save-code").value="";$("upload").scrollIntoView({block:"start"});}));
   row.append(button("Восстановить код",()=>operate(async()=>{const r=await api("/slots/"+s.slot);if(!r.code){message("Слот пуст.");return;}$("download").hidden=false;$("download-code").value=r.code;$("download").scrollIntoView({block:"start"});message("Код готов к переносу в игру.");}),!s.hero));
   c.append(row);grid.append(c);}
 }
 async function operate(fn){if(busy)return;busy=true;document.querySelectorAll("button").forEach(b=>{if(!b.disabled){b.disabled=true;b.dataset.locked="1";}});try{await fn();}catch(e){message(errorText(e),true);}finally{busy=false;document.querySelectorAll("[data-locked]").forEach(b=>{b.disabled=false;delete b.dataset.locked;});}}
 async function refresh(){const r=await api("/me");account=r.account;slots=r.slots;render();message("Личный кабинет готов.");}
 async function copy(el){el.focus();el.select();try{await navigator.clipboard.writeText(el.value);message("Скопировано.");}catch{message("Текст выделен. Скопируй его вручную.");}}
 $("register").addEventListener("submit",e=>{e.preventDefault();operate(async()=>{const displayName=$("name").value.trim();const r=await api("/register","POST",{displayName},false);session(r.token);account=r.account;render();$("issued-key").value=r.key;$("issued").hidden=false;$("name").value="";await refresh();message("Аккаунт создан. Сохрани личный ключ.");});});
 $("login").addEventListener("submit",e=>{e.preventDefault();operate(async()=>{const key=$("key").value.trim();$("key").value="";if(!keyRegex.test(key))throw new Error("invalid_key");const r=await api("/login","POST",{key},false);session(r.token);account=r.account;await refresh();});});
 $("copy-key").addEventListener("click",()=>copy($("issued-key")));
 $("hide-key").addEventListener("click",()=>{if(confirm("Ключ точно сохранён? Повторно он не отображается.")){$("issued").hidden=true;$("issued-key").value="";}});
 $("refresh").addEventListener("click",()=>operate(refresh));
 $("logout").addEventListener("click",()=>operate(async()=>{await api("/logout","POST",{});session("");account=null;slots=[];render();message("Сеанс отозван.");}));
 $("cancel-upload").addEventListener("click",()=>{$("upload").hidden=true;slotChoice=null;});
 $("save-confirm").addEventListener("click",()=>operate(async()=>{if(!slotChoice)return;const code=$("save-code").value.trim();if(code.length>350000||!code.startsWith("SEAL-GODOT-1:"))throw new Error("invalid_save");if(slotChoice.revision>0&&!confirm("Заменить существующую облачную копию?"))return;await api("/slots/"+slotChoice.slot,"PUT",{revision:slotChoice.revision,code});$("save-code").value="";$("upload").hidden=true;slotChoice=null;await refresh();message("Облачное сохранение записано.");}));
 $("copy-code").addEventListener("click",()=>copy($("download-code")));
 $("download-code-file").addEventListener("click",()=>{const url=URL.createObjectURL(new Blob([$("download-code").value],{type:"text/plain"}));const a=document.createElement("a");a.href=url;a.download="seal-depths-save.txt";a.click();setTimeout(()=>URL.revokeObjectURL(url),2000);});
 $("delete").addEventListener("click",()=>operate(async()=>{const key=$("delete-key").value.trim();$("delete-key").value="";if(!keyRegex.test(key))throw new Error("invalid_key");if(!confirm("Безвозвратно удалить аккаунт и четыре облачных слота?"))return;await api("/delete-account","POST",{key,confirm:true});session("");account=null;slots=[];render();message("Аккаунт и облачные слоты удалены. Локальный поход остался.");}));
 if(token)operate(refresh);else message("Создай новый аккаунт или войди по своему ключу.");
})();
